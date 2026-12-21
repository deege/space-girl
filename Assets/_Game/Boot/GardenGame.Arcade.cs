using System;
using UnityEngine;

namespace SpaceGirl
{
    internal sealed partial class GardenGame
    {
        internal IArcadeScores Scores { private get; set; }
        private CampaignStage preview;
        private CampaignStage FlightStage => runKind == RunKind.BossPractice ? preview : campaign[stageIndex];

        /// <summary>Offer both encounters in campaign order without granting stage access or posting scores.</summary>
        private void ShowBossPairs()
        {
            RestoreClock();
            StopFlight();
            field.Attract(campaign[0].scenery);
            sound.StartPlaylist(sounds.menu.Gain, sounds.menu.Clip);
            var pairs = new CampaignStage[campaign.Length + bossPreviews.Length];
            foreach (var stage in campaign) pairs[stage.Load().campaignSlot - 1] = stage;
            foreach (var stage in bossPreviews) pairs[stage.Load().campaignSlot - 1] = stage;
            menu.BossPairs(pairs, Arcade, (stage, support) =>
            {
                menu.ChooseRecord(shortArt, Albums, text["challenge.revue"], album =>
                {
                    selectedAlbum = album;
                    runKind = RunKind.BossPractice;
                    stageIndex = 0;
                    preview = stage;
                    activeStage = stage.BossArena(support);
                    stageEntry = StageEntry.Fresh(difficulty);
                    NewRun();
                }, ShowBossPairs, level => difficulty = level);
            });
        }

        private bool Rush => runKind == RunKind.BossRush;
        private bool Challenge => Rush || runKind == RunKind.ScoreAttack;
        private string ChallengeKey => Rush ? "boss-rush" : campaign[stageIndex].stageId;
        private string ChallengeTitle => text[Rush ? "challenge.rush" : "challenge.attack"];

        /// <summary>Offer only stages reached in Campaign, including the current stage-boundary save.</summary>
        private void ShowScoreAttack() => AttackAlbums(null);

        /// <summary>Return from the heroine carousel to the same unlocked sleeve.</summary>
        private void AttackAlbums(CampaignStage focus) => menu.AttackStages(
            Array.FindAll(campaign, s => reached.Contains(s.stageId)), focus, sound.Preview, ChooseAttack, Arcade);

        /// <summary>Keep the chosen stage fixed through kit selection and fresh attempts.</summary>
        private void ChooseAttack(CampaignStage stage)
        {
            if (!reached.Contains(stage.stageId)) return;
            stageIndex = Array.IndexOf(campaign, stage);
            runKind = RunKind.ScoreAttack;
            ChooseChallenge();
        }

        /// <summary>Begin the unlocked gauntlet with the first campaign boss.</summary>
        private void ChooseBossRush()
        {
            runKind = RunKind.BossRush;
            stageIndex = 0;
            ChooseChallenge();
        }

        /// <summary>Reuse campaign album and difficulty controls before showing the selected board.</summary>
        private void ChooseChallenge() => menu.ChooseRecord(shortArt, Albums, ChallengeTitle, album =>
        {
            selectedAlbum = album;
            ShowBoard(null);
        }, Rush ? Arcade : () => AttackAlbums(campaign[stageIndex]), level => difficulty = level);

        /// <summary>Restart always discards the whole attempt, including prior boss wins.</summary>
        private void StartChallenge()
        {
            if (Rush) stageIndex = 0;
            stageEntry = StageEntry.Fresh(difficulty);
            activeStage = Rush ? campaign[0].BossArena() : campaign[stageIndex].Load();
            NewRun();
        }

        /// <summary>Carry remaining health, score and streak directly into the next arena without a checkpoint.</summary>
        private void AdvanceRush()
        {
            stageEntry = run.Result.Exit;
            activeStage = campaign[++stageIndex].BossArena();
            NewRun();
        }

        /// <summary>Only a defeat or completed attempt posts a score. A pause restart simply abandons the attempt.</summary>
        private void ShowBoard(ArcadeScore result)
        {
            ArcadeScore[] scores = null;
            try
            {
                scores = result == null ? Scores.Read(ChallengeKey, difficulty.ToString()) :
                    Scores.Post(ChallengeKey, difficulty.ToString(), result);
                if (result != null) online?.Changed();
            }
            catch (Exception error) { Debug.LogWarning($"Could not access arcade scores: {error.Message}"); }
            menu.Board(ChallengeKey, ChallengeTitle, Rush ? null : campaign[stageIndex].title, difficulty, scores, result,
                StartChallenge, result == null ? ChooseChallenge : Arcade);
        }
    }
}
