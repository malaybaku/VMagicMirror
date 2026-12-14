using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    internal class GuideSessionTests
    {
        [TestCase(GuideStep.File)]
        [TestCase(GuideStep.Hub)]
        [TestCase(GuideStep.Embedded)]
        public void LoadSuccessLeadsToOptionalAutoLoadThenFit(GuideStep source)
        {
            var guide = new GuideSession();
            guide.Advance(false);
            guide.Choose(source);
            Assert.That(guide.Step, Is.EqualTo(source));
            guide.AvatarLoaded();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.AutoLoad));
            guide.Advance(false);
            guide.AvatarLoaded();
            Assert.That(guide.Step, Is.EqualTo(GuideStep.Fit));
            Assert.That(guide.RequiredTab, Is.EqualTo(GuideTab.Home));
            guide.Back();
            guide.Back();
            Assert.That(guide.Step, Is.EqualTo(source));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanSkipEveryActionWithoutChangingAnySettings(bool camera)
        {
            var guide = new GuideSession();
            foreach (var step in new[] { GuideStep.Welcome, GuideStep.Choose, GuideStep.AutoLoad,
                         GuideStep.Fit, GuideStep.Motion, GuideStep.Devices, GuideStep.Window })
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
