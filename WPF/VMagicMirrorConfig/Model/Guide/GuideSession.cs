using System.Collections.Generic;
using System.Linq;

namespace Baku.VMagicMirrorConfig
{
    internal enum GuideStep
    {
        Welcome, Choose, File, Embedded, Hub, Fit, AutoLoad,
        AskMotion, Motion, Standing, Devices, FreeCamera, FreeLayout, Window, AskTracker, SwitchCamera, KeepTracker,
        Camera, Calibrate, Done, Reminder,
    }

    internal enum GuideTab { None, Home, Streaming, FaceTracker }

    internal readonly record struct GuideTrackingState(
        IReadOnlyCollection<string> Cameras,
        bool ExternalTracking = false,
        bool WebcamEnabled = false,
        string SelectedCamera = "")
    {
        public bool HasCamera => Cameras.Count > 0;
        public bool CanCalibrate => !ExternalTracking && WebcamEnabled &&
            !string.IsNullOrWhiteSpace(SelectedCamera) && Cameras.Contains(SelectedCamera);
    }

    // A session is discarded on exit. The overlay handles changes to app settings.
    internal sealed class GuideSession
    {
        private readonly Stack<GuideStep> _history = new();
        public GuideStep Step { get; private set; } = GuideStep.Welcome;
        public bool CanGoBack => _history.Count > 0;
        public bool IsLoadingStep => Step is GuideStep.File or GuideStep.Hub or GuideStep.Embedded;
        public bool IsFinal => Step == GuideStep.Reminder;

        // Count the main actions only. Skipping a section jumps to the next action's number.
        public (int Current, int Total)? Progress(bool hasCamera)
        {
            const int totalWithoutCamera = 8;
            const int totalWithCamera = 10;
            var current = Step switch
            {
                GuideStep.Choose or GuideStep.File or GuideStep.Embedded or GuideStep.Hub => 1,
                GuideStep.Fit => 2,
                GuideStep.AutoLoad => 3,
                GuideStep.Motion or GuideStep.Standing => 4,
                GuideStep.Devices => 5,
                GuideStep.FreeCamera => 6,
                GuideStep.FreeLayout => 7,
                GuideStep.Window => totalWithoutCamera,
                GuideStep.Camera => 9,
                GuideStep.Calibrate => totalWithCamera,
                _ => 0,
            };
            var total = hasCamera || current > totalWithoutCamera ? totalWithCamera : totalWithoutCamera;
            return current == 0 ? null : (current, total);
        }

        public GuideTab RequiredTab => Step switch
        {
            GuideStep.Welcome or GuideStep.Done or GuideStep.Reminder => GuideTab.None,
            GuideStep.AskMotion or GuideStep.Motion or GuideStep.Standing or GuideStep.Devices
                or GuideStep.FreeCamera or GuideStep.FreeLayout or GuideStep.Window => GuideTab.Streaming,
            GuideStep.AskTracker or GuideStep.SwitchCamera or GuideStep.KeepTracker
                or GuideStep.Camera or GuideStep.Calibrate => GuideTab.FaceTracker,
            _ => GuideTab.Home,
        };

        public void Back()
        {
            if (_history.TryPop(out var previous)) Step = previous;
        }

        public void Choose(GuideStep source)
        {
            if (Step == GuideStep.Choose && source is GuideStep.File or GuideStep.Hub or GuideStep.Embedded)
            {
                Move(source);
            }
        }

        public void AvatarLoaded()
        {
            if (IsLoadingStep) Move(GuideStep.Fit);
        }

        public void RequestExit() => Step = GuideStep.Reminder;

        // Use the current setting also when navigating back. Switching to Default
        // replaces the question so it won't reappear in the history.
        public void UpdateMotionStep(BodyMotionBaseMode mode)
        {
            if (Step is GuideStep.Motion or GuideStep.AskMotion)
                Step = mode == BodyMotionBaseMode.Default ? GuideStep.Motion : GuideStep.AskMotion;
        }

        public void TryStanding()
        {
            if (Step == GuideStep.Motion) Move(GuideStep.Standing);
        }

        public void ChooseTracker(bool useCamera)
        {
            if (Step == GuideStep.AskTracker)
                Move(useCamera ? GuideStep.SwitchCamera : GuideStep.KeepTracker);
        }

        public void SwitchedToCamera()
        {
            if (Step != GuideStep.SwitchCamera) return;
            // Back should not ask to switch again once the actual setting has changed.
            _history.Pop();
            Step = GuideStep.Camera;
        }

        public void Advance(GuideTrackingState tracking, bool skipTab = false)
        {
            if (IsFinal) return;
            if (Step == GuideStep.Done)
            {
                RequestExit();
                return;
            }

            var afterStreaming = tracking.ExternalTracking
                ? (tracking.HasCamera ? GuideStep.AskTracker : GuideStep.KeepTracker)
                : (tracking.HasCamera ? GuideStep.Camera : GuideStep.Done);
            if (skipTab)
            {
                Move(RequiredTab switch
                {
                    GuideTab.Home => GuideStep.Motion,
                    GuideTab.Streaming => afterStreaming,
                    _ => GuideStep.Done,
                });
                return;
            }

            Move(Step switch
            {
                GuideStep.Welcome => GuideStep.Choose,
                GuideStep.Choose or GuideStep.File or GuideStep.Hub or GuideStep.Embedded => GuideStep.Fit,
                GuideStep.Fit => GuideStep.AutoLoad,
                GuideStep.AutoLoad => GuideStep.Motion,
                GuideStep.AskMotion or GuideStep.Motion or GuideStep.Standing => GuideStep.Devices,
                GuideStep.Devices => GuideStep.FreeCamera,
                GuideStep.FreeCamera => GuideStep.FreeLayout,
                GuideStep.FreeLayout => GuideStep.Window,
                GuideStep.Window => afterStreaming,
                GuideStep.Camera => tracking.CanCalibrate ? GuideStep.Calibrate : GuideStep.Done,
                _ => GuideStep.Done,
            });
        }

        private void Move(GuideStep next)
        {
            if (Step == next) return;
            _history.Push(Step);
            Step = next;
        }
    }
}
