using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Flies both authored stages using virtual stick and button reports and submits both menus with the south button.</summary>
        [UnityTest, Timeout(540000)]
        public IEnumerator GamepadFliesFromTitleThroughCanyon()
        {
            var game = boot.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<GardenGame>()).Single();
            string path = Application.isEditor ? "Tools/Playtests/TwoStageCampaign.json" :
                Path.Combine(Application.streamingAssetsPath, "TwoStageCampaign.json");
            var replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText(path));
            bool previousBackground = Application.runInBackground;
            try
            {
                Application.runInBackground = true;
                if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                var title = Label("title");
                Assert.That(title.text, Is.EqualTo("Space Girl"));
                string carriedScore = null, carriedHearts = null, carriedKittens = null;
                foreach (var track in replay.stages)
                {
                    bool canyon = track.stageId == "chrome-canyon";
                    var first = FirstChoice;
                    Assert.That(first.GetComponentInChildren<Text>().text, Is.EqualTo(canyon ? "Next Level" : "Play"));
                    Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(first.gameObject));
                    SaveFrame(canyon ? "garden-stats" : "main-menu");
                    InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    yield return null;
                    yield return null;
                    Assert.That(Label("stage-name").text, Is.EqualTo(canyon ? "LEVEL 2 · CHROME CANYON" : "LEVEL 1 · MIDNIGHT GARDEN"));
                    if (canyon)
                    {
                        Assert.That(Label("score").text, Is.EqualTo(carriedScore));
                        Assert.That(Label("hearts").text, Is.EqualTo(carriedHearts));
                        Assert.That(Label("kittens").text, Is.EqualTo(carriedKittens));
                    }
                    SaveFrame(track.stageId);
                    yield return FlyWithGamepad(game, track, canyon);
                    Assert.That(title.text, Is.EqualTo(canyon ? "Chrome Canyon" : "Midnight Garden"));
                    Assert.That(Label("kicker").text, Is.EqualTo(canyon ? "CAMPAIGN CLEAR" : "LEVEL CLEAR"));
                    var levelRows = Label("levelStats").text.Split('\n');
                    var campaignRows = Label("campaignStats").text.Split('\n');
                    Assert.That(Label("campaignStats").isActiveAndEnabled, Is.True);
                    Assert.That(campaignRows.Length, Is.EqualTo(6));
                    if (canyon)
                        Assert.That(campaignRows[1], Is.Not.EqualTo(levelRows[1]));
                    else
                        Assert.That(campaignRows.Skip(1), Is.EqualTo(levelRows.Skip(1)));
                    if (canyon) Assert.That(slot.Current, Is.Null, "Finishing the campaign retires its checkpoint.");
                    else Assert.That(slot.Current?.stageId, Is.EqualTo("chrome-canyon"), "Save before Next Level or Quit.");
                    var reached = new EasySavePracticeStore(profile).Load();
                    Assert.That(reached, Is.EquivalentTo(canyon ? new[] { "midnight-garden", "chrome-canyon" } :
                        new[] { "midnight-garden" }), "Unlock stages on entry and retain them after campaign completion.");
                    carriedScore = Label("score").text;
                    carriedHearts = Label("hearts").text;
                    carriedKittens = Label("kittens").text;
                    TestContext.WriteLine($"{track.stageId} level {string.Join(" / ", levelRows)}, campaign {string.Join(" / ", campaignRows)}");
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    yield return null;
                    yield return null;
                }
                SaveFrame("canyon-stats");
                Assert.That(FirstChoice.GetComponentInChildren<Text>().text, Is.EqualTo("Main Menu"));
            }
            finally
            {
                Application.runInBackground = previousBackground;
            }
        }

        /// <summary>Queues real gamepad states through the gameplay action map and verifies the rendered Canyon cues.</summary>
        private IEnumerator FlyWithGamepad(GardenGame game, FlightReplay.Track track, bool canyon)
        {
            var tip = Label("encounter-hint");
            var seen = new HashSet<string>();
            var notice = Label("notice");
            var rail = game.transform.Find("Midnight Garden/Railgun center").GetComponent<SpriteRenderer>();
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            bool released = false, dodged = false;
            int index = -1;
            while (game.FlightTick is int tick)
            {
                Assert.That(tick, Is.LessThan(20000), track.stageId);
                bool release = false;
                while (index + 1 < track.commands.Length && track.commands[index + 1].tick <= tick)
                    release |= track.commands[++index].release;
                var state = new GamepadState();
                if (index >= 0)
                {
                    var cmd = track.commands[index];
                    state.leftStick = new Vector2(cmd.x, -cmd.y);
                    if (cmd.fire) state = state.WithButton(GamepadButton.South);
                    if (cmd.bomb) state = state.WithButton(GamepadButton.West);
                    if (release) state = state.WithButton(GamepadButton.North);
                }
                if (canyon && tip.gameObject.activeInHierarchy && !string.IsNullOrEmpty(tip.text) && seen.Add(tip.text))
                    SaveFrame("canyon-hint-" + seen.Count);
                released |= notice.text == "GROUNDWAVE RELEASED";
                if (!dodged && rail.enabled && rail.color == Color.white &&
                    Mathf.Abs(pilot.position.y - rail.transform.position.y) > .18f)
                {
                    dodged = true;
                    SaveFrame("warden-dodge");
                }
                InputSystem.QueueStateEvent(gamepad, state);
                yield return null;
            }
            if (!canyon) yield break;
            Assert.That(released, Is.True, "The gamepad north button must spend a Groundwave charge.");
            Assert.That(dodged, Is.True, "The pilot must leave a locked lane before the shot ends.");
            Assert.That(seen.Any(s => s.StartsWith("Collect the cyan")), Is.True);
            Assert.That(seen.Any(s => s.StartsWith("Rail batteries aligned")), Is.True);
            Assert.That(seen.Any(s => s.StartsWith("Railgun locked")), Is.True);
        }

        /// <summary>Saves a rendered test-player frame for visual review of the campaign flow.</summary>
        private static void SaveFrame(string name)
        {
            if (Application.isEditor) return;
            string directory = System.Environment.GetEnvironmentVariable("SPACE_GIRL_PLAYTEST_CAPTURES") ??
                Path.Combine(Application.temporaryCachePath, "CampaignGamepad");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            TestContext.WriteLine($"Captured {path}");
        }
    }
}
