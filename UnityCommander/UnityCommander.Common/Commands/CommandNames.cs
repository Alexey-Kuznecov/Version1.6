
namespace UnityCommander.Common.Commands
{
    public static class CommandNames
    {
        public static class Test
        {
            public const string ShowDialog = "test.show.dialog";
            public const string ShowParams = "test.show.dialog.params";
        }

        public static class Command
        {
            public const string Execute = "command.execute";
            public const string List = "command.list";
            public const string Help = "command.help";
        }

        public static class Clipboard
        {
            public const string Copy = "clipboard.copy.item";
            public const string Paste = "clipboard.paste.item";
            public const string Cut = "clipboard.cut.item";
            public const string CopyPath = "clipboard.copy.path";
            public const string CopyLink = "clipboard.create.link";
        }

        public static class Item
        {
            public const string Move = "item.move";
            public const string Delete = "item.delete";
            public const string Rename = "item.rename";

            public const string Copy = "item.copy";
            public const string Paste = "item.paste";

            public const string GetInfo = "item.get-info";
            public const string SetAttributes = "item.set-attributes";
        }

        public static class File
        {
            public const string Create = "file.create";
            public const string Open = "file.open";
            public const string OpenWith = "file.open-with";
            public const string OpenInViewer = "file.open-in-viewer";
        }

        public static class Directory
        {
            public const string Create = "directory.create";
            public const string Open = "folder.open";
            public const string OpenInNewTab = "folder.open-in-new-tab";
        }

        public static class Navigation
        {
            public const string Goto = "navigation.goto";
            public const string Back = "navigation.back";
            public const string Forward = "navigation.forward";
            public const string Parent = "navigation.parent";
            public const string Network = "navigation.network";
            public const string Refresh = "navigation.refresh";
            public const string Desktop = "navigation.desktop";
            public const string Drives = "navigation.drives";
            public const string RecycleBin = "navigation.recycle.bin";
            public const string GoUp = "navigation.go.up";
        }

        public static class History
        {
            public const string Undo = "history.undo";
            public const string Redo = "history.redo";
            public const string Clear = "history.clear";
        }

        public static class Panel
        {
            public const string CreationItem = "panel.create-item";
            public const string GetCurrentItem = "panel.get-current-item";
            public const string SetCurrentItem = "panel.set-current-item";

            public const string GetCurrentPath = "panel.get-current-path";
            public const string SetCurrentPath = "panel.set-current-path";

            public const string GetSelectedItems = "panel.get-selected-items";
            public const string SelectItem = "panel.select-item";
            public const string UnselectItem = "panel.unselect-item";
            public const string ClearSelection = "panel.clear-selection";

            public const string ChangeDirectory = "panel.change-directory";
            public const string Refresh = "panel.refresh";

            public const string Focus = "panel.focus";
            public const string Switch = "panel.switch"; // левая/правая
            public const string SelectAll = "panel.select.all";

            public const string SelectFilesAll = "panel.file.select.all";
            public const string SelectFoldersAll = "panel.folder.select.all";

            public const string Sort = "panel.sorting";
        }

        public static class Views
        {
            public const string Toggle = "view.toggle-layout";
            public const string Thumbnails = "view.show-thumbnails-mode";
            public const string Table = "view.show-table-mode";
        }

        public static class Sorting
        {
            public const string Toggle = "sorting.toggle";
            public const string ByName = "sorting.by-name";
            public const string BySize = "sorting.by-size";
            public const string ByDate = "sorting.by-date";
            public const string ByType = "sorting.by-type";
        }

        public static class ToolBar
        {
            public const string Create = "tools.create-console";
        }

        public static class Plugin
        {
            public const string Load = "plugin.load";
            public const string Unload = "plugin.unload";
            public const string Reload = "plugin.reload";
            public const string List = "plugin.list";
        }

        public static class Process
        {
            public const string Kill = "process.kill";
        }

        public static class Search
        {
            public const string Find = "search.find";
            public const string Filter = "search.filter";
        }

        public static class System
        {
            public const string Execute = "system.execute";
            public const string OpenTerminal = "system.open-terminal";

            public const string ProcessKill = "system.process.kill";
            public const string ProcessSuspend = "system.process.suspend";
            public const string ProcessResume = "system.process.resume";
            public const string ProcessInfo = "system.process.info";
        }

        public static class UI
        {
            public const string ShowContextMenu = "ui.show-context-menu";
            public const string ShowDialog = "ui.show-dialog";
            public const string ShowSettings = "ui.show-settings";
            public const string ShowMessage = "ui.show-message";
            public const string ToggleBottomPanel = "ui.toggle.bottom.panel";
            public const string ToggleRibbon = "ui.toggle.ribbon";
            public const string ToggleSidebar = "ui.toggle.sidebar";
        }
    }
}
