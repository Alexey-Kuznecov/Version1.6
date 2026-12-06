
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using UnityCommander.Abstractions.Icons;
using UnityCommander.Rendering.Icons.Strategies;

namespace UnityCommander.Rendering.Icons
{
    public sealed class IconRenderService : IIconRenderService
    {
        private readonly IIconResolver _resolver;
        private readonly IIconBrushResolver _brushResolver;
        private readonly IIconRenderStrategyResolver _strategyResolver;

        private readonly Dictionary<string, IconRenderResult?> _cache = new();

        public IconRenderService(
            IIconResolver resolver,
            IIconBrushResolver brushResolver,
            IIconRenderStrategyResolver strategyResolver)
        {
            _resolver = resolver;
            _brushResolver = brushResolver;
            _strategyResolver = strategyResolver;
        }

        public bool TryGet(
            string key,
            out IconRenderResult result)
        {
            result = default!;

            if (TryGetFromCache(key, out result))
                return true;

            if (!_resolver.TryResolve(key, out RuntimeIcon icon))
                return false;

            var defaultColor = ResolveDefaultColor(icon);
            var strategy = ResolveStrategy(icon);

            result = strategy.Render(icon, defaultColor);

            StoreInCache(key, result);

            return true;
        }

        public bool TryGet(
             string key,
             Brush defaultBrush,
             out IconRenderResult result)
        {
            result = default!;

            if (!_resolver.TryResolve(key, out RuntimeIcon icon))
                return false;

            var strategy = ResolveStrategy(icon);

            result = strategy.Render(icon, defaultBrush);

            return true;
        }

        private bool TryGetFromCache(
            string key,
            out IconRenderResult result)
        {
            return _cache.TryGetValue(key, out result);
        }

        private Brush? ResolveDefaultColor(RuntimeIcon icon)
        {
            return _brushResolver.Resolve(icon.Key?.ToLower());
        }

        private IIconRenderStrategy ResolveStrategy(RuntimeIcon icon)
        {
            return _strategyResolver.Resolve(icon.IconType);
        }

        private void StoreInCache(
            string key,
            IconRenderResult result)
        {
            _cache[key] = result;
        }

        public Path GetPath(string key)
        {
            if (!TryGet(key, out var result))
                return new Path();

            return CreatePath(result);
        }

        public Path CreatePath(IconRenderResult result)
        {
            var firstLayer = result.Layers[0];

            var geometry = new GeometryGroup();

            foreach (var layer in result.Layers)
            {
                geometry.Children.Add(layer.Geometry);
            }

            return new Path
            {
                Data = geometry,
                Fill = firstLayer.Fill,
                Stroke = firstLayer.Stroke,
                StrokeThickness = firstLayer.StrokeWidth ?? 1
            };
        }
    }
}
