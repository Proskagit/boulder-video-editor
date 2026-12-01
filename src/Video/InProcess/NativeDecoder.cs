using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Video.InProcess;

/// <summary>
/// D085 §3: the native decoder library — <c>aivedecode.dll</c> (tools/ffmpeg-minimal/aivedecode) with the LGPL decode-only FFmpeg
/// DLLs beside it. Loaded once from its folder; when it is missing or does not load, the app decodes through <c>ffmpeg.exe</c> as
/// before.
/// </summary>
internal static class NativeDecoderLibrary
{
    public const string LibraryName = "aivedecode";
    public const int ApiVersion = 3;

    private static readonly object Gate = new();
    private static IntPtr _handle;
    private static string? _folder;
    private static bool _resolverSet;

    /// <summary>The folder the library was loaded from (null: not loaded).</summary>
    public static string? Folder => _folder;

    /// <summary>Loads the library from <paramref name="folder"/> (once; a later call with another folder keeps the first). False
    /// when it is not there, does not load, or has another API version.</summary>
    public static bool TryLoad(string folder, ILogger logger)
    {
        lock (Gate)
        {
            if (_handle != IntPtr.Zero) return true;
            var path = Path.Combine(folder, LibraryName + ".dll");
            if (!File.Exists(path)) return false;
            try
            {
                // Its FFmpeg DLLs first, from the same folder (the loader then finds them by name), in any order that works.
                var pending = Directory.GetFiles(folder, "*.dll")
                    .Where(f => !string.Equals(Path.GetFileNameWithoutExtension(f), LibraryName, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                for (var progress = true; pending.Count > 0 && progress;)
                {
                    progress = false;
                    foreach (var dll in pending.ToList())
                    {
                        if (!NativeLibrary.TryLoad(dll, out _)) continue;
                        pending.Remove(dll);
                        progress = true;
                    }
                }
                var handle = NativeLibrary.Load(path);
                if (!_resolverSet)
                {
                    NativeLibrary.SetDllImportResolver(typeof(NativeDecoderLibrary).Assembly,
                        (name, _, _) => name == LibraryName ? _handle : IntPtr.Zero);
                    _resolverSet = true;
                }
                _handle = handle;
                var version = Native.aived_api_version();
                if (version != ApiVersion)
                {
                    logger.LogWarning("The in-process decoder {Path} has API version {Version}, expected {Expected}; decoding through ffmpeg.exe.",
                        path, version, ApiVersion);
                    _handle = IntPtr.Zero;
                    return false;
                }
                _folder = folder;
                logger.LogInformation("The in-process decoder is loaded from {Folder}.", folder);
                return true;
            }
            catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException or IOException)
            {
                logger.LogWarning(ex, "The in-process decoder {Path} could not be loaded; decoding through ffmpeg.exe.", path);
                _handle = IntPtr.Zero;
                return false;
            }
        }
    }

    internal static class Native
    {
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int aived_api_version();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr aived_open([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string filters, int hw, int threads, byte[] err, int errlen);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void aived_info(IntPtr d, out int tbNum, out int tbDen, out long startPts, out int rotation, out int hardware);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int aived_seek(IntPtr d, long seekPts, long targetPts, int allowForward);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int aived_read(IntPtr d, out IntPtr data, out int linesize, out long pts, out int width, out int height);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void aived_close(IntPtr d);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void aived_trim(IntPtr d);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void aived_sleep(IntPtr d);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void aived_error_text(int code, byte[] buf, int len);
    }
}

/// <summary>One open native decoder (a file, its graph, its decoding): not thread-safe — one user at a time.</summary>
internal sealed class NativeDecoder : IDisposable
{
    private IntPtr _handle;

    private static int _live;
    private static int _created;

    /// <summary>The native decoders opened since the start (diagnostics, the bench).</summary>
    public static int CreatedCount => Volatile.Read(ref _created);

    /// <summary>The native decoders open now (diagnostics, the bench).</summary>
    public static int OpenCount => Volatile.Read(ref _live);

    private NativeDecoder(IntPtr handle)
    {
        _handle = handle;
        Interlocked.Increment(ref _live);
        Interlocked.Increment(ref _created);
        NativeDecoderLibrary.Native.aived_info(handle, out var tbNum, out var tbDen, out var start, out var rotation, out var hardware);
        TimeBaseNumerator = tbNum;
        TimeBaseDenominator = tbDen;
        StartPts = start == long.MinValue ? null : start;
        Rotation = rotation;
    }

    public int TimeBaseNumerator { get; }
    public int TimeBaseDenominator { get; }
    public long? StartPts { get; }

    /// <summary>The display matrix's rotation in degrees (0: none).</summary>
    public int Rotation { get; }

    /// <summary>Whether the graphics card decodes (D3D11VA): false without a device, and once a decoded frame came out in software
    /// (the card does not take this stream's profile).</summary>
    public bool Hardware
    {
        get
        {
            NativeDecoderLibrary.Native.aived_info(Live(), out _, out _, out _, out _, out var hardware);
            return hardware != 0;
        }
    }

    /// <summary>Set after a failed read: the decoder is not returned to the pool.</summary>
    public bool Broken { get; private set; }

    /// <exception cref="NativeDecoderException">The file, its stream or the graph could not be opened.</exception>
    public static NativeDecoder Open(string path, string filters, bool hardware, int threads)
    {
        var err = new byte[512];
        var handle = NativeDecoderLibrary.Native.aived_open(path, filters, hardware ? 1 : 0, threads, err, err.Length);
        if (handle == IntPtr.Zero)
            throw new NativeDecoderException(System.Text.Encoding.UTF8.GetString(err).TrimEnd('\0'));
        return new NativeDecoder(handle);
    }

    /// <summary>A seek to the key frame at or before <paramref name="seekPts"/> (null: the file's start); the next read returns
    /// the last frame at or before <paramref name="targetPts"/>, or the first frame decoded when none is.</summary>
    /// <param name="allowForward">When the key frame before the target is not after the last picture returned, decoding on without
    /// a seek (a slow drag forward, the next frames).</param>
    public void Seek(long? seekPts, long targetPts, bool allowForward = false)
    {
        var r = NativeDecoderLibrary.Native.aived_seek(Live(), seekPts ?? long.MinValue, targetPts, allowForward ? 1 : 0);
        Sleeping = false;
        if (r < 0) { Broken = true; throw new NativeDecoderException("seek: " + ErrorText(r)); }
    }

    /// <summary>The next picture copied into a new BGRA buffer, or null at the end.</summary>
    public (byte[] Pixels, int Width, int Height, long Pts)? Read()
    {
        var r = NativeDecoderLibrary.Native.aived_read(Live(), out var data, out var linesize, out var pts, out var width, out var height);
        if (r < 0) { Broken = true; throw new NativeDecoderException("decode: " + ErrorText(r)); }
        if (r == 0) return null;
        var stride = width * 4;
        var pixels = GC.AllocateUninitializedArray<byte>(checked(stride * height));
        if (linesize == stride)
            Marshal.Copy(data, pixels, 0, pixels.Length);
        else
            for (var y = 0; y < height; y++) Marshal.Copy(data + y * (nint)linesize, pixels, y * stride, stride);
        return (pixels, width, height, pts);
    }

    /// <summary>Idle: its frames are given back (the file, the decoder and the graph stay). A seek must follow before the next
    /// read.</summary>
    public void Trim()
    {
        if (_handle != IntPtr.Zero) NativeDecoderLibrary.Native.aived_trim(_handle);
    }

    /// <summary>D085 §5: idle a while — the decoder (the graphics card's surfaces) and the graph closed, the file kept open; the next
    /// seek opens the decoder again.</summary>
    public void Sleep()
    {
        if (_handle == IntPtr.Zero || Sleeping) return;
        NativeDecoderLibrary.Native.aived_sleep(_handle);
        Sleeping = true;
    }

    /// <summary>Asleep (<see cref="Sleep"/>) until the next seek.</summary>
    public bool Sleeping { get; private set; }

    private IntPtr Live() => _handle != IntPtr.Zero ? _handle : throw new ObjectDisposedException(nameof(NativeDecoder));

    private static string ErrorText(int code)
    {
        var buf = new byte[256];
        NativeDecoderLibrary.Native.aived_error_text(code, buf, buf.Length);
        return System.Text.Encoding.UTF8.GetString(buf).TrimEnd('\0');
    }

    public void Dispose()
    {
        var h = Interlocked.Exchange(ref _handle, IntPtr.Zero);
        if (h == IntPtr.Zero) return;
        NativeDecoderLibrary.Native.aived_close(h);
        Interlocked.Decrement(ref _live);
    }
}

internal sealed class NativeDecoderException(string message) : Exception(message);
