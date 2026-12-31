using System.IO;
using System.Threading;
using System.Xml.Linq;
using NUnit.Framework;

namespace Baku.VMagicMirror.Tests
{
    public class StartupAvatarLoadTests
    {
        [TestCase("true", "true", false, "avatar.vrm", "sample", "avatar.vrm", null)]
        [TestCase("true", "true", true, "avatar.mouv", null, "avatar.mouv", null)]
        [TestCase("true", "true", false, "", "sample", "", "sample")]
        [TestCase("true", "true", true, null, null, null, null)]
        [TestCase("true", "false", true, "avatar.vrm", "sample", null, null)]
        [TestCase("false", "true", true, "avatar.vrm", "sample", null, null)]
        [TestCase("true", "invalid", true, "avatar.vrm", "sample", null, null)]
        public void AutoLoadMatchesTheControlPanel(string internalSave, string autoLoad, bool transparent,
            string path, string id, string expectedPath, string expectedId)
        {
            var settings = new DirectSettingFileReader(new XDocument(new XElement("SaveData",
                new XElement("WindowSetting", new XElement("IsTransparent", transparent)),
                new XElement("IsInternalSaveFile", internalSave),
                new XElement("AutoLoadLastLoadedVrm", autoLoad),
                path == null ? null : new XElement("LastLoadedVrmFilePath", path),
                id == null ? null : new XElement("LastLoadedEmbeddedAvatarId", id),
                new XElement("LastLoadedVRoidModelId", "hub"))));
            Assert.That(settings.TransparentBackground, Is.EqualTo(transparent));
            Assert.That(settings.AutoLoadFilePath, Is.EqualTo(expectedPath));
            Assert.That(settings.AutoLoadEmbeddedAvatarId, Is.EqualTo(expectedId));
        }

        [Test]
        public void StartupEndDoesNotCancelAnAcceptedImport()
        {
            var avatar = new EmbeddedAvatar();
            using var load = new StartupAvatarLoad(null, avatar, CancellationToken.None);
            Assert.That(load.Requested.IsCompleted, Is.False);
            Assert.That(load.TryAccept(null, avatar), Is.True);
            load.Cancel();
            Assert.That(load.Requested.IsCompleted, Is.True);
            Assert.That(load.Requested.Result, Is.True);
            Assert.That(load.Token.IsCancellationRequested, Is.False);
            Assert.That(load.TryAccept(null, avatar), Is.False);
        }

        [Test]
        public void ShutdownCancelsEvenAnAcceptedImport()
        {
            var avatar = new EmbeddedAvatar();
            using var lifetime = new CancellationTokenSource();
            using var load = new StartupAvatarLoad(null, avatar, lifetime.Token);
            Assert.That(load.TryAccept(null, avatar), Is.True);
            lifetime.Cancel();
            Assert.That(load.Token.IsCancellationRequested, Is.True);
        }

        [Test]
        public void DifferentModelCancelsImportAndCannotBeReused()
        {
            var avatar = new EmbeddedAvatar();
            using var load = new StartupAvatarLoad(null, avatar, CancellationToken.None);
            Assert.That(load.TryAccept(null, new EmbeddedAvatar()), Is.False);
            Assert.That(load.Token.IsCancellationRequested, Is.True);
            Assert.That(load.Requested.IsCompleted, Is.True);
            Assert.That(load.Requested.Result, Is.False);
            Assert.That(load.TryAccept(null, avatar), Is.False);
        }

        [Test]
        public void StartupWithoutRequestReleasesWaiters()
        {
            using var load = new StartupAvatarLoad(null, new EmbeddedAvatar(), CancellationToken.None);
            load.Cancel();
            Assert.That(load.Token.IsCancellationRequested, Is.True);
            Assert.That(load.Requested.IsCompleted, Is.True);
            Assert.That(load.Requested.Result, Is.False);
        }

        [Test]
        public void OnlyUnchangedFilesCanBeReused()
        {
            var path = Path.GetTempFileName();
            try
            {
                using var same = new StartupAvatarLoad(path, null, CancellationToken.None);
                Assert.That(same.TryAccept(path, null), Is.True);
                using var changed = new StartupAvatarLoad(path, null, CancellationToken.None);
                File.WriteAllText(path, "updated");
                Assert.That(changed.TryAccept(path, null), Is.False);
                using var replaced = new StartupAvatarLoad(path, null, CancellationToken.None);
                File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddMinutes(-1));
                Assert.That(replaced.TryAccept(path, null), Is.False);
                using var missing = new StartupAvatarLoad(path, null, CancellationToken.None);
                File.Delete(path);
                Assert.That(missing.TryAccept(path, null), Is.False);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
