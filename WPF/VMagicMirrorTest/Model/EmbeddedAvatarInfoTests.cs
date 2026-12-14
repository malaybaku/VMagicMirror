using System;
using System.IO;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class EmbeddedAvatarInfoTests
    {
        [Test]
        public void LoadsThumbnailsByIdWithoutLockingTheFiles()
        {
            var root = Directory.CreateTempSubdirectory();
            try
            {
                Assert.That(EmbeddedAvatarInfo.LoadCatalog(root.FullName), Is.Empty);
                var dir = root.CreateSubdirectory("EmbeddedAvatarMetadata").FullName;
                File.WriteAllText(Path.Combine(dir, "EmbeddedAvatars.json"), """
                    [{"id":"a","displayName":"A","sourceUrl":"https://example.com/"},
                     {"id":"b","sourceUrl":"file:///C:/other"}, {"id":""}]
                    """);
                var path = Path.Combine(dir, "a.png");
                File.WriteAllBytes(path, Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));

                var entries = EmbeddedAvatarInfo.LoadCatalog(root.FullName);
                File.Delete(path);
                Assert.That(entries, Has.Length.EqualTo(2));
                Assert.That(entries[0].Thumbnail, Is.Not.Null);
                Assert.That(entries[0].HasSource, Is.True);
                Assert.That(entries[1].Thumbnail, Is.Null);
                Assert.That(entries[1].HasSource, Is.False);
            }
            finally
            {
                root.Delete(true);
            }
        }
    }
}
