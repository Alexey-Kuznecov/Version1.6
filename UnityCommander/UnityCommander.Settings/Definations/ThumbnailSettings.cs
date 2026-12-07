
using System.Windows.Media;
using UnityCommander.Settings.Core;

namespace UnityCommander.Settings.Definations
{
    public static class ThumbnailSettings
    {
        public static readonly SettingDefinition<FolderPreviewMode>
            FolderPreview =
                SettingDefinitionFactory.Create(
                    "thumbnails.folder.previewMode",
                    "Режим предпросмотра папок",
                    "Определяет способ формирования эскизов папок",
                    "Thumbnails",
                    FolderPreviewMode.System);

        //public static readonly SettingDefinition<Color>
        //  FolderPreviewBackgroundColor =
        //      SettingDefinitionFactory.Create(
        //          "thumbnails.folder.backgroundColor",
        //          "Цвет фона папки",
        //          "Цвет фоновой иконки в пользовательском предпросмотре папок",
        //          "Thumbnails",
        //          Colors.Orange);
    }
}
