
namespace UnityCommander.Preview.Abstraction.Interfaces
{
    public interface IToolStateProvider
    {
        string ContentId { get; }

        string StateId { get; }

        object CaptureState();

        void RestoreState(string state);
    }
}
