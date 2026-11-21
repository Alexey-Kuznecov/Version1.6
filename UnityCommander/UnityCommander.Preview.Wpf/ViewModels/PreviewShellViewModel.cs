
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using UnityCommander.Mvvm.Base;
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Wpf.Models;

public sealed class PreviewShellViewModel : PropertiesChanged
{
    private object? _contentView;
    private PreviewItemInfo? _item;
    private PreviewMetadata? _metadata;
    private bool _isInformationPanelVisible;
    private bool _isActionsPanelVisible = true;

    private PreviewSessionState _sessionState;

    public PreviewShellViewModel(PreviewSessionState sessionState)
    {
        _sessionState = sessionState ?? throw new ArgumentNullException(nameof(sessionState));

        OpenCommand = new DelegateCommand(
            Open,
            () => Item != null);

        CopyPathCommand = new DelegateCommand(
            CopyPath,
            () => Item != null);
    }

    public object? ContentView
    {
        get => _contentView;
        private set => SetProperty(ref _contentView, value);
    }

    public PreviewItemInfo? Item
    {
        get => _item;
        private set
        {
            if (SetProperty(ref _item, value))
            {
                OnPropertyChanged(nameof(SizeText));
                OnPropertyChanged(nameof(TypeText));
                OnPropertyChanged(nameof(AttributesText));
            }
        }
    }

    public DelegateCommand OpenCommand { get; }

    public DelegateCommand CopyPathCommand { get; }

    public PreviewMetadata? Metadata
    {
        get => _metadata;
        private set => SetProperty(ref _metadata, value);
    }

    public string Title { get; private set; } = string.Empty;

    public string SizeText =>
        Item == null ? string.Empty :
        Item.IsDirectory ? "Folder" :
        FormatSize(Item.Size);

    public string TypeText =>
        Item == null ? string.Empty :
        Item.IsDirectory ? "Folder" :
        string.IsNullOrEmpty(Item.Extension)
            ? "File"
            : Item.Extension;

    public string AttributesText =>
        Item?.Attributes.ToString() ?? string.Empty;

    public bool IsInformationPanelVisible
    {
        get => _sessionState.IsInformationPanelVisible;
        set
        {
            if (_sessionState.IsInformationPanelVisible == value)
                return;

            _sessionState.IsInformationPanelVisible = value;
            OnPropertyChanged();
        }
    }

    public bool IsActionsPanelVisible
    {
        get => _sessionState.IsActionsPanelVisible;
        set
        {
            if (_sessionState.IsActionsPanelVisible == value)
                return;

            _sessionState.IsActionsPanelVisible = value;
            OnPropertyChanged();
        }
    }

    public void SetPreview(object contentView, PreviewResult result)
    {
        ContentView = contentView
            ?? throw new ArgumentNullException(nameof(contentView));

        Item = result.Item;
        Metadata = result.Metadata;

        Title = result.Metadata.Name ?? result.Item.Name;
        OnPropertyChanged(nameof(Title));
    }

    public void Clear()
    {
        ContentView = null;
        Item = null;
        Metadata = null;

        Title = string.Empty;
        OnPropertyChanged(nameof(Title));
    }

    private void Open()
    {
        if (Item == null)
            return;

        Process.Start(new ProcessStartInfo(Item.Path)
        {
            UseShellExecute = true
        });
    }

    private void CopyPath()
    {
        if (Item == null)
            return;

        Clipboard.SetText(Item.Path);
    }

    public void FollowActivePanel()
    {
        _sessionState.Mode = PreviewMode.FollowActivePanel;
        _sessionState.PanelId = null;
        _sessionState.PinnedPath = null;
    }

    public void FollowPanel(Guid? panelId)
    {
        if (panelId == Guid.Empty)
            throw new ArgumentException(
                "Panel ID cannot be empty.",
                nameof(panelId));

        _sessionState.Mode = PreviewMode.FollowPanel;
        _sessionState.PanelId = panelId;
        _sessionState.PinnedPath = null;
    }

    public void PinFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException(
                "File path cannot be empty.",
                nameof(path));

        _sessionState.Mode = PreviewMode.PinnedFile;
        _sessionState.PinnedPath = path;
        _sessionState.PanelId = null;
    }

    private static string FormatSize(long size)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };

        double value = size;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }
}