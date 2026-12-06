
namespace UnityCommander.Abstractions.Panels
{
    using System;
    using System.Collections.Generic;
    using UnityCommander.Abstractions;
    using UnityCommander.Abstractions.Clipboard;
    using UnityCommander.Abstractions.Selection;
    using UnityCommander.Abstractions.Thumbnail;

    public interface IDirectoryItem : ISelectableItem, ICuttableItem
    {
        public string Name { get; set; }

        public string Path { get; set; }

        public string IconKey { get; set; }

        public ThumbnailResult Thumbnail { get; set; }

        public bool IsDirectory { get; }

        public bool HasThumbnail 
            => Thumbnail is not null;

        public IconKind Kind { get; set; }

        public DateTime CreationTime { get; set; }

        public DateTime LastAccessTime { get; set; }

        public ICellModel Cell { get; set; }

        public TargetPanel TargetPanel { get; set; }
        
        public Dictionary<string, DateTime> LastUpdate { get; }

        public string Key { get; set; }

        public bool IsSelected { get; set; }
    }
}