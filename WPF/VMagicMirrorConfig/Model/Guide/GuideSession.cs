using System.Collections.Generic;
using System.Linq;

namespace Baku.VMagicMirrorConfig
{
    internal enum GuideStep
    {
        Language, Welcome, Choose, File, Embedded, Hub, Fit, AutoLoad,
        AskMotion, Motion, Standing, Devices, FreeCamera, FreeLayout, Window, AskTracker, SwitchCamera, KeepTracker,
        Camera, Microphone, Calibrate, Done, Reminder,
    }

    internal enum GuideTab { None, Home, Streaming, FaceTracker }

    internal readonly record struct GuideTrackingState(
        IReadOnlyCollection<string> Cameras,
        bool ExternalTracking = false,
        bool WebcamEnabled = false,
        string SelectedCamera = "",
        bool HasMicrophone = false)
    {
        public bool HasCamera => Cameras.Count > 0;
        public bool CanCalibrate => !ExternalTracking && WebcamEnabled &&
            !string.IsNullOrWhiteSpace(SelectedCamera) && Cameras.Contains(SelectedCamera);
    }

    // A session is discarded on exit. The overlay handles changes to app settings.
    internal sealed class GuideSession
    {
        private readonly Stack<GuideStep> _history = new();

        public GuideSession(bool confirmLanguage = false)
        {
            Step = confirmLanguage ? GuideStep.Language : GuideStep.Welcome;
        }

        public GuideStep Step { get; private set; }
        public bool CanGoBack => _history.Count > 0;
        public bool IsLoadingStep => Step is GuideStep.File or GuideStep.Hub or GuideStep.Embedded;
        public bool IsFinal => Step == GuideStep.Reminder;

        // Count the main actions only. Skipping a section jumps to the next action's number.
        public (int Current, int Total)? Progress(GuideTrackingState tracking)
        {
            const int baseTotal = 8;
            const int faceTracking = baseTotal + 1;
            var current = Step switch
            {
                GuideStep.Choose or GuideStep.File or GuideStep.Embedded or GuideStep.Hub => 1,
                GuideStep.Fit => 2,
                GuideStep.AutoLoad => 3,
                GuideStep.Motion or GuideStep.Standing => 4,
                GuideStep.Devices => 5,
                GuideStep.FreeCamera => 6,
                GuideStep.FreeLayout => 7,
                GuideStep.Window => baseTotal,
                GuideStep.Camera or GuideStep.Microphone or GuideStep.Calibrate => faceTracking,
                _ => 0,
            };
            if (current == 0) return null;

            // Keep the last step at 9/9 even if the device is unplugged during setup.
            var includesFaceTracking = current == faceTracking || tracking.HasCamera ||
                (tracking.HasMicrophone && !tracking.ExternalTracking);
            return (current, includesFaceTracking ? faceTracking : baseTotal);
        }

        public GuideTab RequiredTab => Step switch
        {
            GuideStep.Welcome or GuideStep.Done or GuideStep.Reminder => GuideTab.None,
            GuideStep.AskMotion or GuideStep.Motion or GuideStep.Standing or GuideStep.Devices
                or GuideStep.FreeCamera or GuideStep.FreeLayout or GuideStep.Window => GuideTab.Streaming,
            GuideStep.AskTracker or GuideStep.SwitchCamera or GuideStep.KeepTracker
                or GuideStep.Camera or GuideStep.Microphone or GuideStep.Calibrate => GuideTab.FaceTracker,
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
            if (Step == GuideStep.Language)
            {
                // The tour's navigation history starts at Welcome.
                Step = GuideStep.Welcome;
                return;
            }
            if (Step == GuideStep.Done)
            {
                RequestExit();
                return;
            }

            var afterStreaming = tracking switch
            {
                { ExternalTracking: true } => tracking.HasCamera ? GuideStep.AskTracker : GuideStep.KeepTracker,
                { HasCamera: true } => GuideStep.Camera,
                { HasMicrophone: true } => GuideStep.Microphone,
                _ => GuideStep.Done,
            };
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
                GuideStep.Camera when tracking.HasMicrophone && !tracking.ExternalTracking => GuideStep.Microphone,
                GuideStep.Camera or GuideStep.Microphone when tracking.CanCalibrate => GuideStep.Calibrate,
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
