using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceGirl
{
    /// <summary>Original, articulated 3D art only. The Garden simulation owns flight and collision.</summary>
    internal sealed class GardenFlightRig : IDisposable
    {
        private static readonly Color32 Ink = new(55, 35, 69, 255);
        private static readonly Color32 Teal = new(65, 174, 156, 255);
        private static readonly Color32 Cream = new(254, 230, 174, 255);
        private static readonly Color32 Skin = new(237, 153, 110, 255);
        private static readonly Color32 Coral = new(233, 91, 70, 255);
        private static readonly Color32 Pink = new(226, 78, 143, 255);
        private static readonly int Tint = Shader.PropertyToID("_InkColor");
        private static readonly int HitTint = Shader.PropertyToID("_HitTint");
        private readonly Transform root, head, hips, nearArm, farArm, nearKnee, farKnee;
        private readonly Mesh oval, rim, star;
        private readonly Material material;
        private readonly MaterialPropertyBlock tint = new();

        /// <summary>Builds the articulated pilot around the torso pivot with shared meshes and ink material.</summary>
        internal GardenFlightRig(Transform parent, Shader shader)
        {
            root = Joint(parent, "Garden 3D flight rig", Vector3.zero);
            // Match the painted avatar’s gameplay footprint, not its transparent canvas.
            root.localScale = Vector3.one * .64f;
            material = new Material(shader) { name = "Midnight Garden heroine inks" };
            oval = RoundMesh(false);
            rim = RoundMesh(true);
            star = BadgeMesh();
            hips = Joint(root, "Hips", V(-.35f, -.047f));
            head = Joint(root, "Helmet pivot", V(.19f, .16f));
            nearArm = Joint(root, "Rear shoulder", V(.018f, .08f, -.092f));
            farArm = Joint(root, "Reach shoulder", V(.06f, .065f, .074f));
            nearKnee = Leg(true);
            farKnee = Leg(false);
            MakeSuit();
            MakeHead();
            Arm(nearArm, -1);
            Arm(farArm, 1);
        }

        /// <summary>Builds the suit, collar, and chest badge around the torso.</summary>
        private void MakeSuit()
        {
            Part(root, "Teal flight suit", Teal, V(-.125f, -.012f), V(.275f, .121f, .106f), -10);
            Part(hips, "Suit at hip", Teal, V(-.05f, -.006f), V(.135f, .113f, .108f), -10);
            Part(root, "Collar and throat", Skin, V(.145f, .082f), V(.080f, .061f, .063f), 32);
            Part(root, "Open shirt lower lapel", Cream, V(.034f, -.030f, -.087f), V(.095f, .018f, .022f), 26);
            Part(root, "Open shirt upper lapel", Cream, V(.039f, .067f, -.095f), V(.093f, .017f, .023f), -12);
            Part(root, "Point of light at the chest", Cream, V(0, 0, -.128f), V(.055f, .055f, 1), shape: star);
            Part(root, "Copper jetpack shell", Coral, V(-.236f, .096f, .035f), V(.151f, .063f, .100f), -14);
            Part(root, "Ivory exhaust cuff", Cream, V(-.36f, .122f, .035f), V(.038f, .057f, .093f), -14);
        }

        /// <summary>Attaches facial details and helmet parts to the animated head pivot.</summary>
        private void MakeHead()
        {
            Part(head, "Face", Skin, V(.044f, .016f, -.018f), V(.115f, .118f, .090f), -22);
            Part(head, "Sculpted pink bob", Pink, V(-.027f, .060f), V(.131f, .128f, .107f), -20);
            Part(head, "Swept fringe", Pink, V(.052f, .102f, -.073f), V(.084f, .041f, .044f), -23);
            Part(head, "Nose profile", Skin, V(.144f, .009f, -.026f), V(.033f, .03f, .036f), -25);
            Part(head, "Eye line", Ink, V(.105f, .037f, -.091f), V(.030f, .011f, .009f), -9);
            Part(head, "Lip", Coral, V(.130f, -.029f, -.064f), V(.025f, .011f, .012f), 6);
            Part(head, "Ivory helmet rim", Cream, V(.025f, .046f, -.007f), V(.201f, .208f, .18f),
                -12, rim).localRotation = Quaternion.Euler(3, 19, -12);
            Part(head, "Copper ear cap", Coral, V(-.075f, .026f, -.110f), V(.035f, .045f, .026f), 12);
        }

        /// <summary>Builds the glove and sleeve along the chosen shoulder direction.</summary>
        private void Arm(Transform shoulder, int direction)
        {
            Limb(shoulder, "Shirt sleeve", Teal, V(0, 0), V(.16f * direction, .01f), .058f);
            Limb(shoulder, "Forearm glove", Coral, V(.12f * direction, .01f), V(.31f * direction, -.01f), .033f);
            Part(shoulder, "Glove cuff", Cream, V(.153f * direction, .008f), V(.033f, .036f, .033f));
            Part(shoulder, "Glove fingertips", Coral, V(.32f * direction, -.015f), V(.059f, .026f, .030f),
                -8 * direction);
        }

        /// <summary>Builds a leg and returns its knee pivot for flight animation.</summary>
        private Transform Leg(bool near)
        {
            float z = near ? -.054f : .054f;
            var knee = near ? V(-.145f, -.235f, z) : V(-.38f, -.017f, z);
            Limb(hips, "Bare thigh", Skin, V(-.04f, -.038f, z), knee, .073f);
            var joint = Joint(hips, near ? "Tucked knee" : "Extended knee", knee);
            Limb(joint, "Bare shin", Skin, Vector3.zero, V(-.12f, near ? .046f : -.012f), .051f);
            var ankle = V(near ? -.33f : -.29f, near ? .095f : -.014f);
            Limb(joint, "Tall coral boot", Coral, V(-.09f, near ? .028f : -.005f), ankle, .055f);
            Part(joint, "Boot cuff", Cream, V(-.123f, near ? .039f : -.009f), V(.028f, .052f, .053f), -15);
            Part(joint, "Pointed boot toe", Coral, ankle + V(-.038f, -.016f), V(.071f, .039f, .049f), 14);
            return joint;
        }

        /// <summary>Samples the flight pose at the given tick and applies bank and visibility to the rig.</summary>
        internal void Pose(int tick, float bank, bool visible, Color hitTint)
        {
            material.SetColor(HitTint, hitTint);
            root.gameObject.SetActive(visible);
            float beat = tick * .075f;
            float drift = Mathf.Sin(beat), follow = Mathf.Sin(beat - .75f);
            root.localRotation = Quaternion.Euler(Mathf.Clamp(bank * .45f, -10f, 10f), drift * 3f, 0);
            hips.localRotation = Quaternion.Euler(drift * 3, 0, follow * 5);
            head.localRotation = Quaternion.Euler(0, -drift * 5, follow * 3);
            nearArm.localRotation = Quaternion.Euler(0, follow * 9, -11 + drift * 6);
            farArm.localRotation = Quaternion.Euler(0, -drift * 6, 7 - follow * 3);
            nearKnee.localRotation = Quaternion.Euler(0, follow * 5, 9 + drift * 12);
            farKnee.localRotation = Quaternion.Euler(0, follow * 5, drift * 5);
        }

        /// <summary>Places a rounded limb segment between two local-space endpoints.</summary>
        private void Limb(Transform parent, string name, Color32 color, Vector3 a, Vector3 b, float width)
        {
            var d = b - a;
            Part(parent, name, color, (a + b) * .5f, V(d.magnitude * .62f, width, width),
                Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>Creates a colored mesh part that shares the rig material.</summary>
        private Transform Part(Transform parent, string name, Color32 color, Vector3 point,
            Vector3 size, float angle = 0, Mesh shape = null)
        {
            var part = Joint(parent, name, point);
            part.localScale = size;
            part.localRotation = Quaternion.Euler(0, 0, angle);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = shape != null ? shape : oval;
            var mesh = part.gameObject.AddComponent<MeshRenderer>();
            mesh.sharedMaterial = material;
            mesh.sortingOrder = 20;
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            mesh.receiveShadows = false;
            tint.SetColor(Tint, color);
            mesh.SetPropertyBlock(tint);
            return part;
        }

        /// <summary>Builds the rounded body mesh or the tubular helmet rim.</summary>
        private static Mesh RoundMesh(bool ring)
        {
            const int u = 32, v = 16;
            var vertices = new Vector3[(u + 1) * (v + 1)];
            var indices = new int[u * v * 6];
            int tri = 0;
            for (int j = 0; j <= v; j++)
            for (int i = 0; i <= u; i++)
            {
                float a = i * Mathf.PI * 2 / u, b = j * Mathf.PI * (ring ? 2 : 1) / v;
                int p = j * (u + 1) + i;
                float r = ring ? 1 + .056f * Mathf.Cos(b) : Mathf.Sin(b);
                vertices[p] = ring ? V(r * Mathf.Cos(a), r * Mathf.Sin(a), .056f * Mathf.Sin(b))
                    : V(r * Mathf.Cos(a), Mathf.Cos(b), r * Mathf.Sin(a));
                if (i == u || j == v) continue;
                int q = p + u + 1;
                indices[tri++] = p; indices[tri++] = p + 1; indices[tri++] = q;
                indices[tri++] = p + 1; indices[tri++] = q + 1; indices[tri++] = q;
            }
            var mesh = new Mesh { name = ring ? "Helmet ring" : "Rounded rig surface", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>Builds the five-point chest badge as a triangle fan.</summary>
        private static Mesh BadgeMesh()
        {
            var points = new Vector3[11];
            var triangles = new int[30];
            for (int i = 0; i < 10; i++)
            {
                float a = (.5f - i * .2f) * Mathf.PI, r = i % 2 == 0 ? 1 : .43f;
                points[i + 1] = V(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % 10 + 1;
            }
            var mesh = new Mesh { name = "Five-point chest badge", vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>Creates a named local-space pivot for articulated parts.</summary>
        private static Transform Joint(Transform parent, string name, Vector3 offset)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = offset;
            return node;
        }

        /// <summary>Creates a rig-space point with an optional depth offset.</summary>
        private static Vector3 V(float x, float y, float z = 0) => new(x, y, z);

        /// <summary>Destroys the rig hierarchy and the runtime meshes and ink material it owns.</summary>
        public void Dispose()
        {
            Object.Destroy(root.gameObject);
            Object.Destroy(material);
            Object.Destroy(oval);
            Object.Destroy(rim);
            Object.Destroy(star);
        }
    }
}
