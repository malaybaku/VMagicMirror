using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    internal class GuideSessionTests
    {
        private static readonly GuideTrackingState NoCamera = new([]);
        private static readonly GuideTrackingState ActiveCamera =
            new(["Webcam"], WebcamEnabled: true, SelectedCamera: "Webcam");

        [TestCase(true)]
        [TestCase(false)]
        public void TourHistoryAlwaysStartsAtWelcome(bool confirmLanguage)
        {
            var guide = new GuideSession(confirmLanguage);
            if (confirmLanguage)
            {
                Assert.That(guide.Step, Is.EqualTo(GuideStep.Language));
                Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Home));
                Assert.That(guide.CanGoBack, Is.False);
                Assert.That(guide.Progress(NoCamera), Is.Null);
                guide.Advance(NoCamera);
            }

            Assert.That(guide.Step, Is.EqualTo(GuideStep.Welcome));
            Assert.That(guide.CanGoBack, Is.False);
            Assert.That(guide.Progress(NoCamera), Is.Null);

            guide.Advance(NoCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Choose));
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((1, 8)));
            Assert.That(guide.CanGoBack, Is.True);

            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Welcome));
            Assert.That(guide.CanGoBack, Is.False);
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Welcome));
        }

        [TestCase(GuideStep.File)]
        [TestCase(GuideStep.Hub)]
        [TestCase(GuideStep.Embedded)]
        public void LoadSuccessLeadsToFitThenOptionalAutoLoad(GuideStep source)
        {
            var guide = new GuideSession();
            guide.Advance(NoCamera);
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((1, 8)));
            guide.Choose(source);
            Assert.That(guide.Step, Is.EqualTo(source));
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((1, 8)));
            guide.AvatarLoaded();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Fit));
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((2, 8)));
            guide.Advance(NoCamera);
            guide.AvatarLoaded();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AutoLoad));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Home));
            guide.Back();
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(source));
        }

        [TestCase(GuideStep.File)]
        [TestCase(GuideStep.Embedded)]
        [TestCase(GuideStep.Hub)]
        public void SkippingLoadAlsoLeadsToFit(GuideStep source)
        {
            var guide = new GuideSession();
            guide.Advance(NoCamera);
            guide.Choose(source);
            guide.Advance(NoCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Fit));
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((2, 8)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanSkipEveryAction(bool camera)
        {
            var tracking = camera ? ActiveCamera : NoCamera;
            var guide = new GuideSession();
            foreach (var step in new[] { GuideStep.Welcome, GuideStep.Choose, GuideStep.Fit,
                         GuideStep.AutoLoad, GuideStep.Motion, GuideStep.Devices, GuideStep.FreeCamera,
                         GuideStep.FreeLayout, GuideStep.Window })
            {
                Assert.That(guide.Step, Is.EqualTo(step));
                guide.Advance(tracking);
            }
            if (camera)
            {
                Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
                Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
                guide.Advance(tracking);
                Assert.That(guide.Step, Is.EqualTo(GuideStep.Calibrate));
                Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
                guide.Advance(tracking);
            }
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
        }

        [TestCase(false, "Webcam")]
        [TestCase(true, "")]
        [TestCase(true, "Disconnected camera")]
        public void UnusedCameraSkipsCalibrationAndBackAllowsSelectingACamera(bool enabled, string selected)
        {
            var guide = new GuideSession();
            var tracking = ActiveCamera with { WebcamEnabled = enabled, SelectedCamera = selected };
            guide.Advance(tracking);
            guide.Advance(tracking, skipTab: true);
            guide.Advance(tracking, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));

            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));

            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
            guide.Advance(ActiveCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Calibrate));
            guide.Advance(ActiveCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
        }

        [TestCase(BodyMotionBaseMode.NoHandTracking)]
        [TestCase(BodyMotionBaseMode.GameInputLocomotion)]
        public void NonDefaultMotionCanBeKeptOrChangedWithoutAddingAStep(BodyMotionBaseMode mode)
        {
            var guide = new GuideSession();
            guide.Advance(ActiveCamera);
            guide.Advance(ActiveCamera, skipTab: true);
            guide.UpdateMotionStep(mode);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskMotion));
            Assert.That(guide.Progress(ActiveCamera), Is.Null);

            guide.Advance(ActiveCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Devices));
            Assert.That(guide.Progress(ActiveCamera), Is.EqualTo((5, 9)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskMotion));
            guide.UpdateMotionStep(BodyMotionBaseMode.Default);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
            Assert.That(guide.Progress(ActiveCamera), Is.EqualTo((4, 9)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Choose));
        }

        [TestCase(BodyMotionBaseMode.Default)]
        [TestCase(BodyMotionBaseMode.NoHandTracking)]
        [TestCase(BodyMotionBaseMode.GameInputLocomotion)]
        public void StandingIsAnOptionalDetourFromMotionToDevices(BodyMotionBaseMode mode)
        {
            var guide = new GuideSession();
            guide.Advance(ActiveCamera);
            guide.Advance(ActiveCamera, skipTab: true);
            guide.TryStanding();
            guide.UpdateMotionStep(mode);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Standing));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            Assert.That(guide.Progress(ActiveCamera), Is.EqualTo((4, 9)));

            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
            Assert.That(guide.Progress(ActiveCamera), Is.EqualTo((4, 9)));
            guide.TryStanding();
            guide.Advance(ActiveCamera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Devices));
            Assert.That(guide.Progress(ActiveCamera), Is.EqualTo((5, 9)));
        }

        [TestCase(false, false, 8)]
        [TestCase(false, true, 9)]
        [TestCase(true, false, 9)]
        [TestCase(true, true, 9)]
        public void ProgressCountsOnlyMainActions(bool camera, bool microphone, int total)
        {
            var tracking = (camera ? ActiveCamera : NoCamera) with { HasMicrophone = microphone };
            var guide = new GuideSession();
            Assert.That(guide.Progress(tracking), Is.Null);
            guide.Advance(tracking);
            for (var i = 1; i <= 8; i++)
            {
                Assert.That(guide.Progress(tracking), Is.EqualTo((i, total)));
                if (i == 1)
                {
                    guide.Choose(GuideStep.Hub);
                    Assert.That(guide.Progress(tracking), Is.EqualTo((i, total)));
                }
                guide.Advance(tracking);
            }
            if (camera) CheckFaceTrackingStep(GuideStep.Camera);
            if (microphone) CheckFaceTrackingStep(GuideStep.Microphone);
            if (camera) CheckFaceTrackingStep(GuideStep.Calibrate);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            Assert.That(guide.IsFinal, Is.False);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.None));
            Assert.That(guide.Progress(tracking), Is.Null);
            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Reminder));
            Assert.That(guide.IsFinal, Is.True);
            Assert.That(guide.Progress(tracking), Is.Null);

            void CheckFaceTrackingStep(GuideStep step)
            {
                Assert.That(guide.Step, Is.EqualTo(step));
                Assert.That(guide.Progress(tracking), Is.EqualTo((9, 9)));
                guide.Advance(tracking);
            }
        }

        [Test]
        public void MicrophoneComesBeforeCalibrationAndBackReturnsToCamera()
        {
            var tracking = ActiveCamera with { HasMicrophone = true };
            var guide = new GuideSession();
            guide.Advance(tracking);
            guide.Advance(tracking, skipTab: true);
            guide.Advance(tracking, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Microphone));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
            Assert.That(guide.Progress(tracking), Is.EqualTo((9, 9)));
            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Calibrate));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Microphone));
            Assert.That(guide.Progress(tracking), Is.EqualTo((9, 9)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));

            var disabled = tracking with { WebcamEnabled = false };
            guide.Advance(disabled);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Microphone));
            Assert.That(guide.Progress(disabled), Is.EqualTo((9, 9)));
            guide.Advance(disabled);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
        }

        [Test]
        public void MicrophoneAloneCanBeShownOrSkippedWithTheFaceTrackerTab()
        {
            var tracking = NoCamera with { HasMicrophone = true };
            var guide = new GuideSession();
            guide.Advance(tracking);
            guide.Advance(tracking, skipTab: true);
            guide.Advance(tracking, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Microphone));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
            Assert.That(guide.Progress(tracking), Is.EqualTo((9, 9)));
            Assert.That(guide.Progress(NoCamera), Is.EqualTo((9, 9)));
            guide.Advance(tracking, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
        }

        [Test]
        public void SwitchRequiresActualSettingChangeAndBackSkipsObsoleteQuestion()
        {
            var tracking = ActiveCamera with { ExternalTracking = true, HasMicrophone = true };
            var guide = ReachExternalTracker(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskTracker));
            Assert.That(guide.Progress(tracking), Is.Null);
            guide.ChooseTracker(true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.SwitchCamera));
            Assert.That(guide.Progress(tracking), Is.Null);
            tracking = tracking with { ExternalTracking = false };
            guide.SwitchedToCamera();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
            Assert.That(guide.Progress(tracking), Is.EqualTo((9, 9)));
            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Microphone));
            guide.Back();
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeepingTrackerOffersHelpWithoutCameraInstructions(bool camera)
        {
            var tracking = (camera ? ActiveCamera : NoCamera) with { ExternalTracking = true, HasMicrophone = true };
            var guide = ReachExternalTracker(tracking);
            if (camera) guide.ChooseTracker(false);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.KeepTracker));
            Assert.That(guide.Progress(tracking), Is.Null);
            guide.Advance(tracking);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            guide.Advance(tracking);
            Assert.That(guide.IsFinal, Is.True);
        }

        private static GuideSession ReachExternalTracker(GuideTrackingState tracking)
        {
            var guide = new GuideSession();
            guide.Advance(tracking);
            guide.Advance(tracking, skipTab: true);
            guide.Advance(tracking, skipTab: true);
            return guide;
        }

        [Test]
        public void EarlyExitShowsOnlyReminder()
        {
            var guide = new GuideSession();
            guide.Advance(ActiveCamera);
            guide.RequestExit();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Reminder));
            Assert.That(guide.IsFinal, Is.True);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.None));
            Assert.That(guide.Progress(ActiveCamera), Is.Null);
        }

        [Test]
        public void SkippingTabBypassesItsEntireSection()
        {
            var guide = new GuideSession();
            guide.Advance(ActiveCamera);
            guide.Advance(ActiveCamera, skipTab: true);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            guide.Advance(ActiveCamera, skipTab: true);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
            guide.Advance(ActiveCamera, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
        }
    }
}
