
namespace UnityCommander.Services.Interfaces
{
    public interface IToolStateDescriptor
    {
        bool OwnsState(string stateId);

        string GetStateId(string contentId);
    }
}
