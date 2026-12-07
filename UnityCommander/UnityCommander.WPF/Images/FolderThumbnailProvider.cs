
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Media;
using UnityCommander.Abstractions.Thumbnail;
using UnityCommander.Rendering.Icons;
using UnityCommander.Rendering.Icons.Services;
using UnityCommander.Settings.Abstactions;
using UnityCommander.Settings.Definations;

namespace UnityCommander.WPF.Images
{

    public sealed class FolderThumbnailProvider : IThumbnailProvider
    {
        private const string FolderIconKey = "thumbnail_folder";

        private const int NegativeCacheMaxEntries = 2048;

        private static readonly long NegativeCacheTtl =
            Stopwatch.Frequency * 5L;

        private static readonly HashSet<string> PreviewExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
            // Images
            ".jpg", ".jpeg", ".png", ".bmp", ".gif",
            ".webp", ".tif", ".tiff", ".avif",

            // Videos
            ".mp4", ".mkv", ".mov", ".avi",
            ".webm", ".wmv", ".m4v"
            };

        private readonly IShellThumbnailExtractor _shell;
        private readonly ISettingsService _settings;
        private readonly IIconRenderService _iconRenderService;

        private readonly ConcurrentDictionary<string, long>
            _negativeCache = new(StringComparer.OrdinalIgnoreCase);

        public FolderThumbnailProvider(
            IShellThumbnailExtractor shell,
            ISettingsService settings,
            IIconRenderService iconRenderService)
        {
            _shell = shell;
            _settings = settings;
            _iconRenderService = iconRenderService;
        }

        public string Id => "unity.folder";

        public int Priority => 100;

        public bool CanProvide(string path)
        {
            return Directory.Exists(path) &&
                   _settings.Get(ThumbnailSettings.FolderPreview)
                       == FolderPreviewMode.Custom;
        }

        public async ValueTask<string?> GetCacheKeyAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token)
        {
            var candidates = await GetCandidatesAsync(path, token);

            if (candidates.Count == 0)
                return null;

            //var color = _settings.Get(
            //    ThumbnailSettings.FolderPreviewBackgroundColor);

            var color = Colors.Orange;

            var builder = new StringBuilder();

            builder.Append("folder-v3|");
            builder.Append(Path.GetFullPath(path));
            builder.Append('|');
            builder.Append(color.ToString());
            builder.Append('|');
            builder.Append(request.Size);

            foreach (var file in candidates)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var info = new FileInfo(file);

                    builder.Append('|');
                    builder.Append(file);
                    builder.Append('|');
                    builder.Append(info.Length);
                    builder.Append('|');
                    builder.Append(info.LastWriteTimeUtc.Ticks);
                }
                catch (IOException)
                {
                    // Файл мог исчезнуть во время перечисления.
                }
                catch (UnauthorizedAccessException)
                {
                    // Файл может быть недоступен.
                }
            }

            return builder.ToString();
        }

        public async Task<ThumbnailResult?> GetAsync(
            string path,
            ThumbnailRequest request,
            CancellationToken token)
        {
            var candidates = await GetCandidatesAsync(path, token);

            if (candidates.Count == 0)
                return null;

            using var semaphore = new SemaphoreSlim(4, 4);

            var tasks = candidates.Select(async file =>
            {
                await semaphore.WaitAsync(token);

                try
                {
                    return await _shell.ExtractAsync(
                        file,
                        request.Size,
                        token);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var results = await Task.WhenAll(tasks);

            token.ThrowIfCancellationRequested();

            var thumbnails = results
                .Where(x => x is not null)
                .Cast<ThumbnailResult>()
                .ToList();

            if (thumbnails.Count == 0)
                return null;

            //var color = _settings.Get(
            //    ThumbnailSettings.FolderPreviewBackgroundColor);

            var color = Colors.Orange;

            var folderBrush = new SolidColorBrush(color);

            if (folderBrush.CanFreeze)
                folderBrush.Freeze();

            if (!_iconRenderService.TryGet(
                    FolderIconKey,
                    folderBrush,
                    out var folderIcon))
                return null;

            var folderBackground = IconBitmapRenderer.Render(
                folderIcon,
                request.Size);

            token.ThrowIfCancellationRequested();

            return FolderThumbnailComposer.Compose(
                folderBackground,
                thumbnails,
                request.Size);
        }

        private async Task<IReadOnlyList<string>> GetCandidatesAsync(
            string path,
            CancellationToken token)
        {
            var cachePath = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(path));

            var now = Stopwatch.GetTimestamp();

            if (_negativeCache.TryGetValue(cachePath, out var expiresAt))
            {
                if (now < expiresAt)
                    return Array.Empty<string>();

                _negativeCache.TryRemove(cachePath, out _);
            }

            var searchResult = await Task.Run(() =>
            {
                try
                {
                    token.ThrowIfCancellationRequested();

                    var result = Directory
                        .EnumerateFiles(
                            path,
                            "*",
                            SearchOption.TopDirectoryOnly)
                        .Where(IsCandidate)
                        .OrderBy(
                            x => Path.GetFileName(x),
                            StringComparer.OrdinalIgnoreCase)
                        .Take(4)
                        .ToList();

                    return (
                        Candidates: (IReadOnlyList<string>)result,
                        Success: true);
                }
                catch (UnauthorizedAccessException)
                {
                    return (
                        Candidates: (IReadOnlyList<string>)Array.Empty<string>(),
                        Success: false);
                }
                catch (DirectoryNotFoundException)
                {
                    return (
                        Candidates: (IReadOnlyList<string>)Array.Empty<string>(),
                        Success: false);
                }
                catch (IOException)
                {
                    return (
                        Candidates: (IReadOnlyList<string>)Array.Empty<string>(),
                        Success: false);
                }
                catch (System.Security.SecurityException)
                {
                    return (
                        Candidates: (IReadOnlyList<string>)Array.Empty<string>(),
                        Success: false);
                }
            }, token);

            token.ThrowIfCancellationRequested();

            if (!searchResult.Success)
                return Array.Empty<string>();

            if (searchResult.Candidates.Count > 0)
            {
                _negativeCache.TryRemove(cachePath, out _);
                return searchResult.Candidates;
            }

            // Успешная проверка: подходящих файлов нет.
            _negativeCache[cachePath] =
                Stopwatch.GetTimestamp() + NegativeCacheTtl;

            CleanupNegativeCache();

            return Array.Empty<string>();
        }

        private void CleanupNegativeCache()
        {
            if (_negativeCache.Count <= NegativeCacheMaxEntries)
                return;

            var now = Stopwatch.GetTimestamp();

            // Сначала удаляем просроченные записи.
            foreach (var entry in _negativeCache)
            {
                if (now >= entry.Value)
                    _negativeCache.TryRemove(entry.Key, out _);
            }

            // Если лимит всё ещё превышен — освобождаем место.
            while (_negativeCache.Count > NegativeCacheMaxEntries)
            {
                var entry = _negativeCache.FirstOrDefault();

                if (entry.Key is null)
                    break;

                _negativeCache.TryRemove(entry.Key, out _);
            }
        }

        private static bool IsCandidate(string path)
        {
            return PreviewExtensions.Contains(Path.GetExtension(path));
        }
    }
}
