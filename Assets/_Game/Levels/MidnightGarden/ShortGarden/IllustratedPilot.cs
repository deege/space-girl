using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    /// <summary>Springs the artwork around the chest, with a softer response for the trailing cape.</summary>
    internal struct FlightBank
    {
        internal float Pitch, Cape, Speed;
        private float velocity;

        /// <summary>Integrate skipped ticks individually so fast reversals have the same overshoot at low frame rates.</summary>
        internal void Advance(float target, int steps)
        {
            if (steps > 30)
            {
                Pitch = Cape = target;
                Speed = velocity = 0;
                return;
            }
            while (steps-- > 0)
            {
                velocity = velocity * .63f + (target - Pitch) * .145f;
                Pitch += velocity;
                Cape += (Pitch - Cape) * .34f;
                Speed = System.Math.Min(1, System.Math.Abs(velocity) * .25f);
            }
        }
    }

    /// <summary>Plays two independent layers at the simulation clock, including across pause and low frame rates.</summary>
    internal sealed class IllustratedPilot
    {
        private const int Cruise = 0, Climb = 1, Dive = 2, Accelerate = 3, Brake = 4, Hit = 5;
        private readonly SpriteRenderer body, arm, cape;
        private readonly FlightMagic magic;
        private Point previous;
        private int lastTick, row, fired, grazed;
        private FlightBank steering;
        internal FlightCels Album { get; private set; }

        /// <summary>Attaches the body and firing cels below the existing torso marker.</summary>
        internal IllustratedPilot(Transform pilot, Material material)
        {
            body = Layer(pilot, "Drawn heroine", material, 19);
            cape = Layer(pilot, "Mirror cape", material, 17);
            arm = Layer(pilot, "Firing gesture", material, 18);
            magic = new FlightMagic(pilot);
        }

        /// <summary>Creates one full-size sprite layer with a common origin at the pilot's chest.</summary>
        private static SpriteRenderer Layer(Transform pilot, string name, Material material, int order)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(pilot, false);
            layer.sharedMaterial = material;
            layer.sortingOrder = order;
            return layer;
        }

        /// <summary>Clears both timelines on a new run, including a retry with the same album.</summary>
        internal void Reset(FlightCels album)
        {
            Album = album;
            body.enabled = arm.enabled = album != null;
            row = Cruise;
            cape.enabled = album?.Heroine == Heroine.DiscoQueen;
            magic.Reset(album);
            steering = default;
            lastTick = -1;
            fired = grazed = -100;
        }

        /// <summary>Brightens the wake only after a safe exit.</summary>
        internal void Graze(int tick) => grazed = tick;

        /// <summary>Starts the firing gesture on a confirmed shot.</summary>
        internal void Fire(int tick) => fired = tick;

        /// <summary>Sample movement once per new tick so repeated renders cannot cancel a held pose.</summary>
        internal void Render(IGardenWorldView run, Color tint, int sinceHit, bool reduceFlashes)
        {
            int tick = run.Tick;
            if (lastTick != tick)
            {
                var delta = lastTick < 0 ? Point.Zero : run.Torso - previous;
                row = sinceHit < 18 ? Hit : delta.Y < 0 ? Climb : delta.Y > 0 ? Dive :
                    delta.X > 0 ? Accelerate : delta.X < 0 ? Brake : Cruise;
                float target = row == Climb ? 9 : row == Dive ? -12 : row == Accelerate ? -6 : row == Brake ? 13 : 0;
                steering.Advance(target, tick - lastTick);
                previous = run.Torso;
                lastTick = tick;
            }
            float bank = steering.Pitch - 4.3f * Mathf.Cos(tick * Mathf.PI / 90) - 1.7f * Mathf.Sin(tick * Mathf.PI / 180);
            body.transform.localRotation = arm.transform.localRotation = Quaternion.Euler(0, 0, bank);
            cape.transform.localRotation = Quaternion.Euler(0, 0, bank + steering.Cape - steering.Pitch);
            body.sprite = Album.Body(row, tick, sinceHit);
            arm.sprite = Album.Arm(tick - fired);
            cape.sprite = Album.Cape(tick);
            cape.color = body.color = arm.color = tint;
            magic.Render(tick, run.Torso, bank + body.transform.parent.localEulerAngles.z,
                row == Hit ? sinceHit : -1, tint.a * (reduceFlashes ? .5f : 1), tick - fired, tick - grazed, run.Multiplier, steering.Speed);
        }

        /// <summary>Releases the trail mesh owned by the field.</summary>
        internal void Dispose() => magic.Dispose();
    }
}
