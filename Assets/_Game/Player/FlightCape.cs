using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGirl
{
    /// <summary>Draws the cape behind its collar clasp with fixed-length sections that follow steering.</summary>
    internal sealed class FlightCape
    {
        private const int Sections = 20;
        private const float Length = .968f;
        private const float SectionLength = Length / Sections;
        private readonly Vector3[] cloth = new Vector3[Sections + 1];
        private readonly float[] steering = new float[Sections];
        private readonly TrailRenderer fabric;
        private int previousTick = -1;

        /// <summary>Attaches the fabric trail to the rear collar with a fixed number of simulated sections.</summary>
        internal FlightCape(Transform figure, Vector3 offset, Material material)
        {
            var clasp = new GameObject("Cape clasp").transform;
            clasp.SetParent(figure, false);
            clasp.localPosition = offset;
            fabric = clasp.gameObject.AddComponent<TrailRenderer>();
            fabric.emitting = false;
            fabric.sharedMaterial = material;
            fabric.sortingOrder = 14;
            fabric.alignment = LineAlignment.View;
            fabric.textureMode = LineTextureMode.Stretch;
            // Render replaces the cloth points explicitly. The menu holds its last pose.
            fabric.time = float.MaxValue;
            fabric.minVertexDistance = .001f;
            fabric.widthCurve = AnimationCurve.Constant(0, 1, 1);
            fabric.widthMultiplier = .0001f;
            fabric.shadowCastingMode = ShadowCastingMode.Off;
            fabric.receiveShadows = false;
        }

        /// <summary>Clears the trail and requests a fresh cloth pose on the next render.</summary>
        internal void Clear()
        {
            fabric.Clear();
            previousTick = -1;
        }

        /// <summary>Carries steering and traveling folds from clasp to hem while conserving the length of each section.</summary>
        internal void Render(int tick)
        {
            if (tick == previousTick) return;
            var clasp = fabric.transform.position;
            bool reset = previousTick < 0 || tick < previousTick;
            float dt = (tick - previousTick) / (float)GardenTuning.Hz;
            float turn = reset ? 0 : Mathf.Clamp((cloth[Sections].y - clasp.y) / (4.3f * dt), -1, 1);
            // Read each upstream section before updating it, so the hem responds last.
            float follow = 1 - Mathf.Exp(-48f * dt);
            for (int i = 0; i < Sections; i++)
            {
                float upstream = i == Sections - 1 ? turn : steering[i + 1];
                steering[i] = reset ? 0 : Mathf.Lerp(steering[i], upstream, follow);
            }

            cloth[Sections] = clasp;
            var back = -fabric.transform.right;
            var up = fabric.transform.up;
            float height = 0;
            for (int i = Sections - 1; i >= 0; i--)
            {
                float distance = (Sections - i) / (float)Sections;
                float airflow = steering[i];
                float roll = .5f + .5f * Mathf.Sin(tick * .076f - 6.8f * distance + airflow * .85f);
                float flutter = .5f + .5f * Mathf.Sin(tick * .121f - 11f * distance);
                // The tucked thigh leaves more space for a fold than the extended boot.
                // Measure in the banked pose so the fabric can overlap the art in either turn.
                float leg = Mathf.Clamp01(distance / .83f);
                float contact = -.12f * Mathf.Sin(Mathf.PI * leg) - .012f * distance;
                float loft = .055f * (1 + airflow) + (.25f + .045f * airflow) * roll + .045f * flutter;
                float target = contact + distance * loft;
                float rise = Mathf.Clamp(target - height, -.90f * SectionLength, .90f * SectionLength);
                height += rise;
                float span = Mathf.Sqrt(SectionLength * SectionLength - rise * rise);
                cloth[i] = cloth[i + 1] + back * span + up * rise;
            }
            // Write in hem-to-clasp order. All sections exist on the first frame and on retry.
            fabric.Clear();
            fabric.AddPositions(cloth);
            previousTick = tick;
        }
    }
}
