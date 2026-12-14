using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        /// <summary>Uses the firing plant's silhouette for both the growing seed and its entire flight.</summary>
        private Sprite GroundSeed(string source) => source switch
        {
            "FlarePod" or "ForgePod" => gardenParts[5],
            "VelvetSnaptrap" or "RailBattery" => gardenParts[6],
            "EchoBud" or "ArcCoil" => gardenParts[7],
            "ThornCrown" or "SpikePress" => gardenParts[8],
            "GiantClam" => theme.pearl,
            _ => null
        };

        /// <summary>Snaps down over four ticks, then eases back to the resting height.</summary>
        private static float ShotRecoil(int elapsed) =>
            elapsed < 4 ? elapsed / 4f : Mathf.Pow(Mathf.Clamp01((18 - elapsed) / 14f), 2);

        /// <summary>Anchors the leaves and lifts a glowing seed into the cup before each arcing volley.</summary>
        private void DrawFlarePod(IFlowerView pod, float tell)
        {
            var bell = Actor(pod, pod.Enemy, gardenParts[4], 88, 84, 10, Color.white);
            bell.color = HitTint(Color.white, pod.TicksSinceHit, 9);
            Layer(gardenParts[3], pod.Position + new Point(0, 24), 108, 78, 0, bell.color, 9);
            float recoil = ShotRecoil(pod.TicksSinceVolley);
            float sway = Mathf.Sin(pod.Age * .1f) * (1 - tell) * (1 - recoil);
            float lift = 14 * (tell * tell + Mathf.Clamp01(1 - pod.TicksSinceVolley / 4f)) - 16 * recoil;
            bell.transform.localPosition = At(pod.Position.X + 5 * sway, pod.Position.Y - 14 - lift);
            bell.transform.localRotation = Quaternion.Euler(0, 0, 7 * sway + 10 * tell - 8 * recoil);
            Size(bell, Mathf.RoundToInt(88 + 18 * recoil), Mathf.RoundToInt(84 + lift));
            DrawPlantLaunch(pod, tell, pod.TicksSinceVolley, pod.Position - new Point(10, 36));
        }

        /// <summary>Compresses the stem, extends the jaws and recoils about the fixed root, including the echo shot.</summary>
        private void ShootPlant(SpriteRenderer plant, IFlowerView flower, float tell)
        {
            int elapsed = flower.TicksSinceVolley;
            if (flower.Enemy is "EchoBud" or "ArcCoil")
            {
                if (elapsed >= 24) elapsed -= 24;
                else tell = Mathf.Clamp01((elapsed - 12) / 12f);
            }
            if (tell <= 0 && elapsed >= 18) return;
            float stretch = .19f * (tell * tell + Mathf.Clamp01(1 - elapsed / 4f))
                - .13f * Mathf.Sin(tell * Mathf.PI) - .24f * ShotRecoil(elapsed);
            plant.transform.localScale = Vector3.Scale(plant.transform.localScale, new Vector3(1 - stretch * .55f, 1 + stretch, 1));
            plant.transform.localPosition += Vector3.up * (52 * stretch / Ppu);
            DrawPlantLaunch(flower, tell, elapsed, flower.Position);
        }

        /// <summary>Unfurls orange petals around the live launch point and peels them away as the shot leaves.</summary>
        private void DrawPlantLaunch(IFlowerView flower, float tell, int elapsed, Point mouth)
        {
            if (tell > 0)
            {
                float open = Mathf.SmoothStep(0, 1, tell);
                int span = Mathf.RoundToInt(10 + 62 * open);
                Layer(gardenParts[9], mouth + new Point(0, 7), span, span, 0, new Color(1, 1, 1, open), 13);
                bool triple = flower.Enemy is "FlarePod" or "ForgePod";
                int count = triple ? 3 : 1;
                int size = Mathf.RoundToInt(7 + (triple ? 22 : 27) * open);
                for (int i = 0; i < count; i++)
                {
                    int side = triple ? i - 1 : 0;
                    var point = mouth + new Point(side * 22 * open, (Mathf.Abs(side) * 9 - 11) * open);
                    Layer(GroundSeed(flower.Enemy), point, size, size, 115 - side * 24, Color.white, 14);
                }
            }
            int duration = flower.Enemy is "FlarePod" or "ForgePod" ? 25 : 17;
            if (elapsed >= duration) return;
            float age = elapsed / (float)duration;
            int width = Mathf.RoundToInt(70 + 82 * age);
            Layer(gardenParts[9], mouth - new Point(0, 24 * age), width, 90, 0, new Color(1, 1, 1, 1 - age), 13);
        }

        /// <summary>Leaves a tapered trail along each arc and rotates the Snaptrap's toothed seeds in flight.</summary>
        private void DrawGroundSeed(IShotView shot, Sprite seed)
        {
            var mark = Actor(shot, "Seed", seed, 1, 1, 32, Color.white);
            mark.transform.localPosition = At(shot.Position.X, shot.Position.Y);
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            float age = shot.TravelTicks;
            if (shot.GroundSource == "GiantClam")
            {
                Size(mark, 22, 22);
                return;
            }
            bool ring = shot.GroundSource is "VelvetSnaptrap" or "RailBattery";
            if (ring) angle += age * 7;
            mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
            int size = ring ? 22 : shot.Pattern == SeedPattern.Comet ? 33 : 29;
            Size(mark, size, size);
            if (ring || age < 2) return;
            float length = Mathf.Min(age, 7) * shot.Velocity.Length() / GardenTuning.Hz;
            var behind = shot.Position - Point.Normalize(shot.Velocity) * (length * .5f);
            Layer(Fx.CometFlare, behind, Mathf.RoundToInt(length), 24, angle, .9f, 30);
        }
    }
}
