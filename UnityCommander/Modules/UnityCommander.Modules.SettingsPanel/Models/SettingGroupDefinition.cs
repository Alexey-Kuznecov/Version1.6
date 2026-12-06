
using System.Collections.Generic;
using UnityCommander.Settings.Core;

namespace UnityCommander.Modules.SettingsPanel.Models 
{
    public sealed class SettingGroupDefinition
    {
        public required string Key { get; init; }

        public required string Title { get; init; }

        public string? Description { get; init; }

        public int Order { get; init; }

        public IReadOnlyList<SettingsKey> Settings { get; init; } = [];
    }
}
