
using UnityCommander.Preview.Abstraction.Models;

namespace UnityCommander.Preview.Abstraction.Interfaces
{
    public interface IStandardPreviewPresenter : IPreviewPresenter
    {
        bool Supports(PreviewKind kind);
    }
}
