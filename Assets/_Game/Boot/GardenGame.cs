using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceGirl
{
    /// <summary>Player entry point for Garden and its developer routes. Owns one disposable run at a time.</summary>
    [RequireComponent(typeof(UIDocument), typeof(Camera))]
    internal sealed class GardenGame : MonoBehaviour
    {
        [SerializeField, Tooltip("Gameplay bindings. Menu navigation uses the project's UI actions.")]
        private InputActionAsset controls;
        [SerializeField, Tooltip("Authored full Midnight Garden stage played from the Main Menu.")]
        private TextAsset stage;
        [SerializeField, Tooltip("Short verified Garden encounter retained as a development fallback.")]
        private TextAsset shortStage;
        [SerializeField, Tooltip("Development-only Prism experiment in the same Garden playfield.")]
        private TextAsset prismTest;
        [SerializeField] private GardenArt art;
        [SerializeField] private GardenClips clips;

        private GardenInput input;
        private GardenMenu menu;
        private GardenField field;
        private GardenAudio sound;
        private GardenStageData stageData;
        private GardenStageData activeStage, shortStageData, prismTestData;
        private GardenEncounter run;
        private PanelSettings panel;
        private bool flying;
        private double remainder;
        private float bank;
        private float? timeScaleBeforePause;
        private int width, height, enteredFrame;

        private void Start()
        {
            var document = GetComponent<UIDocument>();
            panel = document.panelSettings;
            var root = document.rootVisualElement;
            stageData = JsonUtility.FromJson<GardenStageData>(stage.text);
            shortStageData = shortStage ? JsonUtility.FromJson<GardenStageData>(shortStage.text) : null;
            prismTestData = prismTest ? JsonUtility.FromJson<GardenStageData>(prismTest.text) : null;
            activeStage = stageData;
            input = new GardenInput(controls);
            menu = new GardenMenu(root);
            field = new GardenField(GetComponent<Camera>(), art);
            sound = new GardenAudio(gameObject, clips);
            Resize();
            MainMenu();
        }

        private void MainMenu()
        {
            RestoreClock();
            StopFlight();
            sound.Section(null);
            run = null;
            field.Attract();
            const string help = "Move   WASD / arrows / stick    •    Fire   Z / A    •    Bomb   X / pad west\nPrism   C / pad north    •    Select   Enter / pad south    •    Pause   Esc / Start";
            if (Debug.isDebugBuild && prismTestData != null)
                menu.Show("MIDNIGHT GARDEN", "Space Girl", help, null,
                    ("Play", StartGarden), ("Short Garden", StartShortGarden),
                    ("Prism Test", StartPrismTest), ("Quit", Application.Quit));
            else
                menu.Show("MIDNIGHT GARDEN", "Space Girl", help, null,
                    ("Play", StartGarden), ("Quit", Application.Quit));
        }

        private void StartGarden() { activeStage = stageData; NewRun(); }
        private void StartShortGarden() { activeStage = shortStageData; NewRun(); }
        private void StartPrismTest() { activeStage = prismTestData; NewRun(); }

        private void NewRun()
        {
            run = new GardenEncounter(activeStage);
            field.BeginRun(activeStage);
            bank = 0;
            Resume();
        }

        private void Resume()
        {
            RestoreClock();
            enteredFrame = Time.frameCount;
            flying = true;
            remainder = 0;
            input.EnterFlight();
            menu.Flight();
            menu.Read(run);
            field.Render(run, bank);
            sound.Mix(true);
            sound.Section(run.Section?.id);
        }

        private void StopFlight()
        {
            flying = false;
            input.LeaveFlight();
            sound.Mix(false);
        }

        private void Pause()
        {
            StopFlight();
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0;
            menu.Show("MIDNIGHT GARDEN", "Paused", "Move   WASD / arrows / stick   •   Fire   Z / A   •   Bomb   X / pad west   •   Prism   C / pad north",
                Resume, ("Resume", Resume), ("Retry", NewRun), ("Main Menu", MainMenu));
        }

        private void Finish()
        {
            StopFlight();
            int seconds = run.Tick / GardenEncounter.Hz;
            menu.Show("MIDNIGHT GARDEN", run.Cleared ? "Garden clear" : "Flight ended",
                $"Score  {run.Score:000000}   •   Time  {seconds / 60}:{seconds % 60:00}\nPower  {run.Power} / 3   •   Kittens  {run.Kittens}   •   Prism  {run.Charges}", MainMenu,
                ("Retry", NewRun), ("Main Menu", MainMenu));
        }

        private void Resize()
        {
            width = Mathf.Max(1, Screen.width);
            height = Mathf.Max(1, Screen.height);
            field.Layout(width, height);
            menu.Layout(width, height, panel);
        }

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
            const double step = 1.0 / GardenEncounter.Hz;
            while (remainder >= step)
            {
                remainder -= step;
                float y = run.Torso.Y;
                run.Step(input);
                bank = Mathf.Lerp(bank, (run.Torso.Y - y) * 1.65f, 0.25f);
                foreach (var evt in run.Events)
                {
                    sound.Play(evt.Cue);
                    field.Feedback(evt, run.Tick);
                    if (evt.Cue == Cue.Power)
                        menu.Notify(evt.Source == "green-power" ? $"POWER UP  •  TIER {run.Power}" :
                            $"{evt.Source.ToUpperInvariant()} CHARGE");
                    if (evt.Cue == Cue.PrismCycle) menu.Notify($"PRISM  •  {evt.Source.ToUpperInvariant()}");
                    if (evt.Cue == Cue.PrismRelease) menu.Notify($"{evt.Source.ToUpperInvariant()} RELEASED");
                    if (evt.Cue == Cue.Rescue) menu.Notify("KITTEN RESCUED");
                    if (evt.Cue == Cue.Section || evt.Cue == Cue.BossPhase) menu.Notify(evt.Source.ToUpperInvariant());
                    if (evt.Cue == Cue.Section) sound.Section(run.Section.id);
                }
                if (run.Cleared || run.Hearts == 0) break;
            }
            field.Render(run, bank);
            menu.Read(run);
            if (run.Cleared || run.Hearts == 0) Finish();
        }

        /// <summary>Wait for the HUD to render before encoding. Only the next frame shows confirmation.</summary>
        private IEnumerator Capture()
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                var folder = Path.Combine(Application.persistentDataPath, "Screenshots");
                Directory.CreateDirectory(folder);
                var filename = $"MidnightGarden-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Time.frameCount}.png";
                File.WriteAllBytes(Path.Combine(folder, filename), texture.EncodeToPNG());
                menu.Notify("SCREENSHOT SAVED");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Screenshot failed: {error.Message}");
                menu.Notify("SCREENSHOT FAILED");
            }
            finally { Destroy(texture); }
        }

        private void RestoreClock()
        {
            if (timeScaleBeforePause.HasValue) Time.timeScale = timeScaleBeforePause.Value;
            timeScaleBeforePause = null;
        }

        private void OnDestroy()
        {
            RestoreClock();
            input?.Dispose();
            field?.Dispose();
        }
    }
}
