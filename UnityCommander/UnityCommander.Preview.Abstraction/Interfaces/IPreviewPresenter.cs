
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Wpf.Models;

namespace UnityCommander.Preview.Abstraction;

public interface IPreviewPresenter
{
    string Id { get; }

    int Priority { get; }

    PreviewKind Kind { get; }

    object CreateView(PreviewSessionState sessionState);

    void Present(object view, PreviewResult result);

    void Clear(object view);
}