
namespace UnityCommander.Diagnostics.Abstraction;

public sealed record DiagnosticSessionConfiguration(
    string Environment,
    string FileAccessMode,
    bool ThumbnailsEnabled,
    bool DynamicColumnsEnabled);
