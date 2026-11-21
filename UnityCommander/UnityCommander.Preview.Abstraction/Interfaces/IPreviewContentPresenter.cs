
using UnityCommander.Preview.Abstraction.Models;

namespace UnityCommander.Preview.Abstraction.Interfaces;

public interface IPreviewContentPresenter
{
    PreviewKind Kind { get; }

    object CreateView();

    void Present(object view, PreviewContent content);

    void Clear(object view);
}