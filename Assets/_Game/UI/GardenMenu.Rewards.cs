using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        private sealed class Reward
        {
            internal Text Label;
            internal RawImage Vinyl;
            internal Vector2 Origin;
            internal float Start, Duration;
            internal bool Major, Boss;
            internal float ShotAlpha;
        }

        private readonly Reward[] rewards = new Reward[3];
        private IGardenWorldView rewardWorld;

        /// <summary>Creates three reusable, non-interactive labels in playfield coordinates.</summary>
        private void BuildRewards()
        {
            for (int i = 0; i < rewards.Length; i++)
            {
                var label = new GameObject("Reward", typeof(RectTransform)).AddComponent<Text>();
                label.rectTransform.SetParent(hud.transform, false);
                label.font = score.font;
                label.fontStyle = FontStyle.BoldAndItalic;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.raycastTarget = false;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = RecordCarousel.Navy;
                var vinyl = Tile(label.transform, "Reward vinyl", 3, 2, .5f, -115);
                rewards[i] = new Reward { Label = label, Vinyl = vinyl };
            }
            ClearRewards();
        }

        /// <summary>Discards any rewards left from a previous flight.</summary>
        private void ClearRewards()
        {
            rewardWorld = null;
            foreach (var reward in rewards) reward.Label.enabled = reward.Vinyl.enabled = false;
        }

        /// <summary>Keeps the groove bar and floating reward in the same color for each multiplier.</summary>
        private static Color GrooveColor(int multiplier) =>
            multiplier == 2 ? Color.cyan : multiplier == 3 ? RecordCarousel.Pink : RecordCarousel.Gold;

        /// <summary>Consumes reward cues before the notice bar can repeat them.</summary>
        private bool ShowReward(GardenEvent evt, IGardenReadout state)
        {
            var point = new Vector2(evt.Position.X - 640, 360 - evt.Position.Y);
            switch (evt.Cue)
            {
                case Cue.Double:
                case Cue.Triple:
                case Cue.MaxGroove:
                    int rate = evt.Cue == Cue.Double ? 2 : evt.Cue == Cue.Triple ? 3 : 5;
                    FloatReward(text.Format("hud.groove", rate), new Vector2(0, 240),
                        GrooveColor(rate), 28 + rate * 3, true);
                    return true;
                case Cue.Extend:
                    FloatReward("♥ +1", new Vector2(470, 240), RecordCarousel.Pink, 32, true);
                    return true;
                case Cue.Record:
                    if (evt.RecordNumber == GardenTuning.AlbumSize)
                        FloatReward(text.AlbumNotice, new Vector2(0, 165), RecordCarousel.Gold, 34, true);
                    else
                        FloatReward(text.Format("notice.record", text.Number(evt.ScoreAwarded)), AboveActor(point, 65),
                            RecordCarousel.Gold, 28, shotAlpha: .75f, vinyl: true);
                    return true;
                case Cue.Rescue:
                    string rescue = evt.ScoreAwarded > 0 ? text.Format("notice.rescueBonus", text.Number(evt.ScoreAwarded)) : text["notice.rescue"];
                    FloatReward("♥ " + rescue, AboveActor(point, 65, -65), RecordCarousel.Pink, 30, shotAlpha: .75f);
                    return true;
                case Cue.Power:
                    if (showingPrismCycle) Notify("");
                    if (!evt.AtCap) ShowUpgrade(evt, state, AboveActor(point, 65, -65));
                    return true;
                case Cue.Burst:
                    int total = evt.KillPoints + evt.ScoreAwarded;
                    bool boss = evt.Boss || evt.MidBoss;
                    if (!boss && evt.ScoreAwarded > 0)
                    {
                        FloatReward(text.Format("notice.match", text.Number(total)), AboveActor(point, 42),
                            PrismTint(evt.MatchedPrism), 34, shotAlpha: .75f);
                        return true;
                    }
                    if (total <= 0 || (!boss && total < 2000)) return false;
                    var origin = boss ? AboveActor(point, evt.Boss ? 320 : 220, boss: true) : AboveActor(point, 42);
                    int size = evt.Boss ? 84 : evt.MidBoss ? 64 : 28;
                    FloatReward($"+{text.Number(total)}", origin, RecordCarousel.Gold, size,
                        major: boss, boss: boss, shotAlpha: boss ? .9f : .35f);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Replace the ordinary tier message on the pickup that reaches the cap.</summary>
        private void ShowUpgrade(GardenEvent evt, IGardenReadout state, Vector2 point)
        {
            if (evt.Source == "green-power")
            {
                bool max = state.Power == GardenTuning.MaxPower;
                FloatReward(max ? text["notice.maxPower"] : text.Format("notice.power", state.Power),
                    point, PrismTint(PrismKind.Power), max ? 38 : 30, max, shotAlpha: .75f);
            }
            else if (System.Enum.TryParse(evt.Source, out PrismKind kind))
            {
                bool full = evt.PrismLevel == GardenTuning.ChargeCap;
                var name = text.Upper(text.FromSource(HeroineArsenal.Name(state.Heroine, kind)));
                FloatReward(full ? text["notice.fullCharge"] : text.Format("notice.charge", name, evt.PrismLevel),
                    point, PrismTint(kind), full ? 36 : 26, full, shotAlpha: .75f);
            }
        }

        /// <summary>Keep a Prism's pickup and match reward the same color even after its charge is spent.</summary>
        private static Color PrismTint(PrismKind? kind) => kind switch
        {
            PrismKind.Power => new Color32(160, 255, 85, 255),
            PrismKind.Sunburst => RecordCarousel.Gold,
            PrismKind.Groundwave => Color.cyan,
            PrismKind.StarLance => new Color32(205, 145, 255, 255),
            _ => RecordCarousel.White
        };

        /// <summary>Allow for the scaled HUD, initial pop and upward travel.</summary>
        private float RewardCeiling(bool boss) =>
            boss ? frame.rect.height * .5f - 40 * hudPercent / 100f - 74 : 240;

        /// <summary>Move beside the actor when the HUD would force the label down onto it.</summary>
        private Vector2 AboveActor(Vector2 point, float lift, float offset = 0, bool boss = false)
        {
            if (point.y + (boss ? 100 : lift) <= RewardCeiling(boss))
                return point + new Vector2(offset, lift);
            return point + new Vector2(point.x >= -140 ? -260 : 260, -90);
        }

        /// <summary>Protects milestones from ordinary kills and separates simultaneous awards.</summary>
        private void FloatReward(string message, Vector2 point, Color tint, int size, bool major = false,
            bool boss = false, float shotAlpha = .35f, bool vinyl = false)
        {
            Reward slot = null;
            foreach (var reward in rewards)
            {
                if (!reward.Label.enabled) { slot = reward; break; }
                if (reward.Major && !major) continue;
                if (slot == null || (slot.Major && !reward.Major) ||
                    (slot.Major == reward.Major && reward.Start < slot.Start)) slot = reward;
            }
            if (slot == null) return;
            slot.Origin = PlaceReward(slot, point, boss);
            slot.Start = Time.unscaledTime;
            slot.Duration = major ? 1.15f : .65f;
            slot.Major = major;
            slot.Boss = boss;
            slot.ShotAlpha = shotAlpha;
            slot.Label.rectTransform.sizeDelta = new Vector2(380, boss ? 110 : 60);
            slot.Label.GetComponent<Outline>().effectDistance = new Vector2(1, -1) * (boss ? 4 : 2);
            slot.Label.resizeTextMaxSize = size;
            slot.Label.text = message;
            slot.Label.color = tint;
            slot.Vinyl.enabled = vinyl;
            slot.Label.enabled = true;
            AnimateReward(slot);
        }

        /// <summary>Search both ways from the preferred position so stacking never pushes a label into a HUD band.</summary>
        private Vector2 PlaceReward(Reward slot, Vector2 point, bool boss)
        {
            float ceiling = RewardCeiling(boss);
            float floor = boss ? -240 : -270;
            point.x = Mathf.Clamp(point.x, -405, 405);
            point.y = Mathf.Clamp(point.y, floor, ceiling);
            var preferred = FreeRow(slot, point, boss, floor, ceiling);
            if (preferred.HasValue) return preferred.Value;

            // A stack and the pilot can block a whole column. Try the far side first.
            point.x = rewardWorld != null && rewardWorld.Torso.X < 640 ? 405 : -405;
            return FreeRow(slot, point, boss, floor, ceiling) ??
                FreeRow(slot, new Vector2(-point.x, point.y), boss, floor, ceiling) ?? point;
        }

        /// <summary>Find the closest open row within the label's safe vertical range.</summary>
        private Vector2? FreeRow(Reward slot, Vector2 point, bool boss, float floor, float ceiling)
        {
            if (IsClear(slot, point, boss)) return point;
            for (float distance = 10; distance <= ceiling - floor; distance += 10)
            {
                var above = point + Vector2.up * distance;
                if (above.y <= ceiling && IsClear(slot, above, boss)) return above;
                var below = point - Vector2.up * distance;
                if (below.y >= floor && IsClear(slot, below, boss)) return below;
            }
            return null;
        }

        /// <summary>Reserve space for the pilot and for the rise of labels already on screen.</summary>
        private bool IsClear(Reward slot, Vector2 point, bool boss)
        {
            if (rewardWorld != null)
            {
                var pilot = rewardWorld.Torso;
                float gap = point.y - (360 - pilot.Y);
                float clearance = boss ? 85 : 60;
                if (Mathf.Abs(point.x - (pilot.X - 640)) < 240 &&
                    gap > -clearance - 24 && gap < clearance) return false;
            }
            foreach (var other in rewards)
                if (other != slot && other.Label.enabled && Mathf.Abs(point.x - other.Origin.x) < 440 &&
                    Mathf.Abs(point.y - other.Origin.y) < (boss || other.Boss ? 120 : 84)) return false;
            return true;
        }

        /// <summary>Continue animating through the boss finale after simulation ticks stop.</summary>
        private void Update()
        {
            if (!hud || !hud.activeInHierarchy) return;
            foreach (var reward in rewards)
                if (reward.Label.enabled) AnimateReward(reward);
        }

        /// <summary>Pop, drift and fade in playfield space independent of the HUD scale.</summary>
        private void AnimateReward(Reward reward)
        {
            var label = reward.Label;
            float age = Time.unscaledTime - reward.Start;
            if (age >= reward.Duration) { label.enabled = reward.Vinyl.enabled = false; return; }
            float scale = age < .08f ? Mathf.Lerp(.6f, 1.2f, age / .08f) : Mathf.Lerp(1.2f, 1, (age - .08f) / .07f);
            var point = reward.Origin + Vector2.up * ((reward.Boss ? 10 : 24) * age / reward.Duration);
            float factor = 100f / hudPercent;
            label.rectTransform.anchoredPosition = point * factor;
            label.rectTransform.localScale = Vector3.one * (scale * factor);
            float alpha = Mathf.Clamp01((reward.Duration - age) / .2f);
            if (rewardWorld != null)
            {
                var torso = rewardWorld.Torso;
                if (Mathf.Abs(torso.X - 640 - point.x) < 210 && Mathf.Abs(360 - torso.Y - point.y) < 46)
                    alpha *= .35f;
                foreach (var shot in rewardWorld.Shots)
                    if (shot.Kind == ShotKind.Seed && Mathf.Abs(shot.Position.X - 640 - point.x) < 200 &&
                        Mathf.Abs(360 - shot.Position.Y - point.y) < 36)
                    {
                        alpha *= reward.ShotAlpha;
                        break;
                    }
            }
            label.canvasRenderer.SetAlpha(alpha);
            if (reward.Vinyl.enabled) reward.Vinyl.canvasRenderer.SetAlpha(alpha);
        }
    }
}
