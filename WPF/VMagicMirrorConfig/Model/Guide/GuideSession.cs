using System.Collections.Generic;

namespace Baku.VMagicMirrorConfig
{
    internal enum GuideStep
    {
        Welcome, Choose, File, Hub, Embedded, AutoLoad, Fit,
        Motion, Devices, Window, Camera, Calibrate, Done,
    }

    internal enum GuideTab { None, Home, Streaming, FaceTracker }

    // A session is discarded on exit. Only the controls themselves change app settings.
    internal sealed class GuideSession
    {
        private readonly Stack<GuideStep> _history = new();
        public GuideStep Step { get; private set; } = GuideStep.Welcome;
        public bool CanGoBack => _history.Count > 0;
        public bool IsLoadingStep => Step is GuideStep.File or GuideStep.Hub or GuideStep.Embedded;

        public GuideTab RequiredTab => Step switch
        {
            GuideStep.Welcome or GuideStep.Done => GuideTab.None,
            GuideStep.Motion or GuideStep.Devices or GuideStep.Window => GuideTab.Streaming,
            GuideStep.Camera or GuideStep.Calibrate => GuideTab.FaceTracker,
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
            if (IsLoadingStep) Move(GuideStep.AutoLoad);
        }

        public void Advance(bool hasCamera, bool skipTab = false)
        {
            var afterStreaming = hasCamera ? GuideStep.Camera : GuideStep.Done;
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
                GuideStep.Choose or GuideStep.File or GuideStep.Hub or GuideStep.Embedded => GuideStep.AutoLoad,
                GuideStep.AutoLoad => GuideStep.Fit,
                GuideStep.Fit => GuideStep.Motion,
                GuideStep.Motion => GuideStep.Devices,
                GuideStep.Devices => GuideStep.Window,
                GuideStep.Window => afterStreaming,
                GuideStep.Camera => GuideStep.Calibrate,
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
