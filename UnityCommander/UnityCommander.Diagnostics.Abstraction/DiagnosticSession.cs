
using System.Text.Json;

namespace UnityCommander.Diagnostics.Abstraction;

public sealed record DiagnosticSession(
    Guid Id,
    string Name,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    string ApplicationVersion,
    string? GitCommit,
    string? Configuration)
{
    public IReadOnlyList<DiagnosticSessionTag> ConfigurationTags
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Configuration))
                return Array.Empty<DiagnosticSessionTag>();

            try
            {
                var configuration =
                    JsonSerializer.Deserialize<DiagnosticSessionConfiguration>(
                        Configuration);

                if (configuration is null)
                    return Array.Empty<DiagnosticSessionTag>();

                return
               [
                   new("Env", configuration.Environment),
                   new("Access", configuration.FileAccessMode),
                   new("Thumbs", configuration.ThumbnailsEnabled ? "ON" : "OFF"),
                   new("Columns", configuration.DynamicColumnsEnabled ? "ON" : "OFF")
               ];
            }
            catch (JsonException)
            {
                return Array.Empty<DiagnosticSessionTag>();
            }
        }
    }
}
