
using System.Windows.Controls;

namespace UnityCommander.Services.Interfaces
{
    public interface IToolInstanceDescriptor
    {
        Control Create(string instanceId);
    }
}
