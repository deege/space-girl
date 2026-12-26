using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        /// <inheritdoc/>
        public void AttackStages(CampaignStage[] stages, CampaignStage focus,
            Action<CampaignStage> preview, Action<CampaignStage> pick, Action back)
        {
            Show(text["practice.select"], text["challenge.attack"],
                stages.Length == 0 ? text["practice.locked"] : "", back,
                new[] { (text["menu.back"], back) }, settings: true);
            if (stages.Length > 0)
                ShowAlbums(stages, preview, Math.Max(0, Array.IndexOf(stages, focus)), i => pick(stages[i]), back);
        }

        /// <inheritdoc/>
        public void Board(string challenge, string mode, string stage, PracticeDifficulty difficulty, ArcadeScore[] scores,
            ArcadeScore result, Action start, Action back)
        {
            string category = text.Upper(text["practice." + difficulty]);
            if (stage != null) category += "   ·   " + text.Upper(text.FromSource(stage));
            string details = result == null ? text["challenge.kit"] :
                text[result.cleared ? "results.clear" : "results.ended"] + $"    {result.points.ToString("D6", text.Numbers)}";
            if (scores == null || scores.Length == 0)
                details += "\n\n" + text[scores == null ? "records.failed" : "challenge.empty"];
            var choices = new List<(string, Action)>
            {
                (text[result == null ? "challenge.start" : "challenge.restart"], start),
                (text[result == null ? "menu.back" : "menu.arcade"], back)
            };
            if (Online != null)
                choices.Insert(1, (Online.Name, () => OpenService(OnlineSettings.Board(challenge, difficulty.ToString()),
                    category, mode, () => Board(challenge, mode, stage, difficulty, scores, result, start, back))));
            Show(category, mode, details, back, choices);
            if (scores != null && scores.Length > 0)
                ShowScoreRows(scores.Select(s => (text["record." + s.heroine] +
                    (s.cleared ? "    " + text["results.clear"] : ""), s.points.ToString("D6", text.Numbers))).ToArray());
        }

        internal OnlineRecords Online { get; set; }
        private GameObject scoreRows;

        /// <summary>Present native sheets on mobile and render Steam global scores without trusting player markup.</summary>
        private void OpenService(string board, string category, string heading, Action back)
        {
            var options = new[] { (text["menu.back"], back) };
            Show(Online.Name + "  ·  " + category, heading, "…", back, options, settings: true);
            int frame = menuFrame;
            Online.Open(board, (success, rows) =>
            {
                if (!this || frame != menuFrame) return;
                if (success && rows == null) { back(); return; }
                string message = !success ? text["online.failed"] : rows.Length == 0 ? text["challenge.empty"] : "";
                Show(Online.Name + "  ·  " + category, heading, message, back, options, settings: true);
                if (success && rows.Length > 0)
                    ShowScoreRows(rows.Select(row => (row.name, text.Number(row.points))).ToArray());
            });
        }

        /// <summary>Align live names and values in the space between the menu title and its choices.</summary>
        private void ShowScoreRows((string name, string value)[] rows, int? awardOffset = null)
        {
            const int width = 690;
            int height = awardOffset.HasValue ? 60 : 39;
            scoreRows = new GameObject("Score rows", typeof(RectTransform));
            scoreRows.transform.SetParent(card, false);
            scoreRows.transform.SetSiblingIndex(firstChoice.transform.parent.GetSiblingIndex());
            var layout = scoreRows.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = rows.Length * height;
            for (int i = 0; i < rows.Length; i++)
            {
                int y = i * height;
                var line = new GameObject("Divider", typeof(Image)).GetComponent<Image>();
                line.rectTransform.SetParent(scoreRows.transform, false);
                Place(line.rectTransform, 0, y + height, width, 1);
                line.color = new Color(1, 1, 1, .25f);
                line.raycastTarget = false;
                Column((awardOffset.GetValueOrDefault() + i + 1).ToString("D2", text.Numbers), 0, 46, RecordCarousel.Gold);
                if (awardOffset.HasValue)
                {
                    string[] parts = rows[i].name.Split(new[] { "  —  " }, StringSplitOptions.None);
                    Column(parts[0], 56, 470, RecordCarousel.White, offset: -13);
                    Column(parts[1], 56, 630, RecordCarousel.White, offset: 13, size: 18);
                }
                else Column(rows[i].name, 56, 470, RecordCarousel.White);
                Column(rows[i].value, 536, 154, RecordCarousel.Gold, TextAnchor.MiddleRight, awardOffset.HasValue ? -13 : 0);

                /// <summary>Size one localized cell without shrinking the other columns.</summary>
                void Column(string value, int x, int span, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, int offset = 0, int size = 22)
                {
                    var cell = new GameObject("Cell", typeof(Text)).GetComponent<Text>();
                    cell.rectTransform.SetParent(scoreRows.transform, false);
                    Place(cell.rectTransform, x, y + height / 2 + offset, span, 39);
                    cell.font = hint.font;
                    cell.alignment = alignment;
                    cell.color = color;
                    cell.raycastTarget = false;
                    cell.supportRichText = false;
                    cell.text = value;
                    FitLine(cell, size, span);
                }
            }
            foreach (var button in buttons)
            {
                if (!button.gameObject.activeSelf) continue;
                button.GetComponent<LayoutElement>().preferredWidth = 302;
                button.SetRecord(selection);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        /// <summary>Remove the outgoing table before the shared card measures the next page.</summary>
        private void HideScoreRows()
        {
            if (!scoreRows) return;
            scoreRows.SetActive(false);
            Destroy(scoreRows);
            scoreRows = null;
        }

        /// <summary>Separate ranked campaign totals from stage personal bests, including older clear history.</summary>
        private void Records(CampaignClearLedger ledger, CampaignStage[] stages, Action back)
        {
            /// <summary>Return to the local record categories.</summary>
            void Index() => Show(text.Upper(text["menu.arcade"]), text["menu.records"], text["menu.select"], back,
                new (string, Action)[]
                {
                    (text["records.ranked"], () => Table(PracticeDifficulty.Normal, false)),
                    (text["records.best"], () => Table(PracticeDifficulty.Normal, true)),
                    (text["records.awards"], () => Awards(0)),
                    (text["menu.back"], back)
                }, settings: true);

            /// <summary>Keep the current category while moving between the three difficulty tables.</summary>
            void Table(PracticeDifficulty level, bool personal)
            {
                string key = level.ToString();
                var leaders = personal ? Array.Empty<CampaignStageClear>() : ledger.Leaders(key);
                string category = text.Format("records.category", text.Upper(text["menu.records"]), text.Upper(text["practice." + key]));
                var choices = new List<(string, Action)>
                {
                    (text["records.next"], () => Table((PracticeDifficulty)(((int)level + 1) % 3), personal)),
                    (text["menu.back"], Index)
                };
                if (!personal && Online != null)
                    choices.Insert(1, (Online.Name, () => OpenService(OnlineSettings.Board("campaign", key),
                        category, text["records.ranked"], () => Table(level, false))));
                Show(category, text[personal ? "records.best" : "records.ranked"],
                    !personal && leaders.Length == 0 ? text["records.empty"] : "", Index, choices);
                if (personal)
                    ShowScoreRows(stages.Select(s => (text.FromSource(s.title),
                        ledger.Best(s.stageId, key)?.ToString("D6", text.Numbers) ?? "—")).ToArray());
                else if (leaders.Length > 0)
                    ShowScoreRows(leaders.Select(c => (text["record." + c.heroine], c.totalScore.ToString("D6", text.Numbers))).ToArray());
            }

            /// <summary>Keep locked goals visible alongside earned awards.</summary>
            void Awards(int page, int focus = 0)
            {
                const int pageSize = 5;
                var ids = CampaignClearLedger.Awards;
                int pages = ids.Count / pageSize;
                int earned = ids.Count(ledger.unlocked.Contains);
                string category = $"{text.Upper(text["menu.records"])}    {earned.ToString(text.Numbers)} / {ids.Count.ToString(text.Numbers)}";
                string heading = $"{text["records.awards"]}   {(page + 1).ToString(text.Numbers)} / {pages.ToString(text.Numbers)}";
                var choices = new List<(string, Action)>
                {
                    (text["records.more"], () => Awards((page + 1) % pages)),
                    (text["records.previous"], () => Awards((page + pages - 1) % pages, 1)),
                    (text["menu.back"], Index)
                };
                if (Online != null)
                    choices.Insert(2, (Online.Name, () => OpenService(null, text["menu.records"], text["records.awards"], () => Awards(page, 2))));
                Show(category, heading, "", Index, choices, settings: true, focus: focus);
                ShowScoreRows(ids.Skip(page * pageSize).Take(pageSize).Select(id => (text["award." + id],
                    text[ledger.unlocked.Contains(id) ? "records.earned" : "records.locked"])).ToArray(), page * pageSize);
            }

            Index();
        }
    }
}
