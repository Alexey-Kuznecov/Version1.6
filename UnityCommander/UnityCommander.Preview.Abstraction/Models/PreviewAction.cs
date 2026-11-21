
namespace UnityCommander.Preview.Abstraction.Models;

public sealed class PreviewAction
{
    public string Id { get; }
    public string Title { get; }
    public string? Icon { get; }
    public int Priority { get; }
    public bool IsEnabled { get; }

    public Action Execute { get; }

    public PreviewAction(
        string id,
        string title,
        Action execute,
        string? icon = null,
        int priority = 0,
        bool isEnabled = true)
    {
        Id = id;
        Title = title;
        Execute = execute;
        Icon = icon;
        Priority = priority;
        IsEnabled = isEnabled;
    }
}

