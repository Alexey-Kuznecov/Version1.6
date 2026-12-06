
using Prism.Mvvm;
using System;
using UnityCommander.Settings.Abstactions;
using UnityCommander.Settings.Core;

namespace UnityCommander.Modules.SettingsPanel.Editors
{
    public sealed class EnumEditorViewModel : BindableBase
    {
        private readonly ISettingsService _settingsService;
        private object _value;

        public SettingDefinition Definition { get; }

        public string DisplayName => Definition.DisplayName;

        public string Description => Definition.Description;

        public Array Values { get; }

        public object Value
        {
            get => _value;
            set
            {
                if (!SetProperty(ref _value, value))
                    return;

                _settingsService.Set(Definition, value);
            }
        }

        public EnumEditorViewModel(
            ISettingsService settingsService,
            SettingDefinition definition,
            object value)
        {
            _settingsService = settingsService;
            Definition = definition;
            _value = value;

            Values = Enum.GetValues(definition.ValueType);
        }
    }
}
