
using UnityCommander.Preview.Abstraction;
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;
using UnityCommander.Preview.Wpf.ViewModels;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Providers;

public sealed class FilePreviewContentPresenter : IPreviewContentPresenter
{
    public PreviewKind Kind => PreviewKind.File;

    public object CreateView()
    {
        return new FilePreviewView
        {
            DataContext = new FilePreviewViewModel()
        };
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not FilePreviewView fileView ||
            fileView.DataContext is not FilePreviewViewModel viewModel)
        {
            throw new ArgumentException(
                "Invalid file preview view.",
                nameof(view));
        }

        if (content is not FilePreviewContent fileContent)
        {
            throw new ArgumentException(
                "Preview content is not FilePreviewContent.",
                nameof(content));
        }

        viewModel.SetFile(fileContent);
    }

    public void Clear(object view)
    {
        if (view is FilePreviewView fileView &&
            fileView.DataContext is FilePreviewViewModel viewModel)
        {
            viewModel.Clear();
        }
    }
}