
namespace UnityCommander.Preview.Abstraction.Models;

public sealed class PreviewItemInfo
{
    public string Path { get; }
    public string Name { get; }
    public string Extension { get; }
    public long Size { get; }
    public DateTime CreationTime { get; }
    public DateTime LastModified { get; }
    public DateTime LastAccessTime { get; }
    public FileAttributes Attributes { get; }
    public bool IsDirectory { get; }

    private PreviewItemInfo(
        string path,
        string name,
        string extension,
        long size,
        DateTime creationTime,
        DateTime lastModified,
        DateTime lastAccessTime,
        FileAttributes attributes,
        bool isDirectory)
    {
        Path = path;
        Name = name;
        Extension = extension;
        Size = size;
        CreationTime = creationTime;
        LastModified = lastModified;
        LastAccessTime = lastAccessTime;
        Attributes = attributes;
        IsDirectory = isDirectory;
    }

    public static PreviewItemInfo FromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path cannot be empty.", nameof(path));

        if (File.Exists(path))
        {
            var file = new FileInfo(path);

            return new PreviewItemInfo(
                file.FullName,
                file.Name,
                file.Extension,
                file.Length,
                file.CreationTime,
                file.LastWriteTime,
                file.LastAccessTime,
                file.Attributes,
                false);
        }

        if (Directory.Exists(path))
        {
            var directory = new DirectoryInfo(path);

            return new PreviewItemInfo(
                directory.FullName,
                directory.Name,
                string.Empty,
                0,
                directory.CreationTime,
                directory.LastWriteTime,
                directory.LastAccessTime,
                directory.Attributes,
                true);
        }

        throw new FileNotFoundException(
            "Preview item no longer exists.",
            path);
    }
}