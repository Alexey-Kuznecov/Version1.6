
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using UnityCommander.Abstractions.Columns;
using UnityCommander.Abstractions.Panels;

namespace UnityCommander.Modules.FilePanel.Services
{
    public sealed class FilePanelSortService
    {
        public void Sort(
            ObservableCollection<IDirectoryItem> items,
            IEnumerable<ColumnModel> columns,
            string? columnId,
            ListSortDirection direction)
        {
            if (items.Count < 2)
                return;

            var column = columns.FirstOrDefault(
                x => x.Id == columnId && x.CanSort);

            var foldersFirst = column?.SortFoldersFirst ?? true;

            var orderedGroups = items
                .GroupBy(item => GetGroupOrder(item, foldersFirst))
                .OrderBy(group => group.Key);

            var orderedItems = new List<IDirectoryItem>(items.Count);

            foreach (var group in orderedGroups)
            {
                IEnumerable<IDirectoryItem> groupItems = group;

                if (column is not null)
                {
                    var comparer = SortValueComparer.Instance;

                    groupItems = direction == ListSortDirection.Ascending
                        ? groupItems.OrderBy(
                            item => GetSortValue(column, item),
                            comparer)
                        : groupItems.OrderByDescending(
                            item => GetSortValue(column, item),
                            comparer);
                }

                orderedItems.AddRange(groupItems);
            }

            for (var targetIndex = 0;
                 targetIndex < orderedItems.Count;
                 targetIndex++)
            {
                var item = orderedItems[targetIndex];

                if (ReferenceEquals(items[targetIndex], item))
                    continue;

                var currentIndex = items.IndexOf(item);

                if (currentIndex >= 0)
                    items.Move(currentIndex, targetIndex);
            }
        }

        private static int GetGroupOrder(
            IDirectoryItem item,
            bool foldersFirst)
        {
            return foldersFirst
                ? item is IFolderItem ? 0 : 1
                : item is IFileItem ? 0 : 1;
        }

        private static object? GetSortValue(
            ColumnModel column,
            IDirectoryItem item)
        {
            if (item is IFolderItem && column.ForFolders == false)
                return item.Name;

            if (item is IFileItem && column.ForFiles == false)
                return item.Name;

            try
            {
                return column.ColumnValueHandler?.Invoke(item)
                    ?? item.Name;
            }
            catch (InvalidCastException)
            {
                return item.Name;
            }
        }

        private sealed class SortValueComparer : IComparer<object?>
        {
            public static readonly SortValueComparer Instance = new();

            public int Compare(object? x, object? y)
            {
                if (ReferenceEquals(x, y))
                    return 0;

                if (x is null)
                    return -1;

                if (y is null)
                    return 1;

                if (x is string leftString &&
                    y is string rightString)
                {
                    return StringComparer.CurrentCultureIgnoreCase
                        .Compare(leftString, rightString);
                }

                if (IsNumeric(x) && IsNumeric(y))
                {
                    return Convert.ToDecimal(x).CompareTo(
                        Convert.ToDecimal(y));
                }

                if (x.GetType() == y.GetType() &&
                    x is IComparable comparable)
                {
                    return comparable.CompareTo(y);
                }

                return StringComparer.CurrentCultureIgnoreCase.Compare(
                    Convert.ToString(x),
                    Convert.ToString(y));
            }

            private static bool IsNumeric(object value)
            {
                return Type.GetTypeCode(value.GetType()) is
                    TypeCode.Byte or
                    TypeCode.SByte or
                    TypeCode.Int16 or
                    TypeCode.UInt16 or
                    TypeCode.Int32 or
                    TypeCode.UInt32 or
                    TypeCode.Int64 or
                    TypeCode.UInt64 or
                    TypeCode.Single or
                    TypeCode.Double or
                    TypeCode.Decimal;
            }
        }
    }
}
