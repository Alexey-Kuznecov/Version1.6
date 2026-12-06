
using AvalonDock.Core;
using AvalonDock.Layout;
using AvalonDock.Serializer.Xml;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using UnityCommander.Common;
using UnityCommander.Common.State;
using UnityCommander.Logging.Configuration;
using UnityCommander.Logging.Contracts;
using UnityCommander.Logging.Core;
using UnityCommander.Logging.Infrastructure;
using UnityCommander.Services.Interfaces;
using UnityCommander.Services.Interfaces.Bootstrap;
using UnityCommander.WPF;

namespace UnityCommander.Services.Bootstrap
{
    public class LayoutService : ILayoutService
    {
        private readonly string _layoutPath;
        private readonly IDockingService _dockingService;
        private readonly ILayoutContentFactory _factory;
        private readonly ILogger _logger;
        private AppSessionState _session;

        public LayoutService(
            IDockingService dockingService, 
            ILayoutContentFactory factory,
             LoggerCreator logger, 
             UnityCommanderPath commanderPath)
        {
            _layoutPath =
                Path.Combine(
                    commanderPath.DataDirectory,
                    "layout.xml");

            var log = logger;
            _logger = log.Create(
               category: LogCategory.System,
               scope: LogScope.UI
            );

            _dockingService = dockingService;
            _factory = factory;
        }

        public void Load(AppSessionState session)
        {
            var path = _layoutPath;
            _session = session;

            try
            {
                if (!IsValidLayoutFile(_layoutPath))
                {
                    CreateDefaultLayout();
                    return;
                }

                LoadInternal(CreateSerializer(), _layoutPath);

                RemoveOrphanedDocuments();

                if (!IsLayoutSynchronizedWithSession())
                {
                    _logger.Warning(
                        "Layout does not match session. Creating default layout.");

                    CreateDefaultLayout();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Layout load failed: " + ex);

                try
                {
                    var backupPath =
                        $"{_layoutPath}.{DateTime.Now:yyyyMMddHHmmss}.corrupt";

                    File.Move(_layoutPath, backupPath);
                }
                catch (Exception backupException)
                {
                    Debug.WriteLine(backupException);
                }

                CreateDefaultLayout();
            }
        }

        private void RemoveOrphanedDocuments()
        {
            var manager = _dockingService.GetDockingManager();

            var expectedIds = _session.Panels
                .SelectMany(panel => panel.Tabs)
                .Select(tab => tab.TabId)
                .ToHashSet();

            var orphanedDocuments = manager.Layout
                .Descendents()
                .OfType<LayoutDocument>()
                .Where(document =>
                    !Guid.TryParse(document.ContentId, out var id) ||
                    !expectedIds.Contains(id))
                .ToList();

            foreach (var document in orphanedDocuments)
            {
                document.Close();
            }
        }

        private bool IsLayoutSynchronizedWithSession()
        {
            var manager = _dockingService.GetDockingManager();

            var expectedIds = _session.Panels
                .SelectMany(panel => panel.Tabs)
                .Select(tab => tab.TabId)
                .ToHashSet();

            var actualIds = manager.Layout
                .Descendents()
                .OfType<LayoutDocument>()
                .Select(document =>
                    Guid.TryParse(document.ContentId, out var id)
                        ? (Guid?)id
                        : null)
                .Where(id => id.HasValue)
                .Select(id => id.Value)
                .ToHashSet();

            return expectedIds.SetEquals(actualIds);
        }

        private void LoadInternal(XmlLayoutSerializer serializer, string path)
        {
            using var reader = new StreamReader(path);
            serializer.Deserialize(reader);
        }

        private XmlLayoutSerializer CreateSerializer()
        {
            var manager = _dockingService.GetDockingManager();

            var serializer = new XmlLayoutSerializer(manager);
            serializer.LayoutSerializationCallback += OnLayoutItem;

            return serializer;
        }

        private void OnLayoutItem(object sender, LayoutSerializationCallbackEventArgs args)
        {
            var id = args.Model.ContentId;
            var content = new ContentControl();


            if (!Guid.TryParse(id, out var tabId))
            { 
                _logger.Warning($"Invalid ContentId: {id}");
                return;
            }

            var panel = _session.Panels
                .FirstOrDefault(p => p.Tabs.Any(t => t.TabId == tabId));

            var tab = panel?.Tabs
                .FirstOrDefault(t => t.TabId == tabId);

            if (panel is null || tab is null)
            {
                _logger.Error($"Panel or tab not found: {tabId}");
                return;
            }

            var path = tab.Path ?? "C:\\";
            var panelId = panel.PanelId;

            _factory.Create(content, tabId, panelId, path, vm =>
            {
                vm.TabTitleChanged += formatPath =>
                {
                    args.Model.Title = formatPath;
                };
            });

            args.Content = content;
        }

        public void CreateDefaultLayout()
        {
            var manager = _dockingService.GetDockingManager();

            var root = new LayoutRoot();
            var panel = new LayoutPanel { Orientation = Orientation.Horizontal };
            
            root.RootPanel = panel;

            foreach (var panelState in _session.Panels)
            {
                var docPane = new LayoutDocumentPane();

                panel.Children.Add(docPane);

                foreach (var tab in panelState.Tabs)
                {
                    var content = new ContentControl();

                    var doc = new LayoutDocument
                    {
                        Title = tab.Path,
                        ContentId = tab.TabId.ToString()
                    };

                    if (doc is LayoutContent layout) 
                    {
                        _factory.Create(content, tab.TabId, panelState.PanelId, tab.Path, vm =>
                        {
                            vm.TabTitleChanged += formatPath =>
                            {
                                doc.Title = formatPath;
                            };
                        });

                        layout.Content = content;
                    }

                    docPane.Children.Add(doc);
                }
            }

            manager.Layout = root;
        }

        public bool IsValidLayoutFile(string path)
        {
            if (!File.Exists(path))
                return false;

            var text = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(text))
                return false;

            return true;
        }

        public void Save()
        {
            var dock = _dockingService.GetDockingManager();

            var hasDocuments = dock.Layout
                .Descendents()
                .OfType<LayoutDocument>()
                .Any(document =>
                    Guid.TryParse(document.ContentId, out _));

            if (!hasDocuments)
                return;

            var tempFile = _layoutPath + ".tmp";

            var serializer = new XmlLayoutSerializer(dock);

            using (var stream = new StreamWriter(tempFile))
            {
                serializer.Serialize(stream);
            }

            File.Move(tempFile, _layoutPath, true);
        }
    }
}
