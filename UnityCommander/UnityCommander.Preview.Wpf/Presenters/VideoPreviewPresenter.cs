
using LibVLCSharp.Shared;
using UnityCommander.Preview.Abstraction.Interfaces;
using UnityCommander.Preview.Abstraction.Models;
using UnityCommander.Preview.Abstraction.Models.Content;
using UnityCommander.Preview.Wpf.ViewModels;
using UnityCommander.Preview.Wpf.Views;

namespace UnityCommander.Preview.Wpf.Presenters;

public sealed class VideoPreviewContentPresenter : IPreviewContentPresenter
{
    private readonly VideoEngine _engine;

    public VideoPreviewContentPresenter(VideoEngine engine)
    {
        _engine = engine;
    }

    public PreviewKind Kind => PreviewKind.Video;

    public object CreateView()
    {
        var viewModel = new VideoPreviewViewModel();

        var mediaPlayer = new MediaPlayer(_engine.LibVLC);

        viewModel.SetMediaPlayer(mediaPlayer);

        return new VideoPreviewView
        {
            DataContext = viewModel
        };
    }

    public void Present(object view, PreviewContent content)
    {
        if (view is not VideoPreviewView videoView ||
            videoView.DataContext is not VideoPreviewViewModel viewModel)
        {
            throw new ArgumentException("Invalid video preview view.");
        }

        if (content is not VideoPreviewContent videoContent)
        {
            throw new ArgumentException(
                "Preview content is not a video content.");
        }

        viewModel.Stop();

        var media = new Media(_engine.LibVLC, videoContent.Source);

        viewModel.MediaPlayer!.Media = media;
        viewModel.Play();
    }

    public void Clear(object view)
    {
        if (view is VideoPreviewView videoView &&
            videoView.DataContext is VideoPreviewViewModel viewModel)
        {
            viewModel.Stop();
            viewModel.MediaPlayer!.Media = null;
        }
    }
}