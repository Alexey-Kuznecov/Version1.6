
namespace UnityCommander.Index.Indexing
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using UnityCommander.Index.Abstractions;

    public sealed class FileSystemEnumerator
    {
        public IEnumerable<IndexedFile> Enumerate(
            string path,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be empty.", nameof(path));

            path = Path.GetFullPath(path);

            cancellationToken.ThrowIfCancellationRequested();

            // Поддерживаем также перечисление отдельного файла.
            if (File.Exists(path))
            {
                yield return CreateIndexedFile(new FileInfo(path));
                yield break;
            }

            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException($"Directory not found: {path}");

            var root = new DirectoryInfo(path);
            var directories = new Stack<DirectoryInfo>();

            directories.Push(root);

            while (directories.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var directory = directories.Pop();

                // Сначала выдаём сам каталог.
                yield return CreateIndexedDirectory(directory);

                // Затем файлы непосредственно в нём.
                IEnumerable<FileInfo> files;

                try
                {
                    files = directory.EnumerateFiles();
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }

                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    yield return CreateIndexedFile(file);
                }

                // После файлов добавляем вложенные каталоги.
                IEnumerable<DirectoryInfo> childDirectories;

                try
                {
                    childDirectories = directory.EnumerateDirectories();
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }

                foreach (var childDirectory in childDirectories)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Не заходим в junction и symbolic link.
                    if ((childDirectory.Attributes & FileAttributes.ReparsePoint) != 0)
                        continue;

                    directories.Push(childDirectory);
                }
            }
        }


        private static IndexedFile CreateIndexedFile(FileInfo file)
        {
            return new IndexedFile
            {
                Path = file.FullName,
                Name = file.Name,
                Extension = file.Extension,
                IsDirectory = false,
                Size = file.Length,
                CreationTime = file.CreationTime,
                LastWriteTime = file.LastWriteTime,
                LastAccessTime = file.LastAccessTime,
                Attributes = file.Attributes
            };
        }

        private static IndexedFile CreateIndexedDirectory(DirectoryInfo directory)
        {
            return new IndexedFile
            {
                Path = directory.FullName,
                Name = directory.Name,
                Extension = string.Empty,
                IsDirectory = true,
                Size = 0,
                CreationTime = directory.CreationTime,
                LastWriteTime = directory.LastWriteTime,
                LastAccessTime = directory.LastAccessTime,
                Attributes = directory.Attributes
            };
        }
    }
}
