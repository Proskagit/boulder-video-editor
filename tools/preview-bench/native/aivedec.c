/*
 * Phase 65 / D085 §1 — the prototype of variant B: a decoder inside the process (NOT product code).
 *
 * A thin shim over FFmpeg's libraries (libavformat, libavcodec, libavfilter, libavutil — an LGPL build, dynamically linked):
 * the file and the decoder stay open, a seek is av_seek_frame + decoding from the key frame, and the app's own filter graph
 * (scale → [zscale → lut3d] → format=bgra) runs through libavfilter and is kept across seeks. The C# bench
 * (tools/preview-bench, InprocDecoder.cs) calls it through P/Invoke.
 *
 * Build (x64 Native Tools / vcvars64):  see build-native.ps1
 */
#include <stdio.h>
#include <string.h>
#include <libavformat/avformat.h>
#include <libavcodec/avcodec.h>
#include <libavfilter/avfilter.h>
#include <libavfilter/buffersrc.h>
#include <libavfilter/buffersink.h>
#include <libavutil/hwcontext.h>
#include <libavutil/opt.h>
#include <libavutil/pixdesc.h>

#define EXPORT __declspec(dllexport)

typedef struct Dec {
    AVFormatContext *fmt;
    AVCodecContext *dec;
    int si;
    AVRational tb;
    AVBufferRef *hwdev;
    enum AVPixelFormat hwfmt;
    AVPacket *pkt;
    AVFrame *frm, *sw, *out;
    AVFilterGraph *graph;
    AVFilterContext *src, *sink;
    char filters[4096];
    int gw, gh, gfmt, gcs, grange;   /* the frame properties the graph was built for */
    int filter_threads;
    int sent_eof;
    int64_t target;                  /* the first pts wanted after a seek (INT64_MIN: none) */
    int keyframe_mode;               /* after a seek: deliver the first decoded frame whatever its pts */
    /* statistics of the last aive_read */
    int skipped, decoded_total, graph_builds;
    double last_open_ms;
} Dec;

static void set_err(char *err, int len, const char *what, int code)
{
    char buf[256];
    if (!err || len <= 0) return;
    av_strerror(code, buf, sizeof buf);
    snprintf(err, len, "%s: %s", what, buf);
}

static enum AVPixelFormat get_hw_format(AVCodecContext *ctx, const enum AVPixelFormat *fmts)
{
    Dec *d = ctx->opaque;
    for (const enum AVPixelFormat *p = fmts; *p != AV_PIX_FMT_NONE; p++)
        if (*p == d->hwfmt) return *p;
    return fmts[0];   /* the hardware cannot decode it: software */
}

EXPORT void aive_close(Dec *d)
{
    if (!d) return;
    avfilter_graph_free(&d->graph);
    av_frame_free(&d->frm);
    av_frame_free(&d->sw);
    av_frame_free(&d->out);
    av_packet_free(&d->pkt);
    avcodec_free_context(&d->dec);
    avformat_close_input(&d->fmt);
    av_buffer_unref(&d->hwdev);
    av_free(d);
}

/* hw: 0 software, 1 D3D11VA, 2 CUDA (NVDEC). threads: 0 auto. slice_only: frame threads off (lower latency). */
EXPORT Dec *aive_open(const char *path, const char *filters, int hw, int threads, int slice_only, int filter_threads,
                      char *err, int errlen)
{
    Dec *d = av_mallocz(sizeof *d);
    const AVCodec *codec = NULL;
    int r;
    if (!d) return NULL;
    d->target = INT64_MIN;
    d->filter_threads = filter_threads;
    snprintf(d->filters, sizeof d->filters, "%s", filters);
    if ((r = avformat_open_input(&d->fmt, path, NULL, NULL)) < 0) { set_err(err, errlen, "open", r); goto fail; }
    if ((r = avformat_find_stream_info(d->fmt, NULL)) < 0) { set_err(err, errlen, "stream info", r); goto fail; }
    if ((r = av_find_best_stream(d->fmt, AVMEDIA_TYPE_VIDEO, -1, -1, &codec, 0)) < 0) { set_err(err, errlen, "video stream", r); goto fail; }
    d->si = r;
    d->tb = d->fmt->streams[r]->time_base;
    for (unsigned i = 0; i < d->fmt->nb_streams; i++)
        if ((int)i != d->si) d->fmt->streams[i]->discard = AVDISCARD_ALL;
    d->dec = avcodec_alloc_context3(codec);
    avcodec_parameters_to_context(d->dec, d->fmt->streams[r]->codecpar);
    d->dec->pkt_timebase = d->tb;
    d->dec->opaque = d;
    d->dec->thread_count = threads;
    if (slice_only) d->dec->thread_type = FF_THREAD_SLICE;
    if (hw) {
        enum AVHWDeviceType type = hw == 2 ? AV_HWDEVICE_TYPE_CUDA : AV_HWDEVICE_TYPE_D3D11VA;
        d->hwfmt = hw == 2 ? AV_PIX_FMT_CUDA : AV_PIX_FMT_D3D11;
        if ((r = av_hwdevice_ctx_create(&d->hwdev, type, NULL, NULL, 0)) < 0) { set_err(err, errlen, "hw device", r); goto fail; }
        d->dec->hw_device_ctx = av_buffer_ref(d->hwdev);
        d->dec->get_format = get_hw_format;
    }
    if ((r = avcodec_open2(d->dec, codec, NULL)) < 0) { set_err(err, errlen, "codec open", r); goto fail; }
    d->pkt = av_packet_alloc();
    d->frm = av_frame_alloc();
    d->sw = av_frame_alloc();
    d->out = av_frame_alloc();
    return d;
fail:
    aive_close(d);
    return NULL;
}

/* Stream time base as num/den, the stream's start time in its units. */
EXPORT void aive_info(Dec *d, int *tb_num, int *tb_den, int64_t *start_pts, int *width, int *height)
{
    AVStream *s = d->fmt->streams[d->si];
    *tb_num = d->tb.num; *tb_den = d->tb.den;
    *start_pts = s->start_time;
    *width = s->codecpar->width; *height = s->codecpar->height;
}

/* A seek to `pts` (stream units): the key frame at or before it; decoding resumes there. keyframe_mode: the next read
 * returns that key frame (the scrub's fast picture); else the first frame at or after pts. */
EXPORT int aive_seek(Dec *d, int64_t pts, int keyframe_mode)
{
    int r = av_seek_frame(d->fmt, d->si, pts, AVSEEK_FLAG_BACKWARD);
    if (r < 0) return r;
    avcodec_flush_buffers(d->dec);
    d->sent_eof = 0;
    d->target = pts;
    d->keyframe_mode = keyframe_mode;
    return 0;
}

/* The next decoded frame in d->frm: 1, 0 at the end, < 0 an error. */
static int decode_next(Dec *d)
{
    for (;;) {
        int r = avcodec_receive_frame(d->dec, d->frm);
        if (r == 0) { d->decoded_total++; return 1; }
        if (r == AVERROR_EOF) return 0;
        if (r != AVERROR(EAGAIN)) return r;
        if (d->sent_eof) return 0;
        r = av_read_frame(d->fmt, d->pkt);
        if (r < 0) {
            d->sent_eof = 1;
            avcodec_send_packet(d->dec, NULL);
            continue;
        }
        if (d->pkt->stream_index != d->si) { av_packet_unref(d->pkt); continue; }
        r = avcodec_send_packet(d->dec, d->pkt);
        av_packet_unref(d->pkt);
        if (r < 0 && r != AVERROR(EAGAIN)) return r;
    }
}

static int build_graph(Dec *d, const AVFrame *f)
{
    char args[512];
    int r;
    AVFilterInOut *in = avfilter_inout_alloc(), *out = avfilter_inout_alloc();
    avfilter_graph_free(&d->graph);
    d->graph = avfilter_graph_alloc();
    if (d->filter_threads >= 0) av_opt_set_int(d->graph, "threads", d->filter_threads, 0);
    snprintf(args, sizeof args,
             "video_size=%dx%d:pix_fmt=%d:time_base=%d/%d:pixel_aspect=%d/%d:colorspace=%d:range=%d",
             f->width, f->height, f->format, d->tb.num, d->tb.den,
             f->sample_aspect_ratio.num ? f->sample_aspect_ratio.num : 1, f->sample_aspect_ratio.den ? f->sample_aspect_ratio.den : 1,
             f->colorspace, f->color_range);
    if ((r = avfilter_graph_create_filter(&d->src, avfilter_get_by_name("buffer"), "in", args, NULL, d->graph)) < 0) goto done;
    if ((r = avfilter_graph_create_filter(&d->sink, avfilter_get_by_name("buffersink"), "out", NULL, NULL, d->graph)) < 0) goto done;
    out->name = av_strdup("in"); out->filter_ctx = d->src; out->pad_idx = 0; out->next = NULL;
    in->name = av_strdup("out"); in->filter_ctx = d->sink; in->pad_idx = 0; in->next = NULL;
    if ((r = avfilter_graph_parse_ptr(d->graph, d->filters, &in, &out, NULL)) < 0) goto done;
    if ((r = avfilter_graph_config(d->graph, NULL)) < 0) goto done;
    d->gw = f->width; d->gh = f->height; d->gfmt = f->format; d->gcs = f->colorspace; d->grange = f->color_range;
    d->graph_builds++;
done:
    avfilter_inout_free(&in);
    avfilter_inout_free(&out);
    return r;
}

/* Decodes up to the wanted frame, filters it, and returns 1 with *data / *linesize pointing at the BGRA picture (valid until
 * the next call), its pts, size; 0 at the end; < 0 an error. Frames before a seek's target are decoded, not filtered. */
EXPORT int aive_read(Dec *d, uint8_t **data, int *linesize, int64_t *pts, int *width, int *height, int *skipped)
{
    int r;
    AVFrame *src;
    d->skipped = 0;
    for (;;) {
        r = decode_next(d);
        if (r <= 0) return r;
        int64_t p = d->frm->best_effort_timestamp != AV_NOPTS_VALUE ? d->frm->best_effort_timestamp : d->frm->pts;
        if (d->target != INT64_MIN && !d->keyframe_mode && p < d->target) {
            d->skipped++;
            av_frame_unref(d->frm);
            continue;
        }
        d->target = INT64_MIN;
        d->keyframe_mode = 0;
        *pts = p;
        break;
    }
    src = d->frm;
    if (d->frm->format == d->hwfmt && d->hwdev) {
        av_frame_unref(d->sw);
        if ((r = av_hwframe_transfer_data(d->sw, d->frm, 0)) < 0) return r;
        av_frame_copy_props(d->sw, d->frm);
        src = d->sw;
    }
    if (!d->graph || src->width != d->gw || src->height != d->gh || src->format != d->gfmt || src->colorspace != d->gcs ||
        src->color_range != d->grange)
        if ((r = build_graph(d, src)) < 0) return r;
    if ((r = av_buffersrc_add_frame_flags(d->src, src, AV_BUFFERSRC_FLAG_KEEP_REF)) < 0) return r;
    av_frame_unref(d->frm);
    av_frame_unref(d->out);
    if ((r = av_buffersink_get_frame(d->sink, d->out)) < 0) return r;
    *data = d->out->data[0];
    *linesize = d->out->linesize[0];
    *width = d->out->width;
    *height = d->out->height;
    *skipped = d->skipped;
    return 1;
}

EXPORT void aive_stats(Dec *d, int *decoded_total, int *graph_builds)
{
    *decoded_total = d->decoded_total;
    *graph_builds = d->graph_builds;
}

EXPORT const char *aive_versions(void)
{
    static char buf[256];
    snprintf(buf, sizeof buf, "avformat %s, avcodec %s, avfilter %s, avutil %s", AV_STRINGIFY(LIBAVFORMAT_VERSION),
             AV_STRINGIFY(LIBAVCODEC_VERSION), AV_STRINGIFY(LIBAVFILTER_VERSION), AV_STRINGIFY(LIBAVUTIL_VERSION));
    return buf;
}
