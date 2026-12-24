using System.Collections.Generic;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    /// <summary>Draws both boot wakes and their glitter in one unlit mesh behind the illustrated pilot.</summary>
    internal sealed class FlightMagic
    {
        private const int Life = 48;
        private readonly Vector2[,] history = new Vector2[2, Life + 1];
        private readonly Vector2[] path = new Vector2[Life + 1];
        private readonly Vector2[] normals = new Vector2[Life + 1];
        private readonly Vector2[] rays = new Vector2[8];
        private readonly List<Vector3> vertices = new(3200);
        private readonly List<Color32> colors = new(3200);
        private readonly List<int> triangles = new(8000);
        private readonly Mesh mesh = new Mesh { name = "Boot ribbons and stardust" };
        private readonly MeshRenderer renderer;
        private Material material;
        private FlightCels album;
        private int lastTick;
        private Point previous;
        private Color glow, ribbon, accent;
        private float opacity, speed;

        /// <summary>Inherits the pilot's visibility on defeat.</summary>
        internal FlightMagic(Transform pilot)
        {
            var trail = new GameObject("Flight magic");
            trail.transform.SetParent(pilot, false);
            mesh.MarkDynamic();
            trail.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = trail.AddComponent<MeshRenderer>();
            renderer.sortingOrder = 15;
            renderer.enabled = false;
            for (int i = 0; i < rays.Length; i++)
            {
                float angle = i * Mathf.PI / 4;
                rays[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }

        /// <summary>Discards the previous pilot's path on selection, retry or stage change.</summary>
        internal void Reset(FlightCels next)
        {
            album = next;
            lastTick = -1;
            renderer.enabled = false;
            if (album == null) return;
            if (!material)
            {
                material = new Material(album.MagicShader);
                renderer.sharedMaterial = material;
            }
            (glow, ribbon, accent, speed) = album.Heroine switch
            {
                Heroine.DiscoQueen => (Ink(255, 185, 35), Ink(255, 213, 64), Ink(69, 255, 227), 1.73f),
                Heroine.SpaceRacer => (Ink(7, 58, 255), Ink(25, 138, 255), Ink(80, 222, 255), 2.35f),
                _ => (Ink(255, 0, 107), Ink(255, 81, 156), Ink(255, 190, 79), 1.75f)
            };
        }

        /// <summary>Converts the artwork's sRGB swatches to the active rendering space.</summary>
        private static Color Ink(byte r, byte g, byte b)
        {
            Color color = new Color32(r, g, b, 255);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        /// <summary>Samples the SVG boot about its hip, in playfield pixels relative to the chest.</summary>
        private Vector2 Boot(int side, float phase)
        {
            bool far = side == 0;
            Vector2 hip, tip;
            float angle;
            if (album.Heroine == Heroine.DiscoQueen)
            {
                hip = far ? new Vector2(415, 266) : new Vector2(419, 262);
                tip = far ? new Vector2(149, 367) : new Vector2(287, 382);
                angle = far ? 5 * Mathf.Sin(phase - .9f) : -5 * Mathf.Cos(phase);
            }
            else if (album.Heroine == Heroine.SpaceRacer)
            {
                hip = far ? new Vector2(428, 239) : new Vector2(426, 245);
                tip = far ? new Vector2(175, 347) : new Vector2(239, 396);
                angle = far ? 4 * Mathf.Sin(phase + .6f) : -4 * Mathf.Sin(phase - .4f);
            }
            else
            {
                hip = far ? new Vector2(389, 268) : new Vector2(379, 263);
                tip = far ? new Vector2(126, 376) : new Vector2(273, 381);
                angle = far ? -5 * Mathf.Sin(phase - .64f) : 5 * Mathf.Sin(phase);
            }
            Vector2 p = hip + (Vector2)(Quaternion.Euler(0, 0, angle) * (tip - hip));
            return new Vector2(p.x - 472, 224 - p.y) * .25f;
        }

        /// <summary>Advances only with simulation ticks, interpolating over skipped renders.</summary>
        internal void Render(int tick, Point torso, float bank, int hurt, float alpha, int sinceFire, int sinceGraze, int multiplier, float turn)
        {
            if (lastTick == tick && opacity == alpha) return;
            opacity = alpha;
            var transform = renderer.transform;
            transform.localRotation = Quaternion.Inverse(transform.parent.localRotation);
            int steps = lastTick < 0 || tick < lastTick ? Life + 1 : tick - lastTick;
            var shift = new Vector2(previous.X - torso.X - steps * speed, torso.Y - previous.Y);
            float phase = Mathf.PI * (hurt < 0 ? album.FlightFrame(tick) / 15f : (hurt / 3) / 6f);
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            var rotation = Quaternion.Euler(0, 0, bank);
            var aura = album.Heroine == Heroine.GlamRock ? Ink(255, 24, 44) : glow;
            Star(rotation * new Vector2(0, 12), 53, aura, .29f, 1);
            Star(rotation * new Vector2(-34, -12), 43, aura, .22f, 1);
            if (multiplier == 5) DrawGroove(tick, rotation);
            if (sinceFire >= 0 && sinceFire < 7)
            {
                // Keep the flare on the live muzzle while the body banks behind it.
                var hand = new Vector2(GardenEncounter.HandOffset.X, -GardenEncounter.HandOffset.Y);
                float strength = 1 - sinceFire / 7f;
                Star(hand, 16 + 17 * strength, aura, strength * .65f, 1);
                Star(hand, 18 * strength, Color.white, .9f * strength, 1);
            }
            for (int side = 0; side < 2; side++)
            {
                Vector2 tip = rotation * Boot(side, phase);
                Star(tip, 19, aura, .27f, 1);
                Trace(side, tip, steps, shift);
                ShapeRibbon(side, tick);
                if (album.Heroine == Heroine.SpaceRacer)
                {
                    var thrust = rotation * new Vector2(-.94f, -.34f);
                    Jet(tip, thrust, 43 + 5 * Mathf.Sin(tick * .4f + side), 7, glow);
                    Jet(tip, thrust, 30 + 3 * Mathf.Sin(tick * .51f + side), 4, accent);
                    Jet(tip, thrust, 19, 2, Color.white);
                }
                else
                {
                    Strand(tick, 0, 4, glow, .24f);
                    Strand(tick, 0, 1, Color.white, .96f);
                    Strand(tick, -1, 1.4f, ribbon, .95f);
                    Strand(tick, 1, 1.4f, accent, .95f);
                }
                if (turn > .15f) Strand(tick, 0, 2 + 4 * turn, Color.white, .7f * turn);
                if (multiplier >= 2) Strand(tick, 0, 6, glow, .45f);
                if (multiplier >= 3) Strand(tick, side == 0 ? -2 : 2, 2, Ink(255, 209, 53), .9f);
                if (sinceGraze < 12) Strand(tick, 0, 3, Ink(255, 218, 96), .8f * (1 - sinceGraze / 12f));
                Sparkles(side, tick);
            }
            previous = torso;
            lastTick = tick;
            // Drop the previous flare's triangles before uploading a shorter vertex list.
            if (vertices.Count < mesh.vertexCount) mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, false);
            mesh.RecalculateBounds();
            renderer.enabled = true;
        }

        /// <summary>Keep maximum Groove behind the pilot, clear of the chest marker and incoming shots.</summary>
        private void DrawGroove(int tick, Quaternion rotation)
        {
            var center = (Vector2)(rotation * new Vector2(-36, -4));
            Star(center, 66, glow, .44f, 1);
            if (album.Heroine == Heroine.SpaceRacer)
            {
                Jet(center, rotation * Vector2.left, 104, 14, accent);
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                float phase = tick * .065f + i * Mathf.PI * .5f;
                var offset = new Vector2(36 * Mathf.Cos(phase), 28 * Mathf.Sin(phase));
                if (album.Heroine == Heroine.DiscoQueen)
                    Star(center + offset, 9, Color.HSVToRGB((phase * .16f) % 1, .8f, 1), .89f, .32f);
                else
                    Jet(center + offset, new Vector2(-1, .38f * Mathf.Sin(phase * 3)), 32, 4, accent);
            }
        }

        /// <summary>Fans a tapered flame from the moving nozzle, banking with the pilot.</summary>
        private void Jet(Vector2 tip, Vector2 direction, float length, float width, Color ink)
        {
            var across = new Vector2(-direction.y, direction.x) * width;
            int start = vertices.Count;
            Vertex(tip - direction * 3 + across, ink, .95f);
            Vertex(tip - direction * 3 - across, ink, .95f);
            Vertex(tip + direction * length, ink, .44f);
            Triangle(start, start + 1, start + 2);
        }

        /// <summary>Keeps past boot positions in the scrolling playfield as the pilot moves and banks.</summary>
        private void Trace(int side, Vector2 tip, int steps, Vector2 shift)
        {
            if (steps > Life)
            {
                for (int age = 0; age <= Life; age++)
                    history[side, age] = tip + Vector2.left * (age * speed);
                return;
            }
            for (int age = Life; age >= steps; age--)
                history[side, age] = history[side, age - steps] + shift;
            for (int age = 0; age < steps; age++)
                history[side, age] = Vector2.Lerp(tip, history[side, steps], age / (float)steps);
        }

        /// <summary>Limits the wake by distance and age so fast turns stay short and slow sections fade away.</summary>
        private void ShapeRibbon(int side, int tick)
        {
            path[0] = history[side, 0];
            int sample = 1;
            float start = 0;
            for (int age = 1; age <= Life && sample <= Life; age++)
            {
                var from = history[side, age - 1];
                var to = history[side, age];
                float span = Mathf.Max(1, Vector2.Distance(from, to) / speed);
                while (sample <= Life && sample <= start + span)
                {
                    path[sample] = Vector2.Lerp(from, to, (sample - start) / span);
                    path[sample].y -= Mathf.Sin(sample * .1025f) * 6 + Mathf.Min(1, sample * .055f) *
                        Mathf.Sin(tick * .07f + side * Mathf.PI - sample * .025f) * 5;
                    sample++;
                }
                start += span;
            }

            // Center the stroke across the bend, including near-vertical climbs and dives.
            for (int i = 0; i <= Life; i++)
            {
                var tangent = path[Mathf.Min(i + 1, Life)] - path[Mathf.Max(i - 1, 0)];
                normals[i] = new Vector2(tangent.y, -tangent.x).normalized;
            }
        }

        /// <summary>Tapers a pair of translucent edges from a bright center line.</summary>
        private void Strand(int tick, int lane, float width, Color ink, float alpha)
        {
            for (int age = 0; age <= Life; age += 2)
            {
                var p = path[age];
                if (lane != 0)
                    p += normals[age] * (lane * (2.2f + .6f * Mathf.Sin(age * .16f - tick * .052f)));
                float fade = 1 - age / (float)Life;
                float radius = Mathf.Max(.9f, width * fade);
                int start = vertices.Count;
                Vertex(p + normals[age] * radius, ink, 0);
                Vertex(p, ink, alpha * fade);
                Vertex(p - normals[age] * radius, ink, 0);
                if (age == 0) continue;
                for (int j = start; j < start + 2; j++)
                {
                    Triangle(j - 3, j, j + 1);
                    Triangle(j - 3, j + 1, j - 2);
                }
            }
        }

        /// <summary>Emits a bounded set of repeatable sparks without sampling Unity's shared random state.</summary>
        private void Sparkles(int side, int tick)
        {
            for (int i = 0; i < 16; i++)
            {
                int seed = i + side * 41;
                int age = (tick + seed * 17) % Life;
                float u = age / (float)Life;
                var p = path[age];
                p += normals[age] * (Mathf.Sin(seed * 13.73f) * 25 * Mathf.Sqrt(u));
                if (i % 4 == 0) p.y += 35 * Mathf.Sin(u * Mathf.PI);
                float size = (i % 3 == 0 ? 3.6f : 1.6f) * (1 - u * .5f);
                float fade = Mathf.Sin(u * Mathf.PI) * (.72f + .28f * Mathf.Cos(tick * .2f + seed));
                var ink = i % 2 == 0 ? ribbon : accent;
                if (album.Heroine == Heroine.DiscoQueen && i % 5 == 0)
                    ink = i % 2 == 0 ? Color.yellow : Color.cyan;
                Star(p, size * 2.6f, ink, fade * .36f, 1);
                Star(p, size, ink, fade, i % 3 == 0 ? .28f : .8f);
            }
        }

        /// <summary>Fans eight rim vertices around a bright core, varying the inset for stars and halos.</summary>
        private void Star(Vector2 center, float radius, Color ink, float alpha, float inset)
        {
            int start = vertices.Count;
            bool halo = inset == 1;
            Vertex(center, halo ? ink : Color.white, alpha);
            for (int j = 0; j < rays.Length; j++)
            {
                Vertex(center + rays[j] * (j % 2 == 0 ? radius : radius * inset), halo ? Color.black : ink, halo ? 0 : alpha);
                Triangle(start, start + j + 1, start + (j + 1) % rays.Length + 1);
            }
        }

        /// <summary>Converts playfield pixels to local world units, applying protection and reduced flashes.</summary>
        private void Vertex(Vector2 position, Color ink, float alpha)
        {
            vertices.Add(position * .01f);
            ink.a = alpha * opacity;
            colors.Add(ink);
        }

        /// <summary>Appends one triangle to the reusable index buffer.</summary>
        private void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        /// <summary>Releases both runtime resources with the owning field.</summary>
        internal void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
