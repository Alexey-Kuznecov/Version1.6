
namespace UnityCommander.Preview.Wpf.Models;

public sealed class PreviewSessionState
{
    public PreviewMode Mode { get; set; } =
        PreviewMode.FollowActivePanel;

    public Guid? PanelId { get; set; }

    public string? PinnedPath { get; set; }

    public bool IsInformationPanelVisible { get; set; }

    public bool IsActionsPanelVisible { get; set; } = true;
}