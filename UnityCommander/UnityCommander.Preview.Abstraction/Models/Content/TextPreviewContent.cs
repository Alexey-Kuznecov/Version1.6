
namespace UnityCommander.Preview.Abstraction.Models.Content;

public sealed class TextPreviewContent : PreviewContent
{
    public string Path { get; }

    public string Text { get; }

    public string EncodingName { get; }

    public bool IsTruncated { get; }

    public TextPreviewContent(
        string path,
        string text,
        string encodingName,
        bool isTruncated = false)
        : base(PreviewKind.Text)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        Text = text ?? throw new ArgumentNullException(nameof(text));
        EncodingName = encodingName ?? throw new ArgumentNullException(nameof(encodingName));
        IsTruncated = isTruncated;
    }
}