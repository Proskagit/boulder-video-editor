using Avalonia.Input;
using Avalonia.Platform.Storage;

namespace AiVideoEditor.UI.Common;

/// <summary>D080 amendment 1: the local paths of files and folders dragged from Explorer (or another application).</summary>
public static class ExplorerFiles
{
    public static IReadOnlyList<string> Of(IDataObject data) =>
        data.GetFiles() is { } items
            ? items.Select(i => i.TryGetLocalPath()).Where(p => !string.IsNullOrEmpty(p)).Select(p => p!).ToList()
            : Array.Empty<string>();
}
