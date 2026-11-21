
using System.Runtime.CompilerServices;
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Wpf.Models;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class StandardPreviewPresenter : IStandardPreviewPresenter
{
    private readonly IReadOnlyDictionary<PreviewKind, IPreviewContentPresenter>
        _contentPresenters;

    private readonly ConditionalWeakTable<PreviewShellView, ContentState>
        _contentStates = new();

    public string Id => "core.standard";
    public int Priority => 0;
    public PreviewKind Kind => PreviewKind.Custom;

    public bool Supports(PreviewKind kind)
    {
        return _contentPresenters.ContainsKey(kind);
    }

    public StandardPreviewPresenter(
        IEnumerable<IPreviewContentPresenter> contentPresenters)
    {
        _contentPresenters = contentPresenters.ToDictionary(
            presenter => presenter.Kind);
    }

    public object CreateView(PreviewSessionState sessionState)
    {
        return new PreviewShellView
        {
            DataContext = new PreviewShellViewModel(sessionState)
        };
    }

    public void Present(object view, PreviewResult result)
    {
        if (view is not PreviewShellView shellView ||
            shellView.DataContext is not PreviewShellViewModel viewModel)
        {
            throw new ArgumentException(
                "Invalid preview shell view.",
                nameof(view));
        }

        if (!_contentPresenters.TryGetValue(
                result.Content.Kind,
                out var contentPresenter))
        {
            throw new InvalidOperationException(
                $"No content presenter registered for {result.Content.Kind}.");
        }

        // Очищаем только содержимое этого Preview Tool.
        ClearCurrentContent(shellView);

        var contentView = contentPresenter.CreateView();

        try
        {
            contentPresenter.Present(contentView, result.Content);

            _contentStates.Add(
                shellView,
                new ContentState(contentPresenter, contentView));

            viewModel.SetPreview(contentView, result);
        }
        catch
        {
            _contentStates.Remove(shellView);
            contentPresenter.Clear(contentView);
            throw;
        }
    }

    public void Clear(object view)
    {
        if (view is not PreviewShellView shellView ||
            shellView.DataContext is not PreviewShellViewModel viewModel)
        {
            return;
        }

        ClearCurrentContent(shellView);

        viewModel.Clear();
    }

    private void ClearCurrentContent(PreviewShellView shellView)
    {
        if (!_contentStates.TryGetValue(shellView, out var state))
            return;

        _contentStates.Remove(shellView);

        state.Presenter.Clear(state.View);
    }

    private sealed class ContentState
    {
        public IPreviewContentPresenter Presenter { get; }
        public object View { get; }

        public ContentState(
            IPreviewContentPresenter presenter,
            object view)
        {
            Presenter = presenter;
            View = view;
        }
    }
}

