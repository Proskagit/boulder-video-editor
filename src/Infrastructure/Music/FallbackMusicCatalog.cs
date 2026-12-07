using AiVideoEditor.Core.Music;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>
/// D086 Q1 В: Jamendo first, Openverse when Jamendo cannot answer (no key, a refusal, its limit) or finds too few. No connection at all is not
/// retried elsewhere — the same network serves both.
/// </summary>
public sealed class FallbackMusicCatalog(IMusicCatalog? primary, IMusicCatalog fallback, ILogger<FallbackMusicCatalog>? logger = null)
    : IMusicCatalog
{
    private readonly IMusicCatalog _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));

    public string Name => primary is null ? _fallback.Name : $"{primary.Name} / {_fallback.Name}";

    public bool HasFilters => primary?.HasFilters ?? false;

    public Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken) =>
        Run(c => c.SearchAsync(query, cancellationToken), query.Count, strict: !query.Asked.IsNone);

    public Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken) =>
        Run(c => c.FindAsync(text, query, cancellationToken), query.Count);

    public Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken) =>
        Run(c => c.SimilarAsync(track, query, cancellationToken), query.Count, strict: !query.Asked.ForSimilar().IsNone);

    /// <summary>The primary's answer; with fewer than <paramref name="count"/> tracks (none at all: seen 2026-12-01, when Jamendo's
    /// search engine answered nothing) topped up from the fallback, each track once (both serve Jamendo's ids), the primary's first.
    /// A fallback failing after the primary answered something keeps that answer. <paramref name="strict"/> (the user's filter, which only
    /// the primary knows): its failure is told, not hidden behind an empty fallback.</summary>
    private async Task<IReadOnlyList<MusicTrack>> Run(Func<IMusicCatalog, Task<IReadOnlyList<MusicTrack>>> call, int count, bool strict = false)
    {
        IReadOnlyList<MusicTrack> found = [];
        if (primary is not null)
        {
            try
            {
                found = await call(primary).ConfigureAwait(false);
                if (found.Count >= count) return found;
                if (strict) return found;   // the fallback knows no filters
                logger?.LogInformation("Music: {Catalog} found {Found} of {Count}; topping up from {Fallback}",
                    primary.Name, found.Count, count, _fallback.Name);
            }
            catch (MusicCatalogException e) when (e.Failure != MusicCatalogFailure.Offline && !strict)
            {
                logger?.LogWarning("Music: {Catalog} did not answer ({Failure}: {Message}); trying {Fallback}",
                    primary.Name, e.Failure, e.Message, _fallback.Name);
            }
        }
        IReadOnlyList<MusicTrack> more;
        try
        {
            more = await call(_fallback).ConfigureAwait(false);
        }
        catch (MusicCatalogException) when (found.Count > 0)
        {
            return found;
        }
        var keys = found.Select(t => t.Key).ToHashSet(StringComparer.Ordinal);
        return found.Concat(more.Where(t => primary?.Forbids(t) != true && keys.Add(t.Key))).Take(count).ToList();   // each catalogue honoured the exclusions
    }
}
