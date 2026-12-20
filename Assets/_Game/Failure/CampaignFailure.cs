using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>A single silent animation clipped to the campaign scorecard's portrait slot.</summary>
    internal sealed class CampaignFailure : MonoBehaviour
    {
        private RawImage scan, snow, cage, dj, beam, dancer, listener, pupil;
        private Image picture, line;
        private bool reduced;
        internal float Progress { get; private set; }

        /// <summary>Use the selected pilot's result illustration for the live feed beside the score.</summary>
        internal IEnumerator Play(Image portrait, ShortGardenArt art, bool reduceFlashes)
        {
            var frame = (RectTransform)transform;
            frame.SetParent(portrait.transform, false);
            frame.sizeDelta = portrait.rectTransform.sizeDelta;
            gameObject.AddComponent<RectMask2D>();
            reduced = reduceFlashes;

            var sky = Layer("Orbit", art.opening, 0, 145, 885, 550, 283, 175, .65f);
            sky.color = new Color(.5f, .56f, .8f);
            var earth = Layer("Earth", art.opening, 1280, 0, 400, 400, 132, 164, .54f);
            earth.color = new Color(.16f, .19f, .4f);
            Layer("Night", art.opening, 1780, 1024, 240, 240, 132, 164, .54f / .55f);

            BuildDisco(art);

            var screen = Item<Image>("Screen", 380, 157, 222, 178);
            screen.color = Color.black;
            screen.gameObject.AddComponent<RectMask2D>();
            picture = Item<Image>("Transmission", 380, 157, 222, 314);
            picture.rectTransform.SetParent(screen.rectTransform, false);
            picture.sprite = portrait.sprite;
            picture.rectTransform.anchoredPosition = Vector2.down * 55;
            snow = Layer("Static", art.signalLost, 856, 320, 111, 89, 380, 157, 2);
            scan = Layer("Scan lines", art.signalLost, 580, 330, 224, 176, 380, 157, 1);
            line = Item<Image>("Carrier", 380, 157, 209, 4);
            line.color = Color.white;
            Layer("Receiver", art.signalLost, 0, 0, 565, 360, 282.5f, 180, 1);
            return Transmit(Mathf.Clamp(art.signalSeconds, 2, 3));
        }

        /// <summary>Align the stage with the arch and light the decks and floor from the hanging sun.</summary>
        private void BuildDisco(ShortGardenArt art)
        {
            const float boothX = 181, sunX = 434, sunY = 443;
            var room = Layer("Dance floor", art.opening, 0, 820, 1280, 780, boothX, 557, .65f);
            room.color = new Color(.62f, .54f, .79f);
            Layer("Suspension", art.signalLost, 512, 410, 8, 96, sunX, sunY - 93, 1);
            Spotlight(25, new Color(.28f, .86f, 1, .5f));
            Spotlight(-22, new Color(1, .42f, .77f, .5f));

            // The head nods behind the hands. Keep the records and stage fixed to the floor.
            dj = Layer("Evil DJ", art.ending, 0, 0, 660, 314, boothX, 402, .46f);
            Layer("Turntables", art.ending, 0, 306, 660, 194, boothX, 515, .46f);
            Layer("Bandstand", art.signalLost, 0, 366, 332, 144, boothX + 1, 612, 1);
            beam = Spotlight(-64, new Color(1, .78f, .36f, .34f));
            Layer("Spill", art.signalLost, 336, 353, 156, 156, sunX, sunY + 28, 2.15f).color = new Color(1, 1, 1, .65f);
            Layer("Stolen sun", art.opening, 1680, 0, 360, 360, sunX, sunY, .51f);
            cage = Layer("Mirror ball", art.opening, 1280, 760, 480, 480, sunX, sunY, .44f);
            Layer("Dancer shadow", art.signalLost, 492, 379, 88, 22, 302, 768, 1.48f);
            Layer("Listener shadow", art.signalLost, 492, 379, 88, 22, 454, 763, 1.76f);
            dancer = Layer("Dancer", art.ending, 660, 128, 180, 300, 302, 665, .75f);
            listener = Layer("Headphones", art.signalLost, 569, 0, 300, 310, 454, 659, .76f);
            pupil = Layer("Glance", art.signalLost, 888, 24, 80, 80, 454, 624, .76f);

            /// <summary>Cast the opening's lights from the center of the stolen sun.</summary>
            RawImage Spotlight(float angle, Color ink)
            {
                var light = Layer("Spotlight", art.opening, 1730, 400, 310, 340, sunX, sunY, 1);
                light.rectTransform.pivot = new Vector2(.5f, 1);
                light.rectTransform.sizeDelta = new Vector2(150, 450);
                light.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                light.color = ink;
                return light;
            }
        }

        /// <summary>Collapse the feed once. The music and the other dancer miss no beats.</summary>
        private IEnumerator Transmit(float seconds)
        {
            var dancerRest = dancer.rectTransform.anchoredPosition;
            var djRest = dj.rectTransform.anchoredPosition;
            var listenerRest = listener.rectTransform.anchoredPosition;
            do
            {
                float t = Progress;
                TuneOut(t);

                float beat = Mathf.Sin(8 * Mathf.PI * t);
                dj.rectTransform.anchoredPosition = djRest + Vector2.up * (2.5f * beat);
                if (!reduced) beam.rectTransform.localRotation = Quaternion.Euler(0, 0, -64 + 9 * Mathf.Sin(2 * Mathf.PI * t));
                cage.rectTransform.localRotation = Quaternion.Euler(0, 0, 80 * t - 40);
                dancer.uvRect = Bounds(beat >= 0 ? 660 : 840, 128, 180, 300, 1024);
                dancer.rectTransform.anchoredPosition = dancerRest + new Vector2(6 * beat, 8 * Mathf.Abs(beat));
                float glance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .49f, t))
                    - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, .72f, t));
                var center = listenerRest + Vector2.up * (6 * beat * (1 - glance));
                listener.rectTransform.anchoredPosition = center;
                pupil.rectTransform.anchoredPosition = center + new Vector2(-10 + 5 * glance, 35 + 12 * glance);
                if (t >= 1) yield break;
                yield return null;
                Progress = Mathf.Min(1, Progress + Time.unscaledDeltaTime / seconds);
            } while (true);
        }

        /// <summary>Sample moving patches of TV snow, then collapse the raster to a single white line.</summary>
        private void TuneOut(float t)
        {
            float interference = Mathf.InverseLerp(.16f, .22f, t);
            picture.color = new Color(1, 1, 1, 1 - interference);
            float height = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.38f, .49f, t));
            int frame = reduced ? 0 : Mathf.FloorToInt(t * 60);
            snow.uvRect = Bounds(856 + frame * 29 % 49, 320 + frame * 43 % 71, 111, 89, snow.texture.width, snow.texture.height);
            snow.color = new Color(1, 1, 1, interference * (reduced ? .55f : 1));
            snow.rectTransform.localScale = scan.rectTransform.localScale = new Vector3(1, height, 1);
            line.enabled = !reduced && t >= .47f && t < .63f;
            line.rectTransform.localScale = new Vector3(1 - Mathf.InverseLerp(.56f, .63f, t), 1, 1);
        }

        /// <summary>Place a non-interactive graphic in the 565 by 800 portrait coordinates.</summary>
        private T Item<T>(string title, float x, float y, float width, float height) where T : Graphic
        {
            var item = new GameObject(title, typeof(RectTransform)).AddComponent<T>();
            item.raycastTarget = false;
            item.rectTransform.SetParent(transform, false);
            item.rectTransform.sizeDelta = new Vector2(width, height);
            item.rectTransform.anchoredPosition = new Vector2(x - 282.5f, 400 - y);
            return item;
        }

        /// <summary>Sample one cell from the shared space, disco or receiver sheets.</summary>
        private RawImage Layer(string title, Texture2D atlas, int left, int top, int w, int h, float x, float y, float scale)
        {
            var image = Item<RawImage>(title, x, y, w * scale, h * scale);
            image.texture = atlas;
            image.uvRect = Bounds(left, top, w, h, atlas.width, atlas.height);
            return image;
        }

        /// <summary>Inset each edge by half a texel to keep adjacent artwork out of the frame.</summary>
        private static Rect Bounds(int x, int y, int w, int h, int width, int height = 1024) =>
            new((x + .5f) / width, 1 - (y + h - .5f) / height, (w - 1f) / width, (h - 1f) / height);

        /// <summary>Discard the still image when the pooled scorecard closes.</summary>
        private void OnDisable() => Destroy(gameObject);
    }
}
