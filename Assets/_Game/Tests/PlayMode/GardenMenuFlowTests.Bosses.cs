using System.Collections;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Visit each arena from Boot with gamepad navigation. Keep the campaign profile unchanged.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator BossRevueOpensTwentyFights()
        {
            var store = new EasySaveRunStore(profile);
            var entrance = StageEntry.Starter.Checkpoint("chrome-canyon");
            entrance.runId = System.Guid.NewGuid().ToString("N");
            entrance.ranked = entrance.recordsEligible = true;
            store.RecordClear(new CampaignStageClear
            {
                runId = entrance.runId, stageId = "midnight-garden", difficulty = "Normal", ticks = 15000, ranked = true
            }, entrance);
            string savePath = Path.Combine(profile, "Campaign.es3");
            byte[] original = File.ReadAllBytes(savePath);
            campaignStore = store;
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            Assert.That(FirstChoice.GetComponentInChildren<Text>().text, Is.EqualTo("Continue"));
            var game = Game.GetComponent<GardenGame>();
            var previous = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 60;
                var stages = Resources.FindObjectsOfTypeAll<CampaignStage>().Where(s => s.timeline &&
                    s.scenery.bossParts).OrderBy(s => s.Load().campaignSlot).ToArray();
                Assert.That(stages.Length, Is.EqualTo(10));
                string folder = Path.Combine(Application.temporaryCachePath, "BossRevue");
                Directory.CreateDirectory(folder);
                foreach (var stage in stages)
                {
                    int slot = stage.Load().campaignSlot;
                    foreach (bool support in new[] { true, false })
                    {
                        yield return PadChoose("Arcade");
                        yield return PadChoose("Boss Revue");
                        yield return PadChoose(slot <= 5 ? "Side A  /  01–05" : "Side B  /  06–10");
                        yield return PadChoose(stage.title);
                        string label = support ? stage.midBossTitle : stage.bossTitle;
                        yield return PadChoose(label);
                        yield return Tap(true, Key.Enter, GamepadButton.South);
                        var world = (GardenEncounter)game.FlightWorld;
                        var idle = new RestingPilot();
                        int frame = support ? 172 : slot == 2 ? 277 : 250;
                        while (world.Tick < frame && !world.Cleared && world.Hearts > 0) world.Step(idle);
                        yield return null;
                        yield return null;
                        Assert.That(world.Flowers.Single().Enemy, Is.EqualTo(stage.BossArena(support).waves.Single().enemy));
                        Assert.That(world.BossHealth, Is.Positive);
                        Assert.That(game.Ranked, Is.False);
                        string prefix = support ? "BossFace-0-" : slot == 3 ? "Baron-" : "BossFace-1-";
                        var pose = ActiveFace(game, prefix);
                        var path = Path.Combine(folder, $"{slot}-{support}.png");
                        Assert.That(CaptureOffscreen(path), Is.EqualTo((1280, 800)));
                        TestContext.WriteLine(path);
                        while (world.Tick < frame + 100 && !world.Cleared && world.Hearts > 0) world.Step(idle);
                        yield return null;
                        yield return null;
                        Assert.That(ActiveFace(game, prefix), Is.Not.SameAs(pose), label);
                        yield return Tap(true, Key.Escape, GamepadButton.Start);
                        yield return PadChoose("Main Menu");
                    }
                }
                Assert.That(File.ReadAllBytes(savePath), Is.EqualTo(original));
            }
            finally { Time.captureDeltaTime = previous; }
        }

        /// <summary>Require exactly one visible portrait cel for the selected fight.</summary>
        private static Sprite ActiveFace(GardenGame game, string prefix) =>
            game.GetComponentsInChildren<SpriteRenderer>().Single(mark => mark.enabled && mark.sprite &&
                mark.sprite.name.StartsWith(prefix)).sprite;

        private sealed class RestingPilot : IFlightInput
        {
            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => default;
        }
    }
}
