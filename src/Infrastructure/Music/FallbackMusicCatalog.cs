using AiVideoEditor.Core.Music;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>
/// D086 Q1 В: Jamendo first, Openverse when Jamendo cannot answer (no key, a refusal, its limit, nothing found). No connection at all is not
/// retried elsewhere — the same network serves both.
/// </summary>
public sealed class FallbackMusicCatalog(IMusicCatalog? primary, IMusicCatalog fallback, ILogger<FallbackMusicCatalog>? logger = null)
    : IMusicCatalog
{
    private readonly IMusicCatalog _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));

    public string Name => primary is null ? _fallback.Name : $"{primary.Name} / {_fallback.Name}";

    public Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken) =>
        Run(c => c.SearchAsync(query, cancellationToken));

    public Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken) =>
        Run(c => c.SimilarAsync(track, query, cancellationToken));

    private async Task<IReadOnlyList<MusicTrack>> Run(Func<IMusicCatalog, Task<IReadOnlyList<MusicTrack>>> call)
    {
        if (primary is not null)
        {
            try
            {
                var found = await call(primary).ConfigureAwait(false);
                if (found.Count > 0) return found;
                // Seen with a new key (2026-12-01): Jamendo lists tracks but every filtered search answers «success», none.
                logger?.LogWarning("Music: {Catalog} found nothing; trying {Fallback}", primary.Name, _fallback.Name);
            }
            catch (MusicCatalogException e) when (e.Failure != MusicCatalogFailure.Offline)
            {
                logger?.LogWarning("Music: {Catalog} did not answer ({Failure}: {Message}); trying {Fallback}",
                    primary.Name, e.Failure, e.Message, _fallback.Name);
            }
        }
        return await call(_fallback).ConfigureAwait(false);
    }
}
