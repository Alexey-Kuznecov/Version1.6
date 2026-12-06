
using Prism.Commands;
using Prism.Mvvm;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using UnityCommander.Modules.FilePanel.Models;
using UnityCommander.Modules.FilePanel.States;

namespace UnityCommander.Modules.FilePanel.ViewModels
{
    public sealed class SortViewModel : BindableBase
    {
        private readonly UnifiedNodeContext _context;

        private SortColumnOption _selectedColumn;
        private ListSortDirection _direction;

        public SortViewModel(UnifiedNodeContext context)
        {
            _context = context;

            ApplyCommand = new DelegateCommand(Apply, CanApply);

            Columns = new ObservableCollection<SortColumnOption>(
                context.Columns
                    .Where(x => x.IsVisible && x.CanSort)
                    .Select(x => new SortColumnOption
                    {
                        Id = x.Id,
                        Header = x.Header
                    }));

            SelectedColumn = Columns.FirstOrDefault(
                x => x.Id == context.SortColumnId);

            Direction = context.SortDirection;
        }

        public ObservableCollection<SortColumnOption> Columns { get; }

        public SortColumnOption SelectedColumn
        {
            get => _selectedColumn;
            set
            {
                if (!SetProperty(ref _selectedColumn, value))
                    return;

                ApplyCommand.RaiseCanExecuteChanged();
            }
        }

        public ListSortDirection Direction
        {
            get => _direction;
            set => SetProperty(ref _direction, value);
        }

        public DelegateCommand ApplyCommand { get; }

        private bool CanApply()
        {
            return SelectedColumn != null;
        }

        private void Apply()
        {
            _context.SetSort(
                SelectedColumn.Id,
                Direction);
        }
    }
}
