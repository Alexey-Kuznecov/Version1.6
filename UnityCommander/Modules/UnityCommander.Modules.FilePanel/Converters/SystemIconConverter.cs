
using System;
using System.Globalization;
using System.Windows.Data;
using UnityCommander.Modules.FilePanel.Services;
using UnityCommander.Abstractions.Panels;

namespace UnityCommander.Modules.FilePanel.Converters
{
    public sealed class SystemIconConverter : IValueConverter
    {
        private readonly SystemIconProvider _provider;

        public SystemIconConverter(SystemIconProvider provider)
        {
            _provider = provider;
        }

        public object? Convert(
            object value,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            if (value is not IDirectoryItem item)
                return null;

            return _provider.GetIcon(item);
        }

        public object ConvertBack(
            object value,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
