#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGirl
{
    /// <summary>Runs a self-contained weapon range with the same flight, projectiles and renderer as Campaign.</summary>
    [RequireComponent(typeof(Camera))]
    internal sealed class WeaponTestHarness : MonoBehaviour
    {
        internal const string ScenePath = "Assets/_Game/Development/WeaponTest.unity";
        internal const int KittenCap = 3;
        [SerializeField, Tooltip("The gameplay action map used by Campaign and Practice.")]
        private InputActionAsset controls;
        [SerializeField, Tooltip("Stage used for scenery and target artwork.")]
        private CampaignStage backdrop;
        [SerializeField, Tooltip("Heroine, kitten, projectile and effect sprites shared with Boot.")]
        private GardenArt art;
        [SerializeField, Tooltip("Campaign flight and projectile artwork for the range.")]
        private ShortGardenArt records;
        private FlightCels album;
        private GardenInput input;
        private GardenField field;
        private WeaponTestPanel panel;
        private GardenEncounter run;
        private int power = 1, kittens;
        private PrismKind? charge;
        private bool frozen, moving;
        private float bank;
        private double remainder;
        private int width, height;
        private string last = "—";

        /// <summary>Starts fresh without opening a save profile.</summary>
        private void Start()
        {
            input = new GardenInput(controls);
            input.EnterFlight();
            field = new GardenField(GetComponent<Camera>(), art, backdrop.scenery);
            album = new FlightCels(records, Heroine.GlamRock);
            panel = new WeaponTestPanel(transform, this, input.Bindings);
            ResetRange();
        }

        /// <summary>Creates reusable air and ground targets in an open-ended encounter.</summary>
        internal static GardenEncounter OpenRange() => new GardenEncounter(new GardenStageData
        {
            seed = 1971, minimumTicks = int.MaxValue, kittenCap = KittenCap, kittenFireCadence = 36,
            waves = new[] { Target(780, 350), Target(1010, 350), Target(1010, 235), Target(610, 648, true), Target(865, 648, true) }
        });

        /// <summary>Places a quiet, destructible target on a fixed firing lane.</summary>
        private static Wave Target(int x, int y, bool rooted = false) => new Wave
        {
            id = $"target-{x}-{y}", enemy = rooted ? "VelvetSnaptrap" : "PetalPunk", y = y, holdX = x,
            speed = 1440, rooted = rooted, health = rooted ? 160 : 130,
            firstVolley = int.MaxValue, repeat = 120, lifetime = int.MaxValue
        };

        /// <summary>Opens a clean range and rearms the current preview selection.</summary>
        internal void ResetRange()
        {
            run = OpenRange();
            run.SetPreviewLoadout(power, charge, GardenTuning.ChargeCap, kittens);
            moving = frozen = false;
            bank = 0;
            remainder = 0;
            last = "—";
            field.BeginRun(null, backdrop.scenery, album);
        }

        /// <summary>Changes the next regular volley while preserving the remaining Prism stock.</summary>
        internal void ChoosePower(int value)
        {
            power = value;
            run.SetPreviewLoadout(power, run.ChargeKind, run.Charges, kittens);
        }

        /// <summary>Sets the support formation without refilling a spent Prism.</summary>
        internal void ChooseKittens(int value)
        {
            kittens = value;
            run.SetPreviewLoadout(power, run.ChargeKind, run.Charges, kittens);
        }

        /// <summary>Arms three charges of the chosen Prism or empties the slot.</summary>
        internal void ChooseCharge(PrismKind? value)
        {
            charge = value;
            run.SetPreviewLoadout(power, charge, GardenTuning.ChargeCap, kittens);
        }

        /// <summary>Adds live hostile seeds even while frozen for repeatable defensive previews.</summary>
        internal void Volley() => run.SpawnPreviewVolley();

        /// <summary>Toggles inspection without changing the editor or project clock.</summary>
        internal void ToggleFreeze()
        {
            frozen = !frozen;
            remainder = 0;
        }

        /// <summary>Samples the normal gameplay controls and renders every confirmed tick.</summary>
        private void Update()
        {
            if (width != Screen.width || height != Screen.height)
            {
                width = Mathf.Max(1, Screen.width);
                height = Mathf.Max(1, Screen.height);
                field.Layout(width, height);
            }
            input.Sample();
            if (input.PausePressed) ToggleFreeze();
            if (frozen || run.Hearts == 0) input.ReadTick(run.Tick);
            else
            {
                const double step = 1.0 / GardenTuning.Hz;
                remainder += Math.Min(Time.unscaledDeltaTime, .2f);
                while (remainder >= step && run.Hearts > 0)
                {
                    remainder -= step;
                    var before = run.Torso;
                    run.Step(input);
                    moving = run.Torso != before;
                    bank = Mathf.Lerp(bank, (run.Torso.Y - before.Y) * 1.65f, .25f);
                    foreach (var cue in run.Events) ShowCue(cue);
                }
            }
            field.Render(run, bank);
            panel.Read(run, frozen, moving, last);
        }

        /// <summary>Plays the shipped visual cue and records the last player weapon emission.</summary>
        private void ShowCue(GardenEvent cue)
        {
            field.Feedback(cue, run.Tick);
            switch (cue.Cue)
            {
                case Cue.Fire: last = $"Power {run.Power} Fire"; break;
                case Cue.Bomb: last = "Ground Bomb"; break;
                case Cue.PrismRelease:
                    last = Enum.TryParse(cue.Source, out PrismKind kind) ? WeaponTestPanel.ChargeName(kind) : cue.Source;
                    if (cue.ScoreAwarded > 0) last += $" (+{cue.ScoreAwarded})";
                    break;
            }
        }

        /// <summary>Releases cloned controls and transient world resources when the scene unloads.</summary>
        private void OnDestroy()
        {
            panel?.Dispose();
            input?.Dispose();
            field?.Dispose();
            album?.Dispose();
        }
    }
}
#endif
