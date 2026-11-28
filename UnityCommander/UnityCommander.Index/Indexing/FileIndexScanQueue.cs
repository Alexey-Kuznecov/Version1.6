using System;

using System.Collections.Concurrent;
using UnityCommander.Index.Abstractions;

namespace UnityCommander.Index.Indexing
{
    public sealed class FileIndexScanQueue : IFileIndexScanQueue
    {
        private readonly ConcurrentQueue<string> _queue = new();

        private readonly HashSet<string> _queued =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly object _sync = new();

        public void Enqueue(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            path = Path.GetFullPath(path);

            lock (_sync)
            {
                if (!_queued.Add(path))
                    return;

                _queue.Enqueue(path);
            }
        }

        public bool TryDequeue(out string path)
        {
            lock (_sync)
            {
                if (!_queue.TryDequeue(out path!))
                    return false;

                _queued.Remove(path);
                return true;
            }
        }
    }
}
