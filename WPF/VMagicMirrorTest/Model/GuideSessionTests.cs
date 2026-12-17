using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    internal class GuideSessionTests
    {
        [TestCase(GuideStep.File)]
        [TestCase(GuideStep.Hub)]
        [TestCase(GuideStep.Embedded)]
        public void LoadSuccessLeadsToFitThenOptionalAutoLoad(GuideStep source)
        {
            var guide = new GuideSession();
            guide.Advance(false);
            guide.Choose(source);
            Assert.That(guide.Step, Is.EqualTo(source));
            guide.AvatarLoaded();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Fit));
            guide.Advance(false);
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
            guide.Advance(false);
            guide.Choose(source);
            guide.Advance(false);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Fit));
            Assert.That(guide.Progress(false), Is.EqualTo((3, 9)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanSkipEveryAction(bool camera)
        {
            var guide = new GuideSession();
            foreach (var step in new[] { GuideStep.Welcome, GuideStep.Choose, GuideStep.Fit,
                         GuideStep.AutoLoad, GuideStep.Motion, GuideStep.Devices, GuideStep.FreeCamera,
                         GuideStep.FreeLayout, GuideStep.Window })
            {
                Assert.That(guide.Step, Is.EqualTo(step));
                guide.Advance(camera);
            }
            if (camera)
            {
                Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
                Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
                guide.Advance(camera);
                Assert.That(guide.Step, Is.EqualTo(GuideStep.Calibrate));
                Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
                guide.Advance(camera);
            }
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
        }

        [TestCase(BodyMotionBaseMode.NoHandTracking)]
        [TestCase(BodyMotionBaseMode.GameInputLocomotion)]
        public void NonDefaultMotionCanBeKeptOrChangedWithoutAddingAStep(BodyMotionBaseMode mode)
        {
            var guide = new GuideSession();
            guide.Advance(true);
            guide.Advance(true, skipTab: true);
            guide.UpdateMotionStep(mode);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskMotion));
            Assert.That(guide.Progress(true), Is.Null);

            guide.Advance(true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Devices));
            Assert.That(guide.Progress(true), Is.EqualTo((6, 11)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskMotion));
            guide.UpdateMotionStep(BodyMotionBaseMode.Default);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
            Assert.That(guide.Progress(true), Is.EqualTo((5, 11)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Choose));
        }

        [TestCase(BodyMotionBaseMode.Default)]
        [TestCase(BodyMotionBaseMode.NoHandTracking)]
        [TestCase(BodyMotionBaseMode.GameInputLocomotion)]
        public void StandingIsAnOptionalDetourFromMotionToDevices(BodyMotionBaseMode mode)
        {
            var guide = new GuideSession();
            guide.Advance(true);
            guide.Advance(true, skipTab: true);
            guide.TryStanding();
            guide.UpdateMotionStep(mode);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Standing));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            Assert.That(guide.Progress(true), Is.Null);

            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
            Assert.That(guide.Progress(true), Is.EqualTo((5, 11)));
            guide.TryStanding();
            guide.Advance(true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Devices));
            Assert.That(guide.Progress(true), Is.EqualTo((6, 11)));
        }

        [TestCase(false, 9)]
        [TestCase(true, 11)]
        public void ProgressCountsOnlyMainActions(bool camera, int total)
        {
            var guide = new GuideSession();
            Assert.That(guide.Progress(camera), Is.Null);
            guide.Advance(camera);
            for (var i = 1; i <= total; i++)
            {
                Assert.That(guide.Progress(camera), Is.EqualTo((i, total)));
                if (i == 1) guide.Choose(GuideStep.Hub);
                else guide.Advance(camera);
            }
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            Assert.That(guide.IsFinal, Is.False);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.None));
            Assert.That(guide.Progress(camera), Is.Null);
            guide.Advance(camera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Reminder));
            Assert.That(guide.IsFinal, Is.True);
            Assert.That(guide.Progress(camera), Is.Null);
        }

        [Test]
        public void SwitchRequiresActualSettingChangeAndBackSkipsObsoleteQuestion()
        {
            var guide = ReachExternalTracker(true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AskTracker));
            Assert.That(guide.Progress(true), Is.Null);
            guide.ChooseTracker(true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.SwitchCamera));
            Assert.That(guide.Progress(true), Is.Null);
            guide.SwitchedToCamera();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
            Assert.That(guide.Progress(true), Is.EqualTo((10, 11)));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Motion));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeepingTrackerOffersHelpWithoutCameraInstructions(bool camera)
        {
            var guide = ReachExternalTracker(camera);
            if (camera) guide.ChooseTracker(false);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.KeepTracker));
            Assert.That(guide.Progress(camera), Is.Null);
            guide.Advance(camera);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            guide.Advance(camera);
            Assert.That(guide.IsFinal, Is.True);
        }

        private static GuideSession ReachExternalTracker(bool camera)
        {
            var guide = new GuideSession();
            guide.Advance(camera);
            guide.Advance(camera, skipTab: true);
            guide.Advance(camera, skipTab: true, externalTracking: true);
            return guide;
        }

        [Test]
        public void EarlyExitShowsOnlyReminder()
        {
            var guide = new GuideSession();
            guide.Advance(true);
            guide.RequestExit();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Reminder));
            Assert.That(guide.IsFinal, Is.True);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.None));
            Assert.That(guide.Progress(true), Is.Null);
        }

        [Test]
        public void SkippingTabBypassesItsEntireSection()
        {
            var guide = new GuideSession();
            guide.Advance(true);
            guide.Advance(true, skipTab: true);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Streaming));
            guide.Advance(true, skipTab: true);
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.FaceTracker));
            guide.Advance(true, skipTab: true);
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Done));
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Camera));
        }
    }
}
