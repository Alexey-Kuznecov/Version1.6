
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;
using UnityCommander.Preview.Wpf.ViewModels;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class TextPreviewContentPresenter : IPreviewContentPresenter
{
    public PreviewKind Kind => PreviewKind.Text;

    public object CreateView()
    {
        return new TextPreviewView
        {
            DataContext = new TextPreviewViewModel()
        };
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not TextPreviewView textView ||
            textView.DataContext is not TextPreviewViewModel viewModel ||
            content is not TextPreviewContent textContent)
        {
            throw new ArgumentException("Invalid text preview content.");
        }

        viewModel.SetContent(textContent);
    }

    public void Clear(object view)
    {
        if (view is TextPreviewView textView &&
            textView.DataContext is TextPreviewViewModel viewModel)
        {
            viewModel.Clear();
        }
    }
}
