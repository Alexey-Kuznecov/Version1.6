
using System.IO;
using UnityCommander.Abstractions;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.Models.Directory;
using UnityCommander.Index.Abstractions;

namespace UnityCommander.Common.Panels
{
    public sealed class FolderModelFactory
    {
        public FolderModel? Create(string path)
        {
            try
            {
                var info = new DirectoryInfo(path);

                return new FolderModel
                {
                    Name = info.Name,
                    Path = info.FullName,
                    CreationTime = info.CreationTime,
                    LastAccessTime = info.LastAccessTime,
                    TargetPanel = TargetPanel.Folders,
                    Key = info.FullName,
                    IconKey = "thumbnail_folder",
                    Kind = IconKind.Folder,
                    IsDirectory = true
                };
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        public FolderModel? Create(IndexedFile file)
        {
            if (!file.IsDirectory)
                return null;

            return new FolderModel
            {
                Name = file.Name,
                Path = file.Path,
                CreationTime = file.CreationTime,
                LastAccessTime = file.LastAccessTime,
                TargetPanel = TargetPanel.Folders,
                Key = file.Path,
                IconKey = "thumbnail_folder",
                Kind = IconKind.Folder,
                IsDirectory = true
            };
        }
    }
}
