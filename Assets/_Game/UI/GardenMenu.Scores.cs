using System;
using System.Linq;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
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
