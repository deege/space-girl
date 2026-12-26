#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>Provides range controls and a readout of the pilot's actual simulated state.</summary>
    internal sealed class WeaponTestPanel : IDisposable
    {
        private static readonly Color32 Surface = new Color32(14, 22, 36, 248);
        private static readonly Color32 Ink = new Color32(239, 242, 247, 255);
        private static readonly Color32 Accent = new Color32(254, 197, 90, 255);
        private readonly GameObject root;
        private readonly Font font;
        private readonly Text state, shots, freeze;
        private readonly int[] counts = new int[Enum.GetValues(typeof(ShotKind)).Length];

        /// <summary>Creates the range controls on a screen-space canvas above the regular playfield.</summary>
        internal WeaponTestPanel(Transform owner, WeaponTestHarness harness, IControlBindings bindings)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("Weapon test controls", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);

            var top = Bar("Loadout", true, 102);
            Label(top, new Rect(22, 11, 153, 34), "WEAPON TEST", 18, Accent);
            Label(top, new Rect(185, 11, 74, 34), "POWER", 16, Ink);
            for (int power = 1; power <= GardenTuning.MaxPower; power++)
            {
                int value = power;
                Button(top, new Rect(260 + (value - 1) * 44, 11, 38, 34), value.ToString(), () => harness.ChoosePower(value));
            }
            Label(top, new Rect(413, 11, 78, 34), "KITTENS", 16, Ink);
            for (int count = 0; count <= WeaponTestHarness.KittenCap; count++)
            {
                int value = count;
                Button(top, new Rect(492 + value * 44, 11, 38, 34), value.ToString(), () => harness.ChooseKittens(value));
            }
            Button(top, new Rect(690, 11, 144, 34), "Hostile volley", harness.Volley);
            freeze = Button(top, new Rect(842, 11, 96, 34), "Freeze", harness.ToggleFreeze);
            Button(top, new Rect(946, 11, 136, 34), "Reset range", harness.ResetRange);

            Label(top, new Rect(185, 56, 74, 34), "PRISM", 16, Ink);
            Button(top, new Rect(260, 56, 72, 34), "None", () => harness.ChooseCharge(null));
            Charge(340, 110, PrismKind.Sunburst);
            Charge(458, 124, PrismKind.Groundwave);
            Charge(590, 112, PrismKind.StarLance);
            Charge(710, 158, PrismKind.SpectrumBreak);

            /// <summary>Bind each caption to the same charge selected by its button.</summary>
            void Charge(int x, int width, PrismKind kind) =>
                Button(top, new Rect(x, 56, width, 34), ChargeName(kind), () => harness.ChooseCharge(kind));

            var prompts = root.AddComponent<ControlPrompts>();
            prompts.Initialize(Label(top, new Rect(886, 56, 375, 34), "", 15, Ink), bindings);
            prompts.Show("[Move] Move   [Fire] Fire   [Ground Bomb] Bomb   [Prism Release] Prism");

            var bottom = Bar("Live state", false, 64);
            state = Label(bottom, new Rect(22, 4, 1224, 30), "", 20, Accent);
            shots = Label(bottom, new Rect(22, 32, 1224, 24), "", 17, Ink);
        }

        /// <summary>Displays current slot contents, movement, health, and the effects still in flight.</summary>
        internal void Read(GardenEncounter run, bool frozen, bool moving, string last)
        {
            string mode = run.Hearts == 0 ? "Defeated" : frozen ? "Frozen" : run.Protected ? "Hit protected" : moving ? "Moving" : "Ready";
            string spread = run.Power == 1 ? "Single bolt" : run.Power == 2 ? "Twin bolts" : "Three-bolt spread";
            string prism = run.ChargeKind is PrismKind kind ? $"{ChargeName(kind)} Lv {run.Charges}" : "None";
            state.text = $"{mode}  •  Power {run.Power} · {spread}  •  Prism {prism}  •  Kittens {run.Kittens}  •  Hearts {run.Hearts}  •  Tick {run.Tick}";
            Array.Clear(counts, 0, counts.Length);
            foreach (var shot in run.Shots) counts[(int)shot.Kind]++;
            int prismShots = counts[(int)ShotKind.Groundwave] + counts[(int)ShotKind.Lance] + (run.PulseRadius > 0 ? 1 : 0);
            shots.text = $"Active  Fire {counts[(int)ShotKind.Bolt]}   Bomb {counts[(int)ShotKind.Bomb]}   Kitten {counts[(int)ShotKind.KittenBolt]}   Prism {prismShots}   Hostile {counts[(int)ShotKind.Seed]}    |    Last fired  {last}";
            freeze.text = frozen ? "Resume" : "Freeze";
        }

        /// <summary>Uses the same readable charge names on both the selection controls and readout.</summary>
        internal static string ChargeName(PrismKind kind) => kind switch
        {
            PrismKind.StarLance => "Star Lance",
            PrismKind.SpectrumBreak => "Spectrum Break",
            _ => kind.ToString()
        };

        /// <summary>Creates a background bar pinned to the chosen edge of the playtest window.</summary>
        private RectTransform Bar(string name, bool top, float height)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.color = Surface;
            image.raycastTarget = false;
            var bar = image.rectTransform;
            bar.SetParent(root.transform, false);
            float edge = top ? 1 : 0;
            bar.anchorMin = new Vector2(0, edge);
            bar.anchorMax = new Vector2(1, edge);
            bar.pivot = new Vector2(.5f, edge);
            bar.sizeDelta = new Vector2(0, height);
            return bar;
        }

        /// <summary>Creates a pointer-driven control without taking keyboard or gamepad flight focus.</summary>
        private Text Button(RectTransform parent, Rect box, string name, Action select)
        {
            var button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            Place((RectTransform)button.transform, parent, box);
            var image = button.GetComponent<Image>();
            image.color = new Color32(55, 71, 94, 255);
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => select());
            var label = Label((RectTransform)button.transform, new Rect(0, 0, box.width, box.height), name, 17, Ink);
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        /// <summary>Creates legible, non-interactive canvas text.</summary>
        private Text Label(RectTransform parent, Rect box, string content, int size, Color color)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Place(label.rectTransform, parent, box);
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.text = content;
            return label;
        }

        /// <summary>Positions a UI element relative to the upper-left of its bar.</summary>
        private static void Place(RectTransform element, RectTransform parent, Rect box)
        {
            element.SetParent(parent, false);
            element.anchorMin = element.anchorMax = element.pivot = Vector2.up;
            element.anchoredPosition = new Vector2(box.x, -box.y);
            element.sizeDelta = box.size;
        }

        /// <summary>Removes the standalone canvas and its input module.</summary>
        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
#endif
