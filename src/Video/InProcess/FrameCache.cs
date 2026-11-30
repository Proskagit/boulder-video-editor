using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Video.InProcess;

/// <summary>
/// D085 §3 (the owner's Q3): the decoded pictures of <see cref="InProcessVideoDecoder"/>, per stream key (file, graph, decoding),
/// with the order they were decoded in — each picture knows the next one's timestamp once it was decoded after it. Bounded in
/// bytes; the least recently used go first.
/// </summary>
internal sealed class FrameCache
{
    internal sealed class Entry(string key, DecodedFrame frame)
    {
        public string Key { get; } = key;
        public DecodedFrame Frame { get; } = frame;
        public long Pts => Frame.Timestamp.Pts;
        public long Bytes => (long)Frame.Stride * Frame.Height;

        /// <summary>The timestamp of the picture decoded right after this one (null: not known).</summary>
        public long? Next { get; set; }

        public LinkedListNode<Entry>? Node { get; set; }
    }

    private readonly long _capacity;
    private readonly object _gate = new();
    private readonly Dictionary<string, SortedList<long, Entry>> _byKey = new();
    private readonly LinkedList<Entry> _lru = new();

    public FrameCache(long capacityBytes) => _capacity = Math.Max(0, capacityBytes);

    public long Bytes { get; private set; }
    public int Count { get { lock (_gate) return _lru.Count; } }

    /// <summary>Keeps <paramref name="frame"/>; <paramref name="previousPts"/> (the picture decoded right before it in the same
    /// run, if any) learns it as its next.</summary>
    public void Add(string key, DecodedFrame frame, long? previousPts)
    {
        var entry = new Entry(key, frame);
        if (entry.Bytes > _capacity) return;
        lock (_gate)
        {
            if (!_byKey.TryGetValue(key, out var list)) _byKey[key] = list = new SortedList<long, Entry>();
            if (list.TryGetValue(entry.Pts, out var existing))
            {
                Touch(existing);
                entry = existing;
            }
            else
            {
                list.Add(entry.Pts, entry);
                entry.Node = _lru.AddFirst(entry);
                Bytes += entry.Bytes;
            }
            if (previousPts is { } prev && list.TryGetValue(prev, out var before) && prev < entry.Pts) before.Next = entry.Pts;
            while (Bytes > _capacity && _lru.Last is { } last) Remove(last.Value);
        }
    }

    /// <summary>The cached picture a stream starting at <paramref name="target"/> begins with — the last picture at or before it,
    /// known to be the last (its next is after the target) — or null.</summary>
    public Entry? StartAt(string key, long target)
    {
        lock (_gate)
        {
            if (!_byKey.TryGetValue(key, out var list) || list.Count == 0) return null;
            var keys = list.Keys;
            int lo = 0, hi = keys.Count - 1, found = -1;
            while (lo <= hi)
            {
                var mid = (lo + hi) / 2;
                if (keys[mid] <= target) { found = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            if (found < 0) return null;
            var entry = list.Values[found];
            if (entry.Next is not { } next || next <= target) return null;
            Touch(entry);
            return entry;
        }
    }

    /// <summary>The cached picture right after <paramref name="entry"/>, or null when it is not known or not cached.</summary>
    public Entry? Following(string key, Entry entry)
    {
        lock (_gate)
        {
            if (entry.Next is not { } next || !_byKey.TryGetValue(key, out var list) || !list.TryGetValue(next, out var following))
                return null;
            Touch(following);
            return following;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _byKey.Clear();
            _lru.Clear();
            Bytes = 0;
        }
    }

    private void Touch(Entry entry)
    {
        if (entry.Node is null) return;
        _lru.Remove(entry.Node);
        _lru.AddFirst(entry.Node);
    }

    private void Remove(Entry entry)
    {
        if (entry.Node is not null) _lru.Remove(entry.Node);
        entry.Node = null;
        if (_byKey.TryGetValue(entry.Key, out var list))
        {
            list.Remove(entry.Pts);
            if (list.Count == 0) _byKey.Remove(entry.Key);
        }
        Bytes -= entry.Bytes;
    }
}
