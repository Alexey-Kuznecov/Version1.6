
using System.Collections.Generic;
using System.Linq;
using UnityCommander.Modules.SettingsPanel.Models;
using UnityCommander.Modules.SettingsPanel.ViewModels;
using UnityCommander.Settings.Abstactions;

namespace UnityCommander.Modules.SettingsPanel.Services
{
    public class SettingsSectionProvider : ISettingsSectionProvider
    {
        private readonly ISettingsService _settings;
        private readonly ISettingsEditorFactory _factory;

        public SettingsSectionProvider(
            ISettingsService settings,
            ISettingsEditorFactory factory)
        {
            _settings = settings;
            _factory = factory;
        }

        public IEnumerable<SettingsPageViewModel> BuildPages()
        {
            foreach (var category in SettingsLayout.Categories
                         .OrderBy(x => x.Order))
            {
                var page = new SettingsPageViewModel
                {
                    IconKey = category.IconKey,
                    Title = category.Title
                };

                foreach (var groupDefinition in category.Groups
                             .OrderBy(x => x.Order))
                {
                    var group = new SettingGroupViewModel
                    {
                        Title = groupDefinition.Title
                    };

                    foreach (var definition in groupDefinition.Settings)
                    {
                        var value = _settings.Get(definition);
                        var item = _factory.Create(definition, value);

                        group.Items.Add(item);
                    }

                    page.Items.Add(group);
                }

                yield return page;
            }
        }
    }
}
