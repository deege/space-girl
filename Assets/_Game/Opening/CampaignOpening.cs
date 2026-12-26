using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SpaceGirl.CinematicLayout;

namespace SpaceGirl
{
    /// <summary>Shared coordinates, atlas sampling and timing for the illustrated sequences.</summary>
    internal static class CinematicLayout
    {
        /// <summary>Inset SVG bounds by half a texel to prevent seams.</summary>
        internal static Rect Bounds(Texture atlas, int x, int y, int w, int h) =>
            new((x + .5f) / atlas.width, 1 - (y + h - .5f) / atlas.height, (w - 1f) / atlas.width, (h - 1f) / atlas.height);

        /// <summary>Uses the Garden's 1280 by 720 coordinates inside the taller Deck canvas.</summary>
        internal static void Place(Graphic layer, float x, float y, float scale = 1, float angle = 0, bool mirror = false)
        {
            var rect = layer.rectTransform;
            rect.anchoredPosition = new Vector2(x - 640, 360 - y);
            rect.localScale = new Vector3(mirror ? -scale : scale, scale, 1);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
        }

        /// <summary>Expands a normalized timing interval into an eased motion.</summary>
        internal static float Ease(float t, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));
    }

    /// <summary>Three timed illustrations on the menu canvas. The flight clock stays stopped throughout.</summary>
    internal sealed class CampaignOpening : MonoBehaviour, ISubmitHandler, ICancelHandler, IPointerClickHandler
    {
        private Texture2D atlas;
        private FlightCels album;
        private Vector2 entrance;
        private Vector3 durations;
        private bool reduced;
        private IOpeningAudio sound;
        private Action finished;
        private float previous;
        private CanvasGroup dissolve;
        private RawImage space, earth, night, sun, left, right, winch, room, cage, dancers, glint, ship, trail;
        private RawImage dj, decks, booth, spill, leftShadow, rightShadow;
        private readonly RawImage[] lights = new RawImage[6];
        private Image body, arm, cape;
        private float start;
        internal float Elapsed => Time.unscaledTime - start;

        /// <summary>Builds separate layers from the editable atlas and returns the localized skip label.</summary>
        internal Text Play(ShortGardenArt art, FlightCels pilot, Vector2 target, bool reduceFlashes, IOpeningAudio audio, Action done)
        {
            atlas = art.opening;
            album = pilot;
            entrance = target;
            durations = Vector3.Max(Vector3.one * .1f, art.openingSeconds);
            reduced = reduceFlashes;
            sound = audio;
            finished = done;
            start = Time.unscaledTime;
            dissolve = gameObject.AddComponent<CanvasGroup>();
            ((RectTransform)transform).sizeDelta = new Vector2(1280, 800);
            Element<Image>("Matte", 1280, 800).color = RecordCarousel.Navy;

            space = Layer("Orbits", 0, 0, 1280, 800);
            earth = Layer("Earth", 1280, 0, 400, 400);
            night = Layer("City lights", 1780, 1024, 240, 240);
            room = Layer("Ballroom", 0, 800, 1280, 800);
            // Reuse the Run Ended booth. Only the DJ moves above the fixed turntables.
            dj = Layer("Evil DJ", 0, 0, 660, 307, art.ending);
            dj.rectTransform.pivot = new Vector2(.5f, 0);
            Place(dj, 249, 264);
            decks = Layer("Turntables", 0, 306, 660, 194, art.ending);
            booth = Layer("Bandstand", 0, 366, 332, 144, art.signalLost);
            Place(decks, 249, 338, .77f);
            Place(booth, 251, 500, 1.67f);
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i] = Layer("Spot", 1730, 400, 310, 340);
                light.rectTransform.pivot = new Vector2(.5f, 1);
                light.rectTransform.sizeDelta = new Vector2(260, 710);
            }
            spill = Layer("Spill", 336, 353, 156, 156, art.signalLost);
            Place(spill, 640, 235, 4.3f);
            sun = Layer("Sun", 1680, 0, 360, 360);
            left = Layer("Left claw", 1280, 400, 220, 340);
            right = Layer("Right claw", 1280, 400, 220, 340);
            left.rectTransform.pivot = right.rectTransform.pivot = new Vector2(180f / 220, 300f / 340);
            winch = Layer("Winch", 1500, 400, 230, 340);
            cage = Layer("Mirror cage", 1280, 760, 480, 480);
            glint = Layer("Reflection", 1780, 780, 240, 240);
            leftShadow = Layer("Stage left shadow", 492, 379, 88, 22, art.signalLost);
            rightShadow = Layer("Stage right shadow", 492, 379, 88, 22, art.signalLost);
            Place(leftShadow, 438, 690, 1.96f);
            Place(rightShadow, 784, 662, 1.85f);
            dancers = Layer("Dancers", 0, 1600, 1280, 440);
            trail = Layer("Rainbow exhaust", 1280, 1680, 760, 360);
            trail.rectTransform.pivot = new Vector2(1, .5f);
            ship = Layer("Getaway", 1280, 1260, 768, 410);
            cape = Element<Image>("Cape", 192, 112);
            arm = Element<Image>("Arm", 192, 112);
            body = Element<Image>("Heroine", 192, 112);
            var first = album.Body(0, 0);
            cape.rectTransform.pivot = arm.rectTransform.pivot = body.rectTransform.pivot = first.pivot / first.rect.size;

            var band = Element<Image>("Skip strip", 166, 48);
            band.color = RecordCarousel.Navy;
            Place(band, 1170, 676);
            var label = Element<Text>("Skip", 148, 42);
            Place(label, 1170, 676);
            label.fontSize = 23;
            label.alignment = TextAnchor.MiddleLeft;
            Show(0);
            return label;
        }

        /// <summary>Creates a centered element at the same pixel scale as the world camera.</summary>
        private T Element<T>(string title, int width, int height) where T : Graphic
        {
            var item = new GameObject(title, typeof(RectTransform)).AddComponent<T>();
            item.rectTransform.SetParent(transform, false);
            item.rectTransform.sizeDelta = new Vector2(width, height);
            return item;
        }

        /// <summary>Converts top-left SVG bounds to UVs, inset to avoid bleeding across cells.</summary>
        private RawImage Layer(string title, int x, int y, int width, int height, Texture2D source = null)
        {
            source ??= atlas;
            var image = Element<RawImage>(title, width, height);
            image.texture = source;
            image.uvRect = Bounds(source, x, y, width, height);
            return image;
        }

        /// <summary>Uses elapsed time so frame rate and gameplay pause cannot change the cut points.</summary>
        private void Update() => Show(Elapsed);

        /// <summary>Shares the same sun across the cut and reuses the orbit background for the chase.</summary>
        private void Show(float seconds)
        {
            bool theft = seconds < durations.x;
            bool chase = seconds >= durations.x + durations.y;
            bool reveal = !theft && !chase;
            space.enabled = !reveal;
            earth.enabled = night.enabled = left.enabled = right.enabled = winch.enabled = theft;
            sun.enabled = !chase;
            room.enabled = cage.enabled = dancers.enabled = reveal;
            dj.enabled = decks.enabled = booth.enabled = spill.enabled = reveal;
            leftShadow.enabled = rightShadow.enabled = reveal;
            glint.enabled = reveal && !reduced;
            foreach (var light in lights) light.enabled = reveal;
            ship.enabled = trail.enabled = body.enabled = arm.enabled = chase;
            cape.enabled = chase && album.Heroine == Heroine.DiscoQueen;

            if (theft) Theft(seconds / durations.x);
            else if (reveal) Reveal((seconds - durations.x) / durations.y);
            else if (seconds < durations.x + durations.y + durations.z)
                Chase((seconds - durations.x - durations.y) / durations.z);
            else Finish();
            previous = seconds;
        }

        /// <summary>Detect a cue crossed between frames while its shot is still active.</summary>
        private bool Crossed(float seconds) => previous < seconds && Elapsed >= seconds;

        /// <summary>Close both fingers about the sun before pulling the light out of Earth's atmosphere.</summary>
        private void Theft(float t)
        {
            const float closed = .53f, drain = .56f;
            if (Crossed(durations.x * closed)) sound.ClawClick();
            if (Crossed(durations.x * drain)) sound.PowerDown();
            float lift = Ease(t, .54f, .94f);
            float x = Mathf.Lerp(720, 640, lift);
            float y = Mathf.Lerp(407, 235, lift);
            float hinge = y - 158 - 435 * (1 - Ease(t, .04f, .42f));
            float spread = 39 * (1 - Ease(t, .34f, closed));
            Place(space, 640 - 21 * t, 360, 1.04f);
            Place(earth, 224 + 10 * t, 421, .94f);
            earth.color = Color.Lerp(Color.white, new Color(.13f, .14f, .32f), Ease(t, drain, .88f));
            Place(night, 224 + 10 * t, 421, .94f / .55f);
            night.color = new Color(1, 1, 1, Ease(t, .65f, .89f));
            space.color = Color.Lerp(Color.white, new Color(.44f, .5f, .8f), lift);
            Place(sun, x, y, 1, 25 * t);
            Place(left, x, hinge, 1, -spread);
            Place(right, x, hinge, 1, spread, true);
            Place(winch, x, hinge - 105);
        }

        /// <summary>Strike the bass cue on the lighting change, then hold the whole dance floor in frame.</summary>
        private void Reveal(float t)
        {
            const float beat = .09f;
            if (Crossed(durations.x + durations.y * beat)) sound.OpeningHit();
            float power = Ease(t, beat, reduced ? .43f : .14f);
            float sway = Mathf.Sin((t - beat) * Mathf.PI * 8) * power;
            var dim = new Color(.19f, .16f, .33f);
            room.color = Color.Lerp(dim, new Color(.62f, .54f, .79f), power);
            dj.color = decks.color = booth.color = dancers.color = Color.Lerp(dim, Color.white, power);
            spill.color = new Color(1, 1, 1, .65f * power);
            dj.rectTransform.localScale = new Vector3(.77f, .77f + .013f * sway, 1);
            Place(sun, 640, 235, 1, 25 + 60 * t);
            Place(cage, 640, 235, .86f, -12 + 24 * t);
            Place(glint, 517 + 46 * t, 125 - 36 * t, .28f + .14f * sway);
            Place(dancers, 640 + 9 * sway, 602 - 8 * Mathf.Abs(sway), 1.03f, sway);
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                var ink = i % 2 == 0 ? new Color(1, .64f, .24f) : new Color(.25f, .99f, 1);
                if (i == 0) ink = new Color(1, .78f, .36f);
                ink.a = power * (reduced ? .27f : i < 2 ? .34f : .5f);
                light.color = ink;
                Place(light, 640, 235, 1, (i - 2.5f) * 26 + (reduced ? 0 : sway * 7));
            }
        }

        /// <summary>Match the selected flight layers to the stationary tick-zero pilot before dissolving.</summary>
        private void Chase(float t)
        {
            space.color = Color.white;
            Place(space, 806 - 332 * t, 360, 1.3f);
            float escape = Ease(t, .32f, .78f);
            float x = 701 + 303 * t + 870 * escape;
            float y = 290 - 106 * t - 118 * escape;
            // Keep the wide end of the exhaust outside the frame as the ship accelerates.
            trail.rectTransform.sizeDelta = new Vector2(x + 112, 335);
            Place(trail, x - 151, y + 48, 1, 7);
            trail.color = new Color(1, 1, 1, 1 - Ease(t, .48f, .72f));
            Place(ship, x, y, .51f, 7);

            float arrival = Ease(t, 0, .32f);
            float settle = Ease(t, .45f, .79f);
            float scale = Mathf.Lerp(2.85f, 1, settle);
            float bank = Mathf.Lerp(9, -4.3f, settle);
            x = Mathf.Lerp(-90 + 542 * arrival, entrance.x, settle);
            y = Mathf.Lerp(475 - 100 * arrival, entrance.y, settle);
            int tick = settle >= 1 ? 0 : (int)(t * durations.z * GardenTuning.Hz);
            body.sprite = album.Body(0, tick);
            arm.sprite = album.Arm(-1);
            cape.sprite = album.Cape(tick);
            Place(cape, x, y, scale, bank);
            Place(arm, x, y, scale, bank);
            Place(body, x, y, scale, bank);
            dissolve.alpha = 1 - Ease(t, .79f, .99f);
        }

        /// <inheritdoc/>
        public void OnSubmit(BaseEventData data) => Finish();

        /// <inheritdoc/>
        public void OnCancel(BaseEventData data) => Finish();

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData data) => Finish();

        /// <summary>Retire the input target before handing off, even if a button lands on the last frame.</summary>
        private void Finish()
        {
            if (finished == null) return;
            var done = finished;
            finished = null;
            sound.StopTheft();
            gameObject.SetActive(false);
            Destroy(gameObject);
            done();
        }
    }
}
