using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceGirl
{
    /// <summary>Owns scene adapters and the active Garden run for the player and development routes.</summary>
    [RequireComponent(typeof(UIDocument), typeof(Camera))]
    internal sealed class GardenGame : MonoBehaviour
    {
        [SerializeField, Tooltip("Gameplay bindings. Menu navigation uses the project's UI actions.")]
        private InputActionAsset controls;
        [SerializeField, Tooltip("Campaign stages in play order. Each owns its timeline, artwork, and boss name.")]
        private CampaignStage[] campaign;
        [SerializeField, Tooltip("Short verified Garden encounter retained as a development fallback.")]
        private TextAsset shortStage;
        [SerializeField, Tooltip("Development-only Prism experiment in the same Garden playfield.")]
        private TextAsset prismTest;
        [SerializeField] private GardenArt art;
        [SerializeField] private GardenClips clips;

        private IGardenControls input;
        private IFlightInput pilot;
        private FlightReplay replay;
        private IGardenMenu menu;
        private IGardenField field;
        private IGardenAudio sound;
        private GardenStageData stageData;
        private StageEntry stageEntry;
        private int stageIndex;
        private bool campaignRun, sceneryTour;
        private GardenStageData activeStage, shortStageData, prismTestData;
        private IGardenRun run;
        private bool flying;
        private bool captureSceneryJoins;
        private int nextSceneryCapture;
        private static readonly int[] SceneryOffsets = { -160, 0, 160 };
        private double remainder;
        private float bank;
        private float? timeScaleBeforePause;
        private int width, height, enteredFrame;

        /// <summary>Loads the authored routes, wires the scene adapters, and opens the main menu.</summary>
        private void Start()
        {
            var document = GetComponent<UIDocument>();
            stageData = campaign[0].Load();
            var args = Environment.GetCommandLineArgs();
            if (Debug.isDebugBuild && Array.IndexOf(args, "-sg-scenery-tour") >= 0)
            {
                sceneryTour = true;
                stageData = new GardenStageData
                {
                    seed = stageData.seed,
                    sections = stageData.sections,
                    minimumTicks = 280 * GardenTuning.Hz
                };
                Application.runInBackground = true;
                captureSceneryJoins = Array.IndexOf(args, "-sg-scenery-captures") >= 0;
            }
            int replayArg = Array.IndexOf(args, "-sg-replay");
            if (Debug.isDebugBuild && replayArg >= 0 && replayArg + 1 < args.Length)
            {
                try
                {
                    replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText(args[replayArg + 1]));
                    Application.runInBackground = true;
                }
                catch (Exception error) { Debug.LogWarning($"Could not load flight replay: {error.Message}"); }
            }
            shortStageData = shortStage ? JsonUtility.FromJson<GardenStageData>(shortStage.text) : null;
            prismTestData = prismTest ? JsonUtility.FromJson<GardenStageData>(prismTest.text) : null;
            activeStage = stageData;
            input = new GardenInput(controls);
            menu = new GardenMenu(document);
            field = new GardenField(GetComponent<Camera>(), art, campaign[0].scenery);
            sound = new GardenAudio(gameObject, clips);
            Resize();
            MainMenu();
        }

        /// <summary>Ends the current run and restores the Garden title screen.</summary>
        private void MainMenu()
        {
            RestoreClock();
            StopFlight();
            sound.Section(null);
            run = null;
            field.Attract(campaign[0].scenery);
            menu.MainMenu(StartGarden,
                Debug.isDebugBuild && shortStageData != null ? StartShortGarden : null,
                Debug.isDebugBuild && prismTestData != null ? StartPrismTest : null,
                Application.Quit);
        }

        /// <summary>Starts a fresh run on the full Midnight Garden route.</summary>
        private void StartGarden() => StartRoute(stageData, !sceneryTour);

        /// <summary>Starts the short development encounter with its own timeline.</summary>
        private void StartShortGarden() => StartRoute(shortStageData, false);

        /// <summary>Starts the development route for exercising Prism progression.</summary>
        private void StartPrismTest() => StartRoute(prismTestData, false);

        /// <summary>Starts at level one with a fresh loadout and selects campaign or single-route progression.</summary>
        private void StartRoute(GardenStageData route, bool isCampaign)
        {
            stageIndex = 0;
            stageEntry = StageEntry.Starter;
            activeStage = route;
            campaignRun = isCampaign;
            NewRun();
        }

        /// <summary>Transfers the cleared stage's exit loadout once and starts the next authored encounter.</summary>
        private void NextStage()
        {
            if (flying || !campaignRun || !run.Cleared || stageIndex + 1 >= campaign.Length) return;
            stageEntry = run.Result.Exit;
            stageIndex++;
            activeStage = campaign[stageIndex].Load();
            NewRun();
        }

        /// <summary>Resets the simulation, scenery, and camera bank for the selected route.</summary>
        private void NewRun()
        {
            var stage = campaign[stageIndex];
            pilot = (campaignRun ? replay?.Open(stage.stageId) : null) ?? input;
            run = new GardenEncounter(activeStage, stageEntry);
            if (pilot != input) Debug.Log($"Replay entered {stage.stageId} at score {run.Score}, hearts {run.Hearts}.");
            menu.SetStage(campaignRun ? $"Level {stageIndex + 1} · {stage.title}" : stage.title, stage.bossTitle);
            field.BeginRun(activeStage.sections, stage.scenery);
            nextSceneryCapture = 0;
            bank = 0;
            Resume();
        }

        /// <summary>Returns control to the pilot and discards accumulated menu time.</summary>
        private void Resume()
        {
            RestoreClock();
            enteredFrame = Time.frameCount;
            flying = true;
            remainder = 0;
            input.EnterFlight();
            menu.Flight();
            menu.Read(run);
            field.Render(run.World, bank);
            sound.Mix(true);
            sound.Section(run.World.Section?.Id);
        }

        /// <summary>Disables gameplay input and switches to the menu music level.</summary>
        private void StopFlight()
        {
            flying = false;
            input.LeaveFlight();
            sound.Mix(false);
        }

        /// <summary>Freezes the clock and opens the in-flight menu.</summary>
        private void Pause()
        {
            StopFlight();
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0;
            menu.Pause(Resume, NewRun, MainMenu);
        }

        /// <summary>Shows the final score and loadout after defeat or stage clear.</summary>
        private void Finish()
        {
            StopFlight();
            bool hasNext = run.Cleared && campaignRun && stageIndex + 1 < campaign.Length;
            if (pilot != input) Debug.Log($"Replay result {campaign[stageIndex].stageId} clear={run.Cleared} tick={run.World.Tick} score={run.Score} hits={run.Result.HitsTaken}.");
            menu.Results(run.Result, run.Cleared, hasNext ? campaign[stageIndex + 1].title : null,
                hasNext ? NextStage : null, NewRun, MainMenu);
        }

        /// <summary>Fits the world camera and UI frame to the current window.</summary>
        private void Resize()
        {
            width = Mathf.Max(1, Screen.width);
            height = Mathf.Max(1, Screen.height);
            field.Layout(width, height);
            menu.Layout(width, height);
        }

        /// <summary>Samples one frame of input and presents the results of each elapsed simulation tick.</summary>
        private void Update()
        {
            if (width != Screen.width || height != Screen.height) Resize();
            if (!flying || Time.frameCount == enteredFrame) return;
            input.Sample();
            if (input.PausePressed)
            {
                Pause();
                return;
            }
            if (input.CapturePressed) StartCoroutine(Capture());
            remainder += Math.Min(Time.unscaledDeltaTime, 0.2f);
            const double step = 1.0 / GardenTuning.Hz;
            while (remainder >= step)
            {
                remainder -= step;
                float y = run.World.Torso.Y;
                run.Step(pilot);
                bank = Mathf.Lerp(bank, (run.World.Torso.Y - y) * 1.65f, 0.25f);
                foreach (var evt in run.Events)
                {
                    if (pilot != input && (evt.Cue == Cue.Hurt || evt.Cue == Cue.BossPhase))
                        Debug.Log($"Replay {evt.Cue} {evt.Source} at tick {run.World.Tick}.");
                    sound.Play(evt.Cue);
                    field.Feedback(evt, run.World.Tick);
                    menu.Feedback(evt, run);
                    if (evt.Cue == Cue.Section) sound.Section(run.World.Section.Id);
                }
                if (run.Cleared || run.Hearts == 0) break;
            }
            field.Render(run.World, bank);
            menu.Read(run);
            if (captureSceneryJoins && activeStage == stageData) CaptureSceneryJoin();
            if (run.Cleared || run.Hearts == 0) Finish();
        }

        /// <summary>Saves the approach, center, and exit of each authored panorama join in a scenery tour.</summary>
        private void CaptureSceneryJoin()
        {
            int join = nextSceneryCapture / SceneryOffsets.Length;
            int sample = nextSceneryCapture % SceneryOffsets.Length;
            if (join >= field.PanoramaJoins.Count)
            {
                if (join == field.PanoramaJoins.Count && sample == 0 &&
                    run.World.Tick >= stageData.minimumTicks - 12)
                {
                    nextSceneryCapture++;
                    StartCoroutine(Capture("GardenScenery-Clearing"));
                }
                return;
            }
            if (run.World.MiddleScroll < field.PanoramaJoins[join] + SceneryOffsets[sample]) return;
            nextSceneryCapture++;
            StartCoroutine(Capture($"GardenScenery-{join + 1}-{sample + 1}-tick{run.World.Tick:00000}"));
        }

        /// <summary>Wait for the HUD to render before encoding. Only the next frame shows confirmation.</summary>
        private IEnumerator Capture(string sceneryCapture = null)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                var folder = Path.Combine(Application.persistentDataPath, "Screenshots");
                Directory.CreateDirectory(folder);
                var prefix = sceneryCapture ?? campaign[stageIndex].stageId;
                var filename = $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Time.frameCount}.png";
                File.WriteAllBytes(Path.Combine(folder, filename), texture.EncodeToPNG());
                if (sceneryCapture == null) menu.Notify("SCREENSHOT SAVED");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Screenshot failed: {error.Message}");
                menu.Notify("SCREENSHOT FAILED");
            }
            finally { Destroy(texture); }
        }

        /// <summary>Restores the time scale saved when this run entered pause.</summary>
        private void RestoreClock()
        {
            if (timeScaleBeforePause.HasValue) Time.timeScale = timeScaleBeforePause.Value;
            timeScaleBeforePause = null;
        }

        /// <summary>Restores the clock and releases the input and rendering resources owned by this scene.</summary>
        private void OnDestroy()
        {
            RestoreClock();
            input?.Dispose();
            field?.Dispose();
        }
    }
}
