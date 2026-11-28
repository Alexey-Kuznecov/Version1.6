
using System.IO;
using System.Windows;
using UnityCommander.Abstractions.Background;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.StatusBar;
using UnityCommander.Core.Navigation;
using UnityCommander.Index.Abstractions;
using UnityCommander.Modules.StatusBar.Services;
using UnityCommander.Modules.StatusBar.ViewModels;
using UnityCommander.Services.Interfaces;
using UnityCommander.SystemMetrics.Monitoring;
using UnityCommander.WPF.Overlays;

namespace UnityCommander.Core.Background
{
    public class DirectoryChangeService : IBackgroundService, IStatusBarProvider
    {
        private readonly IDirectoryWatchManager _watchManager;
        private readonly IDirectoryPanelUpdater _updater;
        private readonly IFileIndexSynchronizer _fileIndexSynchronizer;
        private readonly IPanelRegistry _panelRegistry;
        private readonly ITabRegistry _tabRegistry;
        private readonly IDirectoryChangeNotifier _notifier;

        private readonly IFileIndexScanQueue _scanQueue;

        private readonly Dictionary<ITabContentAdapter, Action<string>>
            _pathChangedHandlers = new();

        private readonly IVisibleTabResolver _visibleTabResolver;
        private readonly WatchDirectoryItem _item;

        public DirectoryChangeService(
            IDirectoryWatchManager watchManager,
            IDirectoryPanelUpdater updater,
            ITabRegistry tabRegistry, 
            IPanelRegistry panelRegistry,
            IPopupService popup,
            IDirectoryChangeNotifier notifier,
            IVisibleTabResolver visibleTabResolver,
            IFileIndexSynchronizer fileIndexSynchronizer, 
            IFileIndexScanQueue scanQueue)
        {
            _item = new WatchDirectoryItem
            {
                Details = new WatchDirectoryViewModel()
            };
            _item.Command = new DelegateCommand<FrameworkElement>(obj =>
            {
                popup.Show("Отслеживание файлов", obj, _item.Details, PopupPlacement.Top, true);
            });

            _tabRegistry = tabRegistry;
            _panelRegistry = panelRegistry;
            _notifier = notifier;
            _watchManager = watchManager;
            _updater = updater;
            _visibleTabResolver = visibleTabResolver;
            _fileIndexSynchronizer = fileIndexSynchronizer;
            _scanQueue = scanQueue;
        }

        public string Id => "core.directory.change.service";

        public string Name => "Directory Change Service";

        public bool IsRunning { get; private set; }

        public bool AutoStart => true;

        public string OwnerId => "core.backround.service";

        public Task RunAsync(CancellationToken token)
        {
            IsRunning = true;

            _watchManager.FileChanged += OnFileChanged;

            _panelRegistry.TabAdded += OnTabAdded;
            _panelRegistry.TabRemoved += OnTabRemoved;
            _panelRegistry.ActiveTabChanged += OnActiveTabChanged;

            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            IsRunning = false;

            _watchManager.FileChanged -= OnFileChanged;

            _panelRegistry.TabAdded -= OnTabAdded;
            _panelRegistry.TabRemoved -= OnTabRemoved;
            _panelRegistry.ActiveTabChanged -= OnActiveTabChanged;

            return Task.CompletedTask;
        }

        public IEnumerable<IStatusBarItem> GetItems()
        {
            yield return _item;
        }

        private void OnActiveTabChanged(ActiveTabChangedEvent obj)
        {
            SynchronizeVisibleTabs();

            var tab = _tabRegistry.GetTab(obj.TabId);

            if (tab == null)
                return;

            //_notifier.NotifyChanged(tab.GetCurrentPath());
        }

        private void SynchronizeVisibleTabs()
        {
            var visibleTabIds = _visibleTabResolver
                .GetVisibleTabs()
                .ToHashSet();

            // Добавляем watcher только для реально видимых вкладок
            foreach (var tabId in visibleTabIds)
            {
                var tab = _tabRegistry.GetTab(tabId);

                if (tab == null)
                    continue;

                EnsureWatching(tab);
            }

            // Убираем watcher со всех невидимых вкладок
            foreach (var watchingTabId in _watchManager.GetAll())
            {
                if (visibleTabIds.Contains(watchingTabId.Tag))
                    continue;

                _watchManager.Unwatch(watchingTabId.Tag);
            }
        }

        private bool EnsureWatching(ITabContentAdapter tab)
        {
            SubscribeToPathChanges(tab);

            if (_watchManager.IsWatching(tab.TabId))
                return true;

            var path = tab.GetCurrentPath();

            if (path != VirtualPaths.MyComputer &&
                Directory.Exists(path))
            {
                _watchManager.Watch(tab.TabId, path);
            }

            return false;
        }

        private void OnTabAdded(TabAddedEvent panel)
        {
            var tab = _tabRegistry.GetTab(panel.TabId);

            if (tab == null)
                return;

            EnsureWatching(tab);
        }

        private void OnTabRemoved(TabRemovedEvent panel)
        {
            var tab = _tabRegistry.GetTab(panel.TabId);

            if (tab == null)
                return;

            _watchManager.Unwatch(panel.TabId);
            UnsubscribeFromPathChanges(tab);
        }

        private void OnFileChanged(
           object sender,
           FileSystemChangedEventArgs e)
        {
            switch (e.ChangeType)
            {
                case WatcherChangeTypes.Created:
                    _updater.Created(e.Token, e.FullPath, e.EntryType);
                    break;

                case WatcherChangeTypes.Deleted:
                    _updater.Deleted(e.Token, e.FullPath, e.EntryType);
                    break;

                case WatcherChangeTypes.Changed:
                    _updater.Changed(e.Token, e.FullPath, e.EntryType);
                    break;

                case WatcherChangeTypes.Renamed:
                    _updater.Renamed(
                        e.Token,
                        e.OldPath,
                        e.FullPath,
                        e.EntryType);
                    break;
            }

            _fileIndexSynchronizer.ProcessChange(e);
        }

        private void OnTabPathChanged(
            ITabContentAdapter tab,
            string path)
        {
            _watchManager.Unwatch(tab.TabId);

            if (path == VirtualPaths.MyComputer)
                return;

            if (!Directory.Exists(path))
                return;

            _watchManager.Watch(tab.TabId, path);

            _scanQueue.Enqueue(path);
        }

        private void SubscribeToPathChanges(ITabContentAdapter tab)
        {
            if (_pathChangedHandlers.ContainsKey(tab))
                return;

            Action<string> handler = path =>
                OnTabPathChanged(tab, path);

            tab.PathChanged += handler;
            _pathChangedHandlers.Add(tab, handler);
        }

        private void UnsubscribeFromPathChanges(ITabContentAdapter tab)
        {
            if (!_pathChangedHandlers.Remove(tab, out var handler))
                return;

            tab.PathChanged -= handler;
        }
    }
}
