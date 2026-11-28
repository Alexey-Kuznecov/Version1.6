
using UnityCommander.Common.Diagnostic;
using UnityCommander.Index.Abstractions;

namespace UnityCommander.Index.Indexing
{
    public sealed class FileIndexChangeQueue : IFileIndexChangeQueue, IDiagnosticReporter
    {
        private readonly Dictionary<string, IndexChange> _changes =
            new(StringComparer.OrdinalIgnoreCase);

        // Актуальный путь -> исходный ключ операции в _changes.
        private readonly Dictionary<string, string> _currentPaths =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly object _sync = new();

        public string Name => "file.index.change.queue";

        public DiagnosticCardinality Cardinality => DiagnosticCardinality.Single;

        public FileIndexChangeQueue(IDiagnosticRegistry registry)
        {
            registry.Register(this);
        }

        public int Count
        {
            get
            {
                lock (_sync)
                    return _changes.Count;
            }
        }

        public void Enqueue(IndexChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            lock (_sync)
            {
                if (change.Type == IndexChangeType.Renamed)
                    EnqueueRename(change);
                else
                    EnqueueRegular(change);
            }
        }

        private void EnqueueRegular(IndexChange change)
        {
            var key = FindKey(change.Path);

            if (key == null)
            {
                _changes[change.Path] = change;
                return;
            }

            var existing = _changes[key];

            var merged = Merge(existing, change);

            if (merged == null)
            {
                RemoveChange(key);
                return;
            }

            _changes[key] = merged;

            UpdateCurrentPath(key, merged.Path);
        }

        private void EnqueueRename(IndexChange change)
        {
            if (string.IsNullOrWhiteSpace(change.OldPath))
                throw new ArgumentException(
                    "A rename change must contain OldPath.",
                    nameof(change));

            var oldPath = change.OldPath;
            var newPath = change.Path;

            var key = FindKey(oldPath);

            if (key == null)
            {
                // До переименования других событий для объекта не было.
                key = oldPath;

                var renamed = new IndexChange(
                    newPath,
                    IndexChangeType.Renamed,
                    oldPath);

                _changes[key] = renamed;
                _currentPaths[newPath] = key;

                return;
            }

            var existing = _changes[key];

            // Если объект был создан после запуска наблюдения,
            // переименование не превращает Created в Renamed.
            if (existing.Type == IndexChangeType.Created)
            {
                _changes[key] = existing with
                {
                    Path = newPath
                };

                UpdateCurrentPath(key, newPath);
                return;
            }

            // Если объект уже был удалён, новое переименование
            // пока рассматриваем как отдельную операцию.
            if (existing.Type == IndexChangeType.Deleted)
            {
                key = oldPath;

                var renamed = new IndexChange(
                    newPath,
                    IndexChangeType.Renamed,
                    oldPath);

                _changes[key] = renamed;
                _currentPaths[newPath] = key;

                return;
            }

            var originalPath = existing.Type == IndexChangeType.Renamed
                ? existing.OldPath!
                : key;

            _changes[key] = new IndexChange(
                newPath,
                IndexChangeType.Renamed,
                originalPath);

            UpdateCurrentPath(key, newPath);
        }

        private IndexChange? Merge(
            IndexChange current,
            IndexChange incoming)
        {
            return (current.Type, incoming.Type) switch
            {
                // Создали, затем изменили — остаётся Created.
                (IndexChangeType.Created, IndexChangeType.Changed)
                    => current,

                // Создали, затем удалили — объекта в индексе нет.
                (IndexChangeType.Created, IndexChangeType.Deleted)
                    => null,

                // Повторные изменения.
                (IndexChangeType.Changed, IndexChangeType.Changed)
                    => current,

                // Изменили, затем удалили.
                (IndexChangeType.Changed, IndexChangeType.Deleted)
                    => new IndexChange(
                        current.OldPath ?? current.Path,
                        IndexChangeType.Deleted),

                // Удалили, затем создали — объект нужно обновить.
                (IndexChangeType.Deleted, IndexChangeType.Created)
                    => new IndexChange(
                        incoming.Path,
                        IndexChangeType.Changed),

                (IndexChangeType.Deleted, IndexChangeType.Changed)
                    => new IndexChange(
                        incoming.Path,
                        IndexChangeType.Changed),

                (IndexChangeType.Deleted, IndexChangeType.Deleted)
                    => current,

                // Переименованный объект изменился — переименование
                // сохраняется, индексатор получит конечный путь.
                (IndexChangeType.Renamed, IndexChangeType.Changed)
                    => current,

                // Переименованный объект удалили.
                // В индексе он пока находится по первоначальному пути.
                (IndexChangeType.Renamed, IndexChangeType.Deleted)
                    => new IndexChange(
                        current.OldPath!,
                        IndexChangeType.Deleted),

                // Повторное создание по текущему пути.
                (IndexChangeType.Renamed, IndexChangeType.Created)
                    => new IndexChange(
                        incoming.Path,
                        IndexChangeType.Changed),

                _ => incoming
            };
        }

        private string? FindKey(string path)
        {
            if (_currentPaths.TryGetValue(path, out var originalPath))
                return originalPath;

            if (_changes.ContainsKey(path))
                return path;

            return null;
        }

        private void UpdateCurrentPath(string key, string newPath)
        {
            // Удаляем старые ссылки на эту операцию.
            var pathsToRemove = _currentPaths
                .Where(x => string.Equals(
                    x.Value,
                    key,
                    StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key)
                .ToArray();

            foreach (var path in pathsToRemove)
                _currentPaths.Remove(path);

            // Для обычных операций отдельное отображение не требуется.
            if (!string.Equals(
                    key,
                    newPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                _currentPaths[newPath] = key;
            }
        }

        private void RemoveChange(string key)
        {
            _changes.Remove(key);

            var pathsToRemove = _currentPaths
                .Where(x => string.Equals(
                    x.Value,
                    key,
                    StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key)
                .ToArray();

            foreach (var path in pathsToRemove)
                _currentPaths.Remove(path);
        }

        public bool TryDequeue(out IndexChange? change)
        {
            lock (_sync)
            {
                if (_changes.Count == 0)
                {
                    change = null;
                    return false;
                }

                var item = _changes.First();

                _changes.Remove(item.Key);
                RemoveCurrentPathMappings(item.Key);

                change = item.Value;
                return true;
            }
        }

        private void RemoveCurrentPathMappings(string key)
        {
            var pathsToRemove = _currentPaths
                .Where(x => string.Equals(
                    x.Value,
                    key,
                    StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key)
                .ToArray();

            foreach (var path in pathsToRemove)
                _currentPaths.Remove(path);
        }

        public void Report(IDiagnosticWriter writer)
        {
            IndexChange[] snapshot;

            lock (_sync)
                snapshot = _changes.Values.ToArray();

            writer.BeginTable("File Index Change Queue");

            foreach (var change in snapshot)
            {
                writer.Row(
                    change.Type.ToString(),
                    $"Old: {change.OldPath ?? string.Empty} > New: {change.Path ?? string.Empty}"
                    );
            }

            writer.Row("Change Count", snapshot.Length.ToString());

            writer.EndTable();
        }
    }
}
