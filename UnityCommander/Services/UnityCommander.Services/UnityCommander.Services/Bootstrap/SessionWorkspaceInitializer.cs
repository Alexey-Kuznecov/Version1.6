
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.Models.Directory;
using UnityCommander.Common.State;

namespace UnityCommander.Services.Bootstrap
{

    public sealed class SessionWorkspaceInitializer
    {
        public void EnsureWorkspace(AppSessionState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            state.Panels ??= new List<PanelSessionState>();

            // Удаляем панели без вкладок.
            state.Panels.RemoveAll(panel =>
                panel.Tabs == null || panel.Tabs.Count == 0);

            // Рабочее пространство уже существует.
            if (state.Panels.Count > 0)
            {
                EnsureActiveTabs(state);
                return;
            }

            CreateInitialWorkspace(state);
        }

        private static void CreateInitialWorkspace(AppSessionState state)
        {
            var path = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);

            if (!Directory.Exists(path))
                path = Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments);

            var tabId = Guid.NewGuid();

            var tab = new TabSessionState
            {
                TabId = tabId,
                Title = Path.GetFileName(path.TrimEnd(
                    Path.DirectorySeparatorChar)),
                Path = path,
                ViewMode = ViewMode.Table
            };

            var panel = new PanelSessionState
            {
                PanelId = Guid.NewGuid(),
                Mode = PanelMode.Directory,
                ViewMode = ViewMode.Table,
                ActiveTabId = tabId,
                Tabs = new List<TabSessionState> { tab }
            };

            state.Panels.Add(panel);
        }

        private static void EnsureActiveTabs(AppSessionState state)
        {
            foreach (var panel in state.Panels)
            {
                if (panel.ActiveTabId.HasValue &&
                    panel.Tabs.Any(tab =>
                        tab.TabId == panel.ActiveTabId.Value))
                {
                    continue;
                }

                panel.ActiveTabId = panel.Tabs[0].TabId;
            }
        }
    }

}
