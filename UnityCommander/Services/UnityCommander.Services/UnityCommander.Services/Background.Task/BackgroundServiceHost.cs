
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityCommander.Abstractions.Background;
using UnityCommander.Modules.StatusBar.Services;

namespace UnityCommander.Services.Background
{
    public sealed class BackgroundServiceHost
    {
        private readonly IBackgroundServiceRegistry _registry;

        public BackgroundServiceHost(IBackgroundServiceRegistry registry)
        {
            _registry = registry;
        }

        public void Start(CancellationToken token)
        {
            foreach (var service in _registry.GetAll())
            {
                if (!service.AutoStart)
                    continue;

                if (service is IUiBackgroundService)
                {
                    _ = service.RunAsync(token);
                }
                else
                {
                    _ = Task.Run(
                        () => service.RunAsync(token),
                        token);
                }
            }
        }

        public IEnumerable<IStatusBarItem> GetItems()
        {
            foreach (var service in _registry.GetAll())
            {
                if (service is not IStatusBarProvider provider)
                    continue;

                foreach (var item in provider.GetItems())
                    yield return item;
            }
        }
    }
}
