
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Wpf.ViewModels;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class FolderPreviewContentPresenter : IPreviewContentPresenter
{
    public PreviewKind Kind => PreviewKind.Folder;

    public object CreateView()
    {
        return new FolderPreviewView
        {
            DataContext = new FolderPreviewViewModel()
        };
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not FolderPreviewView folderView ||
            folderView.DataContext is not FolderPreviewViewModel viewModel)
        {
            throw new ArgumentException(
                "Invalid folder preview view.",
                nameof(view));
        }

        if (content is not FolderPreviewContent folderContent)
        {
            throw new ArgumentException(
                "Preview content is not FolderPreviewContent.",
                nameof(content));
        }

        viewModel.SetFolder(folderContent);
    }

    public void Clear(object view)
    {
        if (view is FolderPreviewView folderView &&
            folderView.DataContext is FolderPreviewViewModel viewModel)
        {
            viewModel.Clear();
        }
    }
}
