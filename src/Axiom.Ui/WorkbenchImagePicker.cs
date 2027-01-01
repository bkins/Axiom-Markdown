using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Axiom.Ui;

public static class WorkbenchImagePicker
{
    public static async Task<IStorageFile?> SelectAsync(Window                      owner
                                                      , string                      title
                                                      , IReadOnlyCollection<string> patterns
                                                      , string?                     startFolder = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(patterns);
        if (!owner.StorageProvider.CanOpen) throw new NotSupportedException("Image file selection is unavailable on this platform.");
        var initial = startFolder is null ? null : await owner.StorageProvider.TryGetFolderFromPathAsync(startFolder);
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title                  = title
          , AllowMultiple          = false
          , SuggestedStartLocation = initial
          , FileTypeFilter         = [new FilePickerFileType("Supported images") { Patterns = patterns.ToArray() }]
        });
        return files.FirstOrDefault();
    }
}
