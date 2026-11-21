
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class MediaElementVideoPreviewContentPresenter : IPreviewContentPresenter
{
    public PreviewKind Kind => PreviewKind.Video;

    public object CreateView()
    {
        var viewModel = new MediaElementVideoPreviewViewModel();

        var view = new MediaElementVideoPreviewView
        {
            DataContext = viewModel
        };

        viewModel.Attach(view.VideoPlayer);

        return view;
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not MediaElementVideoPreviewView videoView ||
            videoView.DataContext is not MediaElementVideoPreviewViewModel viewModel)
        {
            throw new ArgumentException(
                "Invalid MediaElement video preview view.");
        }

        if (content is not VideoPreviewContent videoContent)
        {
            throw new ArgumentException(
                "Preview content does not contain video content.");
        }

        viewModel.SetSource(videoContent.Source);
    }

    public void Clear(object view)
    {
        if (view is MediaElementVideoPreviewView videoView &&
            videoView.DataContext is MediaElementVideoPreviewViewModel viewModel)
        {
            viewModel.Clear();
        }
    }
}

