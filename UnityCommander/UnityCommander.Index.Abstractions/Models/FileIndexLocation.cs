
namespace UnityCommander.Index.Abstractions
{
    public sealed class FileIndexLocation
    {
        public long Id { get; internal set; }

        public string Path { get; init; } = string.Empty;

        public FileIndexLocationStatus Status { get; internal set; }

        public DateTime? StartedAt { get; internal set; }

        public DateTime? CompletedAt { get; internal set; }

        public DateTime? LastSynchronizedAt { get; internal set; }

        public long FilesCount { get; internal set; }

        public long DirectoriesCount { get; internal set; }

        public long TotalSize { get; internal set; }

        public string? LastError { get; internal set; }
    }
}
