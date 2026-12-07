
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UnityCommander.Abstractions.Thumbnail;

namespace UnityCommander.WPF.Images
{
    public enum FolderThumbnailLayout
    {
        Single,
        Double,
        Quad
    }

    public static class FolderThumbnailComposer
    {
        private static int _composeCount;

        private static readonly Rect SingleSlot =
            new(0.19, 0.34, 0.62, 0.43);

        private static readonly Rect[] DoubleSlots =
        [
            new(0.13, 0.36, 0.35, 0.39),
        new(0.52, 0.36, 0.35, 0.39)
        ];

        private static readonly Rect[] QuadSlots =
        [
            new(0.16, 0.32, 0.32, 0.27),
        new(0.52, 0.32, 0.32, 0.27),
        new(0.16, 0.63, 0.32, 0.25),
        new(0.52, 0.63, 0.32, 0.25)
        ];

        public static ThumbnailResult Compose(
            BitmapSource folderBackground,
            IReadOnlyList<ThumbnailResult> thumbnails,
            int size)
        {
            var callCount = Interlocked.Increment(ref _composeCount);

            Debug.WriteLine(
                $"[FolderComposer] Calls: {callCount}");

            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));

            if (thumbnails.Count == 0)
                throw new ArgumentException(
                    "At least one thumbnail is required.",
                    nameof(thumbnails));

            var visual = new DrawingVisual();

            using (var context = visual.RenderOpen())
            {
                context.DrawImage(
                    folderBackground,
                    new Rect(0, 0, size, size));

                var thumbnailCount = Math.Min(thumbnails.Count, 4);

                for (var i = 0; i < thumbnailCount; i++)
                {
                    var slot = GetSlot(i, thumbnailCount, size);

                    var image = ThumbnailImageCodec.Decode(
                        thumbnails[i]);

                    var brush = new ImageBrush(image)
                    {
                        Stretch = Stretch.UniformToFill
                    };

                    var radius = Math.Max(2, size * 0.025);

                    context.DrawRoundedRectangle(
                        brush,
                        new Pen(Brushes.White, Math.Max(1, size * 0.012)),
                        slot,
                        radius,
                        radius);
                }
            }

            var bitmap = new RenderTargetBitmap(
                size,
                size,
                96,
                96,
                PixelFormats.Pbgra32);

            bitmap.Render(visual);
            bitmap.Freeze();

            return ThumbnailImageCodec.Encode(bitmap);
        }

        private static Rect GetSlot(int index, int count, int size)
        {
            Rect normalized;

            if (count == 1)
            {
                normalized = SingleSlot;
            }
            else if (count == 2)
            {
                normalized = DoubleSlots[index];
            }
            else
            {
                normalized = QuadSlots[index];
            }

            return new Rect(
                normalized.X * size,
                normalized.Y * size,
                normalized.Width * size,
                normalized.Height * size);
        }
    }

}
