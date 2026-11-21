
namespace UnityCommander.Preview.Abstraction.Models;

public sealed class PreviewResult : IDisposable
{
    public PreviewItemInfo Item { get; }

    public PreviewContent Content { get; }

    public PreviewMetadata Metadata { get; }

    public PreviewCapabilities Capabilities { get; }

    public string? PresenterId { get; }

    public PreviewResult(
        PreviewItemInfo item,
        PreviewContent content,
        PreviewMetadata? metadata = null,
        PreviewCapabilities capabilities = PreviewCapabilities.Preview,
        string? presenterId = null)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        Content = content ?? throw new ArgumentNullException(nameof(content));
        Metadata = metadata ?? new PreviewMetadata();
        Capabilities = capabilities;
        PresenterId = presenterId;
    }

    public void Dispose()
    {
        Content.Dispose();
    }
}