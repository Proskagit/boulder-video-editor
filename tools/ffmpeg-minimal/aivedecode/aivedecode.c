/*
 * aivedecode — the Preview's and the export's decoder inside Boulder Video Editor (DECISIONS.md D085 §3).
 *
 * A small C shim over FFmpeg's libraries (libavformat, libavcodec, libavfilter, libavutil) of the LGPL decode-only build that
 * tools/ffmpeg-minimal/build.sh makes from the same sources as ffmpeg.exe; dynamically linked (the DLLs stay replaceable).
 * The application calls it through P/Invoke (src/Video/InProcess/NativeDecoder.cs) and never sees FFmpeg's structures.
 *
 * - The file and the decoder stay open: a seek is av_seek_frame (the key frame at or before the point) + decoding forward; the
 *   frames before the wanted one are decoded but not filtered.
 * - After a seek to T the first frame returned is the last frame at or before T (or the first frame when none is) — the same
 *   «first frame at or before the sample point» FfmpegVideoDecoder's preroll gives; then every following frame in order.
 * - The application's own -vf graph (FfmpegVideoDecoder.FilterGraph: scale → [zscale → lut3d] → format=bgra) runs through
 *   libavfilter and is kept across seeks.
 * - D3D11VA (Windows' own API) when asked and available; its frame is downloaded and repacked losslessly into the software
 *   decoder's pixel format (NV12 → yuv420p, P010 → yuv420p10le) before the graph, so the bytes equal software decoding's.
 *
 * Licence: this file is part of Boulder Video Editor; the FFmpeg libraries it links are LGPL-2.1-or-later.
 */
#include <stdio.h>
#include <string.h>
#include <libavformat/avformat.h>
#include <libavcodec/avcodec.h>
#include <libavfilter/avfilter.h>
#include <libavfilter/buffersrc.h>
#include <libavfilter/buffersink.h>
#include <libavutil/display.h>
#include <libavutil/hwcontext.h>
#include <libavutil/opt.h>
#include <libavutil/pixdesc.h>

#ifdef _WIN32
#define EXPORT __declspec(dllexport)
#else
#define EXPORT __attribute__((visibility("default")))
#endif

#define AIVED_API_VERSION 3

typedef struct Dec {
    AVFormatContext *fmt;
    AVCodecContext *dec;
    int si;
    AVRational tb;
    AVBufferRef *hwdev;
    int hw;                          /* 1: D3D11VA asked and its device created */
    AVPacket *pkt;
    AVFrame *frm;                    /* the frame being decoded */
    AVFrame *held;                   /* after a seek: the last frame at or before the target so far */
    AVFrame *pending;                /* a decoded frame to return before decoding on */
    AVFrame *sw;                     /* a hardware frame downloaded */
    AVFrame *out;                    /* the graph's output */
    AVFilterGraph *graph;
    AVFilterContext *src, *sink;
    char filters[4096];
    int gw, gh, gfmt, gcs, grange, ghw;
    int sent_eof;
    int64_t target;                  /* INT64_MIN: no seek pending */
    int64_t last_pts;                /* the last picture returned (has_last) */
    int has_last;
    int want_hw, threads;            /* how the decoder is opened (again after a sleep) */
    int sleeping;                    /* the decoder and the graph are closed; the file stays open */
} Dec;

static int64_t pts_of(const AVFrame *f);

static void set_err(char *err, int len, const char *what, int code)
{
    char buf[256];
    if (!err || len <= 0) return;
    av_strerror(code, buf, sizeof buf);
    snprintf(err, len, "%s: %s", what, buf);
}

static enum AVPixelFormat get_hw_format(AVCodecContext *ctx, const enum AVPixelFormat *fmts)
{
    for (const enum AVPixelFormat *p = fmts; *p != AV_PIX_FMT_NONE; p++)
        if (*p == AV_PIX_FMT_D3D11) return *p;
    /* The hardware cannot decode this stream: the software format (the first non-hardware one). */
    for (const enum AVPixelFormat *p = fmts; *p != AV_PIX_FMT_NONE; p++) {
        const AVPixFmtDescriptor *d = av_pix_fmt_desc_get(*p);
        if (d && !(d->flags & AV_PIX_FMT_FLAG_HWACCEL)) return *p;
    }
    return fmts[0];
}

EXPORT int aived_api_version(void) { return AIVED_API_VERSION; }

static AVBufferRef *device_ref(void);

/* The decoder of d's stream, opened as asked (D3D11VA when wanted and there is a device). */
static int open_codec(Dec *d)
{
    AVStream *st = d->fmt->streams[d->si];
    const AVCodec *codec = avcodec_find_decoder(st->codecpar->codec_id);
    int r;
    if (!codec) return AVERROR_DECODER_NOT_FOUND;
    if (!(d->dec = avcodec_alloc_context3(codec))) return AVERROR(ENOMEM);
    if ((r = avcodec_parameters_to_context(d->dec, st->codecpar)) < 0) return r;
    d->dec->pkt_timebase = d->tb;
    d->dec->thread_count = d->threads;
    d->hw = 0;
    if (d->want_hw && !d->hwdev) d->hwdev = device_ref();
    if (d->want_hw && d->hwdev) {
        d->hw = 1;
        d->dec->hw_device_ctx = av_buffer_ref(d->hwdev);
        d->dec->get_format = get_hw_format;
        d->dec->thread_count = 1;
        /* The frames this shim keeps beside the decoder's own (held, pending, the one being downloaded): the pool needs them. */
        d->dec->extra_hw_frames = 4;
    }
    return avcodec_open2(d->dec, codec, NULL);
}

/* One D3D11VA device for every decoder (creating it costs 50–180 ms; D085 §3), made on the first hardware open. */
#ifdef _WIN32
#include <windows.h>
static INIT_ONCE device_once = INIT_ONCE_STATIC_INIT;
static AVBufferRef *shared_device;
static BOOL CALLBACK create_device(PINIT_ONCE once, PVOID param, PVOID *context)
{
    (void)once; (void)param; (void)context;
    if (av_hwdevice_ctx_create(&shared_device, AV_HWDEVICE_TYPE_D3D11VA, NULL, NULL, 0) < 0) shared_device = NULL;
    return TRUE;
}
static AVBufferRef *device_ref(void)
{
    InitOnceExecuteOnce(&device_once, create_device, NULL, NULL);
    return shared_device ? av_buffer_ref(shared_device) : NULL;
}
#else
static AVBufferRef *device_ref(void) { return NULL; }
#endif

EXPORT void aived_close(Dec *d)
{
    if (!d) return;
    avfilter_graph_free(&d->graph);
    av_frame_free(&d->frm);
    av_frame_free(&d->held);
    av_frame_free(&d->pending);
    av_frame_free(&d->sw);
    av_frame_free(&d->out);
    av_packet_free(&d->pkt);
    avcodec_free_context(&d->dec);
    avformat_close_input(&d->fmt);
    av_buffer_unref(&d->hwdev);
    av_free(d);
}

/* path: UTF-8. filters: the -vf graph. hw: 1 tries D3D11VA (software if it cannot be created). threads: 0 = automatic. */
EXPORT Dec *aived_open(const char *path, const char *filters, int hw, int threads, char *err, int errlen)
{
    Dec *d = av_mallocz(sizeof *d);
    const AVCodec *codec = NULL;
    int r;
    if (!d) { set_err(err, errlen, "memory", AVERROR(ENOMEM)); return NULL; }
    d->target = INT64_MIN;
    if (strlen(filters) >= sizeof d->filters) { set_err(err, errlen, "filter graph too long", AVERROR(EINVAL)); goto fail; }
    snprintf(d->filters, sizeof d->filters, "%s", filters);
    if ((r = avformat_open_input(&d->fmt, path, NULL, NULL)) < 0) { set_err(err, errlen, "open", r); goto fail; }
    if ((r = avformat_find_stream_info(d->fmt, NULL)) < 0) { set_err(err, errlen, "stream info", r); goto fail; }
    if ((r = av_find_best_stream(d->fmt, AVMEDIA_TYPE_VIDEO, -1, -1, &codec, 0)) < 0) { set_err(err, errlen, "video stream", r); goto fail; }
    d->si = r;
    d->tb = d->fmt->streams[r]->time_base;
    for (unsigned i = 0; i < d->fmt->nb_streams; i++)
        if ((int)i != d->si) d->fmt->streams[i]->discard = AVDISCARD_ALL;
    d->want_hw = hw;
    d->threads = threads;
    if ((r = open_codec(d)) < 0) { set_err(err, errlen, "codec open", r); goto fail; }
    d->pkt = av_packet_alloc();
    d->frm = av_frame_alloc();
    d->held = av_frame_alloc();
    d->pending = av_frame_alloc();
    d->sw = av_frame_alloc();
    d->out = av_frame_alloc();
    if (!d->pkt || !d->frm || !d->held || !d->pending || !d->sw || !d->out) { set_err(err, errlen, "memory", AVERROR(ENOMEM)); goto fail; }
    return d;
fail:
    aived_close(d);
    return NULL;
}

/* The stream's time base, its start (in its units; INT64_MIN when unknown), the display rotation in degrees (0 when none), whether
 * the hardware decoder is in use. */
EXPORT void aived_info(Dec *d, int *tb_num, int *tb_den, int64_t *start_pts, int *rotation, int *hardware)
{
    AVStream *s = d->fmt->streams[d->si];
    const AVPacketSideData *sd = av_packet_side_data_get(s->codecpar->coded_side_data, s->codecpar->nb_coded_side_data,
                                                         AV_PKT_DATA_DISPLAYMATRIX);
    *tb_num = d->tb.num;
    *tb_den = d->tb.den;
    *start_pts = s->start_time == AV_NOPTS_VALUE ? INT64_MIN : s->start_time;
    *rotation = 0;
    if (sd && sd->size >= 9 * 4) {
        double rot = av_display_rotation_get((const int32_t *)sd->data);
        if (rot == rot) *rotation = (int)(rot < 0 ? rot - 0.5 : rot + 0.5);   /* rot == rot: not NaN */
    }
    *hardware = d->sleeping ? d->want_hw && d->hwdev != NULL : d->hw;
}

/* A seek to the key frame at or before `seek_pts` (stream units; INT64_MIN: the file's start): the next read returns the last
 * frame at or before `target_pts`, or the first frame decoded when none is (the caller seeks earlier if that is after the
 * target and the seek was not to the start). */
EXPORT int aived_seek(Dec *d, int64_t seek_pts, int64_t target_pts, int allow_forward)
{
    int r;
    if (d->sleeping) {
        if ((r = open_codec(d)) < 0) return r;
        d->sleeping = 0;
        d->has_last = 0;
        allow_forward = 0;
    }
    /* Forward within reach (a slow drag, the next frames): when the key frame before the target is not after the last picture
     * returned, decoding on from here costs less than going back to that key frame — no seek, the decoder's state kept. A frame
     * decoded already and waiting (pending) must not be past the target: the picture at the target was then returned before. */
    if (allow_forward && d->has_last && !d->sent_eof && target_pts > d->last_pts && seek_pts != INT64_MIN) {
        AVStream *st = d->fmt->streams[d->si];
        const AVIndexEntry *key = avformat_index_get_entry_from_timestamp(st, target_pts, AVSEEK_FLAG_BACKWARD);
        int pending = d->pending->buf[0] || d->pending->hw_frames_ctx;
        if (key && key->timestamp <= d->last_pts && (!pending || pts_of(d->pending) <= target_pts)) {
            av_frame_unref(d->held);
            d->target = target_pts;
            return 0;
        }
    }
    r = seek_pts == INT64_MIN ? -1 : av_seek_frame(d->fmt, d->si, seek_pts, AVSEEK_FLAG_BACKWARD);
    if (r < 0) {
        /* The file's start (asked, or before the first key frame): its first byte where the format seeks by bytes (MPEG-TS: a
         * time seek there is a search that can land past the first key frame), else the container's start time. */
        int64_t start = d->fmt->start_time != AV_NOPTS_VALUE ? d->fmt->start_time : 0;
        r = -1;
        if (!(d->fmt->iformat->flags & AVFMT_NO_BYTE_SEEK)) r = av_seek_frame(d->fmt, -1, 0, AVSEEK_FLAG_BYTE);
        if (r < 0) r = avformat_seek_file(d->fmt, -1, INT64_MIN, start, start, 0);
        if (r < 0) r = av_seek_frame(d->fmt, -1, start, AVSEEK_FLAG_BACKWARD);
        if (r < 0) return r;
    }
    avcodec_flush_buffers(d->dec);
    av_frame_unref(d->held);
    av_frame_unref(d->pending);
    d->sent_eof = 0;
    d->has_last = 0;
    d->target = target_pts;
    return 0;
}

/* The next decoded frame into d->frm: 1, 0 at the end, < 0 an error. */
static int decode_next(Dec *d)
{
    for (;;) {
        int r = avcodec_receive_frame(d->dec, d->frm);
        if (r == 0) {
            /* The device is there but the graphics card did not take this stream (a profile it lacks): software from here. */
            if (d->hw && d->frm->format != AV_PIX_FMT_D3D11) d->hw = 0;
            return 1;
        }
        if (r == AVERROR_EOF) return 0;
        if (r != AVERROR(EAGAIN)) return r;
        if (d->sent_eof) return 0;
        r = av_read_frame(d->fmt, d->pkt);
        if (r < 0) {
            if (r != AVERROR_EOF && r != AVERROR(EIO)) return r;
            d->sent_eof = 1;
            avcodec_send_packet(d->dec, NULL);
            continue;
        }
        if (d->pkt->stream_index != d->si) { av_packet_unref(d->pkt); continue; }
        r = avcodec_send_packet(d->dec, d->pkt);
        av_packet_unref(d->pkt);
        if (r < 0 && r != AVERROR(EAGAIN) && r != AVERROR_INVALIDDATA) return r;
    }
}

/* The next frame into d->frm: the frame waiting (pending) first, else the next decoded one. 1, 0 at the end, < 0 an error. */
static int next_frame(Dec *d)
{
    if (d->pending->buf[0] || d->pending->hw_frames_ctx) {
        av_frame_move_ref(d->frm, d->pending);
        return 1;
    }
    return decode_next(d);
}

static int64_t pts_of(const AVFrame *f) { return f->best_effort_timestamp != AV_NOPTS_VALUE ? f->best_effort_timestamp : f->pts; }

static int build_graph(Dec *d, const AVFrame *f, int from_hw)
{
    char args[512];
    char graph[4200];
    int r;
    AVFilterInOut *in = avfilter_inout_alloc(), *out = avfilter_inout_alloc();
    if (!in || !out) { r = AVERROR(ENOMEM); goto done; }
    avfilter_graph_free(&d->graph);
    if (!(d->graph = avfilter_graph_alloc())) { r = AVERROR(ENOMEM); goto done; }
    snprintf(args, sizeof args,
             "video_size=%dx%d:pix_fmt=%d:time_base=%d/%d:pixel_aspect=%d/%d:colorspace=%d:range=%d",
             f->width, f->height, f->format, d->tb.num, d->tb.den,
             f->sample_aspect_ratio.num ? f->sample_aspect_ratio.num : 1, f->sample_aspect_ratio.den ? f->sample_aspect_ratio.den : 1,
             f->colorspace, f->color_range);
    if ((r = avfilter_graph_create_filter(&d->src, avfilter_get_by_name("buffer"), "in", args, NULL, d->graph)) < 0) goto done;
    if ((r = avfilter_graph_create_filter(&d->sink, avfilter_get_by_name("buffersink"), "out", NULL, NULL, d->graph)) < 0) goto done;
    /* A downloaded hardware frame: repacked losslessly into the software decoder's format first (the same bytes as software). */
    if (from_hw && d->dec->sw_pix_fmt != AV_PIX_FMT_NONE && d->dec->sw_pix_fmt != f->format)
        snprintf(graph, sizeof graph, "format=%s,%s", av_get_pix_fmt_name(d->dec->sw_pix_fmt), d->filters);
    else
        snprintf(graph, sizeof graph, "%s", d->filters);
    out->name = av_strdup("in"); out->filter_ctx = d->src; out->pad_idx = 0; out->next = NULL;
    in->name = av_strdup("out"); in->filter_ctx = d->sink; in->pad_idx = 0; in->next = NULL;
    if ((r = avfilter_graph_parse_ptr(d->graph, graph, &in, &out, NULL)) < 0) goto done;
    if ((r = avfilter_graph_config(d->graph, NULL)) < 0) goto done;
    d->gw = f->width; d->gh = f->height; d->gfmt = f->format; d->gcs = f->colorspace; d->grange = f->color_range; d->ghw = from_hw;
done:
    avfilter_inout_free(&in);
    avfilter_inout_free(&out);
    if (r < 0) avfilter_graph_free(&d->graph);
    return r;
}

/* Filters `f` (consumed) and points *data at the BGRA picture. */
static int filter(Dec *d, AVFrame *f, uint8_t **data, int *linesize, int64_t *pts, int *width, int *height)
{
    int r, from_hw = 0;
    AVFrame *src = f;
    *pts = pts_of(f);
    d->last_pts = *pts;
    d->has_last = 1;
    if (f->format == AV_PIX_FMT_D3D11) {
        av_frame_unref(d->sw);
        if ((r = av_hwframe_transfer_data(d->sw, f, 0)) < 0) { av_frame_unref(f); return r; }
        av_frame_copy_props(d->sw, f);
        /* The software decoder's frame names its chroma siting from the stream; the card's does not: the same value, so the graph
         * (the scaler places chroma by it) takes the same path (D085 §5: 8-bit HEVC turned at full size differed). */
        if (d->dec->chroma_sample_location != AVCHROMA_LOC_UNSPECIFIED) d->sw->chroma_location = d->dec->chroma_sample_location;
        av_frame_unref(f);
        src = d->sw;
        from_hw = 1;
    }
    if (!d->graph || src->width != d->gw || src->height != d->gh || src->format != d->gfmt || src->colorspace != d->gcs ||
        src->color_range != d->grange || from_hw != d->ghw)
        if ((r = build_graph(d, src, from_hw)) < 0) { av_frame_unref(src); return r; }
    r = av_buffersrc_add_frame_flags(d->src, src, 0);   /* takes the reference */
    if (r < 0) { av_frame_unref(src); return r; }
    av_frame_unref(d->out);
    if ((r = av_buffersink_get_frame(d->sink, d->out)) < 0) return r;
    *data = d->out->data[0];
    *linesize = d->out->linesize[0];
    *width = d->out->width;
    *height = d->out->height;
    return 1;
}

/* The next picture: 1 with *data (BGRA, valid until the next call on this decoder), its pts (stream units) and size; 0 at the
 * end; < 0 an error. */
EXPORT int aived_read(Dec *d, uint8_t **data, int *linesize, int64_t *pts, int *width, int *height)
{
    int r;
    if (d->sleeping) return AVERROR(EINVAL);   /* a seek wakes it first */
    if (d->target == INT64_MIN) {
        r = next_frame(d);
        if (r <= 0) return r;
        return filter(d, d->frm, data, linesize, pts, width, height);
    }
    /* After a seek (or a forward continuation): the waiting frame and then the decoded ones, keeping the last frame at or before
     * the target — every frame goes through this choice, so none is returned out of turn and none is skipped. */
    for (;;) {
        r = next_frame(d);
        if (r < 0) return r;
        if (r == 0) {                                     /* the end: the last frame at or before the target, if any */
            d->target = INT64_MIN;
            if (!d->held->buf[0] && !d->held->hw_frames_ctx) return 0;
            av_frame_move_ref(d->frm, d->held);
            return filter(d, d->frm, data, linesize, pts, width, height);
        }
        if (pts_of(d->frm) <= d->target) {
            av_frame_unref(d->held);
            av_frame_move_ref(d->held, d->frm);
            continue;
        }
        d->target = INT64_MIN;
        if (d->held->buf[0] || d->held->hw_frames_ctx) {  /* the held frame now, this one next */
            av_frame_move_ref(d->pending, d->frm);
            av_frame_move_ref(d->frm, d->held);
        }
        return filter(d, d->frm, data, linesize, pts, width, height);
    }
}

/* An idle decoder gives back its frames (the graph stays: building it again costs ≈ 0.1 s, mostly loading the LUT). */
EXPORT void aived_trim(Dec *d)
{
    av_frame_unref(d->held);   /* the pending frame stays: it is the next picture if the next seek continues forward */
    av_frame_unref(d->sw);
    av_frame_unref(d->out);
    av_frame_unref(d->frm);
    d->target = INT64_MIN;
}

/* A decoder idle for a while (D085 §5): its decoder — the graphics card's surfaces, ≈ 0.46 GB of video memory for 4K HEVC — and its
 * graph are closed, the file stays open (its header is not read again). The next seek opens the decoder again (tens of ms) and
 * the next picture builds the graph. */
EXPORT void aived_sleep(Dec *d)
{
    if (d->sleeping) return;
    av_frame_unref(d->held);
    av_frame_unref(d->pending);
    av_frame_unref(d->sw);
    av_frame_unref(d->out);
    av_frame_unref(d->frm);
    avfilter_graph_free(&d->graph);
    d->src = d->sink = NULL;
    d->gw = d->gh = 0;
    avcodec_free_context(&d->dec);
    d->hw = 0;
    d->has_last = 0;
    d->sent_eof = 0;
    d->target = INT64_MIN;
    d->sleeping = 1;
}

EXPORT void aived_error_text(int code, char *buf, int len)
{
    if (buf && len > 0) av_strerror(code, buf, len);
}
