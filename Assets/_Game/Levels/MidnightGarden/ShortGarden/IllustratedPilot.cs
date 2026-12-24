using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    /// <summary>Plays two independent layers at the simulation clock, including across pause and low frame rates.</summary>
    internal sealed class IllustratedPilot
    {
        private const int Cruise = 0, Climb = 1, Dive = 2, Accelerate = 3, Brake = 4, Hit = 5;
        private readonly SpriteRenderer body, arm, cape;
        private readonly FlightMagic magic;
        private Point previous;
        private int lastTick, row, fired, grazed;
        private float pitch;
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
            pitch = 0;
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
                pitch = Mathf.MoveTowards(pitch, target, (tick - lastTick) * 2.5f);
                previous = run.Torso;
                lastTick = tick;
            }
            float bank = pitch - 4.3f * Mathf.Cos(tick * Mathf.PI / 90) - 1.7f * Mathf.Sin(tick * Mathf.PI / 180);
            cape.transform.localRotation = body.transform.localRotation = arm.transform.localRotation = Quaternion.Euler(0, 0, bank);
            body.sprite = Album.Body(row, tick, sinceHit);
            arm.sprite = Album.Arm(tick - fired);
            cape.sprite = Album.Cape(tick);
            cape.color = body.color = arm.color = tint;
            magic.Render(tick, run.Torso, bank + body.transform.parent.localEulerAngles.z,
                row == Hit ? sinceHit : -1, tint.a * (reduceFlashes ? .5f : 1), tick - fired, tick - grazed, run.Multiplier);
        }

        /// <summary>Releases the trail mesh owned by the field.</summary>
        internal void Dispose() => magic.Dispose();
    }
}
