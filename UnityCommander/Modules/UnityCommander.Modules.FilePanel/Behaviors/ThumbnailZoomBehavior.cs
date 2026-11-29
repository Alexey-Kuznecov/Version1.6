
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using UnityCommander.Modules.FilePanel.States;

namespace UnityCommander.Modules.FilePanel.Behaviors
{
    public static class ThumbnailZoomBehavior
    {
        public static readonly DependencyProperty EnableProperty =
            DependencyProperty.RegisterAttached(
                "Enable",
                typeof(bool),
                typeof(ThumbnailZoomBehavior),
                new PropertyMetadata(false, OnEnableChanged));

        public static void SetEnable(DependencyObject obj, bool value)
            => obj.SetValue(EnableProperty, value);

        public static bool GetEnable(DependencyObject obj)
            => (bool)obj.GetValue(EnableProperty);

        public static readonly DependencyProperty TargetProperty =
            DependencyProperty.RegisterAttached(
                "Target",
                typeof(UnifiedNodeContext),
                typeof(ThumbnailZoomBehavior),
                new PropertyMetadata(null));

        public static void SetTarget(
            DependencyObject obj,
            UnifiedNodeContext value)
            => obj.SetValue(TargetProperty, value);

        public static UnifiedNodeContext GetTarget(DependencyObject obj)
            => (UnifiedNodeContext)obj.GetValue(TargetProperty);

        private static readonly DependencyProperty StateProperty =
            DependencyProperty.RegisterAttached(
                "State",
                typeof(ZoomBehaviorState),
                typeof(ThumbnailZoomBehavior),
                new PropertyMetadata(null));

        private const double MinWidth = 64;
        private const double MaxWidth = 256;
        private const double ScaleStep = 1.1;

        private sealed class ZoomBehaviorState
        {
            public ListView ListView { get; set; }

            public UnifiedNodeContext Target { get; set; }

            public RoutedEventHandler LoadedHandler { get; set; }

            public RoutedEventHandler UnloadedHandler { get; set; }

            public MouseWheelEventHandler MouseWheelHandler { get; set; }

            public void Detach()
            {
                if (ListView != null && MouseWheelHandler != null)
                    ListView.PreviewMouseWheel -= MouseWheelHandler;

                ListView = null;
                Target = null;
            }
        }

        private static void OnEnableChanged(
            DependencyObject d,
            DependencyPropertyChangedEventArgs e)
        {
            if (d is not ListView listView)
                return;

            if ((bool)e.NewValue)
            {
                var state = new ZoomBehaviorState();

                state.LoadedHandler = (_, _) =>
                    Attach(listView, state);

                state.UnloadedHandler = (_, _) =>
                    state.Detach();

                listView.Loaded += state.LoadedHandler;
                listView.Unloaded += state.UnloadedHandler;

                listView.SetValue(StateProperty, state);

                if (listView.IsLoaded)
                    Attach(listView, state);
            }
            else
            {
                if (listView.GetValue(StateProperty) is not ZoomBehaviorState state)
                    return;

                listView.Loaded -= state.LoadedHandler;
                listView.Unloaded -= state.UnloadedHandler;

                state.Detach();

                listView.ClearValue(StateProperty);
            }
        }

        private static void Attach(
            ListView listView,
            ZoomBehaviorState state)
        {
            state.Detach();

            listView.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    if (!listView.IsLoaded)
                        return;

                    var target = GetTarget(listView);

                    if (target == null)
                        return;

                    state.ListView = listView;
                    state.Target = target;

                    state.MouseWheelHandler = (_, e) =>
                    {
                        if (!ReferenceEquals(
                            GetTarget(listView),
                            state.Target))
                        {
                            return;
                        }

                        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
                            return;

                        ChangeZoom(state.Target, e.Delta);

                        e.Handled = true;
                    };

                    listView.PreviewMouseWheel +=
                        state.MouseWheelHandler;
                }),
                DispatcherPriority.Loaded);
        }

        private static void ChangeZoom(
            UnifiedNodeContext target,
            int delta)
        {
            if (delta == 0)
                return;

            var currentWidth = target.ThumbnailItemWidth;

            var newWidth = delta > 0
                ? currentWidth * ScaleStep
                : currentWidth / ScaleStep;

            newWidth = Math.Clamp(
                newWidth,
                MinWidth,
                MaxWidth);

            if (Math.Abs(newWidth - currentWidth) < 0.01)
                return;

            var scale = newWidth / currentWidth;

            target.ThumbnailItemWidth = newWidth;
            target.ThumbnailItemHeight *= scale;
        }
    }
}
