
using Prism.Commands;
using Prism.Ioc;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using UnityCommander.Abstractions;
using UnityCommander.Abstractions.Columns;
using UnityCommander.Abstractions.Panels;
using UnityCommander.Diagnostics.Tracing;
using UnityCommander.Modules.FilePanel.Controllers;
using UnityCommander.Modules.FilePanel.Services;
using UnityCommander.Modules.FilePanel.States.Resolver;
using UnityCommander.Modules.FilePanel.ViewModels;
using UnityCommander.Services.Interfaces;
using UnityCommander.WPF.DragDrop;

namespace UnityCommander.Modules.FilePanel.States
{
    public sealed class UnifiedNodeContext : BindableBase, IContextMenuHost, IViewportHost, IDisposable
    {
        private FilePanelSortService _sortService;

        private readonly IFileLauncher _fileLauncher;

        public FolderNodeContext Folder { get; }
        
        public FileNodeContext File { get; }

        public ICommand OpenCommand { get; }
        
        public ICommand OpenMenuCommand { get; }

        public ViewMode ViewMode { get; set; }

        public ObservableCollection<IDirectoryItem> Items { get; } = [];

        public ObservableCollection<MenuItemViewModel> ContextMenuItems { get; }
            = [];

        public ViewportService<IDirectoryItem>? ScrollService { get; private set; }

        public ISelectionManager SelectionManager => File.SelectionManager;

        private IEnumerable<ColumnModel> _columns = [];

        public IEnumerable<ColumnModel> Columns
        {
            get => _columns;
            set => SetProperty(ref _columns, value);
        }

        public ViewportMapper Mapper => File.Mapper;

        public IDropTarget DropTarget => File.DropTarget;

        public Guid TabId => File.TabId;

        public double ThumbnailScale => ThumbnailItemWidth / 122.0;

        public double ThumbnailCardWidth => 110 * ThumbnailScale;

        public double ThumbnailCardHeight => 120 * ThumbnailScale;

        public double ThumbnailSpacing => 6 * ThumbnailScale;

        public double ThumbnailPadding => 8 * ThumbnailScale;

        public double ThumbnailContentSize => 86 * ThumbnailScale;

        public double ThumbnailIconSize => 48 * ThumbnailScale;

        public double ThumbnailTextWidth => 80 * ThumbnailScale;

        public double ThumbnailTextMargin => 8 * ThumbnailScale;

        private double _thumbnailItemHeight = 132;

        public double ThumbnailItemHeight
        {
            get => _thumbnailItemHeight;
            set => SetProperty(ref _thumbnailItemHeight, value);
        }

        private double _thumbnailItemWidth = 122;

        public double ThumbnailItemWidth
        {
            get => _thumbnailItemWidth;
            set
            {
                if (SetProperty(ref _thumbnailItemWidth, value))
                {
                    RaisePropertyChanged(nameof(ThumbnailScale));
                    RaisePropertyChanged(nameof(ThumbnailContentSize));
                    RaisePropertyChanged(nameof(ThumbnailIconSize));
                    RaisePropertyChanged(nameof(ThumbnailTextWidth));
                    RaisePropertyChanged(nameof(ThumbnailCardHeight));
                    RaisePropertyChanged(nameof(ThumbnailCardWidth));
                    RaisePropertyChanged(nameof(ThumbnailSpacing));
                    RaisePropertyChanged(nameof(ThumbnailPadding));
                }
            }
        }

        private string? _sortColumnId;

        public string? SortColumnId
        {
            get => _sortColumnId;
            private set => SetProperty(ref _sortColumnId, value);
        }

        private ListSortDirection _sortDirection =
            ListSortDirection.Ascending;

        public ListSortDirection SortDirection
        {
            get => _sortDirection;
            private set => SetProperty(ref _sortDirection, value);
        }

        public ICommand SortByColumnCommand { get; }

        public bool IsUnified { get; set; }

        public string Current { get; set; }

        public event Action<
            UnifiedNodeContext,
            IReadOnlyList<IDirectoryItem>>? ItemsAdded;

        public UnifiedNodeContext(
             ContextMenuController menu,
             FolderNodeContext folder,
             FileNodeContext file,
             IFileLauncher fileLauncher,
             FilePanelSortService sortService)
        {
            Folder = folder;
            File = file;

            _sortService = sortService;

            OpenCommand = new DelegateCommand<IDirectoryItem>(Open);
           
            OpenMenuCommand = new DelegateCommand<object>(parameter =>
            {
                menu.Show(this, parameter);
            });

            SortByColumnCommand = 
                new DelegateCommand<string>(SortByColumn);

            ScrollService = new ViewportService<IDirectoryItem>(
                () => Items);

            Folder.Folders.CollectionChanged += OnFoldersChanged;
            File.Files.CollectionChanged += OnFilesChanged;

            RebuildItems();

            Mapper.RangeChanged += OnRangeChanged;

            _fileLauncher = fileLauncher;
        }

        private void OnFoldersChanged(
            object? sender,
            NotifyCollectionChangedEventArgs e)
        {
            ApplyCollectionChange(e);
        }

        private void OnFilesChanged(
            object? sender,
            NotifyCollectionChangedEventArgs e)
        {
            ApplyCollectionChange(e);
        }

        private void ApplyCollectionChange(
            NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (e.NewItems is null)
                        return;

                    var addedItems =
                        e.NewItems
                            .Cast<IDirectoryItem>()
                            .ToList();

                    foreach (var item in addedItems)
                    {
                        Items.Add(item);
                    }

                    ApplySort();

                    ItemsAdded?.Invoke(
                        this,
                        addedItems);

                    break;

                case NotifyCollectionChangedAction.Remove:
                    if (e.OldItems is not null)
                    {
                        foreach (IDirectoryItem item in e.OldItems)
                            Items.Remove(item);
                    }

                    ApplySort();

                    break;

                case NotifyCollectionChangedAction.Replace:
                    if (e.NewItems is not null)
                    {
                        for (var i = 0; i < e.NewItems.Count; i++)
                        {
                            if (e.NewItems[i] is IDirectoryItem item &&
                                e.OldItems?[i] is IDirectoryItem oldItem)
                            {
                                var index = Items.IndexOf(oldItem);

                                if (index >= 0)
                                    Items[index] = item;
                            }
                        }

                        ApplySort();
                    }

                    break;

                case NotifyCollectionChangedAction.Reset:
                    RebuildItems();
                    break;
            }
        }
        public void RebuildItems()
        {
            Items.Clear();

            foreach (var item in Folder.Folders)
                Items.Add(item);

            foreach (var item in File.Files)
                Items.Add(item);

            ApplySort();

            _trace.Write(
               "UnifiedNodeContext",
               "ItemsRebuilt",
               new Dictionary<string, object?>
               {
                   ["Count"] = Items.Count
               });

            ItemsAdded?.Invoke(this, Items);
        }

#pragma warning disable CS8632 // Аннотацию для ссылочных типов, допускающих значения NULL, следует использовать в коде только в контексте аннотаций "#nullable".
        private IDiagnosticTrace? _trace = ContainerLocator.Container.Resolve<IDiagnosticTrace>();
#pragma warning restore CS8632 // Аннотацию для ссылочных типов, допускающих значения NULL, следует использовать в коде только в контексте аннотаций "#nullable".

        private void OnRangeChanged(int start, int end)
        {
            _trace.Write(
                "UnifiedNodeContext",
                "ViewportRangeChanged",
                new Dictionary<string, object?>
                {
                    ["Start"] = start,
                    ["End"] = end,
                    ["ItemCount"] = Items.Count
                });

            ScrollService?.SetRange(start, end);
        }

        private void Open(IDirectoryItem? item)
        {
            if (item is null)
                return;

            if (item is IFolderItem folder)
            {
                Folder.NavigateCommand.Execute(folder);
                return;
            }

            if (item is IFileItem file)
            {
                _fileLauncher.Open(file.Path);
            }
        }

        private void SortByColumn(string? columnId)
        {
            if (string.IsNullOrWhiteSpace(columnId))
                return;

            var column = Columns.FirstOrDefault(
                x => x.Id == columnId &&
                     x.IsVisible &&
                     x.CanSort);

            if (column is null)
                return;

            var direction =
                SortColumnId == columnId
                    ? SortDirection == ListSortDirection.Ascending
                        ? ListSortDirection.Descending
                        : ListSortDirection.Ascending
                    : ListSortDirection.Ascending;

            SetSort(columnId, direction);
        }

        public void SetSort(
            string columnId,
            ListSortDirection direction)
        {
            var column = Columns.FirstOrDefault(
                x => x.Id == columnId &&
                     x.IsVisible &&
                     x.CanSort);

            if (column is null)
                return;

            SortColumnId = columnId;
            SortDirection = direction;

            ApplySort();
        }

        private void ApplySort()
        {
            _sortService.Sort(
                Items,
                Columns,
                SortColumnId,
                SortDirection);
        }

        public void Dispose()
        {
            Folder.Folders.CollectionChanged -= OnFoldersChanged;
            File.Files.CollectionChanged -= OnFilesChanged;
            Mapper.RangeChanged -= OnRangeChanged;
        }
    }
}
