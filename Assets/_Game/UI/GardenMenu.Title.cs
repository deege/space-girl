using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        [SerializeField, Tooltip("Text-free artwork behind the main menu.")] private Sprite concert;
        [SerializeField, Tooltip("Default title when Resources/Localization/Wordmarks/<locale> is missing. Clear to hide all titles.")]
        private Sprite wordmark;
        [SerializeField, Tooltip("Gold record used only on the selected menu row.")] private Sprite selection;
        [SerializeField, Tooltip("Light reflected from stars and helmet glass.")] private Sprite shine;
        [SerializeField, Tooltip("Vinyl and ribbon border for secondary menus.")] private Sprite encore;
        [SerializeField, Tooltip("Text-free turntable illustration shown while paused.")] private Sprite intermission;
        private RectTransform poster, logo, border, turntable;
        private RawImage backdrop;
        private readonly RectTransform[] stars = new RectTransform[5];
        private Vector2 ordinaryPosition;
        private float helpWidth;
        private Color helpColor;

        /// <summary>Use the selected language's title art when available.</summary>
        private Sprite TitleArtwork()
        {
            var localized = text.Locale == "en" ? null : Resources.Load<Sprite>("Localization/Wordmarks/" + text.Locale);
            return localized ? localized : wordmark;
        }

        /// <summary>Keep the whole title in one face when the script lacks an accent in a localized name.</summary>
        private Font HeadingFont(string heading)
        {
            if (!displayFont || string.IsNullOrEmpty(heading)) return hint.font;
            // HasCharacter can include OS fallbacks. Stay within Oleo's Latin-1 and punctuation coverage.
            foreach (char letter in heading)
                if (letter > 'ÿ' && letter is not ('Œ' or 'œ' or '’' or '‘' or '“' or '”' or '–' or '—' or '•'))
                    return hint.font;
            return displayFont;
        }

        /// <summary>Builds the printed layers below the existing interactive choices, preserving their navigation.</summary>
        private void BuildPoster()
        {
            ordinaryPosition = card.anchoredPosition;
            if (encore)
            {
                border = Print(overlay.transform, encore, 1280, 800, 0, 0);
                border.SetAsFirstSibling();
            }
            helpWidth = hint.GetComponent<LayoutElement>().preferredWidth;
            helpColor = hint.color;
            poster = new GameObject("Concert poster", typeof(RectTransform)).GetComponent<RectTransform>();
            poster.SetParent(overlay.transform, false);
            poster.SetAsFirstSibling();
            poster.sizeDelta = new Vector2(1280, 800);
            backdrop = new GameObject("Concert", typeof(RectTransform)).AddComponent<RawImage>();
            backdrop.rectTransform.SetParent(poster, false);
            backdrop.rectTransform.pivot = backdrop.rectTransform.anchorMin =
                backdrop.rectTransform.anchorMax = new Vector2(1, .5f);
            backdrop.rectTransform.anchoredPosition = Vector2.zero;
            backdrop.texture = concert.texture;
            backdrop.raycastTarget = false;
            if (wordmark) logo = Print(poster, TitleArtwork(), 478, 239, -395, 261, preserveAspect: true);
            stars[0] = Print(poster, shine, 32, 44, -51, 353);
            stars[1] = Print(poster, shine, 23, 32, 402, 302);
            stars[2] = Print(poster, shine, 29, 38, 163, -173);
            stars[3] = Print(poster, shine, 17, 23, 478, -203);
            stars[4] = Print(poster, shine, 18, 24, -204, -90);
            var version = new GameObject("Build version", typeof(RectTransform)).AddComponent<Text>();
            version.rectTransform.SetParent(poster, false);
            version.rectTransform.sizeDelta = new Vector2(180, 28);
            version.rectTransform.anchoredPosition = new Vector2(528, -374);
            version.font = hint.font;
            version.fontSize = 18;
            version.alignment = TextAnchor.MiddleRight;
            version.raycastTarget = false;
            version.color = RecordCarousel.White;
            version.text = $"v{Application.version}";
            version.gameObject.AddComponent<Shadow>().effectColor = RecordCarousel.Navy;
        }

        /// <summary>Creates a decorative layer that cannot take pointer events from the menu.</summary>
        private static RectTransform Print(Transform parent, Sprite art, int width, int height, int x, int y,
            bool preserveAspect = false)
        {
            var image = new GameObject(art.name, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = art;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        /// <summary>Restores the shared card and its pooled buttons when leaving the title screen.</summary>
        private void ShowPoster(bool active)
        {
            if (active && !poster) BuildPoster();
            if (turntable && turntable.gameObject.activeSelf)
            {
                overlay.color = RecordCarousel.Ocean;
                turntable.gameObject.SetActive(false);
                hint.GetComponent<LayoutElement>().ignoreLayout = false;
                kicker.fontSize = 21;
            }
            if (!poster) return;
            poster.gameObject.SetActive(active);
            if (border) border.gameObject.SetActive(!active);
            title.gameObject.SetActive(!active);
            kicker.gameObject.SetActive(!active);
            hint.GetComponent<LayoutElement>().preferredWidth = active ? 282 : helpWidth;
            hint.color = active ? RecordCarousel.White : helpColor;
            if (active) FitPoster();
            else
            {
                card.anchoredPosition = ordinaryPosition;
                card.localScale = Vector3.one;
            }
            foreach (var button in buttons) button.SetRecord(active ? selection : null);
        }

        /// <summary>Reuses the poster focus marker and keeps the device prompts over a plain footer.</summary>
        private void ShowIntermission()
        {
            if (!turntable)
            {
                turntable = Print(overlay.transform, intermission, 1280, 800, 0, 0);
                turntable.SetAsFirstSibling();
            }
            if (border) border.gameObject.SetActive(false);
            overlay.color = RecordCarousel.Ocean;
            turntable.gameObject.SetActive(true);
            hint.GetComponent<LayoutElement>().ignoreLayout = true;
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0, .5f);
            hint.rectTransform.sizeDelta = new Vector2(1160, 60);
            hint.rectTransform.anchoredPosition = new Vector2(580, -370);
            FitLine(title, 127, 530);
            FitLine(kicker, 23, 540);
            foreach (var button in buttons) button.SetRecord(selection);
            FitPoster();
        }

        /// <summary>Keeps the logo and menu choices inside the shorter 16:9 viewport.</summary>
        private void FitPoster()
        {
            float scale = frame.sizeDelta.y / 800;
            if (turntable && turntable.gameObject.activeSelf)
            {
                turntable.localScale = card.localScale = Vector3.one * scale;
                turntable.anchoredPosition = Vector2.right * (640 - 640 * scale);
                card.anchoredPosition = new Vector2(60, 16) * scale;
                return;
            }
            if (!poster || !poster.gameObject.activeSelf) return;
            // Fit the artwork by height and extend the clamped navy left edge on wider screens.
            float margin = 640 * (1 - scale);
            poster.localScale = card.localScale = Vector3.one * scale;
            poster.anchoredPosition = new Vector2(margin, 0);
            backdrop.rectTransform.sizeDelta = new Vector2(1280 / scale, 800);
            backdrop.uvRect = new Rect(1 - 1 / scale, 0, 1 / scale, 1);
            card.anchoredPosition = new Vector2(68 * scale + margin, (logo ? -114 : 0) * scale);
            if (logo) logo.anchoredPosition = new Vector2(-395 - margin / scale, 261);
        }

        /// <summary>Gently varies the printed glints while leaving the focus indicator steady.</summary>
        private void LateUpdate()
        {
            if (!poster || !poster.gameObject.activeInHierarchy) return;
            for (int i = 0; i < stars.Length; i++)
            {
                float size = displaySettings.Current.reduceFlashes ? .7f :
                    .7f + .35f * Mathf.Sin(Time.unscaledTime * 1.9f + i * 2.4f);
                stars[i].localScale = Vector3.one * size;
            }
        }
    }
}
