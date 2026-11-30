using AiVideoEditor.Core.Highlights;

namespace AiVideoEditor.Core.Interfaces;

/// <summary>D082 §3: the moments' features of video files kept between sessions (the cache rules of D061 / D064): keyed by the
/// file's content fingerprint, the model and the analysis's version; a damaged or stale entry is analysed again.</summary>
public interface IHighlightAnalysisCache
{
    /// <summary>The file's content fingerprint (null when it can't be read).</summary>
    string? Fingerprint(string filePath);

    HighlightFeatures? TryLoad(string key);

    void Save(string key, HighlightFeatures features);
}
