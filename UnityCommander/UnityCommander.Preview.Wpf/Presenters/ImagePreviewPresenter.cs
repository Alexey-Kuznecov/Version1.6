
using System.Windows.Media.Imaging;
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;
using UnityCommander.Preview.Wpf.ViewModels;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class ImagePreviewContentPresenter : IPreviewContentPresenter
{
    public PreviewKind Kind => PreviewKind.Image;

    public object CreateView()
    {
        return new ImagePreviewView
        {
            DataContext = new ImagePreviewViewModel()
        };
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not ImagePreviewView imageView ||
            imageView.DataContext is not ImagePreviewViewModel viewModel)
        {
            throw new ArgumentException(
                "Invalid image preview view.",
                nameof(view));
        }

        if (content is not ImagePreviewContent imageContent)
        {
            throw new ArgumentException(
                "Preview content is not an image content.",
                nameof(content));
        }

        var bitmap = new BitmapImage();

        if (imageContent.Data.CanSeek)
            imageContent.Data.Position = 0;

        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = imageContent.Data;
        bitmap.EndInit();
        bitmap.Freeze();

        viewModel.SetImage(bitmap);
    }

    public void Clear(object view)
    {
        if (view is ImagePreviewView imageView &&
            imageView.DataContext is ImagePreviewViewModel viewModel)
        {
            viewModel.Clear();
        }
    }
}