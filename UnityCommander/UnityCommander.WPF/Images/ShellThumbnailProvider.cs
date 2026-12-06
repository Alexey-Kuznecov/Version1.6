
using System.IO;
using UnityCommander.Abstractions.Thumbnail;
using UnityCommander.Settings.Abstactions;
using UnityCommander.Settings.Definations;

namespace UnityCommander.WPF.Images
{
    public sealed class ShellThumbnailProvider : IThumbnailProvider
    {
        private readonly IShellThumbnailExtractor _extractor;
        private readonly ISettingsService _settings;

        public ShellThumbnailProvider(
            IShellThumbnailExtractor extractor,
            ISettingsService settings)
        {
            _settings = settings;
            _extractor = extractor;
        }

        public string Id => "windows.shell";

        public int Priority => 0;

        public bool CanProvide(string path)
        {
            if (File.Exists(path))
                return true;

            return Directory.Exists(path) &&
                   _settings.Get(ThumbnailSettings.FolderPreview)
                       == FolderPreviewMode.System;
        }
        public ValueTask<string?> GetCacheKeyAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            try
            {
                var fullPath = Path.GetFullPath(path);

                if (File.Exists(fullPath))
                {
                    var info = new FileInfo(fullPath);

                    return ValueTask.FromResult<string?>(
                        $"file|{fullPath}|{info.Length}|{info.LastWriteTimeUtc.Ticks}");
                }

                if (Directory.Exists(fullPath))
                {
                    var info = new DirectoryInfo(fullPath);

                    return ValueTask.FromResult<string?>(
                        $"dir|{fullPath}|{info.LastWriteTimeUtc.Ticks}");
                }
            }
            catch
            {
            }

            return ValueTask.FromResult<string?>(null);
        }

        public Task<ThumbnailResult?> GetAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token)
        {
            return _extractor.ExtractAsync(
                path,
                request.Size,
                token);
        }
    }
}
