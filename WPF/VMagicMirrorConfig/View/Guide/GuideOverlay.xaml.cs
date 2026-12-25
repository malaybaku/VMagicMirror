using System;
using System.ComponentModel;
using System.Linq;
using Baku.VMagicMirrorConfig.ViewModel;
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
        private FaceTrackerViewModel _tracker = null!;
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
            _tracker = (FaceTrackerViewModel)host.FaceTracker.DataContext;
            TrackerLink.Command = _tracker.OpenInstructionUrlCommand;
            GuideHelpLink.Command = host.HelpCommands.OpenManualUrlCommand;
        }

        internal void Start(bool confirmLanguage)
        {
            if (_session != null) return;
            _session = new GuideSession(confirmLanguage);
            if (confirmLanguage)
            {
                // The user may have switched tabs during startup.
                _host.MainTabControl.SelectedItem = _host.HomeTab;
                LanguageSelector.Instance.LanguageChanged += UpdateLanguagePrompt;
            }
            _loader.AvatarLoaded += OnAvatarLoaded;
            _tracker.EnableExternalTracking.PropertyChanged += OnTrackingChanged;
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
            LanguageSelector.Instance.LanguageChanged -= UpdateLanguagePrompt;
            _loader.AvatarLoaded -= OnAvatarLoaded;
            _tracker.EnableExternalTracking.PropertyChanged -= OnTrackingChanged;
            _host.HelpButton.IsEnabled = true;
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

            if (_session?.Step == GuideStep.Language && Forward.IsKeyboardFocused && e.Key == Key.Tab)
            {
                e.Handled = true;
                _host.Home.GuideLanguage.Focus();
                return;
            }

            // Users may press Space or Enter to try the avatar's keyboard reactions.
            if (Forward.IsKeyboardFocused && !_waitingForTab &&
                _session?.Step is GuideStep.Motion or GuideStep.Standing &&
                e.Key is Key.Space or Key.Enter)
            {
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Tab && (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ||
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

        private void OnExit(object sender, RoutedEventArgs e)
        {
            if (_session == null || _session.IsFinal) return;
            if (_session.Step == GuideStep.Welcome)
            {
                Stop();
                return;
            }
            _session.RequestExit();
            ShowStep();
        }

        private void OnUseDefaultMotion(object sender, RoutedEventArgs e)
        {
            SetDefaultMotion();
            ShowStep();
        }

        private void SetDefaultMotion()
        {
            var motion = _host.Streaming.GuideMotionSettings;
            motion.BodyMotionMode = motion.BodyMotionAvailableModes.First(m => m.Mode == BodyMotionBaseMode.Default);
        }

        private void OnTryStanding(object sender, RoutedEventArgs e)
        {
            _session?.TryStanding();
            ShowStep();
        }

        private void OnChooseTracker(object sender, RoutedEventArgs e)
        {
            _session?.ChooseTracker(sender == UseCamera);
            ShowStep();
        }

        private void OnTrackingChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_session?.Step != GuideStep.SwitchCamera || _tracker.EnableExternalTracking.Value) return;
            _session.SwitchedToCamera();
            ShowStep();
        }

        private void OnChoose(object sender, RoutedEventArgs e)
        {
            _session?.Choose((GuideStep)((Button)sender).Tag);
            ShowStep();
        }

        private void OnBack(object sender, RoutedEventArgs e)
        {
            if (_session?.Step == GuideStep.Standing) SetDefaultMotion();
            _session?.Back();
            ShowStep();
        }

        private void OnForward(object sender, RoutedEventArgs e)
        {
            if (_session?.IsFinal == true)
            {
                Stop();
                return;
            }
            if (_session?.Step == GuideStep.Standing) SetDefaultMotion();
            if (!_waitingForTab)
            {
                // Only Next ends editing. Back and early exit leave the current mode alone.
                switch (_session?.Step)
                {
                    case GuideStep.FreeCamera:
                        _host.Streaming.GuideCameraSettings.EnableFreeCameraMode.Value = false;
                        break;
                    case GuideStep.FreeLayout:
                        _host.Streaming.GuideLayoutSettings.EnableDeviceFreeLayout.Value = false;
                        break;
                }
            }
            _session?.Advance(GetTrackingState(), _waitingForTab);
            ShowStep();
        }

        private GuideTrackingState GetTrackingState() => new(
            _tracker.WebCameraNames,
            _tracker.EnableExternalTracking.Value,
            _tracker.EnableWebCamera.Value,
            _tracker.WebCameraDeviceName.Value,
            HasMicrophone: _tracker.MicrophoneNames.Count > 0);

        private void UpdateLanguagePrompt()
        {
            // Refresh just the text so keyboard selection keeps focus in the combo box.
            if (_session?.Step != GuideStep.Language) return;
            Heading.Text = WithEnglish("Guide_Title_Language", " / ");
            Message.Text = WithEnglish("Guide_Language", "\n\n");

            static string WithEnglish(string key, string separator)
            {
                var text = LocalizedString.GetString(key);
                var english = LanguageSelector.Instance.GetEnglishString(key);
                // External dictionaries may also fall back to English for this key.
                return text == english ? text : text + separator + english;
            }
        }

        private void ShowStep()
        {
            if (_session is not { } guide) return;
            if (_host.Streaming.GuideMotionSettings.BodyMotionMode is { } motion)
                guide.UpdateMotionStep(motion.Mode);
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
                GuideStep.Language => _host.Home.GuideLanguage,
                GuideStep.File => _host.Home.GuideFile,
                GuideStep.Hub => _host.Home.GuideHub,
                GuideStep.Embedded => _host.Home.GuideEmbedded,
                GuideStep.AutoLoad => _host.Home.GuideAutoLoad,
                GuideStep.Fit => _host.Home.GuideFit,
                GuideStep.Motion => _host.Streaming.GuideMotion,
                GuideStep.Standing => _host.Streaming.GuideBodyMotion,
                GuideStep.Devices => _host.Streaming.GuideDevices,
                GuideStep.FreeCamera => _host.Streaming.GuideFreeCamera,
                GuideStep.FreeLayout => _host.Streaming.GuideFreeLayout,
                GuideStep.Window => _host.Streaming.GuideTransparency,
                GuideStep.SwitchCamera => _host.FaceTracker.GuideSwitchCamera,
                GuideStep.Camera => _host.FaceTracker.GuideEnableCamera,
                GuideStep.Microphone => _host.FaceTracker.GuideEnableMicrophone,
                GuideStep.Calibrate => _host.FaceTracker.GuideCalibrate,
                _ => null,
            };
            _secondTarget = _waitingForTab ? null : step switch
            {
                GuideStep.Camera => _host.FaceTracker.GuideCamera,
                GuideStep.Microphone => _host.FaceTracker.GuideMicrophone,
                _ => null,
            };

            if (step == GuideStep.Language)
            {
                UpdateLanguagePrompt();
            }
            else
            {
                Heading.Text = LocalizedString.GetString(step == GuideStep.Welcome ? "Guide_Welcome" : "Guide_Title_" + step);
                Message.Text = _waitingForTab
                    ? string.Format(LocalizedString.GetString("Guide_OpenTab"),
                        LocalizedString.GetString("TopBar_" + guide.RequiredTab))
                    : LocalizedString.GetString(step switch
                    {
                        GuideStep.Welcome => "Guide_Intro",
                        _ when guide.IsLoadingStep => "Guide_Load_" + step,
                        _ => "Guide_" + step,
                    });
            }
            GuideHelp.Visibility = step == GuideStep.Done ? Visibility.Visible : Visibility.Collapsed;

            _host.HelpButton.IsEnabled = !guide.IsFinal;
            var confirmOnly = guide.IsFinal || step == GuideStep.Language;
            Exit.Visibility = confirmOnly ? Visibility.Collapsed : Visibility.Visible;
            Choices.Visibility = !_waitingForTab && step == GuideStep.Choose ? Visibility.Visible : Visibility.Collapsed;
            StandingHint.Visibility = !_waitingForTab && step == GuideStep.Motion ? Visibility.Visible : Visibility.Collapsed;
            var askMotion = !_waitingForTab && step == GuideStep.AskMotion;
            MotionChoices.Visibility = askMotion ? Visibility.Visible : Visibility.Collapsed;
            Forward.Visibility = askMotion ? Visibility.Collapsed : Visibility.Visible;
            TrackerChoices.Visibility = !_waitingForTab && step == GuideStep.AskTracker ? Visibility.Visible : Visibility.Collapsed;
            TrackerHelp.Visibility = !_waitingForTab && step == GuideStep.KeepTracker ? Visibility.Visible : Visibility.Collapsed;
            Embedded.Visibility = _loader.EmbeddedAvatars.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Back.Visibility = guide.CanGoBack && !guide.IsFinal ? Visibility.Visible : Visibility.Collapsed;
            var skip = _waitingForTab || guide.IsLoadingStep ||
                step is GuideStep.Choose or GuideStep.AskTracker or GuideStep.SwitchCamera;
            Forward.Content = confirmOnly ? "OK" : LocalizedString.GetString(skip ? "Guide_Skip" : "Guide_Next");
            Progress.Visibility = Visibility.Collapsed;
            if (guide.Progress(GetTrackingState()) is { } progress)
            {
                Progress.Visibility = Visibility.Visible;
                Counter.Text = $"{progress.Current}/{progress.Total}";
                ProgressBar.Maximum = progress.Total;
                ProgressBar.Value = progress.Current;
            }

            _lastLayout = null;
            // Dragablz attaches the new content after SelectionChanged.
            Dispatcher.InvokeAsync(() =>
            {
                if (_session != guide || guide.Step != step) return;
                if (!_waitingForTab) _target?.BringIntoView();
                if (askMotion) KeepMotion.Focus();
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

            // The Help button sits above this canvas, in the title bar. Point at it without
            // opening an input hole in the tab strip below it.
            var pointToHelp = _session?.IsFinal == true;
            if (pointToHelp)
            {
                var help = Bounds(_host.HelpButton);
                if (!help.IsEmpty) hole = new Rect(help.Left, 0, help.Width, 0);
            }

            // Setting Canvas coordinates triggers another layout pass.
            var layout = (RenderSize, Card.RenderSize, hole);
            if (_lastLayout == layout) return;
            _lastLayout = layout;

            var area = new RectangleGeometry(new Rect(RenderSize));
            if (hole.IsEmpty)
            {
                Mask.Data = area;
                Ring.Data = null;
                PlaceCard((ActualWidth - Card.ActualWidth) / 2, (ActualHeight - Card.ActualHeight) / 2);
                return;
            }

            var cutout = new RectangleGeometry(hole, 6, 6);
            Mask.Data = pointToHelp ? area : new CombinedGeometry(GeometryCombineMode.Exclude, area, cutout);
            Ring.Data = pointToHelp ? null : cutout;
            var center = hole.Left + hole.Width / 2;
            var margin = Math.Min(16, (ActualWidth - Card.ActualWidth) / 2);
            var left = Math.Clamp(center - Card.ActualWidth / 2, margin, ActualWidth - Card.ActualWidth - margin);
            var below = ActualHeight - hole.Bottom >= hole.Top;
            var edge = below ? hole.Bottom + 16 : hole.Top - 16;
            var top = Math.Clamp(below ? edge : edge - Card.ActualHeight, 0,
                Math.Max(0, ActualHeight - Card.ActualHeight));
            var arrow = new StreamGeometry();
            using (var context = arrow.Open())
            {
                context.BeginFigure(new Point(center - 10, edge), true, true);
                context.LineTo(new Point(center, edge + (below ? -10 : 10)), true, false);
                context.LineTo(new Point(center + 10, edge), true, false);
            }
            PlaceCard(left, top, arrow);
        }

        private void PlaceCard(double left, double top, Geometry? pointer = null)
        {
            Canvas.SetLeft(Card, left);
            Canvas.SetTop(Card, top);
            Pointer.Data = pointer;

            // Draw one contour so the base of the pointer has no dividing line.
            var radius = Card.CornerRadius.TopLeft;
            var body = new RectangleGeometry(new Rect(new Point(left, top), Card.RenderSize), radius, radius);
            Outline.Data = pointer == null ? body : Geometry.Combine(body, pointer, GeometryCombineMode.Union, null);
        }
    }
}
