
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UnityCommander.Rendering.Icons.Services
{
    public static class IconBitmapRenderer
    {
        public static BitmapSource Render(
            IconRenderResult icon,
            int size)
        {
            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));

            if (icon.ViewBoxWidth <= 0 ||
                icon.ViewBoxHeight <= 0)
                throw new InvalidOperationException(
                    "Invalid icon viewbox.");

            var drawing = new DrawingGroup();

            foreach (var layer in icon.Layers.OrderBy(x => x.Order))
            {
                Pen? pen = null;

                if (layer.Stroke is not null)
                {
                    pen = new Pen(
                        layer.Stroke,
                        layer.StrokeWidth ?? 1);

                    if (layer.StrokeLineCap is { } cap)
                    {
                        pen.StartLineCap = cap;
                        pen.EndLineCap = cap;
                    }

                    if (layer.StrokeLineJoin is { } join)
                        pen.LineJoin = join;

                    pen.Freeze();
                }

                var geometryDrawing = new GeometryDrawing(
                    layer.Fill,
                    pen,
                    layer.Geometry);

                drawing.Children.Add(geometryDrawing);
            }

            var scale = Math.Min(
                size / icon.ViewBoxWidth,
                size / icon.ViewBoxHeight);

            var offsetX =
                (size - icon.ViewBoxWidth * scale) / 2;

            var offsetY =
                (size - icon.ViewBoxHeight * scale) / 2;

            drawing.Transform = new TransformGroup
            {
                Children =
            {
                new ScaleTransform(scale, scale),
                new TranslateTransform(offsetX, offsetY)
            }
            };

            drawing.Freeze();

            var visual = new DrawingVisual();

            using (var context = visual.RenderOpen())
            {
                context.DrawDrawing(drawing);
            }

            var bitmap = new RenderTargetBitmap(
                size,
                size,
                96,
                96,
                PixelFormats.Pbgra32);

            bitmap.Render(visual);
            bitmap.Freeze();

            return bitmap;
        }
    }
}
