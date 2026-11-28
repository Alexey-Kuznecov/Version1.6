
using System.Windows;
using UnityCommander.Abstractions.Background;
using UnityCommander.Index.Indexing;
using UnityCommander.Modules.StatusBar.Models;
using UnityCommander.Modules.StatusBar.ViewModels;
using UnityCommander.WPF.Overlays;

namespace UnityCommander.Modules.StatusBar.Services
{
    public sealed class FileIndexBackgroundService :
    IBackgroundService,
    IStatusBarProvider
    {
        private readonly FileIndexer _indexer;
        private readonly FileIndexStatusBarItem _item;

        private CancellationTokenSource? _cts;
        private Task? _executionTask;

        public string Id => "core.file.index.service";

        public string Name => "File Index Service";

        public string OwnerId => "core.background.service";

        public bool AutoStart => true;

        public bool IsRunning { get; private set; }

        public FileIndexBackgroundService(
            FileIndexer indexer,
            IPopupService popup)
        {
            _indexer = indexer;

            _item = new FileIndexStatusBarItem
            {
                Details = new FileIndexViewModel(indexer)
            };

            _item.Command = new DelegateCommand<FrameworkElement>(
                obj => popup.Show(
                    "Индексирование файлов",
                    obj,
                    _item.Details,
                    PopupPlacement.Top,
                    true));
        }

        public Task RunAsync(CancellationToken token)
        {
            if (_executionTask is { IsCompleted: false })
                return Task.CompletedTask;

            _cts?.Dispose();

            _cts = CancellationTokenSource.CreateLinkedTokenSource(token);

            IsRunning = true;

            _executionTask = ExecuteAsync(_cts.Token);

            return Task.CompletedTask;
        }

        private async Task ExecuteAsync(CancellationToken token)
        {
            try
            {
                await _indexer.RunAsync(token);
            }
            finally
            {
                IsRunning = false;
            }
        }

        public async Task StopAsync()
        {
            var cts = _cts;
            var executionTask = _executionTask;

            if (cts == null && executionTask == null)
                return;

            IsRunning = false;

            cts?.Cancel();

            if (executionTask != null)
            {
                try
                {
                    await executionTask;
                }
                catch (OperationCanceledException) when (cts?.IsCancellationRequested == true)
                {
                    // Normal shutdown.
                }
                catch
                {
                    // Execution errors are reported by BackgroundServiceHost.
                }
            }

            cts?.Dispose();

            _cts = null;
            _executionTask = null;
        }

        public IEnumerable<IStatusBarItem> GetItems()
        {
            yield return _item;
        }
    }
}
