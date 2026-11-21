
using UnityCommander.Preview.Abstraction;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;

namespace UnityCommander.Preview.Providers;

public sealed class FilePreviewProvider : IPreviewProvider
{
    public string Id => "core.preview.files";

    public int Priority => 0;

    public ValueTask<bool> CanPreviewAsync(
        PreviewRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(
            File.Exists(request.Path));
    }

    public Task<PreviewResult> CreatePreviewAsync(
        PreviewRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        cancellationToken.ThrowIfCancellationRequested();

        var file = new FileInfo(request.Path);
        file.Refresh();

        if (!file.Exists)
            throw new FileNotFoundException(
                "File does not exist.",
                request.Path);

        var item = PreviewItemInfo.FromPath(file.FullName);

        var content = new FilePreviewContent(
            file.FullName,
            file.Name,
            file.Extension,
            file.Length,
            file.CreationTime,
            file.LastWriteTime,
            file.LastAccessTime,
            file.Attributes);

        return Task.FromResult(
            new PreviewResult(item, content));
    }
}