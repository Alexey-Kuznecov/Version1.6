
namespace UnityCommander.Index.Abstractions
{
    public interface IFileIndexService
    {
        bool IsAvailable { get; }

        IAsyncEnumerable<IndexedFile> EnumerateAsync(
            CancellationToken cancellationToken = default);

        IAsyncEnumerable<IndexedFile> EnumerateChildrenAsync(
            long? parentId,
            CancellationToken cancellationToken = default);

        Task<IndexedFile?> GetAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task<IndexedFile?> GetByPathAsync(
            string path,
            CancellationToken cancellationToken = default);
    }
}
