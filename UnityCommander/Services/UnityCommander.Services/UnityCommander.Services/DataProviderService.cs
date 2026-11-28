
namespace UnityCommander.Services
{
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using UnityCommander.Abstractions.Panels;
    using UnityCommander.Common.Models.Directory;
    using UnityCommander.Common.Panels;
    using UnityCommander.Diagnostics.Abstraction.Performance;
    using UnityCommander.Index.Abstractions;
    using UnityCommander.Logging.Contracts;
    using UnityCommander.Logging.Core;
    using UnityCommander.Logging.Infrastructure;
    using UnityCommander.Services.Interfaces;

    /// <summary>
    /// Сервис получения данных с диска — формирует готовые модели для приложения.
    /// </summary>
    public class DataProviderService : IDataProviderService
    {
        private readonly FileModelFactory _factory;
        private readonly FolderModelFactory _folderFactory;
        private readonly IFileIndexService _fileIndexService;

        private IPerformanceProfiler? _performanceProfiler;

        private LoggerCreator _loggerCreator;
        private ILogger _logger;

        public DataProviderService(
            FileModelFactory factory, 
            FolderModelFactory folderFactory,
            IFileIndexService indexService,
            LoggerCreator loggerCreator,
            IPerformanceProfiler? performanceProfiler)
        {
            _fileIndexService = indexService;
            _factory = factory;
            _folderFactory = folderFactory;
            _loggerCreator = loggerCreator;
            _performanceProfiler = performanceProfiler;
            _logger = loggerCreator.For<DataProviderService>(LogScope.Runtime);
        }

        public async Task<(
            List<FolderModel> Directories,
            List<FileModel> Files)> GetDirectoryContentAsync(
                string path,
                CancellationToken cancellationToken)
        {
            using (_loggerCreator.ProfileScope(
                LogScope.Runtime,
                "DataProviderService: Indexed Directory Content"))
            {
                var directories = new List<FolderModel>();
                var files = new List<FileModel>();
                
                var indexedDirectory = default(IndexedFile);

                using (_performanceProfiler.Measure("FileIndex.GetByPath"))
                {
                    //indexedDirectory = await _fileIndexService.GetByPathAsync(
                    //    path,
                    //    cancellationToken);
                }

                if (indexedDirectory == null || !indexedDirectory.IsDirectory)
                {
                    //return (directories, files);
                    var dirsTask = GetDirectoriesAsync(path, cancellationToken);
                    var filesTask = GetFilesAsync(path, cancellationToken);

                    await Task.WhenAll(dirsTask, filesTask);

                    return (
                        await dirsTask ?? directories,
                        await filesTask ?? files);
                }

                using (_performanceProfiler.Measure("FileIndex.EnumerateChildren"))
                {
                    await foreach (var item in _fileIndexService.EnumerateChildrenAsync(
                    indexedDirectory.Id,
                    cancellationToken))
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if ((item.Attributes & FileAttributes.Hidden) != 0)
                            continue;

                        if (item.IsDirectory)
                        {
                            var folder = _folderFactory.Create(item);

                            if (folder != null)
                                directories.Add(folder);
                        }
                        else
                        {
                            var file = _factory.Create(item);

                            if (file != null)
                                files.Add(file);
                        }
                    }
                }

                return (directories, files);
            }
        }

        public async Task<List<FileModel>> GetFilesAsync(string path, CancellationToken cancellation)
        {
            return await Task.Run(() =>
            {
                using (_loggerCreator.ProfileScope(LogScope.Runtime, "DataProviderService: Files"))
                {
                    try
                    {
                        var dir = new DirectoryInfo(path);
                        var files = new List<FileModel>();

                        using (_performanceProfiler.Measure("FileSystem.GetFiles"))
                        {
                            foreach (var file in dir.GetFiles())
                            {
                                if (cancellation.IsCancellationRequested)
                                    return files;

                                if ((file.Attributes & FileAttributes.Hidden) == 0)
                                {
                                    files.Add(_factory.Create(file.FullName));
                                }
                            }
                        }

                        return files;
                    }
                    catch (DirectoryNotFoundException)
                    {
                        return null;
                    }
                    catch (DriveNotFoundException)
                    {
                        return null;
                    }
                    catch (IOException ex)
                    {
                        _logger.Error($"Failed to enumerate directory: {path}", ex);
                        return null;
                    }
                }
            });
        }

        /// <summary>
        /// Получить папки в директории.
        /// </summary>
        public async Task<List<FolderModel>> GetDirectoriesAsync(string path, CancellationToken cancellation)
        {
            return await Task.Run(() =>
            {
                using (_loggerCreator.ProfileScope(LogScope.Runtime, "DataProviderService: Folders"))
                {
                    var dir = new DirectoryInfo(path);
                    var folders = new List<FolderModel>();

                    using (_performanceProfiler.Measure("FileSystem.GetDirectories"))
                    {
                        foreach (var folder in dir.GetDirectories())
                        {
                            if (cancellation.IsCancellationRequested)
                                return folders;

                            if ((folder.Attributes & FileAttributes.Hidden) == 0)
                            {
                                folders.Add(_folderFactory.Create(folder.FullName));
                            }
                        }
                    }

                    return folders;
                }
            });
        }

        /// <summary>
        /// Получить локальные диски.
        /// </summary>
        public async Task<List<DriveModel>> GetDrivesAsync()
        {
            return await Task.Run(() =>
            {
                var drives = new List<DriveModel>();

                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (!drive.IsReady) continue;
                    if (drive.DriveType == DriveType.Network) continue;

                    drives.Add(new DriveModel
                    {
                        Letter = drive.Name,
                        FreeSpace = drive.AvailableFreeSpace,   // сырые байты
                        UsedSpace = drive.TotalSize - drive.AvailableFreeSpace, // сырые байты
                        TotalAmount = drive.TotalSize,          // сырые байты
                        TargetPanel = TargetPanel.LocalDisk,
                        IconKey = "core.drive",
                    });
                }

                return drives;
            });
        }
    }
}