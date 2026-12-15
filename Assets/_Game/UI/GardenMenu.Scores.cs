using System;
using System.Linq;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        /// <inheritdoc/>
        public void AttackStages(CampaignStage[] stages, UnityEngine.Texture2D vinyl,
            Action<UnityEngine.AudioClip[]> preview, Action<CampaignStage> pick, Action back)
        {
            Show(text["practice.select"], text["challenge.attack"],
                text[stages.Length == 0 ? "practice.locked" : "challenge.kit"], back,
                new[] { (text["menu.back"], back) }, settings: true);
            if (stages.Length > 0) ShowAlbums(stages, vinyl, preview, 0, i => pick(stages[i]), back);
        }

        /// <inheritdoc/>
        public void Board(string mode, string stage, PracticeDifficulty difficulty, ArcadeScore[] scores,
            ArcadeScore result, Action start, Action back)
        {
            string category = text["practice." + difficulty];
            if (stage != null) category += "   ·   " + text.FromSource(stage);
            string details = result == null ? text["challenge.kit"] :
                text[result.cleared ? "results.clear" : "results.ended"] + $"    {result.points:D6}";
            details += "\n\n" + (scores == null ? text["records.failed"] : scores.Length == 0 ? text["challenge.empty"] :
                string.Join("\n", scores.Select((s, i) => $"{i + 1}    {text["record." + s.heroine]}    {s.points:D6}" +
                    (s.cleared ? "    " + text["results.clear"] : ""))));
            Show(category, mode, details, back, new[]
            {
                (text[result == null ? "challenge.start" : "challenge.restart"], start),
                (text[result == null ? "menu.back" : "menu.arcade"], back)
            });
        }

        /// <summary>Separate ranked campaign totals from stage personal bests, including older clear history.</summary>
        private void Records(CampaignClearLedger ledger, CampaignStage[] stages, Action back)
        {
            /// <summary>Return to the local record categories.</summary>
            void Index() => Show(text["menu.arcade"], text["menu.records"], text["menu.select"], back,
                new (string, Action)[]
                {
                    (text["records.ranked"], () => Table(PracticeDifficulty.Normal, false)),
                    (text["records.best"], () => Table(PracticeDifficulty.Normal, true)),
                    (text["records.awards"], Awards),
                    (text["menu.back"], back)
                });

            /// <summary>Keep the current category while moving between the three difficulty tables.</summary>
            void Table(PracticeDifficulty level, bool personal)
            {
                string key = level.ToString();
                var leaders = ledger.Leaders(key);
                string rows = personal
                    ? string.Join("\n", stages.Select(s => text.FromSource(s.title) + "   ·   " +
                        (ledger.Best(s.stageId, key)?.ToString("D6") ?? "—")))
                    : leaders.Length == 0 ? text["records.empty"] :
                        string.Join("\n", leaders.Select((c, i) => $"{i + 1}    {text["record." + c.heroine]}    {c.totalScore:D6}"));
                Show(text["practice." + key], text[personal ? "records.best" : "records.ranked"], rows, Index,
                    new (string, Action)[]
                    {
                        (text["records.next"], () => Table((PracticeDifficulty)(((int)level + 1) % 3), personal)),
                        (text["menu.back"], Index)
                    });
            }

            /// <summary>Keep locked goals visible alongside earned awards.</summary>
            void Awards()
            {
                string[] ids = { CampaignClearLedger.FirstLight, CampaignClearLedger.HighTide, CampaignClearLedger.Campaign,
                    CampaignClearLedger.OneCredit, CampaignClearLedger.Album };
                string rows = string.Join("\n", ids.Select(id =>
                    text[ledger.unlocked.Contains(id) ? "records.earned" : "records.locked"] + "   ·   " + text["award." + id]));
                Show(text["menu.records"], text["records.awards"], rows, Index, new (string, Action)[] { (text["menu.back"], Index) });
            }

            Index();
        }
    }
}
