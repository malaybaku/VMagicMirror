using System.IO;
using System.Xml.Serialization;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class MotionSettingTests
    {
        [Test]
        public void LegacyHandAdjustmentsAreIgnoredAndNotSavedAgain()
        {
            const string xml = """
                <SaveData>
                  <MotionSetting>
                    <PresentationArmRadiusMin>27</PresentationArmRadiusMin>
                    <LengthFromWristToTip>18</LengthFromWristToTip>
                    <HandYOffsetBasic>7</HandYOffsetBasic>
                    <HandYOffsetAfterKeyDown>15</HandYOffsetAfterKeyDown>
                    <WaitMotionScale>80</WaitMotionScale>
                  </MotionSetting>
                </SaveData>
                """;
            var serializer = new XmlSerializer(typeof(SaveData));
            using var input = new StringReader(xml);
            var data = (SaveData)serializer.Deserialize(input);
            Assert.That(data.MotionSetting.PresentationArmRadiusMin, Is.EqualTo(27));
            Assert.That(data.MotionSetting.WaitMotionScale, Is.EqualTo(80));

            using var output = new StringWriter();
            serializer.Serialize(output, data);
            var saved = output.ToString();
            Assert.That(saved, Does.Not.Contain("LengthFromWristToTip"));
            Assert.That(saved, Does.Not.Contain("HandYOffsetBasic"));
            Assert.That(saved, Does.Not.Contain("HandYOffsetAfterKeyDown"));
        }
    }
}
