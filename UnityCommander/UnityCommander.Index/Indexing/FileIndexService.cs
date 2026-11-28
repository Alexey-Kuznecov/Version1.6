
using UnityCommander.Index.Abstractions;
using UnityCommander.Logging.Contracts;
using UnityCommander.Logging.Core;
using UnityCommander.Logging.Infrastructure;

namespace UnityCommander.Index.Indexing
{
    public sealed class FileIndexService : IFileIndexService
    {
        private readonly IFileIndexReader _reader;
        private readonly ILogger _logger;

        public bool IsAvailable { get; }

        public FileIndexService(
            IFileIndexReader reader,
            LoggerCreator loggerCreator)
        {
            _logger = loggerCreator.For<FileIndexService>(LogScope.Runtime);
            _reader = reader;

            _logger.Info(
                $"FileIndexService initialized with reader hash code: {_reader.GetHashCode()}");
        }

        public IAsyncEnumerable<IndexedFile> EnumerateAsync(
            CancellationToken cancellationToken = default)
            => _reader.EnumerateAsync(cancellationToken);

        public IAsyncEnumerable<IndexedFile> EnumerateChildrenAsync(
            long? parentId,
            CancellationToken cancellationToken = default)
            => _reader.EnumerateChildrenAsync(
                parentId,
                cancellationToken);

        public Task<IndexedFile?> GetAsync(
            long id,
            CancellationToken cancellationToken = default)
            => _reader.GetAsync(id, cancellationToken);

        public Task<IndexedFile?> GetByPathAsync(
            string path,
            CancellationToken cancellationToken = default)
            => _reader.GetByPathAsync(path, cancellationToken);
    }
}
