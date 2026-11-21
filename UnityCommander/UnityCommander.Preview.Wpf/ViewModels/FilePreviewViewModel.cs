
using System.IO;
using UnityCommander.Mvvm.Base;
using UnityCommander.Preview.Abstraction.Models.Content;

namespace UnityCommander.Preview.Wpf.ViewModels
{
    public sealed class FilePreviewViewModel : PropertiesChanged
    {
        private FilePreviewContent? _file;

        public string Name => _file?.Name ?? string.Empty;

        public string Extension => _file?.Extension ?? string.Empty;

        public string Path => _file?.Path ?? string.Empty;

        public long Size => _file?.Size ?? 0;

        public DateTime CreationTime => _file?.CreationTime ?? default;

        public DateTime LastModified => _file?.LastModified ?? default;

        public DateTime LastAccessTime => _file?.LastAccessTime ?? default;

        public FileAttributes Attributes => _file?.Attributes ?? 0;

        public bool IsReadOnly => Attributes.HasFlag(FileAttributes.ReadOnly);

        public bool IsHidden => Attributes.HasFlag(FileAttributes.Hidden);

        public bool IsSystem => Attributes.HasFlag(FileAttributes.System);

        public void SetFile(FilePreviewContent file)
        {
            _file = file ?? throw new ArgumentNullException(nameof(file));
            //OnPropertiesChanged();
        }

        public void Clear()
        {
            _file = null;
            //OnPropertiesChanged();
        }
    }
}
