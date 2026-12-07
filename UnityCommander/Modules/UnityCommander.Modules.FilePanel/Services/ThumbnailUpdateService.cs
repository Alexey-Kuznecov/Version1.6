
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using UnityCommander.Abstractions.Background;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Abstractions.Thumbnail;
using UnityCommander.Modules.FilePanel.Columns;
using UnityCommander.Services.Interfaces;
using UnityCommander.Settings.Abstactions;
using UnityCommander.Settings.Core;
using UnityCommander.Settings.Definations;

public sealed class ThumbnailUpdateService : IBackgroundService
{
    private const int MaxConcurrentRequests = 3;
    private const int MaxRetryEntries = 2048;

    private static readonly long RetryDelay =
        Stopwatch.Frequency * 5L;

    private readonly NodeContextRegistry _contexts;
    private readonly IVisibleTabResolver _visibleTabResolver;
    private readonly IThumbnailService _thumbnailService;
    private readonly ISettingsService _settingsService;

    private int _refreshRequested;
    private int _thumbnailVersion;

    private readonly SemaphoreSlim _thumbnailSlots =
        new(MaxConcurrentRequests, MaxConcurrentRequests);

    private readonly ConcurrentDictionary<string, byte> _loadingItems =
        new(StringComparer.OrdinalIgnoreCase);

    // Путь -> время следующей разрешённой попытки.
    private readonly ConcurrentDictionary<string, long> _retryAfter =
        new(StringComparer.OrdinalIgnoreCase);

    public string Id => "thumbnail-update-service";

    public string Name => "Thumbnail Update Service";

    public bool IsRunning { get; private set; }

    public bool AutoStart => true;

    public string OwnerId => "core.background.service";

    public ThumbnailUpdateService(
        NodeContextRegistry contexts,
        IVisibleTabResolver visibleTabResolver,
        IThumbnailService thumbnailService,
        ISettingsService settingsService)
    {
        _contexts = contexts;
        _visibleTabResolver = visibleTabResolver;
        _thumbnailService = thumbnailService;
        _settingsService = settingsService;

        _settingsService.SettingChanged += OnSettingChanged;
    }

    public async Task RunAsync(CancellationToken token)
    {
        if (IsRunning)
            return;

        IsRunning = true;

        try
        {
            while (IsRunning && !token.IsCancellationRequested)
            {
                var refreshRequested =
                    Interlocked.Exchange(ref _refreshRequested, 0) == 1;

                if (refreshRequested)
                    Interlocked.Increment(ref _thumbnailVersion);

                var visibleTabs = _visibleTabResolver.GetVisibleTabs();

                foreach (var context in _contexts.UnifiedContexts)
                {
                    if (context.ViewMode != ViewMode.Thumbnails)
                        continue;

                    if (!visibleTabs.Contains(context.TabId))
                        continue;

                    var visibleItems =
                        context.ScrollService?.GetVisibleItems()?.ToList();

                    if (visibleItems is null)
                        continue;

                    RefreshThumbnails(visibleItems, token);
                }

                await Task.Delay(50, token);
            }
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine(
                $"[ThumbnailService] CANCELLED. " +
                $"Token cancelled: {token.IsCancellationRequested}. {ex}");

            if (!token.IsCancellationRequested)
                throw;
        }
        catch (Exception ex)
        {
            throw;
        }
        finally
        {
            IsRunning = false;
        }
    }

    private void RefreshThumbnails(
        IEnumerable<IDirectoryItem> visibleItems,
        CancellationToken token)
    {
        foreach (var item in visibleItems)
        {
            if (token.IsCancellationRequested)
                return;

            if (item.Thumbnail is not null)
                continue;

            var path = item.Path;

            if (string.IsNullOrWhiteSpace(path))
                continue;

            // Не запускаем повторную загрузку до истечения TTL.
            if (IsRetryDeferred(path))
                continue;

            if (_thumbnailSlots.CurrentCount == 0)
                break;

            if (!_loadingItems.TryAdd(path, 0))
                continue;

            if (!_thumbnailSlots.Wait(0))
            {
                _loadingItems.TryRemove(path, out _);
                break;
            }

            var version = Volatile.Read(ref _thumbnailVersion);

            _ = LoadThumbnailAsync(item, path, version, token);
        }
    }

    private async Task LoadThumbnailAsync(
        IDirectoryItem item,
        string path,
        int version,
        CancellationToken token)
    {
        try
        {
            if (item.Thumbnail is not null)
            {
                _retryAfter.TryRemove(path, out _);
                return;
            }

            var thumbnail = await _thumbnailService.GetAsync(
                path,
                new ThumbnailRequest(128),
                token);

            if (token.IsCancellationRequested)
                return;

            if (thumbnail is null)
            {
                if (version == Volatile.Read(ref _thumbnailVersion))
                    DeferRetry(path);

                return;
            }

            _retryAfter.TryRemove(path, out _);

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (version != Volatile.Read(ref _thumbnailVersion))
                    return;

                if (item.Thumbnail is null)
                    item.Thumbnail = thumbnail;
            });
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (version == Volatile.Read(ref _thumbnailVersion))
                DeferRetry(path);

            Debug.WriteLine(
                $"Thumbnail loading failed: {path}{Environment.NewLine}{exception}");
        }
        finally
        {
            _loadingItems.TryRemove(path, out _);
            _thumbnailSlots.Release();
        }
    }

    private bool IsRetryDeferred(string path)
    {
        if (!_retryAfter.TryGetValue(path, out var retryAt))
            return false;

        if (Stopwatch.GetTimestamp() < retryAt)
            return true;

        _retryAfter.TryRemove(path, out _);
        return false;
    }

    private void DeferRetry(string path)
    {
        _retryAfter[path] =
            Stopwatch.GetTimestamp() + RetryDelay;

        CleanupRetryCache();

        Debug.WriteLine(
            $"[ThumbnailRetry] Deferred for 5 seconds: {path}");
    }

    private void CleanupRetryCache()
    {
        if (_retryAfter.Count <= MaxRetryEntries)
            return;

        var now = Stopwatch.GetTimestamp();

        foreach (var entry in _retryAfter)
        {
            if (now >= entry.Value)
                _retryAfter.TryRemove(entry.Key, out _);
        }

        while (_retryAfter.Count > MaxRetryEntries)
        {
            var entry = _retryAfter.FirstOrDefault();

            if (entry.Key is null)
                break;

            _retryAfter.TryRemove(entry.Key, out _);
        }
    }

    private void OnSettingChanged(
        object? sender,
        SettingChangedEventArgs e)
    {
        if (e.Definition.Key != ThumbnailSettings.FolderPreview.Key)
            return;

        _retryAfter.Clear();

        Interlocked.Exchange(ref _refreshRequested, 1);
    }

    public Task StopAsync()
    {
        IsRunning = false;
        return Task.CompletedTask;
    }
}
