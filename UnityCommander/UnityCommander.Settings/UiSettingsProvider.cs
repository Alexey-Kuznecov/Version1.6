
using UnityCommander.Abstractions.Settings;
using UnityCommander.Settings.Core;
using UnityCommander.Settings.Definations;

namespace UnityCommander.Settings
{
    public sealed class UiSettingsProvider : ISettingsProvider
    {
        public IEnumerable<SettingDefinition> GetDefinitions()
        {
            yield return GeneralSettings.ShowHiddenFiles;
            yield return GeneralSettings.ShowCopyProgressDialog;
            yield return ThumbnailSettings.FolderPreview;
            //yield return ThumbnailSettings.FolderPreviewBackgroundColor;
        }
    }
}
