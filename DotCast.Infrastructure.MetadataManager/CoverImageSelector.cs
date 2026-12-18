using DotCast.Storage.Abstractions;

namespace DotCast.Infrastructure.MetadataManager;

public static class CoverImageSelector
{
    public static bool IsImage(string path) => Path.GetExtension(path).ToLowerInvariant() is
        ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".tif" or ".tiff" or ".webp" or ".avif";

    public static string? SelectCover(StorageEntryWithFiles source) => source.Files
        .Where(file => IsImage(file.LocalPath) && new FileInfo(file.LocalPath).Length > 0)
        .OrderByDescending(file => string.Equals(Path.GetFileNameWithoutExtension(file.LocalPath), "cover", StringComparison.OrdinalIgnoreCase))
        .ThenBy(file => Path.GetFileName(file.LocalPath), StringComparer.OrdinalIgnoreCase)
        .Select(file => file.RemotePath).FirstOrDefault();
}
