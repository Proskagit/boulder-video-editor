namespace AiVideoEditor.Core.Music;

/// <summary>
/// D086 step 4: the tracks taken onto the timeline — downloaded once into a folder (the project's «Музыка», or the user's own for an
/// unsaved project), each with a small credits file beside it (<c>&lt;file&gt;.credits.json</c>: title, artist, licence, the track's
/// page) that the export's credits read. No project format change: the credits travel with the file.
/// </summary>
public interface IMusicLibrary
{
    /// <summary>The folder for a project saved in <paramref name="projectFolder"/> (null: not saved yet).</summary>
    string FolderFor(string? projectFolder);

    /// <summary>Downloads <paramref name="track"/> into <paramref name="folder"/> (a file there already is kept) and writes its credits;
    /// returns the file's path. Throws <see cref="MusicCatalogException"/> (<see cref="MusicCatalogFailure.Refused"/> when the track
    /// may not be downloaded, <see cref="MusicCatalogFailure.Offline"/> when it can't be).</summary>
    Task<string> DownloadAsync(MusicTrack track, string folder, CancellationToken cancellationToken);

    /// <summary>The credits of a downloaded track's file, or null for any other file.</summary>
    MusicTrack? CreditsOf(string filePath);
}
