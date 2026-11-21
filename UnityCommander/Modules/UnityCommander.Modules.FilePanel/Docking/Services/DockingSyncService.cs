
using AvalonDock;
using AvalonDock.Layout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.Docking;
using UnityCommander.Common.State;
using UnityCommander.Modules.FilePanel.Docking.Builders;
using UnityCommander.Modules.FilePanel.Docking.Diff;
using UnityCommander.Modules.FilePanel.Docking.Snapshot;
using UnityCommander.Services.Docking;
using UnityCommander.Services.Interfaces;

namespace UnityCommander.Modules.FilePanel.Docking.Services
{
    public class DockingSyncService : IDockingSyncService
    {
        private IDockingDiffEngine _diff;
        private IDockingSnapshotBuilder _builder;
        private IPanelRegistry _panelRegistry;
        private ITabRegistry _tabRegistry;
        private DockingSyncContext _dockingSyncContext;
        private DockingManager _manager;
        private DockingSnapshot _previous;
        public event Action<DiffResult> OnDiff;
        public event Action<object> OnDocumentClose;
        public event Action<object> OnFloatingWindow;

        private bool _initialized;
        private bool _syncPending;
        private bool _syncRequested;

        public DockingSyncService(
            DockingSyncContext syncContext,
            IPanelRegistry panelRegistry,
            ITabRegistry tabRegistry,
            IDockingService dockingService = null,
            IDockingDiffEngine diffEngine = null,
            IDockingSnapshotBuilder snapshotBuilder = null)
        {
            _manager = dockingService.GetDockingManager();
            _dockingSyncContext = syncContext;
            _builder = snapshotBuilder ?? new DockingSnapshotBuilder(dockingService, panelRegistry, syncContext);
            _diff = diffEngine ?? new DockingDiffEngine();
            _panelRegistry = panelRegistry;
            _tabRegistry = tabRegistry;
        }

        public void Initialize(List<PanelSessionState> panels)
        {
            HydrateLayoutIds();
            RestorePanels(panels);
            RestoreFloatingWindows();
            RestoreActiveState(panels);
            FinalizeInitialization();
        }

        private void HydrateLayoutIds()
        {
            foreach (var doc in _manager.Layout.Descendents().OfType<LayoutDocument>())
            {
                if (!string.IsNullOrEmpty(doc.ContentId))
                    _dockingSyncContext.GetOrCreateTabId(doc);
            }
        }

        private void RestorePanels(List<PanelSessionState> panels)
        {
            var panes = _manager.Layout.Descendents().OfType<LayoutDocumentPane>();

            foreach (var pane in panes)
            {
                var state = FindPanelStateForPane(pane, panels);
                if (state == null) continue;

                _panelRegistry.EnsurePanel(state.PanelId);
                _dockingSyncContext.Register(pane, state.PanelId);

                foreach (var tab in state.Tabs)
                    _panelRegistry.AddTab(state.PanelId, tab.TabId);
            }

            SynchronizeLayout(panels);
        }

        private void SynchronizeLayout(
          IEnumerable<PanelSessionState> panels)
        {
            var validPanelIds = panels
                .Select(x => x.PanelId)
                .ToHashSet();

            var validTabIds = panels
                .SelectMany(x => x.Tabs)
                .Select(x => x.TabId)
                .ToHashSet();

            var panes = _manager.Layout
                .Descendents()
                .OfType<LayoutDocumentPane>()
                .ToList();

            foreach (var pane in panes)
            {
                foreach (var document in pane.Children.OfType<LayoutDocument>().ToList())
                {
                    if (!validTabIds.Contains(Guid.Parse(document.ContentId)))
                        pane.RemoveChild(document);
                }
            }
        }

        private void RestoreFloatingWindows()
        {
            var floating = _manager.Layout.FloatingWindows
                .OfType<LayoutDocumentFloatingWindow>()
                .ToList();

            foreach (var fw in floating)
            {
                var docs = fw.Descendents().OfType<LayoutDocument>();

                foreach (var doc in docs)
                {
                    if (!Guid.TryParse(doc.ContentId, out var tabId))
                        continue;

                    // 1. получить VM
                    var vm = _tabRegistry.GetTab(tabId);

                    if (vm == null)
                        continue;

                    // 2. убедиться что панель существует
                    var panelId = _dockingSyncContext.EnsurePaneForFloatingWindow(fw);

                    _panelRegistry.EnsurePanel(panelId);

                    // 3. register mapping
                    _dockingSyncContext.Register(fw, panelId);

                    // 4. ВАЖНО: attach VM → View будет позже, но VM уже жива
                    vm.OnAttached(doc /* или view через callback */);
                }
            }
        }

        private void RestoreActiveState(List<PanelSessionState> panels)
        {
            foreach (var pane in _manager.Layout
                .Descendents()
                .OfType<LayoutDocumentPane>())
            {
                var state = FindPanelStateForPane(pane, panels);

                if (state == null || state.Tabs.Count == 0)
                    continue;

                var activeTabId = state.ActiveTabId is Guid savedId &&
                                  state.Tabs.Any(tab => tab.TabId == savedId)
                    ? savedId
                    : state.Tabs[0].TabId;

                _panelRegistry.SetActiveTab(state.PanelId, activeTabId);
                _panelRegistry.SetActivePanel(state.PanelId);
            }
        }

        private void FinalizeInitialization()
        {
            _previous = _builder.Build();
            _initialized = true;

            _manager.ActiveContentChanged += (_, __) => HandleLayoutChanged(_, __);
        }

        private void HandleLayoutChanged(object sender, EventArgs e)
            => RequestSync();

        private void HandleDocumentClosed(
            object? sender,
            DocumentClosedEventArgs e)
        {
            OnDocumentClose?.Invoke(sender);
        }

        private PanelSessionState FindPanelStateForPane(
            LayoutDocumentPane pane,
            List<PanelSessionState> states)
        {
            var paneTabs = pane.Children
                .OfType<LayoutDocument>()
                .Select(d => Guid.Parse(d.ContentId))
                .ToHashSet();

            return states.FirstOrDefault(state =>
                state.Tabs.Any(t => paneTabs.Contains(t.TabId)));
        }

        private void RequestSync()
        {
            if (!_initialized) return;

            _syncRequested = true;

            if (_syncPending)
                return;

            _syncPending = true;

            Dispatcher.CurrentDispatcher.BeginInvoke(() => ProcessSync());
        }

        private void ProcessSync()
        {
            try
            {
                while (_syncRequested)
                {
                    _syncRequested = false;

                    var current = _builder.Build();

                    var diff = _diff.Diff(_previous, current);

                    if (HasChanges(diff))
                        OnDiff?.Invoke(diff);

                    _previous = current;
                }
            }
            finally
            {
                _syncPending = false;
            }
        }

        public bool HasMeaningfulChanges(DiffResult diff)
        {
            return diff.Operations.Any(op =>
                op.Type == TabOperationType.Add ||
                op.Type == TabOperationType.Remove ||
                op.Type == TabOperationType.Move);
        }

        private bool HasChanges(DiffResult diff)
        {
            return diff.Operations.Any();
        }
    }
}
