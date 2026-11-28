
namespace UnityCommander.Index.Abstractions
{
    public sealed record IndexChange(
     string Path,
     IndexChangeType Type,
     string? OldPath = null);
}
