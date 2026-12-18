using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>One focus target for the three sleeves. The existing UI input map drives navigation.</summary>
    internal sealed class RecordCarousel : MonoBehaviour, IMoveHandler, ISubmitHandler, ICancelHandler, IPointerClickHandler
    {
        internal static readonly Color32 Navy = new(7, 22, 57, 255);
        internal static readonly Color32 White = new(255, 255, 255, 255);
        internal static readonly Color32 Gold = new(255, 211, 51, 255);
        internal static readonly Color32 Orange = new(255, 112, 27, 255);
        internal static readonly Color32 Ocean = new(3, 47, 89, 255);
        internal static readonly Color32 Pink = new(255, 36, 116, 255);
        private static readonly string[] Names = { "Glam Rock", "Disco Queen", "Space Racer" };
        private GameText text;

        private readonly RawImage[] sleeves = new RawImage[3];
        private readonly Vector2[] from = new Vector2[3];
        private readonly float[] fromSize = new float[3];
        private RawImage vinyl, play, playGlyph, backGlyph;
        private Text campaign, abilities, caption, back, difficulty;
        private RawImage vertical;
        private Action<PracticeDifficulty> chooseDifficulty;
        private int level;
        private Image body, arm, cape;
        private Font font;
        private FlightCels[] albums;
        private Action<FlightCels> confirm;
        private Action cancel;
        private int selected, opened;
        private float moved;

        /// <summary>Builds the record display once under the existing menu canvas.</summary>
        internal static RecordCarousel Create(RectTransform parent, ShortGardenArt art, Font font, Font headingFont, GameText text)
        {
            var root = Element<Image>(parent, "Record collection", 1280, 800);
            root.color = Ocean;
            Element<RawImage>(root.transform, "Record shop", 1280, 800).texture = art.recordShop;
            var view = root.gameObject.AddComponent<RecordCarousel>();
            view.font = font;
            view.text = text;
            view.Build(art, headingFont);
            return view;
        }

        /// <summary>Places a centered UI element in the same design units as the flight HUD.</summary>
        private static T Element<T>(Transform parent, string name, float width, float height,
            float x = 0, float y = 0) where T : Graphic
        {
            var item = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
            item.rectTransform.SetParent(parent, false);
            item.rectTransform.sizeDelta = new Vector2(width, height);
            item.rectTransform.anchoredPosition = new Vector2(x, y);
            item.raycastTarget = false;
            return item;
        }

        /// <summary>Reuses the authored menu font at fixed sizes inside the safe area.</summary>
        private Text Label(string name, float width, int size, float x, float y)
        {
            var label = Element<Text>(transform, name, width, 56, x, y);
            label.font = font;
            label.fontSize = size;
            label.resizeTextForBestFit = text.HasTranslations;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 16;
            label.color = White;
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        /// <summary>Layers the disc behind the three covers and the animated preview next to Play.</summary>
        private void Build(ShortGardenArt art, Font headingFont)
        {
            campaign = Label("Campaign", 148, 30, -521, 376);
            campaign.text = text["menu.campaign"];
            campaign.alignment = TextAnchor.MiddleLeft;
            campaign.fontStyle = FontStyle.Italic;
            campaign.resizeTextForBestFit = false;
            GardenMenu.FitLine(campaign, 30, 148);
            campaign.color = Gold;
            var heading = Label("Record title", 550, 67, -331, 324);
            heading.rectTransform.sizeDelta = new Vector2(550, 98);
            heading.alignment = TextAnchor.MiddleLeft;
            heading.font = headingFont;
            heading.text = text["record.title"];
            heading.resizeTextForBestFit = false;
            GardenMenu.FitLine(heading, 67, 550);
            GardenMenu.Ink(heading, Pink, 9);
            GardenMenu.Ink(heading, Orange, 5);

            vinyl = Element<RawImage>(transform, "Vinyl", 440, 440, 70, 32);
            vinyl.texture = art.vinyl;
            for (int index = 0; index < sleeves.Length; index++)
            {
                var frame = Element<Image>(transform, Names[index], 458, 458);
                frame.color = Gold;
                var cover = Element<RawImage>(frame.transform, "Sleeve", 444, 444);
                cover.texture = art.sleeves;
                cover.uvRect = new Rect(index / 3f, 0, 1f / 3, 1);
                cover.raycastTarget = true;
                sleeves[index] = cover;
            }
            difficulty = Label("Campaign difficulty", 308, 24, 0, -271);
            difficulty.raycastTarget = true;
            difficulty.color = Gold;
            vertical = Element<RawImage>(transform, "Difficulty control", 34, 34, -176, -271);
            vertical.color = Gold;
            vertical.raycastTarget = true;
            abilities = Label("Abilities", 1100, 27, 0, -224);
            play = Element<RawImage>(transform, "Play record", 435, 49, -8, -349);
            play.texture = art.playButton;
            play.raycastTarget = true;
            playGlyph = Element<RawImage>(transform, "Play control", 40, 40, -199, -349);
            playGlyph.color = Navy;
            caption = Label("Confirm heroine", 341, 27, 0, -349);
            caption.color = Navy;
            back = Label("Back to menu", 136, 25, -307, -349);
            back.text = text["record.back"];
            back.raycastTarget = true;
            backGlyph = Element<RawImage>(transform, "Back control", 42, 42, -384, -349);
            backGlyph.color = White;
            cape = Element<Image>(transform, "Cape preview", 180, 105, 365, -344);
            arm = Element<Image>(transform, "Fire preview", 180, 105, 365, -344);
            body = Element<Image>(transform, "Flight preview", 180, 105, 365, -344);
        }

        /// <summary>Shows the current menu controls without changing the record selection or pointer targets.</summary>
        internal void SetPrompts(ControlPrompts prompts)
        {
            vertical.texture = ControlGlyphs.Load(prompts.MenuIcon().StartsWith("keyboard") ?
                "keyboard_arrows_vertical" : prompts.Touch ? "touch_tap" : ControlGlyphs.Pad(prompts.Family, "dpad_vertical"));
            playGlyph.texture = ControlGlyphs.Load(prompts.MenuIcon());
            playGlyph.enabled = playGlyph.texture;
            backGlyph.texture = ControlGlyphs.Load(prompts.MenuIcon(true));
            backGlyph.enabled = backGlyph.texture;
        }

        /// <summary>Scale the sleeves uniformly, extending only the solid background across the side margins.</summary>
        internal void Fit(float height)
        {
            float scale = Mathf.Min(1, height / 800);
            transform.localScale = Vector3.one * scale;
            ((RectTransform)transform).sizeDelta = new Vector2(1280 / scale, 800);
        }

        /// <summary>Reopens the collection at the last selection without replaying an old transition.</summary>
        internal void Open(FlightCels[] choices, Action<FlightCels> start, Action exit, Action<PracticeDifficulty> choose)
        {
            chooseDifficulty = choose;
            campaign.gameObject.SetActive(choose != null);
            difficulty.gameObject.SetActive(choose != null);
            vertical.gameObject.SetActive(choose != null);
            SetDifficulty(1);
            albums = choices;
            confirm = start;
            cancel = exit;
            opened = Time.frameCount;
            gameObject.SetActive(true);
            Select(selected);
            moved -= 1;
            Update();
        }

        /// <summary>Cycle a campaign difficulty independently of horizontal album navigation.</summary>
        private void SetDifficulty(int index)
        {
            if (chooseDifficulty == null) return;
            level = (index + 3) % 3;
            var choice = (PracticeDifficulty)level;
            difficulty.text = text.Format("record.difficulty", text["practice." + choice]);
            chooseDifficulty(choice);
        }

        /// <summary>Captures actual starting positions so a quick reversal continues without a jump.</summary>
        private void Select(int index)
        {
            selected = index;
            moved = Time.unscaledTime;
            var heroine = albums[index].Heroine;
            cape.enabled = heroine == Heroine.DiscoQueen;
            abilities.text = text["abilities." + heroine];
            caption.text = text.Format("record.play", text["record." + heroine]);
            for (int i = 0; i < sleeves.Length; i++)
            {
                var frame = (RectTransform)sleeves[i].transform.parent;
                from[i] = frame.anchoredPosition;
                fromSize[i] = frame.localScale.x;
                frame.GetComponent<Image>().color = i == selected ? Gold : Navy;
            }
            vinyl.transform.SetAsLastSibling();
            sleeves[index].transform.parent.SetAsLastSibling();
        }

        /// <summary>Slides the previous sleeve behind the record while the next sleeve takes focus.</summary>
        private void Update()
        {
            float age = Time.unscaledTime - moved;
            float t = Mathf.SmoothStep(0, 1, age / .24f);
            for (int i = 0; i < sleeves.Length; i++)
            {
                int side = (i - selected + 4) % 3 - 1;
                var frame = (RectTransform)sleeves[i].transform.parent;
                var position = new Vector2(side == 0 ? 0 : side < 0 ? -442 : 457, side == 0 ? 32 : 22);
                frame.anchoredPosition = Vector2.Lerp(from[i], position, t);
                frame.localScale = Vector3.one * Mathf.Lerp(fromSize[i], side == 0 ? 1 : .76f, t);
            }
            vinyl.rectTransform.anchoredPosition = new Vector2(70 * t, 32);
            vinyl.rectTransform.localRotation = Quaternion.Euler(0, 0, -age * 45);
            int tick = (int)(age * GardenTuning.Hz);
            cape.sprite = albums[selected].Cape(tick);
            body.sprite = albums[selected].Body(0, tick);
            arm.sprite = albums[selected].Arm(tick % 50);
        }

        /// <summary>Keep the carousel navigable after a pointer click clears UI focus.</summary>
        private void LateUpdate()
        {
            if (EventSystem.current && !EventSystem.current.currentSelectedGameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        /// <inheritdoc/>
        public void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Up) SetDifficulty(level - 1);
            if (data.moveDir == MoveDirection.Down) SetDifficulty(level + 1);
            if (data.moveDir == MoveDirection.Left) Select((selected + 2) % 3);
            if (data.moveDir == MoveDirection.Right) Select((selected + 1) % 3);
        }

        /// <inheritdoc/>
        public void OnSubmit(BaseEventData data)
        {
            if (Time.frameCount <= opened) return;
            gameObject.SetActive(false);
            confirm(albums[selected]);
        }

        /// <inheritdoc/>
        public void OnCancel(BaseEventData data)
        {
            gameObject.SetActive(false);
            cancel();
        }

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            var target = data.pointerPressRaycast.gameObject;
            if (target == difficulty.gameObject || target == vertical.gameObject) SetDifficulty(level + 1);
            else if (target == play.gameObject) OnSubmit(data);
            else if (target == back.gameObject) OnCancel(data);
            else
            {
                for (int i = 0; i < sleeves.Length; i++)
                    if (target == sleeves[i].gameObject) Select(i);
            }
        }
    }
}
