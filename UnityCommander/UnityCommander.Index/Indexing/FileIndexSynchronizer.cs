
using UnityCommander.Index.Abstractions;
using UnityCommander.Logging.Contracts;
using UnityCommander.Logging.Core;
using UnityCommander.Logging.Infrastructure;
using UnityCommander.SystemMetrics.Monitoring;

namespace UnityCommander.Index.Indexing
{
    public sealed class FileIndexSynchronizer : IFileIndexSynchronizer
    {
        private readonly IFileIndexChangeQueue _queue;
        private readonly ILogger _logger;

        public FileIndexSynchronizer(
            IFileIndexChangeQueue queue,
            LoggerCreator loggerCreator)
        {
            _queue = queue;
            _logger = loggerCreator.For<FileIndexSynchronizer>(LogScope.Runtime);
        }

        public void ProcessChange(FileSystemChangedEventArgs e)
        {
            if (e == null)
                throw new ArgumentNullException(nameof(e));

            if (ShouldIgnore(e.FullPath))
                return;

            if (e.ChangeType == WatcherChangeTypes.Renamed &&
                !string.IsNullOrEmpty(e.OldPath) &&
                ShouldIgnore(e.OldPath))
                return;

            var change = e.ChangeType switch
            {
                WatcherChangeTypes.Created =>
                    new IndexChange(
                        e.FullPath,
                        IndexChangeType.Created,
                        string.Empty),

                WatcherChangeTypes.Changed =>
                    new IndexChange(
                        e.FullPath,
                        IndexChangeType.Changed,
                        string.Empty),

                WatcherChangeTypes.Deleted =>
                    new IndexChange(
                        e.FullPath,
                        IndexChangeType.Deleted,
                        string.Empty),

                WatcherChangeTypes.Renamed =>
                    new IndexChange(
                        e.FullPath,
                        IndexChangeType.Renamed,
                        e.OldPath ?? string.Empty),

                _ => null
            };

            if (change == null)
                return;

            _queue.Enqueue(change);

            _logger.Info(
                $"File system change queued: {e.ChangeType}, {e.FullPath}");
        }

        private static bool ShouldIgnore(string path)
        {
            var parts = path.Split(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);

            return parts.Any(part =>
                part.Equals(
                    "$RECYCLE.BIN",
                    StringComparison.OrdinalIgnoreCase));
        }
    }

}
