
namespace UnityCommander.Preview.Abstraction.Models.Content;

public sealed class FilePreviewContent : PreviewContent
{
    public string Path { get; }

    public string Name { get; }

    public string Extension { get; }

    public long Size { get; }

    public DateTime CreationTime { get; }

    public DateTime LastModified { get; }

    public DateTime LastAccessTime { get; }

    public FileAttributes Attributes { get; }

    public FilePreviewContent(
        string path,
        string name,
        string extension,
        long size,
        DateTime creationTime,
        DateTime lastModified,
        DateTime lastAccessTime,
        FileAttributes attributes)
        : base(PreviewKind.File)
    {
        Path = path;
        Name = name;
        Extension = extension;
        Size = size;
        CreationTime = creationTime;
        LastModified = lastModified;
        LastAccessTime = lastAccessTime;
        Attributes = attributes;
    }
}