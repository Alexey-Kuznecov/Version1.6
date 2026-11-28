
using UnityCommander.SystemMetrics.Monitoring;

namespace UnityCommander.Index.Abstractions
{
    public interface IFileIndexSynchronizer
    {
        void ProcessChange(FileSystemChangedEventArgs e);
    }
}
