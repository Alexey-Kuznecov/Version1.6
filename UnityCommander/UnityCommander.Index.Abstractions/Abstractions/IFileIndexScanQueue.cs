
namespace UnityCommander.Index.Abstractions
{
    public interface IFileIndexScanQueue
    {
        void Enqueue(string path);

        bool TryDequeue(out string path);
    }
}
