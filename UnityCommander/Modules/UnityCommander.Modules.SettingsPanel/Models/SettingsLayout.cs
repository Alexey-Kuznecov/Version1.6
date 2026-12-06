
using System.Collections.Generic;
using UnityCommander.Settings.Definations;

namespace UnityCommander.Modules.SettingsPanel.Models
{
    public static class SettingsLayout
    {
        public static IReadOnlyList<SettingsCategoryDefinition> Categories { get; } =
        [
            new()
        {
            Title = "Appearance",
            IconKey = "Palette",
            Order = 10,

            Groups =
            [
                new()
                {
                    Title = "Thumbnails",
                    Order = 10,

                    Settings =
                    [
                        ThumbnailSettings.FolderPreview
                    ]
                }
            ]
        }
        ];
    }
}
