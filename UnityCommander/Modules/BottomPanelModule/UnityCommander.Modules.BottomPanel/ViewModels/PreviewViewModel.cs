
using UnityCommander.Abstractions.Panels;
using UnityCommander.Preview.Abstraction;
using UnityCommander.Services.Interfaces;

namespace UnityCommander.Modules.BottomPanel.ViewModels
{
    using Prism.Commands;
    using Prism.Mvvm;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using UnityCommander.Common.Panels;
    using UnityCommander.Logging.Contracts;
    using UnityCommander.Logging.Core;
    using UnityCommander.Logging.Infrastructure;
    using UnityCommander.Preview.Abstraction.Interfaces;
    using UnityCommander.Preview.Abstraction.Models;
    using UnityCommander.Preview.Wpf.Models;

    // Добавить using из существующих проектов, где объявлены:
    // ISelectionService, ISelectionManager, IPanelRegistry,
    // ActiveTabChangedEvent и IDirectoryItem.

    public sealed class PreviewViewModel : BindableBase, IDisposable, IToolStateProvider
    {
        private readonly IPreviewService _previewService;
        private readonly IPreviewRegistry _previewRegistry;
        private readonly ISelectionService _selectionService;
        private readonly IPanelRegistry _panelRegistry;
        private readonly ILogger _logger;

        private readonly string _stateId;
        private readonly string _contentId;

        private readonly ActiveTabContext _activeTabContext;

        private readonly ITabStateRegistry _tabStates;

        private TabState? _sourceTab;

        private IDictionary<string, string>? _pendingStates;

        private ISelectionManager? _selectionManager;

        private CancellationTokenSource? _previewCancellation;
        private int _requestVersion;

        private PreviewSessionState _sessionState = new();

        private PreviewResult? _previewResult;

        private IPreviewPresenter? _currentPresenter;
        private object? _presenterView;

        private string? _requestedPath;

        private string? _filePath;
        private string? _fileName;
        private string? _errorMessage;

        private bool _isLoading;
        private bool _isUnsupported;

        private PreviewKind? _kind;
        private PreviewMetadata? _metadata;
        private PreviewCapabilities _capabilities;

        private object? _presenterContent;

        private bool _disposed;

        private PreviewMode _selectedPreviewMode;

        public string? FilePath
        {
            get => _filePath;
            private set => SetProperty(ref _filePath, value);
        }

        public string? FileName
        {
            get => _fileName;
            private set => SetProperty(ref _fileName, value);
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public bool IsUnsupported
        {
            get => _isUnsupported;
            private set => SetProperty(ref _isUnsupported, value);
        }

        public PreviewKind? Kind
        {
            get => _kind;
            private set => SetProperty(ref _kind, value);
        }

        public PreviewMetadata? Metadata
        {
            get => _metadata;
            private set => SetProperty(ref _metadata, value);
        }

        public PreviewCapabilities Capabilities
        {
            get => _capabilities;
            private set => SetProperty(ref _capabilities, value);
        }

        public object? PresenterContent
        {
            get => _presenterContent;
            private set => SetProperty(ref _presenterContent, value);
        }

        public IReadOnlyList<PreviewMode> PreviewModes { get; } =
            Enum.GetValues(typeof(PreviewMode))
                .Cast<PreviewMode>()
                .ToArray();

        public PreviewMode SelectedPreviewMode
        {
            get => _sessionState.Mode;
            set
            {
                if (_sessionState.Mode == value)
                    return;

                switch (value)
                {
                    case PreviewMode.FollowActivePanel:
                        FollowActivePanel();
                        break;

                    case PreviewMode.FollowPanel:
                        FollowPanel(_panelRegistry.ActivePanelId);
                        break;

                    case PreviewMode.PinnedFile:
                        var path = GetPreviewSourcePath();

                        if (!string.IsNullOrWhiteSpace(path))
                            PinFile(path);

                        break;
                }

                RaisePropertyChanged(nameof(SelectedPreviewMode));
            }
        }

        public string StateId => _stateId;

        public string ContentId => _contentId;

        public DelegateCommand FollowActivePanelCommand { get; }
        public DelegateCommand PinFileCommand { get; }
        public DelegateCommand UnpinFileCommand { get; }

        public PreviewViewModel(
            IPreviewService previewService,
            IPreviewRegistry previewRegistry,
            ISelectionService selectionService,
            IPanelRegistry panelRegistry,
            ITabStateRegistry tabStates,
            ActiveTabContext activeTabContext,
            LoggerCreator loggerCreator,
            string instanceId)
        {
            _logger = loggerCreator.For<PreviewViewModel>(LogScope.Diagnostic);

            _contentId = instanceId;
            _stateId = $"preview.shell:{instanceId}";
            _previewService = previewService;
            _previewRegistry = previewRegistry;
            _selectionService = selectionService;
            _panelRegistry = panelRegistry;
            _tabStates = tabStates;
            _activeTabContext = activeTabContext;

            //FollowActivePanelCommand = new DelegateCommand(FollowActivePanel);

            //PinFileCommand = new DelegateCommand(
            //    () =>
            //    {
            //        var path = GetPreviewSourcePath();ы

            //        if (!string.IsNullOrWhiteSpace(path))
            //            PinFile(path);
            //    });

            //UnpinFileCommand = new DelegateCommand(UnpinFile);

            _panelRegistry.ActiveTabChanged += OnActiveTabChanged;

            _logger.Info(
                $"PreviewViewModel created: InstanceId={instanceId}");

            //UpdatePreviewSource();
        }

        #region Panel and selection

        private void OnActiveTabChanged(ActiveTabChangedEvent args)
        {
            if (_sessionState.Mode == PreviewMode.PinnedFile)
                return;

            if (_sessionState.Mode == PreviewMode.FollowPanel)
            {
                if (_sessionState.PanelId is not Guid panelId)
                    return;

                if (_panelRegistry.FindPanelByTab(args.TabId) != panelId)
                    return;

                var tab = _tabStates.Get(args.TabId);

                if (tab == null)
                    return;

                UpdatePreviewSource(tab);
                return;
            }

            UpdatePreviewSource();
        }

        private void BindSelection(ISelectionManager? manager)
        {
            if (ReferenceEquals(_selectionManager, manager))
                return;

            if (_selectionManager != null)
                _selectionManager.SelectionChanged -= OnSelectionChanged;

            _selectionManager = manager;

            if (_selectionManager != null)
                _selectionManager.SelectionChanged += OnSelectionChanged;

            //OnSelectionChanged();
        }

        private void OnCurrentPathChanged(string path)
        {
            OnPreviewSourceChanged();
        }

        private void OnSelectionChanged()
        {
            OnPreviewSourceChanged();
        }

        private void OnPreviewSourceChanged()
        {
            if (_sessionState.Mode == PreviewMode.PinnedFile)
                return;

            _ = RefreshPreviewAsync();
        }

        private string? GetSelectedPath()
        {
            if (_selectionManager == null)
                return null;

            // В первую очередь используем элемент в фокусе.
            if (_selectionManager.FocusedItem is IDirectoryItem focused)
                return focused.Path;

            // Если фокуса нет, используем единственный выбранный элемент.
            if (_selectionManager.SelectedItems.Count == 1)
            {
                foreach (var selected in _selectionManager.SelectedItems)
                {
                    if (selected is IDirectoryItem item)
                        return item.Path;
                }
            }

            return null;
        }

        #endregion

        #region Preview

        private Task RefreshPreviewAsync()
        {
            _logger.Info(
              $"RefreshPreviewAsync: Instance={_stateId}, " +
                $"Mode={_sessionState.Mode}, " +
                $"PreviewPanel={_sessionState.PanelId}, " +
                $"contentId={_contentId}");

            if (_disposed)
                return Task.CompletedTask;

           var path = GetPreviewSourcePath();

            // Повторное уведомление для того же файла
            // не должно запускать повторную обработку.
            if (string.Equals(_requestedPath, path, StringComparison.OrdinalIgnoreCase)
                && (IsLoading || _previewResult != null || IsUnsupported))
            {
                return Task.CompletedTask;
            }

            _requestedPath = path;

            var version = ++_requestVersion;

            CancelCurrentRequest();
            ClearCurrentPreview();

            FilePath = path;
            FileName = path == null ? null : Path.GetFileName(path);

            Metadata = null;
            Kind = null;
            Capabilities = PreviewCapabilities.None;

            ErrorMessage = null;
            IsUnsupported = false;
            IsLoading = false;

            if (string.IsNullOrWhiteSpace(path))
                return Task.CompletedTask;

            var cancellation = new CancellationTokenSource();

            _previewCancellation = cancellation;

            IsLoading = true;

            var request = LoadPreviewAsync(path, version, cancellation);

            return request;
        }

        private async Task LoadPreviewAsync(
            string path,
            int version,
            CancellationTokenSource cancellation)
        {
            PreviewResult? result = null;

            IPreviewPresenter? presenter = null;
            object? presenterView = null;

            try
            {
                result = await _previewService.PreviewAsync(
                    new PreviewRequest(path),
                    cancellation.Token);

                if (!IsCurrentRequest(version, cancellation.Token))
                    return;

                if (result == null)
                {
                    _requestedPath = null;
                    IsUnsupported = true;
                    return;
                }

                // Используем существующую модель результата.
                Metadata = result.Metadata;
                Kind = result.Content.Kind;
                Capabilities = result.Capabilities;

                // Выбираем Presenter из существующего реестра.
                presenter = _previewRegistry.FindPresenter(result);

                if (presenter == null)
                {
                    IsUnsupported = true;
                    return;
                }

                presenterView = presenter.CreateView(_sessionState);

                presenter.Present(presenterView, result);

                if (!IsCurrentRequest(version, cancellation.Token))
                {
                    ClearPresenter(presenter, presenterView);
                    presenterView = null;
                    return;
                }

                // Сохраняем весь PreviewResult.
                // Он будет освобождён при смене файла или закрытии инструмента.
                _previewResult = result;
                _currentPresenter = presenter;
                _presenterView = presenterView;

                PresenterContent = presenterView;

                TryRestorePresenterState();

                // Владение результатом передано ViewModel.
                result = null;
                presenter = null;
                presenterView = null;
            }
            catch (OperationCanceledException)
                when (cancellation.IsCancellationRequested)
            {
                // Предыдущий запрос больше не актуален.
            }
            catch (Exception ex)
            {
                if (IsCurrentRequest(version, cancellation.Token))
                    ErrorMessage = ex.Message;
            }
            finally
            {
                if (presenter != null && presenterView != null)
                    ClearPresenter(presenter, presenterView);

                result?.Dispose();

                if (ReferenceEquals(_previewCancellation, cancellation))
                    _previewCancellation = null;

                if (IsCurrentRequest(version, cancellation.Token))
                    IsLoading = false;

                cancellation.Dispose();
            }
        }

        private bool IsCurrentRequest(
            int version,
            CancellationToken cancellationToken)
        {
            return !_disposed
                && version == _requestVersion
                && !cancellationToken.IsCancellationRequested;
        }

        private void CancelCurrentRequest()
        {
            var cancellation = _previewCancellation;

            _previewCancellation = null;

            cancellation?.Cancel();
        }

        private void ClearCurrentPreview()
        {
            var result = _previewResult;
            var presenter = _currentPresenter;
            var presenterView = _presenterView;

            _previewResult = null;
            _currentPresenter = null;
            _presenterView = null;

            PresenterContent = null;

            try
            {
                if (presenter != null && presenterView != null)
                    presenter.Clear(presenterView);
            }
            finally
            {
                result?.Dispose();
            }
        }

        private static void ClearPresenter(
            IPreviewPresenter presenter,
            object view)
        {
            try
            {
                presenter.Clear(view);
            }
            catch
            {
                // Не скрываем исходную ошибку обработки.
            }
        }

        #endregion

        public object CaptureState()
        {
            return new PreviewSessionState
            {
                Mode = _sessionState.Mode,
                PanelId = _sessionState.PanelId,
                PinnedPath = _sessionState.PinnedPath,
                IsInformationPanelVisible = _sessionState.IsInformationPanelVisible,
                IsActionsPanelVisible = _sessionState.IsActionsPanelVisible
            };
        }

        public void RestoreState(string state)
        {
            if (string.IsNullOrWhiteSpace(state))
                return;

            var restored = JsonSerializer.Deserialize<PreviewSessionState>(state);

            if (restored == null)
                return;

            _logger.Info(
                $"RestoreState called: StateId={StateId}, " +
                $"Mode={restored.Mode}, PanelId={restored.PanelId}");

            _sessionState.Mode = restored.Mode;
            _sessionState.PanelId = restored.PanelId;
            _sessionState.PinnedPath = restored.PinnedPath;
            _sessionState.IsInformationPanelVisible = restored.IsInformationPanelVisible;
            _sessionState.IsActionsPanelVisible = restored.IsActionsPanelVisible;

            UpdatePreviewSource(forceRefresh: true);
        }

        public void CaptureState(IDictionary<string, string> states)
        {
            var state = CaptureState();

            states[StateId] = JsonSerializer.Serialize(
                state,
                state.GetType(),
                new JsonSerializerOptions());
        }

        public void RestoreState(IDictionary<string, string> states)
        {
            if (states.TryGetValue(StateId, out var state))
                RestoreState(state);
        }

        private void TryRestorePresenterState()
        {
            if (_pendingStates == null)
                return;

            if (!_pendingStates.TryGetValue(StateId, out var json))
                return;

            RestoreState(json);

            _pendingStates.Remove(StateId);

            if (_pendingStates.Count == 0)
                _pendingStates = null;
        }

        private string? GetPreviewSourcePath()
        {
            if (_sessionState.Mode == PreviewMode.PinnedFile)
                return _sessionState.PinnedPath;

            return GetSelectedPath() ?? _sourceTab?.CurrentPath;
        }

        private TabState? GetSourceTab()
        {
            switch (_sessionState.Mode)
            {
                case PreviewMode.FollowActivePanel:
                    return _tabStates.Get(_activeTabContext.ActiveTabId);

                case PreviewMode.FollowPanel:
                    if (_sessionState.PanelId is not Guid panelId)
                        return null;

                    var panel = _panelRegistry.GetPanel(panelId);

                    if (panel.ActiveTabId is not Guid tabId)
                        return null;

                    return _tabStates.Get(tabId);

                default:
                    return null;
            }
        }

        private void UpdatePreviewSource(TabState tab)
        {
            if (_sourceTab != null)
                _sourceTab.CurrentPathChanged -= OnCurrentPathChanged;

            _sourceTab = tab;
            _sourceTab.CurrentPathChanged += OnCurrentPathChanged;

            BindSelection(_selectionService.Get(tab.TabId));

            OnPreviewSourceChanged();
        }

        private void UpdatePreviewSource(bool forceRefresh = false)
        {
            UpdatePathSubscription();
            UpdateSelectionBinding();

            if (forceRefresh)
            {
                _ = RefreshPreviewAsync();
                return;
            }

            OnPreviewSourceChanged();
        }

        private void UpdatePathSubscription()
        {
            if (_sourceTab != null)
                _sourceTab.CurrentPathChanged -= OnCurrentPathChanged;

            _sourceTab = GetSourceTab();

            if (_sourceTab != null)
                _sourceTab.CurrentPathChanged += OnCurrentPathChanged;
        }

        private void UpdateSelectionBinding()
        {
            var tab = GetSourceTab();

            BindSelection(
                tab != null
                    ? _selectionService.Get(tab.TabId)
                    : null);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _requestVersion++;

            _activeTabContext.UnsubscribeCurrentPath(OnCurrentPathChanged);

            _panelRegistry.ActiveTabChanged -= OnActiveTabChanged;

            if (_selectionManager != null)
            {
                _selectionManager.SelectionChanged -= OnSelectionChanged;
                _selectionManager = null;
            }

            CancelCurrentRequest();
            ClearCurrentPreview();
        }

        public void FollowActivePanel()
        {
            _logger.Info(
                $"FollowActivePanel invoked. PreviousMode={_sessionState.Mode}");

            _sessionState.Mode = PreviewMode.FollowActivePanel;
            _sessionState.PanelId = null;
            _sessionState.PinnedPath = null;

            //_logger.Info($"[Preview] FollowActivePanel");
            //_logger.Info($"[Preview] ActiveTabId: {_activeTabContext.ActiveTabId}");
            //_logger.Info($"[Preview] ActiveTab: {_activeTabContext.Active?.TabId}");
            //_logger.Info($"[Preview] ActivePath: {_activeTabContext.CurrentPath}");

            UpdatePreviewSource();
        }

        public void FollowPanel(Guid? panelId)
        {
            _logger.Info(
                $"FollowPanel invoked. PreviousMode={_sessionState.Mode}");

            if (panelId == Guid.Empty)
                throw new ArgumentException(
                    "Panel ID cannot be empty.",
                    nameof(panelId));

            if (panelId.HasValue && _panelRegistry.GetPanel(panelId.Value) == null)
                throw new ArgumentException(
                    "Panel does not exist.",
                    nameof(panelId));

            _sessionState.Mode = PreviewMode.FollowPanel;
            _sessionState.PanelId = panelId;
            _sessionState.PinnedPath = null;

            UpdatePreviewSource();
        }

        public void PinFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException(
                    "File path cannot be empty.",
                    nameof(path));

            _sessionState.Mode = PreviewMode.PinnedFile;
            _sessionState.PinnedPath = path;
            _sessionState.PanelId = null;

            UpdatePreviewSource();
        }

        public void UnpinFile()
        {
            FollowActivePanel();
        }
    }
}
