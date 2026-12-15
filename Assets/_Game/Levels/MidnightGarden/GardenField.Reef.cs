using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        /// <summary>Rising bubbles trace the current's width and pop at its upper limit.</summary>
        private void DrawBubbleVent(int age)
        {
            float x = ReefPose.VentX(age);
            if (x < -ReefPose.VentRadius || x > PlayfieldWidth + ReefPose.VentRadius) return;
            const int floor = GardenEncounter.Ground;
            Layer(machineParts[5], new Point(x, floor), 116, 98, 0, Color.white, 6);
            for (int i = 0; i < 26; i++)
            {
                float rise = Mathf.Repeat(age * (2.8f + i % 3 * .5f) + 137 * i, floor - ReefPose.VentTop);
                float lane = (i * 7 % 11 - 5) * 8 + Mathf.Sin(age * .055f + i) * 9;
                int size = 12 + i % 5 * 4;
                float alpha = Mathf.Clamp01((floor - ReefPose.VentTop - rise) / 48);
                Layer(machineParts[6], new Point(x + lane, floor - rise), size, size, 0, new Color(1, 1, 1, alpha), 7);
            }
        }

        /// <summary>The squid compresses for a second under rising chevrons before stretching into its dash.</summary>
        private void DrawJetSquid(IFlowerView squid)
        {
            int windup = squid.Age - ReefPose.SquidStop;
            bool launched = squid.Age > ReefPose.SquidLaunch;
            float charge = Mathf.Clamp01(windup / (float)GardenTuning.Hz);
            if (windup > 0 && !launched)
            {
                for (int i = 0; i < 3; i++)
                {
                    float rise = Mathf.Repeat(windup * 2 + i * 40, 120);
                    Layer(machineParts[1], squid.Position - new Point(0, 36 + rise), 34, 24, 0,
                        new Color(1, 1, 1, 1 - rise / 145), 14);
                }
            }
            if (launched)
                for (int i = 1; i <= 4; i++)
                    Layer(machineParts[6], squid.Position + new Point(Mathf.Sin(squid.Age + i) * 9, 26 + i * 12),
                        20 - 3 * i, 20 - 3 * i, 0, Color.white, 13);
            int squash = Mathf.RoundToInt(14 * charge + 3 * Mathf.Sin(squid.Age * .2f));
            Layer(machineParts[7], squid.Position, launched ? 44 : 54 + squash, launched ? 84 : 64 - squash,
                0, HitTint(Color.white, squid.TicksSinceHit, 8), 16);
        }
    }
}
