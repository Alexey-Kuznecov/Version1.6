
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityCommander.Abstractions.Background;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Abstractions.Thumbnail;
using UnityCommander.Common.Panels;

namespace UnityCommander.Modules.FilePanel.Services
{
    public sealed class ThumbnailCacheWarmupService : IBackgroundService
    {
        private const int ThumbnailSize = 128;
        private const int PollIntervalMs = 100;
        private const int IdleDelayMs = 3000;

        private readonly IThumbnailService _thumbnailService;
        private readonly IBackgroundResourcePolicy _resourcePolicy;
        private readonly ActiveTabContext _activeTabContext;

        private readonly SemaphoreSlim _pathChanged = new(0, 1);

        private CancellationTokenSource? _runCts;
        private TaskCompletionSource<bool>? _completion;

        private string? _currentPath;
        private int _pathVersion;
        private int _running;

        public string Id => "thumbnail-cache-warmup-service";
        public string Name => "Thumbnail Cache Warmup";
        public bool AutoStart => true;
        public string OwnerId => "core.background.service";

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        public ThumbnailCacheWarmupService(
            IThumbnailService thumbnailService,
            IBackgroundResourcePolicy resourcePolicy,
            ActiveTabContext activeTabContext)
        {
            _thumbnailService = thumbnailService;
            _resourcePolicy = resourcePolicy;
            _activeTabContext = activeTabContext;
        }

        public async Task RunAsync(CancellationToken token)
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
                return;

            using var cts =
                CancellationTokenSource.CreateLinkedTokenSource(token);

            _runCts = cts;
            _completion = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            try
            {
                _activeTabContext.SubscribeCurrentPath(OnPathChanged);

                OnPathChanged(
                    _activeTabContext.CurrentPath ?? string.Empty);

                await ProcessFoldersAsync(cts.Token);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
            }
            finally
            {
                _activeTabContext.UnsubscribeCurrentPath(OnPathChanged);

                _runCts = null;

                Interlocked.Exchange(ref _running, 0);

                _completion.TrySetResult(true);
            }
        }

        public async Task StopAsync()
        {
            var cts = _runCts;
            var completion = _completion;

            if (cts is null)
                return;

            cts.Cancel();

            if (completion is not null)
                await completion.Task;
        }

        private void OnPathChanged(string path)
        {
            Interlocked.Exchange(ref _currentPath, path);

            Interlocked.Increment(ref _pathVersion);

            try
            {
                _pathChanged.Release();
            }
            catch (SemaphoreFullException)
            {
            }
        }

        private async Task ProcessFoldersAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                var path = Volatile.Read(ref _currentPath);
                var version = Volatile.Read(ref _pathVersion);

                if (string.IsNullOrWhiteSpace(path))
                {
                    await Task.Delay(PollIntervalMs, token);
                    continue;
                }

                var content = _activeTabContext.ActiveContent;

                if (content is null)
                {
                    await Task.Delay(PollIntervalMs, token);
                    continue;
                }

                var items = GetCurrentItems(content);

                Debug.WriteLine(
                    $"[Warmup] Path: {path} | Items: {items.Count}");

                foreach (var item in items)
                {
                    token.ThrowIfCancellationRequested();

                    if (version != Volatile.Read(ref _pathVersion))
                        break;

                    if (!await WaitUntilReadyAsync(version, token))
                        break;

                    var itemPath = item.Path;

                    if (string.IsNullOrWhiteSpace(itemPath))
                        continue;

                    var request = new ThumbnailRequest(ThumbnailSize);

                    var cached = await _thumbnailService.IsCachedAsync(
                        itemPath,
                        request,
                        token);

                    if (cached)
                        continue;

                    if (version != Volatile.Read(ref _pathVersion))
                        break;

                    if (!await WaitUntilReadyAsync(version, token))
                        break;

                    Debug.WriteLine($"[Warmup] Loading: {itemPath}");

                    await _thumbnailService.GetAsync(
                        itemPath,
                        request,
                        token);
                }

                if (version == Volatile.Read(ref _pathVersion))
                {
                    Debug.WriteLine(
                        $"[Warmup] Folder completed: {path}");

                    // Папка обработана. Ждём изменения пути.
                    while (version == Volatile.Read(ref _pathVersion))
                        await Task.Delay(PollIntervalMs, token);
                }
            }
        }

        private static IReadOnlyList<IDirectoryItem> GetCurrentItems(
            ITabContentAdapter content)
        {
            return content.GetCurrentDirectoryFiles()
                .Concat(content.GetCurrentDirectoryDirectories())
                .GroupBy(
                    item => item.Path,
                    StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
        }

        private async Task<bool> WaitUntilReadyAsync(
            int version,
            CancellationToken token)
        {
            var idleStarted = Stopwatch.GetTimestamp();

            while (!token.IsCancellationRequested)
            {
                if (version != Volatile.Read(ref _pathVersion))
                    return false;

                if (_resourcePolicy.Priority == BackgroundPriority.Low)
                {
                    idleStarted = Stopwatch.GetTimestamp();

                    await Task.Delay(PollIntervalMs, token);
                    continue;
                }

                var elapsed = Stopwatch.GetElapsedTime(idleStarted);

                if (elapsed.TotalMilliseconds >= IdleDelayMs)
                    return true;

                await Task.Delay(PollIntervalMs, token);
            }

            return false;
        }

        private async Task WaitForNextPathAsync(
            CancellationToken token)
        {
            Debug.WriteLine("[Warmup] Waiting for next path");

            await _pathChanged.WaitAsync(token);
        }
    }
}
