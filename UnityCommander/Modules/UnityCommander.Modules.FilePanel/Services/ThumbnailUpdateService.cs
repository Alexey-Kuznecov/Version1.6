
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

public sealed class ThumbnailUpdateService : IBackgroundService
{
    private const int MaxConcurrentRequests = 3;

    private readonly NodeContextRegistry _contexts;
    private readonly IVisibleTabResolver _visibleTabResolver;
    private readonly IThumbnailService _thumbnailService;

    private readonly SemaphoreSlim _thumbnailSlots =
        new(MaxConcurrentRequests, MaxConcurrentRequests);

    private readonly ConcurrentDictionary<string, byte> _loadingItems =
        new(StringComparer.OrdinalIgnoreCase);

    public string Id => "thumbnail-update-service";

    public string Name => "Thumbnail Update Service";

    public bool IsRunning { get; private set; }

    public bool AutoStart => true;

    public string OwnerId => "core.background.service";

    public ThumbnailUpdateService(
        NodeContextRegistry contexts,
        IVisibleTabResolver visibleTabResolver,
        IThumbnailService thumbnailService)
    {
        _contexts = contexts;
        _visibleTabResolver = visibleTabResolver;
        _thumbnailService = thumbnailService;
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
                var visibleTabs = _visibleTabResolver.GetVisibleTabs();

                foreach (var context in _contexts.UnifiedContexts)
                {
                    if (!visibleTabs.Contains(context.TabId))
                        continue;

                    var visibleItems =
                        context.ScrollService?.GetVisibleItems();

                    if (visibleItems is null)
                        continue;

                    RefreshThumbnails(visibleItems, token);
                }

                await Task.Delay(50, token);
            }
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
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

            if (_thumbnailSlots.CurrentCount == 0)
                break;

            var path = item.Path;

            if (string.IsNullOrWhiteSpace(path))
                continue;

            if (!_loadingItems.TryAdd(path, 0))
                continue;

            if (!_thumbnailSlots.Wait(0))
            {
                _loadingItems.TryRemove(path, out _);
                break;
            }

            _ = LoadThumbnailAsync(item, path, token);
        }
    }

    private async Task LoadThumbnailAsync(
        IDirectoryItem item,
        string path,
        CancellationToken token)
    {
        try
        {
            if (item.Thumbnail is not null)
                return;

            var thumbnail = await _thumbnailService.GetAsync(
                path,
                new ThumbnailRequest(128),
                token);

            if (thumbnail is null || token.IsCancellationRequested)
                return;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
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
            Debug.WriteLine(
                $"Thumbnail loading failed: {path}{Environment.NewLine}{exception}");
        }
        finally
        {
            _loadingItems.TryRemove(path, out _);
            _thumbnailSlots.Release();
        }
    }

    public Task StopAsync()
    {
        IsRunning = false;
        return Task.CompletedTask;
    }
}
