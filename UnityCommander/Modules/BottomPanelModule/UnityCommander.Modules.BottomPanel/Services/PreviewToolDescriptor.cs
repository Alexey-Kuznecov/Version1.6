
using System;
using System.Collections.Generic;
using System.Windows.Controls;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Common.Panels;
using UnityCommander.Common.State;
using UnityCommander.Logging.Infrastructure;
using UnityCommander.Modules.BottomPanel.ViewModels;
using UnityCommander.Modules.BottomPanel.Views;
using UnityCommander.Preview.Abstraction;
using UnityCommander.Services.Interfaces;
using UnityCommander.Services.Interfaces.Docking;

namespace UnityCommander.Modules.BottomPanel.Services
{
    public sealed class PreviewToolDescriptor :
      IToolDescriptor,
      IToolInstanceDescriptor, 
      IToolStateDescriptor
    {
        private readonly Dictionary<string, PreviewViewModel> _viewModels = new();

        private Dictionary<string, string>? _pendingStates;
        private readonly LoggerCreator _logCreator;
        private readonly IPreviewService _previewService;
        private readonly IPreviewRegistry _previewRegistry;
        private readonly ISelectionService _selectionService;
        private readonly IPanelRegistry _panelRegistry;
        private readonly ITabStateRegistry _tabStates;
        private readonly ActiveTabContext _activeTabContext;

        private string _contentId;

        public string Id => "Preview";
        public string Title => "Preview";

        public bool CanCreateMultiple => true;
        public int MaxInstances => 2;

        public ToolDockSide DockSide => ToolDockSide.Center;

        public string Icon => "preview";
        public string Description => "Preview selected files.";
        public string Category => "Utilities";

        public string ContentId => _contentId;

        public PreviewToolDescriptor(
            IPreviewService previewService,
            IPreviewRegistry previewRegistry,
            ISelectionService selectionService,
            IPanelRegistry panelRegistry,
            ISessionAggregator aggregator,
            ITabStateRegistry tabStates,
            ActiveTabContext activeTabContext, 
            LoggerCreator loggerCreator)
        {
            _logCreator = loggerCreator;
            _previewService = previewService;
            _previewRegistry = previewRegistry;
            _selectionService = selectionService;
            _panelRegistry = panelRegistry;
            _tabStates = tabStates;
            _activeTabContext = activeTabContext;

            aggregator.RegisterCapture(Capture);
            aggregator.RegisterRestore(Restore);
        }

        public Control Create()
        {
            throw new InvalidOperationException(
                "Preview tool requires an instance ID.");
        }

        public Control Create(string instanceId)
        {
            var viewModel = new PreviewViewModel(
                _previewService,
                _previewRegistry,
                _selectionService,
                _panelRegistry,
                _tabStates,
                _activeTabContext,
                _logCreator,
                instanceId);

            _viewModels.Add(instanceId, viewModel);

            if (_pendingStates != null &&
                _pendingStates.TryGetValue(viewModel.StateId, out var state))
            {
                viewModel.RestoreState(state);
                _pendingStates.Remove(viewModel.StateId);
            }

            return new PreviewView
            {
                DataContext = viewModel
            };
        }

        public void Capture(AppSessionState state)
        {
            foreach (var viewModel in _viewModels.Values)
                viewModel.CaptureState(state.ExtensionStates);
        }

        public void Restore(AppSessionState state)
        {
            _pendingStates = new Dictionary<string, string>(
                state.ExtensionStates);

            foreach (var viewModel in _viewModels.Values)
                viewModel.RestoreState(_pendingStates);
        }

        public bool OwnsState(string stateId)
        {
            return stateId.StartsWith(
                "preview.shell:Preview:",
                StringComparison.OrdinalIgnoreCase);
        }

        public string GetStateId(string contentId)
        {
            return $"preview.shell:{contentId}";
        }
    }
}
