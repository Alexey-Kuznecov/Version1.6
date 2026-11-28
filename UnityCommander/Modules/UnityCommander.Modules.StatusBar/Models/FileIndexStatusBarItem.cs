
using System.Windows.Input;
using UnityCommander.Modules.StatusBar.Services;

namespace UnityCommander.Modules.StatusBar.Models
{

    public sealed class FileIndexStatusBarItem : BindableBase, IStatusBarItem
    {
        public string Id { get; } = "file.index.status";

        public string OwnerId { get; } = "core.background.service";

        public bool IsVisible { get; set; } = true;

        public string Title => "File Index";

        public string Description { get; set; } = "File index";

        public long Speed { get; set; }

        public object? Icon => "background.service.index";

        public ICommand? Command { get; set; }

        public object Details { get; set; } = null!;

        public bool ShowProgress { get; set; }

        public double Progress { get; set; }
    }

}
