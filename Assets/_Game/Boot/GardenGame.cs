using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceGirl
{
    /// <summary>Player entry point for the Midnight Garden slice. Owns one disposable run at a time.</summary>
    [RequireComponent(typeof(UIDocument), typeof(Camera))]
    internal sealed class GardenGame : MonoBehaviour
    {
        [SerializeField, Tooltip("Gameplay bindings. Menu navigation uses the project's UI actions.")]
        private InputActionAsset controls;
        [SerializeField, Tooltip("Fixed-tick spawn score for the Midnight Garden encounter.")]
        private TextAsset stage;
        [SerializeField] private GardenArt art;
        [SerializeField] private GardenClips clips;

        private GardenInput input;
        private GardenMenu menu;
        private GardenField field;
        private GardenAudio sound;
        private GardenStageData stageData;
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
            run = null;
            field.Attract();
            menu.Show("MIDNIGHT GARDEN", "Space Girl", "Move   WASD / arrows / stick    •    Fire   Z / A    •    Bomb   X / pad west\nSelect   Enter / pad south    •    Pause   Esc / Start",
                null, ("Play", NewRun), ("Quit", Application.Quit));
        }

        private void NewRun()
        {
            run = new GardenEncounter(stageData);
            field.ClearActors();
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
            menu.Show("MIDNIGHT GARDEN", "Paused", "Move   WASD / arrows / stick      Fire   Z / A      Ground Bomb   X / X",
                Resume, ("Resume", Resume), ("Retry", NewRun), ("Main Menu", MainMenu));
        }

        private void Finish()
        {
            StopFlight();
            menu.Show("MIDNIGHT GARDEN", run.Cleared ? "Garden clear" : "Flight ended",
                $"Score  {run.Score:000000}     •     Power  {run.Power} / 2", MainMenu,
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
                    if (evt.Cue == Cue.Power) menu.Notify("POWER UP  •  TWIN BOLTS");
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
