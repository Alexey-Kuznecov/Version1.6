
using UnityCommander.Index.Abstractions;
using UnityCommander.Logging.Contracts;
using UnityCommander.Logging.Core;
using UnityCommander.Logging.Infrastructure;

namespace UnityCommander.Index.Indexing
{
    public sealed class FileIndexer
    {
        private readonly FileSystemEnumerator _enumerator;
        private readonly Dictionary<string, IndexedFile> _files =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly SemaphoreSlim _stateLock = new(1, 1);

        private readonly ILogger _logger;

        private bool _initialized;
        private readonly IFileIndexChangeQueue _changeQueue;
        private readonly IFileIndexScanQueue _scanQueue;
        private readonly IFileIndexReader _reader;
        private readonly IFileIndexWriter _writer;

        public FileIndexer(
            FileSystemEnumerator enumerator,
            IFileIndexChangeQueue changeQueue,
            IFileIndexScanQueue scanQueue,
            IFileIndexReader reader,
            IFileIndexWriter writer, 
            LoggerCreator loggerCreator)
        {
            _logger = loggerCreator.For<FileIndexer>(LogScope.Runtime);
            _enumerator = enumerator;
            _changeQueue = changeQueue;
            _scanQueue = scanQueue;
            _reader = reader;
            _writer = writer;
        }

        public async Task RunAsync(
            CancellationToken cancellationToken = default)
        {
            await InitializeAsync(cancellationToken);

            await Task.WhenAll(
                ProcessChangesAsync(cancellationToken),
                ProcessScanRequestsAsync(cancellationToken));
        }

        public async Task InitializeAsync(
            CancellationToken cancellationToken = default)
        {
            await _stateLock.WaitAsync(cancellationToken);

            try
            {
                if (_initialized)
                    return;

                var files = await LoadIndexAsync(cancellationToken);

                _files.Clear();

                foreach (var file in files)
                    _files[file.Key] = file.Value;

                _initialized = true;
            }
            finally
            {
                _stateLock.Release();
            }
        }

        public async Task ScanAsync(
            string path,
            CancellationToken cancellationToken = default)
        {
            if (!_initialized)
                throw new InvalidOperationException(
                    "FileIndexer is not initialized.");

            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException(
                    "Path cannot be empty.", nameof(path));

            path = Path.GetFullPath(path);

            var isDirectory = Directory.Exists(path);

            if (!isDirectory && !File.Exists(path))
                throw new FileNotFoundException("Path not found.", path);

            await _stateLock.WaitAsync(cancellationToken);

            try
            {
                var scannedPaths = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var file in _enumerator.Enumerate(
                             path, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await UpsertAsync(file, _files, cancellationToken);
                    scannedPaths.Add(file.Path);
                }

                var staleFiles = _files.Values
                    .Where(file =>
                        IsInScope(file.Path, path, isDirectory) &&
                        !scannedPaths.Contains(file.Path))
                    .OrderByDescending(file => GetPathDepth(file.Path))
                    .ToList();

                foreach (var file in staleFiles)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await _writer.DeleteAsync(file.Id, cancellationToken);
                    _files.Remove(file.Path);
                }
            }
            finally
            {
                _stateLock.Release();
            }
        }

        private async Task ProcessScanRequestsAsync(
            CancellationToken cancellationToken)
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!_scanQueue.TryDequeue(out var path))
                {
                    await Task.Delay(100, cancellationToken);
                    continue;
                }

                try
                {
                    await ScanAsync(path, cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.Error(ex.ToString());
                }
            }
        }

        public async Task ProcessChangesAsync(
            CancellationToken cancellationToken = default)
        {
            if (!_initialized)
                throw new InvalidOperationException(
                    "FileIndexer is not initialized.");

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!_changeQueue.TryDequeue(out var change))
                {
                    await Task.Delay(100, cancellationToken);
                    continue;
                }

                if (change is null)
                    continue;

                await _stateLock.WaitAsync(cancellationToken);

                try
                {
                    await ProcessChangeAsync(
                        change, _files, cancellationToken);
                }
                finally
                {
                    _stateLock.Release();
                }
            }
        }

        private async Task<Dictionary<string, IndexedFile>> LoadIndexAsync(
            CancellationToken cancellationToken)
        {
            var files = new Dictionary<string, IndexedFile>(
                StringComparer.OrdinalIgnoreCase);

            await foreach (var file in _reader
                .EnumerateAsync(cancellationToken)
                .ConfigureAwait(false))
            {
                files[file.Path] = file;
            }

            return files;
        }

        private async Task ProcessChangeAsync(
            IndexChange change,
            Dictionary<string, IndexedFile> files,
            CancellationToken cancellationToken)
        {
            switch (change.Type)
            {
                case IndexChangeType.Created:
                case IndexChangeType.Changed:
                    await ScanPathAsync(change.Path, files, cancellationToken);
                    break;

                case IndexChangeType.Deleted:
                    await RemovePathAsync(change.Path, files, cancellationToken);
                    break;

                case IndexChangeType.Renamed:
                    if (change.OldPath is not null)
                    {
                        await RemovePathAsync(
                            change.OldPath,
                            files,
                            cancellationToken);
                    }

                    await ScanPathAsync(change.Path, files, cancellationToken);
                    break;
            }
        }

        private async Task ScanPathAsync(
            string path,
            Dictionary<string, IndexedFile> files,
            CancellationToken cancellationToken)
        {
            try
            {
                foreach (var file in _enumerator.Enumerate(path, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await UpsertAsync(file, files, cancellationToken);
                }
            }
            catch (FileNotFoundException)
            {
                // The path may have disappeared between the watcher event
                // and the enumeration.
            }
            catch (DirectoryNotFoundException)
            {
                // The path may have disappeared between the watcher event
                // and the enumeration.
            }
        }

        private async Task UpsertAsync(
            IndexedFile file,
            Dictionary<string, IndexedFile> files,
            CancellationToken cancellationToken)
        {
            var parentPath = Directory.GetParent(file.Path)?.FullName;

            if (parentPath is not null &&
                files.TryGetValue(parentPath, out var parent))
            {
                file.ParentId = parent.Id;
            }
            else
            {
                file.ParentId = null;
            }

            if (files.TryGetValue(file.Path, out var existing))
            {
                file.Id = existing.Id;

                await _writer.UpdateAsync(file, cancellationToken);
            }
            else
            {
                file.Id = await _writer.AddAsync(file, cancellationToken);
            }

            files[file.Path] = file;
        }

        private async Task RemovePathAsync(
            string path,
            Dictionary<string, IndexedFile> files,
            CancellationToken cancellationToken)
        {
            path = Path.GetFullPath(path);

            var items = files.Values
                .Where(file => IsSameOrChildPath(file.Path, path))
                .OrderByDescending(file => GetPathDepth(file.Path))
                .ToList();

            foreach (var file in items)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await _writer.DeleteAsync(file.Id, cancellationToken);
                files.Remove(file.Path);
            }
        }

        private static bool IsInScope(
            string candidatePath,
            string rootPath,
            bool isDirectory)
        {
            candidatePath = Path.GetFullPath(candidatePath);
            rootPath = Path.GetFullPath(rootPath);

            if (!isDirectory)
            {
                return string.Equals(
                    candidatePath,
                    rootPath,
                    StringComparison.OrdinalIgnoreCase);
            }

            return IsSameOrChildPath(candidatePath, rootPath);
        }

        private static bool IsSameOrChildPath(
            string candidatePath,
            string parentPath)
        {
            candidatePath = Path.GetFullPath(candidatePath);
            parentPath = Path.GetFullPath(parentPath);

            if (string.Equals(
                candidatePath,
                parentPath,
                StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var relativePath = Path.GetRelativePath(parentPath, candidatePath);

            return !Path.IsPathRooted(relativePath) &&
                   relativePath != ".." &&
                   !relativePath.StartsWith(
                       ".." + Path.DirectorySeparatorChar,
                       StringComparison.Ordinal) &&
                   !relativePath.StartsWith(
                       ".." + Path.AltDirectorySeparatorChar,
                       StringComparison.Ordinal);
        }

        private static int GetPathDepth(string path)
        {
            return path.Count(c =>
                c == Path.DirectorySeparatorChar ||
                c == Path.AltDirectorySeparatorChar);
        }
    }
}
