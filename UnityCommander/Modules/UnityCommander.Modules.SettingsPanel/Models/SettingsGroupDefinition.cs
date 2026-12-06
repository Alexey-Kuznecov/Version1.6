
using System.Collections.Generic;
using UnityCommander.Settings.Core;

namespace UnityCommander.Modules.SettingsPanel.Models
{
    public sealed class SettingsGroupDefinition
    {
        public required string Title { get; init; }
        public int Order { get; init; }

        public IReadOnlyList<SettingDefinition> Settings { get; init; } = [];
    }
}
