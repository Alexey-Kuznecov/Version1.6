
using UnityCommander.Index.Indexing;

namespace UnityCommander.Modules.StatusBar.ViewModels
{
    public sealed class FileIndexViewModel : BindableBase, IDisposable
    {
        private readonly FileIndexer _indexer;

        private CancellationTokenSource? _cts;
        private Task? _executionTask;

        private string _message = "Waiting for indexing...";
        private string _currentPath = string.Empty;
        private long _indexedCount;
        private bool _isRunning;

        // Temporary path for development.
        private const string TestPath = @"C:\Test";

        public FileIndexViewModel(FileIndexer indexer)
        {
            _indexer = indexer;

            StartCommand = new DelegateCommand(
                Start,
                () => !IsRunning);

            StopCommand = new DelegateCommand(
                Stop,
                () => IsRunning);
        }

        public string Message
        {
            get => _message;
            set => SetProperty(ref _message, value);
        }

        public string CurrentPath
        {
            get => _currentPath;
            set => SetProperty(ref _currentPath, value);
        }

        public long IndexedCount
        {
            get => _indexedCount;
            set => SetProperty(ref _indexedCount, value);
        }

        public bool IsRunning
        {
            get => _isRunning;
            private set
            {
                if (SetProperty(ref _isRunning, value))
                {
                    StartCommand.RaiseCanExecuteChanged();
                    StopCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public DelegateCommand StartCommand { get; }

        public DelegateCommand StopCommand { get; }

        private async void Start()
        {
            if (IsRunning)
                return;

            _cts = new CancellationTokenSource();

            IsRunning = true;
            Message = "Indexing...";
            CurrentPath = TestPath;
            IndexedCount = 0;

            try
            {
                _executionTask = _indexer.RunAsync(
                    _cts.Token);

                await _executionTask;
            }
            catch (OperationCanceledException)
            {
                Message = "Indexing stopped.";
            }
            catch (Exception ex)
            {
                Message = $"Indexing error: {ex.Message}";
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                _executionTask = null;

                IsRunning = false;
            }
        }

        private void Stop()
        {
            _cts?.Cancel();
        }

        public void Dispose()
        {
            _cts?.Cancel();
        }
    }

}
