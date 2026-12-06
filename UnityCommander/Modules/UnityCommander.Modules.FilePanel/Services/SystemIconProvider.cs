
using System;

namespace UnityCommander.Modules.FilePanel.Services
{
    using System.Collections.Concurrent;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Threading;
    using System.Windows;
    using System.Windows.Interop;
    using System.Windows.Media.Imaging;
    using UnityCommander.Abstractions.Panels;

    public sealed class SystemIconProvider
    {
        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_SMALLICON = 0x000000001;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;

        private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

        private readonly ConcurrentDictionary<string, Lazy<BitmapSource?>> _cache =
            new(StringComparer.OrdinalIgnoreCase);

        public BitmapSource? GetIcon(IDirectoryItem item)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Path))
                return null;

            string path = item.Path;

            // Папка: одна общая системная иконка.
            if (item is not IFileItem)
            {
                return GetCached(
                    "folder",
                    () => LoadIcon(
                        "folder",
                        FILE_ATTRIBUTE_DIRECTORY,
                        useFileAttributes: true));
            }

            string extension = Path.GetExtension(path);

            // EXE может иметь собственную иконку.
            if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                return GetCached(
                    "exe:" + path,
                    () => LoadIcon(
                        path,
                        0,
                        useFileAttributes: false));
            }

            // Для остальных файлов достаточно расширения.
            return GetCached(
                "extension:" + extension,
                () => LoadIcon(
                    "file" + extension,
                    FILE_ATTRIBUTE_NORMAL,
                    useFileAttributes: true));
        }

        private BitmapSource? GetCached(
            string key,
            Func<BitmapSource?> factory)
        {
            return _cache.GetOrAdd(
                key,
                _ => new Lazy<BitmapSource?>(
                    factory,
                    LazyThreadSafetyMode.ExecutionAndPublication))
                .Value;
        }

        private static BitmapSource? LoadIcon(
            string path,
            uint attributes,
            bool useFileAttributes)
        {
            uint flags = SHGFI_ICON | SHGFI_SMALLICON;

            if (useFileAttributes)
                flags |= SHGFI_USEFILEATTRIBUTES;

            IntPtr result = SHGetFileInfo(
                path,
                attributes,
                out SHFILEINFO info,
                (uint)Marshal.SizeOf<SHFILEINFO>(),
                flags);

            if (result == IntPtr.Zero || info.hIcon == IntPtr.Zero)
                return null;

            try
            {
                var bitmap = Imaging.CreateBitmapSourceFromHIcon(
                    info.hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromWidthAndHeight(16, 16));

                bitmap.Freeze();

                return bitmap;
            }
            finally
            {
                DestroyIcon(info.hIcon);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(
            string pszPath,
            uint dwFileAttributes,
            out SHFILEINFO psfi,
            uint cbFileInfo,
            uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
