
using Prism.Ioc;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using UnityCommander.Controls;
using UnityCommander.Diagnostics.Tracing;
using UnityCommander.Modules.FilePanel.Services;

namespace UnityCommander.Modules.FilePanel.Behaviors
{
    public static class ScrollBehavior
    {
        public static readonly DependencyProperty EnableProperty =
            DependencyProperty.RegisterAttached(
                "Enable",
                typeof(bool),
                typeof(ScrollBehavior),
                new PropertyMetadata(false, OnEnableChanged));

        public static void SetEnable(DependencyObject obj, bool value)
            => obj.SetValue(EnableProperty, value);

        public static readonly DependencyProperty ViewportTargetProperty =
            DependencyProperty.RegisterAttached(
                "ViewportTarget",
                typeof(object),
                typeof(ScrollBehavior),
                new PropertyMetadata(null));

        public static void SetViewportTarget(
            DependencyObject obj,
            IViewportHost value)
            => obj.SetValue(ViewportTargetProperty, value);

        public static IViewportHost GetViewportTarget(DependencyObject obj)
            => (IViewportHost)obj.GetValue(ViewportTargetProperty);

        private static readonly DependencyProperty StateProperty =
            DependencyProperty.RegisterAttached(
                "State",
                typeof(ScrollBehaviorState),
                typeof(ScrollBehavior),
                new PropertyMetadata(null));

        private sealed class ScrollBehaviorState
        {
            public ScrollViewer ScrollViewer { get; set; }

            public VirtualizingWrapPanel WrapPanel { get; set; }

            public IViewportHost Target { get; set; }

            public RoutedEventHandler LoadedHandler { get; set; }

            public RoutedEventHandler UnloadedHandler { get; set; }

            public ScrollChangedEventHandler ScrollChangedHandler { get; set; }

            public Action<int, int> VisibleRangeChangedHandler { get; set; }

            public void Detach()
            {
                if (ScrollViewer != null && ScrollChangedHandler != null)
                    ScrollViewer.ScrollChanged -= ScrollChangedHandler;

                if (WrapPanel != null && VisibleRangeChangedHandler != null)
                    WrapPanel.VisibleRangeChanged -= VisibleRangeChangedHandler;

                ScrollViewer = null;
                WrapPanel = null;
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
                var state = new ScrollBehaviorState();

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
                if (listView.GetValue(StateProperty) is not ScrollBehaviorState state)
                    return;

                listView.Loaded -= state.LoadedHandler;
                listView.Unloaded -= state.UnloadedHandler;

                state.Detach();

                listView.ClearValue(StateProperty);
            }
        }

        private static void Attach(
            ListView listView,
            ScrollBehaviorState state)
        {
            state.Detach();

            listView.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    if (!listView.IsLoaded)
                        return;

                    var scrollViewer = GetScrollViewer(listView);
                    var target = GetViewportTarget(listView);

                    if (scrollViewer == null || target == null)
                        return;

                    state.ScrollViewer = scrollViewer;
                    state.Target = target;

                    var wrapPanel =
                        FindVisualChild<VirtualizingWrapPanel>(listView);

                    if (wrapPanel != null)
                    {
                        state.WrapPanel = wrapPanel;

                        state.VisibleRangeChangedHandler = (start, end) =>
                        {
                            if (ReferenceEquals(
                                GetViewportTarget(listView),
                                state.Target))
                            {
                                state.Target.Mapper.UpdateRange(start, end);
                            }
                        };

                        wrapPanel.VisibleRangeChanged +=
                            state.VisibleRangeChangedHandler;

                        // Передаем уже вычисленный диапазон.
                        state.Target.Mapper.UpdateRange(
                            wrapPanel.FirstVisibleIndex,
                            wrapPanel.LastVisibleIndex + 1);
                    }
                    else
                    {
                        // Обычный ListView: прежняя логика.
                        state.ScrollChangedHandler = (_, _) =>
                        {
                            if (!ReferenceEquals(
                                GetViewportTarget(listView),
                                state.Target))
                            {
                                return;
                            }

                            state.Target.Mapper.Update(
                                scrollViewer.VerticalOffset,
                                scrollViewer.ViewportHeight);
                        };

                        scrollViewer.ScrollChanged +=
                            state.ScrollChangedHandler;

                        state.Target.Mapper.Update(
                            scrollViewer.VerticalOffset,
                            scrollViewer.ViewportHeight);
                    }
                }),
                DispatcherPriority.Loaded);
        }

        private static T FindVisualChild<T>(DependencyObject parent)
            where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    return result;

                var descendant = FindVisualChild<T>(child);

                if (descendant != null)
                    return descendant;
            }

            return null;
        }

        public static ScrollViewer GetScrollViewer(DependencyObject obj)
        {
            if (obj is ScrollViewer scrollViewer)
                return scrollViewer;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var child = VisualTreeHelper.GetChild(obj, i);

                var result = GetScrollViewer(child);

                if (result != null)
                    return result;
            }

            return null;
        }

        public static event Action<int, int> ScrollChanged;

        public static void InitializeIDiagnostic(IDiagnosticTrace diagnostic)
        {
        }
    }
}
