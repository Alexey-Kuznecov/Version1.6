
using System.Collections.Generic;

namespace UnityCommander.Services.Interfaces.Docking
{
    public interface IToolDockingStore
    {
        IEnumerable<string> GetLoadedContentIds();

        void Load();
        void Save();
    }
}
