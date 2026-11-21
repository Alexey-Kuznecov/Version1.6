
using System.Text;
using UnityCommander.Preview.Abstraction;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;


namespace UnityCommander.Preview.Providers;

public sealed class TextPreviewProvider : IPreviewProvider
{
    private const int MaxPreviewSize = 1024 * 1024;

    public string Id => "core.preview.text";
    public int Priority => 50;

    public ValueTask<bool> CanPreviewAsync(
        PreviewRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(request.Path))
            return ValueTask.FromResult(false);

        return ValueTask.FromResult(IsTextFile(request.Path));
    }

    public async Task<PreviewResult> CreatePreviewAsync(
        PreviewRequest request,
        CancellationToken cancellationToken)
    {
        var path = request.Path;

        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite,
            4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var buffer = new byte[MaxPreviewSize + 1];
        var length = 0;

        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(
                buffer.AsMemory(length, buffer.Length - length),
                cancellationToken);

            if (read == 0)
                break;

            length += read;
        }

        var isTruncated = length > MaxPreviewSize;
        var encoding = DetectEncoding(buffer, length);

        var text = encoding.GetString(
            buffer,
            encoding.GetPreamble().Length,
            Math.Min(length, MaxPreviewSize) - encoding.GetPreamble().Length);

        var item = PreviewItemInfo.FromPath(path);

        var content = new TextPreviewContent(
            path,
            text,
            encoding.WebName,
            isTruncated);

        var metadata = new PreviewMetadata(
            contentType: "text/plain");

        return new PreviewResult(
            item,
            content,
            metadata);
    }

    private static bool IsTextFile(string path)
    {
        var extension = System.IO.Path.GetExtension(path);

        return extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".log", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".md", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".xml", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".xaml", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ini", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".yaml", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".yml", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".csv", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".html", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".css", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".js", StringComparison.OrdinalIgnoreCase);
    }

    private static Encoding DetectEncoding(byte[] buffer, int length)
    {
        if (length >= 3 &&
            buffer[0] == 0xEF &&
            buffer[1] == 0xBB &&
            buffer[2] == 0xBF)
            return new UTF8Encoding(true);

        if (length >= 2 && buffer[0] == 0xFF && buffer[1] == 0xFE)
            return Encoding.Unicode;

        if (length >= 2 && buffer[0] == 0xFE && buffer[1] == 0xFF)
            return Encoding.BigEndianUnicode;

        return new UTF8Encoding(false, false);
    }
}
