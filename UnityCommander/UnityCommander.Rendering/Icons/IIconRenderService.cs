
using System.Windows.Media;
using System.Windows.Shapes;

namespace UnityCommander.Rendering.Icons
{
    public interface IIconRenderService
    {
        bool TryGet(string key, out IconRenderResult result);

        bool TryGet(
            string key,
            Brush defaultBrush,
            out IconRenderResult result);

        Path GetPath(string key);
    }
}