using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        private sealed class TestDashboard : IOnlinePlatform
        {
            public string Name => "Google Play Games";
            public string Player => "Test";
            public bool CanPostScore => false;
            internal string requested;
            internal Action<bool, (string name, int points)[]> respond;

            /// <inheritdoc/>
            public void Open(string board, Action<bool, (string name, int points)[]> complete)
            {
                requested = board;
                respond = complete;
            }

            /// <inheritdoc/>
            public void Submit(string key, int? score, Action<bool> complete) => Assert.Fail("No live submissions in UI tests.");
            /// <inheritdoc/>
            public void Pump() { }
            /// <inheritdoc/>
            public void Dispose() { }
        }

        /// <summary>Navigate the configured menu, including a delayed response, a network failure and native return.</summary>
        [UnityTest]
        public IEnumerator OnlineRecordsNavigation()
        {
            var service = new TestDashboard();
            using var online = new OnlineRecords(profile, service, new EasySaveRunStore(profile), new ArcadeScores(profile), new[] { "chrome-canyon" });
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            menu.Online = online;
            yield return PadChoose("Arcade");
            yield return PadChoose("Records");
            yield return PadChoose("1CC High Scores");
            yield return PadChoose(service.Name);
            Assert.That(service.requested, Is.EqualTo("score.campaign.normal"));
            service.respond(true, new[] { ("<b>Pilot</b>", 50000) });
            yield return null;
            var name = canvas.GetComponentsInChildren<Text>().Single(t => t.text == "<b>Pilot</b>");
            Assert.That(name.supportRichText, Is.False);
            yield return PadChoose("Back");
            yield return PadChoose(service.Name);
            yield return PadChoose("Back");
            service.respond(false, null);
            Assert.That(Label("title").text, Is.EqualTo("1CC High Scores"));
            yield return PadChoose("Back");
            yield return PadChoose("Achievements");
            SaveFrame("OnlineAwards", 720);
            yield return PadChoose(service.Name);
            Assert.That(service.requested, Is.Null);
            service.respond(true, null);
            yield return null;
            Assert.That(Label("title").text, Does.Contain("Achievements"));
            menu.Board("chrome-canyon", "Score Attack", "Chrome Canyon", PracticeDifficulty.Hard,
                Array.Empty<ArcadeScore>(), null, null, null);
            yield return null;
            yield return PadChoose(service.Name);
            Assert.That(service.requested, Is.EqualTo("score.chrome-canyon.hard"));
            service.respond(false, null);
            yield return null;
            Assert.That(Label("hint").text, Does.Contain("Online service unavailable"));
            yield return PadChoose("Back");
            Assert.That(Label("title").text, Is.EqualTo("Score Attack"));
        }
    }
}
