using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>One editable printed credit on the back sleeve.</summary>
    [System.Serializable]
    internal struct SleeveCredit
    {
        [Tooltip("Role or contribution above the credit.")] public string role;
        [Tooltip("Verified name or product as it should appear in print.")] public string name;
    }

    /// <summary>Two illustrated shots and a scrolling back sleeve on the existing menu canvas.</summary>
    internal sealed class CampaignEnding : MonoBehaviour, ISubmitHandler, ICancelHandler, IPointerClickHandler
    {
        private RectTransform sunrise, disco, sleeve, roll;
        private RawImage space, earth, cities, glow, sun, spark, room, dj, ball, cage, crowd, beam, dancer, record;
        private Image cape, arm, body;
        private FlightCels pilot;
        private Font font;
        private Vector3 seconds;
        private float start, travel;
        private bool reduced, skipped;
        internal float Elapsed => Time.unscaledTime - start;

        /// <summary>Build the three shots once and expose the skip label for the current device.</summary>
        internal Text Play(ShortGardenArt art, FlightCels album, SleeveCredit[] rows, Font face, Sprite logo, bool reduceFlashes)
        {
            pilot = album;
            font = face;
            reduced = reduceFlashes;
            seconds = Vector3.Max(art.endingSeconds, Vector3.one * .1f);
            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(1280, 800);
            Paper(root, "Matte", 1280, 800, 640, 360, RecordCarousel.Navy);
            sunrise = Group(root, "First light");
            space = Cell(sunrise, "Orbits", art.opening, 0, 0, 1280, 800);
            glow = Cell(sunrise, "Dawn", art.ending, 0, 512, 512, 512);
            sun = Cell(sunrise, "Sun", art.opening, 1680, 0, 360, 360);
            earth = Cell(sunrise, "Earth", art.opening, 1280, 0, 400, 400);
            cities = Cell(sunrise, "City lights", art.opening, 1780, 1024, 240, 240);
            cape = Item<Image>(sunrise, "Cape", 192, 112);
            arm = Item<Image>(sunrise, "Arm", 192, 112);
            body = Item<Image>(sunrise, "Heroine", 192, 112);
            spark = Cell(sunrise, "Sunlight", art.opening, 1780, 780, 240, 240);
            var first = pilot.Body(0, 0);
            cape.rectTransform.pivot = arm.rectTransform.pivot = body.rectTransform.pivot = first.pivot / first.rect.size;
            cape.enabled = pilot.Heroine == Heroine.DiscoQueen;
            arm.sprite = pilot.Arm(-1);

            disco = Group(root, "Last dance");
            room = Cell(disco, "Ballroom", art.opening, 0, 800, 1280, 800);
            dj = Cell(disco, "DJ", art.ending, 0, 0, 660, 500);
            ball = Cell(disco, "Mirror ball", art.ending, 512, 512, 512, 512);
            cage = Cell(disco, "Cage", art.opening, 1280, 760, 480, 480);
            crowd = Cell(disco, "Crowd", art.opening, 0, 1600, 1280, 440);
            beam = Cell(disco, "Emergency light", art.opening, 1730, 400, 310, 340);
            dancer = Cell(disco, "Still dancing", art.ending, 660, 128, 180, 300);
            Place(Cell(disco, "Exit", art.ending, 660, 0, 360, 128), 1034, 325, .56f);
            Place(ball, 764, 211, .52f);
            Place(crowd, 640, 559, 1.03f);
            Place(beam, 1034, 492, 1.05f);

            sleeve = Group(root, "Back sleeve");
            Credits(art, logo, rows);
            Paper(root, "Skip strip", 166, 48, 1170, 676, RecordCarousel.Navy);
            start = Time.unscaledTime;
            return Label(root, "", 1170, 676, 148, 23, Color.white);
        }

        /// <summary>Use one clock and a single exit for natural completion, submit, cancel and touch.</summary>
        internal bool Advance()
        {
            float time = Elapsed;
            if (skipped || time >= seconds.x + seconds.y + seconds.z) return false;
            sunrise.gameObject.SetActive(time < seconds.x);
            disco.gameObject.SetActive(time >= seconds.x && time < seconds.x + seconds.y);
            sleeve.gameObject.SetActive(time >= seconds.x + seconds.y);
            if (sunrise.gameObject.activeSelf) ReturnSun(time / seconds.x);
            else if (disco.gameObject.activeSelf) Blackout((time - seconds.x) / seconds.y);
            else
            {
                float t = (time - seconds.x - seconds.y) / seconds.z;
                roll.anchoredPosition = Vector2.up * (travel * Mathf.InverseLerp(.16f, .84f, t));
                Place(record, 411, 421, 1, -t * 180);
            }
            return true;
        }

        /// <summary>Fly the sun over the dark limb and return it to its original orbital mark.</summary>
        private void ReturnSun(float t)
        {
            float arch = Ease(t, 0, .78f);
            float x = Mathf.Lerp(234, 720, arch);
            float y = 407 - 182 * Mathf.Sin(arch * Mathf.PI);
            float day = Ease(t, .19f, .76f);
            Place(space, 619 + 21 * day, 360, 1.04f);
            space.color = Color.Lerp(new Color(.44f, .5f, .8f), Color.white, day);
            Place(sun, x, y, 1, 25 * (1 - t));
            Place(glow, x, y, 1.9f + day * .55f, -18 * t);
            glow.color = new Color(1, 1, 1, Ease(t, .06f, .4f) * (reduced ? .35f : .78f));
            Place(earth, 234 - 10 * day, 421, .94f);
            Place(cities, 234 - 10 * day, 421, .94f / .55f);
            earth.color = Color.Lerp(new Color(.13f, .14f, .32f), Color.white, day);
            cities.color = new Color(1, 1, 1, 1 - day);
            int tick = (int)(t * seconds.x * GardenTuning.Hz);
            body.sprite = pilot.Body(0, tick);
            cape.sprite = pilot.Cape(tick);
            float release = Ease(t, .62f, 1);
            float bank = 14 * Mathf.Cos(arch * Mathf.PI) + 23 * release;
            Place(spark, x + 144, y - 43, .33f, t * 36);
            spark.color = new Color(1, 1, .8f, reduced ? 0 : Ease(t, .15f, .35f) * (1 - release));
            x += 273 + 67 * release;
            y -= 34 + 74 * release;
            Place(cape, x, y, 2.1f, bank);
            Place(arm, x, y, 2.1f, bank);
            Place(body, x, y, 2.1f, bank);
        }

        /// <summary>Stop the decks and mirror ball together. Only the alien in the exit light keeps time.</summary>
        private void Blackout(float t)
        {
            float off = Ease(t, .29f, reduced ? .62f : .47f);
            float beat = Mathf.Sin(t * Mathf.PI * 12);
            room.color = crowd.color = Color.Lerp(Color.white, new Color(.085f, .08f, .2f), off);
            dj.color = Color.Lerp(Color.white, new Color(.23f, .14f, .32f), off);
            ball.color = Color.Lerp(Color.white, new Color(.07f, .08f, .18f), off);
            cage.color = Color.Lerp(Color.white, new Color(.28f, .28f, .46f), off);
            Place(dj, 332, 266 + 9 * beat * (1 - off) + 31 * off, .99f, -4 * off);
            Place(cage, 764, 211, .78f, Mathf.Min(.47f, t) * 45 - 12);
            beam.color = new Color(.36f, 1, .6f, .08f + .42f * off);
            dancer.uvRect = Bounds((Texture2D)dancer.texture, beat > 0 ? 660 : 840, 128, 180, 300);
            Place(dancer, 1034 + 13 * beat, 509 - 9 * Mathf.Abs(beat), .97f, 5 * beat);
        }

        /// <summary>Print four rows at a time with a hold at both ends of the roll.</summary>
        private void Credits(ShortGardenArt art, Sprite logo, SleeveCredit[] rows)
        {
            var cream = new Color32(255, 238, 191, 255);
            var ink = RecordCarousel.Navy;
            Paper(sleeve, "Stock", 1280, 800, 640, 360, cream);
            int stripe = 0;
            foreach (var color in new[] { RecordCarousel.Pink, RecordCarousel.Orange, RecordCarousel.Gold })
            {
                Paper(sleeve, "Stripe", 1280, 15, 640, 20 + stripe, color);
                Paper(sleeve, "Stripe", 1280, 15, 640, 698 - stripe, color);
                stripe += 15;
            }
            var title = Item<Image>(sleeve, "Title", 354, 172);
            title.sprite = logo;
            title.preserveAspect = true;
            Place(title, 305, 151);
            record = Item<RawImage>(sleeve, "Vinyl", 361, 361);
            record.texture = art.vinyl;
            var border = Paper(sleeve, "Jacket", 365, 365, 247, 432, ink);
            var cover = Item<RawImage>(border.rectTransform, "Album", 352, 352);
            cover.texture = art.sleeves;
            cover.uvRect = new Rect((int)pilot.Heroine / 3f, 0, 1f / 3, 1);
            Place(border, 247, 441, .97f, 4);
            Label(sleeve, "LP     /     STEREO", 833, 118, 350, 27, ink);
            Label(sleeve, "33 1/3 RPM", 1133, 118, 148, 26, ink);
            Paper(sleeve, "Rule", 542, 5, 929, 145, ink);
            Paper(sleeve, "Rule", 542, 5, 929, 606, ink);
            var window = Group(sleeve, "Credit window");
            window.sizeDelta = new Vector2(550, 432);
            window.anchoredPosition = new Vector2(289, -16);
            window.gameObject.AddComponent<RectMask2D>();
            roll = Group(window, "Credits");
            int row = 0;
            foreach (var credit in rows)
            {
                int y = 176 + row * 108;
                Label(roll, credit.role, 640, y, 534, 23, new Color32(173, 30, 74, 255));
                Label(roll, credit.name, 640, y + 36, 534, 39, ink);
                row++;
            }
            travel = Mathf.Max(0, row - 4) * 108;
        }

        /// <summary>Group the layers under a single visibility or scrolling transform.</summary>
        private static RectTransform Group(Transform parent, string title)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Size a graphic in reference pixels on its parent plate.</summary>
        private static T Item<T>(Transform parent, string title, int width, int height) where T : Graphic
        {
            var rect = Group(parent, title);
            rect.sizeDelta = new Vector2(width, height);
            return rect.gameObject.AddComponent<T>();
        }

        /// <summary>Create a solid print layer.</summary>
        private static Image Paper(Transform parent, string title, int width, int height, int x, int y, Color color)
        {
            var layer = Item<Image>(parent, title, width, height);
            layer.color = color;
            Place(layer, x, y);
            return layer;
        }

        /// <summary>Fit each editable line independently to preserve the role and name hierarchy.</summary>
        private Text Label(Transform parent, string value, int x, int y, int width, int size, Color color)
        {
            var label = Item<Text>(parent, "Line", width, size + 18);
            label.font = font;
            label.color = color;
            label.text = value;
            label.alignment = TextAnchor.MiddleLeft;
            GardenMenu.FitLine(label, size, width);
            Place(label, x, y);
            return label;
        }

        /// <summary>Keep each illustration independently movable without importing a sprite sheet.</summary>
        private static RawImage Cell(Transform parent, string title, Texture2D atlas, int x, int y, int w, int h)
        {
            var layer = Item<RawImage>(parent, title, w, h);
            layer.texture = atlas;
            layer.uvRect = Bounds(atlas, x, y, w, h);
            return layer;
        }

        /// <summary>Inset SVG bounds by half a texel to prevent seams.</summary>
        private static Rect Bounds(Texture2D atlas, int x, int y, int w, int h) =>
            new((x + .5f) / atlas.width, 1 - (y + h - .5f) / atlas.height, (w - 1f) / atlas.width, (h - 1f) / atlas.height);

        /// <summary>Use the opening's 720-line composition, with overscan above and below on Deck.</summary>
        private static void Place(Graphic item, float x, float y, float scale = 1, float angle = 0)
        {
            item.rectTransform.anchoredPosition = new Vector2(x - 640, 360 - y);
            item.rectTransform.localScale = new Vector3(scale, scale, 1);
            item.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        /// <summary>Ease a cue within its shot's normalized time.</summary>
        private static float Ease(float t, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        /// <inheritdoc/>
        public void OnSubmit(BaseEventData data) => skipped = true;

        /// <inheritdoc/>
        public void OnCancel(BaseEventData data) => skipped = true;

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData data) => skipped = true;
    }
}
