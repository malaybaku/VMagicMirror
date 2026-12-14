using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Baku.VMagicMirrorConfig.View
{
    public partial class GuideOverlay : Canvas
    {
        private MainWindow _host = null!;
        private AvatarLoader _loader = null!;
        private DeviceListSource _devices = null!;
        private GuideSession? _session;
        private FrameworkElement? _target;
        private FrameworkElement? _secondTarget;
        private bool _waitingForTab;
        private (Size Area, Size Card, Rect Hole)? _lastLayout;

        public GuideOverlay() => InitializeComponent();

        internal void Attach(MainWindow host)
        {
            _host = host;
            _loader = ModelResolver.Instance.Resolve<AvatarLoader>();
            _devices = ModelResolver.Instance.Resolve<DeviceListSource>();
        }

        internal void Start()
        {
            Stop();
            _session = new GuideSession();
            _loader.AvatarLoaded += OnAvatarLoaded;
            _host.MainTabControl.SelectionChanged += OnTabChanged;
            _host.MainTabControl.PreviewMouseWheel += BlockScrolling;
            _host.PreviewKeyDown += OnKeyDown;
            LayoutUpdated += OnLayoutUpdated;
            Visibility = Visibility.Visible;
            ShowStep();
        }

        internal void Stop()
        {
            if (_session == null) return;
            _session = null;
            _loader.AvatarLoaded -= OnAvatarLoaded;
            _host.MainTabControl.SelectionChanged -= OnTabChanged;
            _host.MainTabControl.PreviewMouseWheel -= BlockScrolling;
            _host.PreviewKeyDown -= OnKeyDown;
            LayoutUpdated -= OnLayoutUpdated;
            Visibility = Visibility.Collapsed;
        }

        private static void BlockScrolling(object sender, MouseWheelEventArgs e) => e.Handled = true;

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Leave input in Metro dialogs and open combo boxes alone.
            if (!IsKeyboardFocusWithin && !_host.MainTabControl.IsKeyboardFocusWithin) return;
            if (_target is ComboBox { IsDropDownOpen: true } ||
                _secondTarget is ComboBox { IsDropDownOpen: true }) return;

            if (e.Key == Key.Escape)
            {
                Stop();
                e.Handled = true;
            }
            else if (e.Key == Key.Tab && (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ||
                                         _host.MainTabControl.IsKeyboardFocusWithin))
            {
                e.Handled = true;
                Forward.Focus();
            }
            else if (_host.MainTabControl.IsKeyboardFocusWithin &&
                     _target?.IsKeyboardFocusWithin != true && _secondTarget?.IsKeyboardFocusWithin != true)
            {
                e.Handled = true;
                Forward.Focus();
            }
        }

        private void OnTabChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.OriginalSource == _host.MainTabControl) ShowStep();
        }

        private void OnAvatarLoaded()
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_session?.IsLoadingStep != true || _waitingForTab) return;
                _session.AvatarLoaded();
                ShowStep();
            });
        }

        private void OnExit(object sender, RoutedEventArgs e) => Stop();

        private void OnChoose(object sender, RoutedEventArgs e)
        {
            _session?.Choose((GuideStep)((Button)sender).Tag);
            ShowStep();
        }

        private void OnBack(object sender, RoutedEventArgs e)
        {
            _session?.Back();
            ShowStep();
        }

        private void OnForward(object sender, RoutedEventArgs e)
        {
            _session?.Advance(_devices.CameraNames.Count > 0, _waitingForTab);
            ShowStep();
        }

        private void ShowStep()
        {
            if (_session is not { } guide) return;
            var step = guide.Step;
            var tab = guide.RequiredTab switch
            {
                GuideTab.Home => _host.HomeTab,
                GuideTab.Streaming => _host.StreamingTab,
                GuideTab.FaceTracker => _host.FaceTrackerTab,
                _ => null,
            };
            _waitingForTab = tab != null && _host.MainTabControl.SelectedItem != tab;
            _target = _waitingForTab ? tab!.Header as FrameworkElement : step switch
            {
                GuideStep.File => _host.Home.GuideFile,
                GuideStep.Hub => _host.Home.GuideHub,
                GuideStep.Embedded => _host.Home.GuideEmbedded,
                GuideStep.AutoLoad => _host.Home.GuideAutoLoad,
                GuideStep.Fit => _host.Home.GuideFit,
                GuideStep.Motion => _host.Streaming.GuideMotion,
                GuideStep.Devices => _host.Streaming.GuideDevices,
                GuideStep.Window => _host.Streaming.GuideTransparency,
                GuideStep.Camera => _host.FaceTracker.GuideEnableCamera,
                GuideStep.Calibrate => _host.FaceTracker.GuideCalibrate,
                _ => null,
            };
            _secondTarget = !_waitingForTab && step == GuideStep.Camera ? _host.FaceTracker.GuideCamera : null;

            Heading.Text = LocalizedString.GetString(step switch
            {
                GuideStep.Welcome => "Guide_Welcome",
                GuideStep.Done => "Guide_Menu",
                _ => "TopBar_" + guide.RequiredTab,
            });
            Message.Text = _waitingForTab
                ? string.Format(LocalizedString.GetString("Guide_OpenTab"), Heading.Text)
                : LocalizedString.GetString(step switch
                {
                    GuideStep.Welcome => "Guide_Intro",
                    _ when guide.IsLoadingStep => "Guide_Load",
                    _ => "Guide_" + step,
                });
            Choices.Visibility = !_waitingForTab && step == GuideStep.Choose ? Visibility.Visible : Visibility.Collapsed;
            Embedded.Visibility = _loader.EmbeddedAvatars.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Back.Visibility = guide.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
            Forward.Visibility = step == GuideStep.Done ? Visibility.Collapsed : Visibility.Visible;
            Forward.Content = LocalizedString.GetString(_waitingForTab || guide.IsLoadingStep || step == GuideStep.Choose
                ? "Guide_Skip" : "Guide_Next");

            _lastLayout = null;
            // Dragablz attaches the new content after SelectionChanged.
            Dispatcher.InvokeAsync(() =>
            {
                if (_session != guide || guide.Step != step) return;
                if (!_waitingForTab) _target?.BringIntoView();
                if (step == GuideStep.Done) Exit.Focus();
                else Forward.Focus();
            }, DispatcherPriority.Loaded);
        }

        private Rect Bounds(FrameworkElement? element)
        {
            if (element?.IsVisible != true || !_host.IsAncestorOf(element)) return Rect.Empty;
            if (_waitingForTab)
            {
                // The header text may be much narrower than the actual clickable tab.
                for (DependencyObject? parent = element; parent != null; parent = VisualTreeHelper.GetParent(parent))
                {
                    if (parent is Dragablz.DragablzItem item)
                    {
                        element = item;
                        break;
                    }
                }
            }
            return element.TransformToVisual(this).TransformBounds(new Rect(element.RenderSize));
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (!IsVisible || ActualWidth < Card.Width || Card.ActualHeight == 0) return;
            var hole = Bounds(_target);
            hole.Union(Bounds(_secondTarget));
            if (!hole.IsEmpty)
            {
                if (_waitingForTab) hole.Inflate(-2, -2);
                else hole.Inflate(4, 4);
                hole.Intersect(new Rect(RenderSize));
            }

            // Setting Canvas coordinates triggers another layout pass.
            var layout = (RenderSize, Card.RenderSize, hole);
            if (_lastLayout == layout) return;
            _lastLayout = layout;

            var area = new RectangleGeometry(new Rect(RenderSize));
            if (hole.IsEmpty)
            {
                Mask.Data = area;
                Ring.Data = Pointer.Data = null;
                Canvas.SetLeft(Card, (ActualWidth - Card.ActualWidth) / 2);
                Canvas.SetTop(Card, (ActualHeight - Card.ActualHeight) / 2);
                return;
            }

            var cutout = new RectangleGeometry(hole, 6, 6);
            Mask.Data = new CombinedGeometry(GeometryCombineMode.Exclude, area, cutout);
            Ring.Data = cutout;
            var center = hole.Left + hole.Width / 2;
            var margin = Math.Min(16, (ActualWidth - Card.ActualWidth) / 2);
            var left = Math.Clamp(center - Card.ActualWidth / 2, margin, ActualWidth - Card.ActualWidth - margin);
            var below = ActualHeight - hole.Bottom >= hole.Top;
            var edge = below ? hole.Bottom + 16 : hole.Top - 16;
            Canvas.SetLeft(Card, left);
            Canvas.SetTop(Card, Math.Clamp(below ? edge : edge - Card.ActualHeight, 0,
                Math.Max(0, ActualHeight - Card.ActualHeight)));
            var arrow = new StreamGeometry();
            using (var context = arrow.Open())
            {
                context.BeginFigure(new Point(center - 10, edge), true, true);
                context.LineTo(new Point(center, edge + (below ? -10 : 10)), true, false);
                context.LineTo(new Point(center + 10, edge), true, false);
            }
            Pointer.Data = arrow;
        }
    }
}
