using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        private GameObject albumRow;

        /// <summary>Fits the reached stages between the menu heading and Back, in campaign order.</summary>
        private void ShowAlbums(IReadOnlyList<CampaignStage> stages, Texture2D vinyl, Action<AudioClip[]> preview,
            int focus, Action<int> select, Action back)
        {
            const int gap = 18;
            int width = Mathf.Min(282, Mathf.FloorToInt((card.rect.width + gap) / stages.Count) - gap);
            int height = width + 46;
            int peek = width / 4;
            albumRow = new GameObject("Stage albums", typeof(RectTransform));
            albumRow.transform.SetParent(card, false);
            albumRow.transform.SetSiblingIndex(firstChoice.transform.parent.GetSiblingIndex());
            var row = albumRow.AddComponent<LayoutElement>();
            row.preferredWidth = card.rect.width;
            row.preferredHeight = height + peek;

            var albums = new GardenMenuButton[stages.Count];
            for (int i = 0; i < stages.Count; i++)
            {
                int index = i;
                var button = Instantiate(firstChoice, albumRow.transform);
                albums[i] = button;
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height + peek);
                rect.anchoredPosition = new Vector2(i * (width + gap), 0);
                DrawAlbum(button, stages[i].practiceCover, vinyl, width, height, peek,
                    active => preview(active ? stages[index].musicPlaylist : null));
                button.Bind(text.FromSource(stages[i].title), () => { if (Time.frameCount > menuFrame) select(index); },
                    () => { if (Time.frameCount > menuFrame) back(); });
            }
            for (int i = 0; i < albums.Length; i++)
                albums[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? albums[i - 1] : null,
                    selectOnRight = i + 1 < albums.Length ? albums[i + 1] : null,
                    selectOnDown = firstChoice
                };
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            navigation.SetSelectedGameObject(albums[focus].gameObject);
        }

        /// <summary>Layers the sliding vinyl behind the stage illustration and its localized title.</summary>
        private static void DrawAlbum(GardenMenuButton button, Sprite cover, Texture2D vinyl, int width, int height,
            int peek, Action<bool> preview)
        {
            int size = width - 12;
            var disc = new GameObject("Vinyl", typeof(RectTransform)).AddComponent<RawImage>();
            disc.texture = vinyl;
            disc.rectTransform.SetParent(button.transform, false);
            disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = disc.rectTransform.pivot = new Vector2(.5f, 1);
            disc.rectTransform.sizeDelta = Vector2.one * size;
            button.gameObject.AddComponent<PracticeRecord>().Initialize(disc.rectTransform, peek, preview);
            var sleeve = new GameObject("Sleeve", typeof(RectTransform)).AddComponent<Image>();
            sleeve.rectTransform.SetParent(button.transform, false);
            sleeve.rectTransform.sizeDelta = new Vector2(width, height);
            sleeve.rectTransform.anchoredPosition = new Vector2(0, -peek * .5f);
            button.image.color = Color.clear;
            button.image.raycastTarget = false;
            button.targetGraphic = sleeve;
            var palette = button.colors;
            palette.normalColor = new Color32(30, 80, 123, 255);
            button.colors = palette;

            if (cover) Print(sleeve.transform, cover, size, size, 0, 23);

            var label = button.GetComponentInChildren<Text>();
            label.transform.SetAsLastSibling();
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(.5f, 0);
            label.rectTransform.sizeDelta = new Vector2(width - 8, 52);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = width < 230 ? 18 : 23;
            FitCaption(label);
        }
    }
}
