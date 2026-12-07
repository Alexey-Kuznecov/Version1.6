
namespace UnityCommander.Abstractions.Thumbnail
{
    public interface IThumbnailService
    {
        Task<bool> IsCachedAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token);

        Task<ThumbnailResult?> GetAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token);
    }
}
