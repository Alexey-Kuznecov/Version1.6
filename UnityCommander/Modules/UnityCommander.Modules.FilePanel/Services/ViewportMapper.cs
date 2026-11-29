
using System;
using UnityCommander.Diagnostics.Tracing;
using Prism.Ioc;

namespace UnityCommander.Modules.FilePanel.Services
{
    public class ViewportMapper
    {
#pragma warning disable CS8632 // Аннотацию для ссылочных типов, допускающих значения NULL, следует использовать в коде только в контексте аннотаций "#nullable".
        private IDiagnosticTrace? _trace;
#pragma warning restore CS8632 // Аннотацию для ссылочных типов, допускающих значения NULL, следует использовать в коде только в контексте аннотаций "#nullable".

        public ViewportMapper()
        {
            _trace = ContainerLocator.Container.Resolve<IDiagnosticTrace>();
        }

        public event Action<int, int>? RangeChanged;

        public void Update(double offset, double viewport)
        {
            int start = (int)offset;
            int end = start + (int)Math.Ceiling(viewport);

            RangeChanged?.Invoke(start, end + 1);
        }

        public void UpdateRange(int start, int end)
        {
            RangeChanged?.Invoke(start, end);
        }
    }
}
