
using System.IO;
using UnityCommander.Abstractions;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.Models.Directory;
using UnityCommander.Index.Abstractions;

namespace UnityCommander.Common.Panels
{
    public class FileModelFactory
    {
        public FileModel? Create(string path)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                var info = new FileInfo(path);

                return new FileModel
                {
                    Name = Path.GetFileNameWithoutExtension(info.Name),
                    Path = info.FullName,
                    Extension = info.Extension,
                    CreationTime = info.CreationTime,
                    LastAccessTime = info.LastAccessTime,
                    TargetPanel = TargetPanel.Files,
                    Key = info.FullName,
                    Size = info.Length,
                    IconKey = "core.file",
                    Kind = IconKind.File,
                    IsDirectory = false
                };
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        public FileModel? Create(IndexedFile file)
        {
            if (file.IsDirectory)
                return null;

            return new FileModel
            {
                Name = Path.GetFileNameWithoutExtension(file.Name),
                Path = file.Path,
                Extension = file.Extension,
                CreationTime = file.CreationTime,
                LastAccessTime = file.LastAccessTime,
                TargetPanel = TargetPanel.Files,
                Key = file.Path,
                Size = file.Size,
                IconKey = "core.file",
                Kind = IconKind.File,
                IsDirectory = false
            };
        }
    }
}
