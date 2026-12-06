
using System.Windows;

namespace UnityCommander.WPF
{
    public interface IViewFactory
    {
        FrameworkElement Create(object viewModel);

        FrameworkElement Create<TViewModel>();

        FrameworkElement Create<TViewModel>(params object[] parameters);
    }
}