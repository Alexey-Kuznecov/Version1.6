
using System.Collections.Generic;

namespace UnityCommander.Modules.SettingsPanel.Models
{
    public sealed class SettingsPageDefinition
    {
        public required string Key { get; init; }

        public required string Title { get; init; }

        public string IconKey { get; init; } = string.Empty;

        public IReadOnlyList<SettingsPageItemDefinition> Items { get; init; }
            = [];
    }
}
