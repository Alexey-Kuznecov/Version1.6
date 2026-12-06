
using System.Collections.Generic;

namespace UnityCommander.Modules.SettingsPanel.Models
{
    public sealed class SettingsCategoryDefinition
    {
        public required string Title { get; init; }
        public required string IconKey { get; init; }
        public int Order { get; init; }

        public IReadOnlyList<SettingsGroupDefinition> Groups { get; init; } = [];
    }
}
