
using UnityCommander.Preview.Abstraction.Models.Content;

namespace UnityCommander.Preview.Wpf.ViewModels;

public sealed class TextPreviewViewModel
{
    public string Text { get; private set; } = string.Empty;
    public string Encoding { get; private set; } = string.Empty;
    public bool IsTruncated { get; private set; }

    public void SetContent(TextPreviewContent content)
    {
        Text = content.Text;
        Encoding = content.EncodingName;
        IsTruncated = content.IsTruncated;
    }

    public void Clear()
    {
        Text = string.Empty;
        Encoding = string.Empty;
        IsTruncated = false;
    }
}

