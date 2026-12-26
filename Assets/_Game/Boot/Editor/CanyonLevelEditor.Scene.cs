using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl.Editor
{
    internal sealed partial class CanyonLevelEditor
    {
        private readonly List<GardenIsland> visibleIslands = new();
        private int previewTick = -1;
        private float skyPhase, groundScroll;
        private GardenIslandData editIsland;
        private Vector2 editCenter, originalCenter, editSize;
        private static readonly Vector2 FrameSize = new(12.8f, 7.2f);

        /// <summary>Draws the real artwork before the interactive route, collision and selection handles.</summary>
        private void DrawScene(SceneView view)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !view.in2DMode || !Refresh()) return;
            CacheFrame();
            if (Event.current.type == EventType.Repaint) DrawSprites();
            if (data.passage?.ceiling is { Length: > 1 }) DrawPassage(data.passage);
            using (new Handles.DrawingScope(Color.yellow)) Handles.DrawWireCube(Center, FrameSize);
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (!Event.current.alt) HandleUtility.AddDefaultControl(control);
            var ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
            Vector2 mouse = ray.GetPoint(-ray.origin.z / ray.direction.z);
            if (pathMode) DrawPath(control, mouse);
            else DrawObjects(control, mouse);
        }

        /// <summary>Shows the two solid passage edges on the same clock as Play From Here.</summary>
        private void DrawPassage(CanyonPassage passage)
        {
            using var ink = new Handles.DrawingScope(new Color(1, .65f, .2f));
            float x = passage.Left(tick - 1);
            float y = passage.Top(tick - 1);
            for (int i = 1; i < passage.ceiling.Length; i++, x += CanyonPassage.Panel)
            {
                if (x < -CanyonPassage.Panel || x > 1280) continue;
                float next = x + CanyonPassage.Panel;
                Handles.DrawLine(Center + (Vector2)GardenField.At(x, y + passage.ceiling[i - 1]),
                    Center + (Vector2)GardenField.At(next, y + passage.ceiling[i]), 4);
                Handles.DrawLine(Center + (Vector2)GardenField.At(x, y + passage.floor[i - 1]),
                    Center + (Vector2)GardenField.At(next, y + passage.floor[i]), 4);
            }
        }

        /// <summary>Runs the same terrain motion used by combat, including despawn and the first movement tick.</summary>
        private void CacheFrame()
        {
            if (previewTick == tick) return;
            visibleIslands.Clear();
            groundScroll = GroundScrollAt(Route, tick);
            skyPhase = 0;
            for (int i = 0; i < data.sections.Length; i++)
            {
                var section = data.sections[i];
                int end = i + 1 < data.sections.Length ? data.sections[i + 1].tick : tick;
                skyPhase += Mathf.Max(0, Mathf.Min(end, tick) - section.tick) * section.skyRate / 7f;
            }
            foreach (var spec in data.islands)
            {
                if (tick <= spec.tick) continue;
                var island = new GardenIsland(spec, Route.PositionAt(spec.tick));
                for (int frame = spec.tick; frame < tick; frame++)
                {
                    island.Fly(spec.anchoredToRoute ? Route.PositionAt(frame) : null);
                    if (island.Position.X < -spec.width) break;
                }
                if (island.Position.X >= -spec.width) visibleIslands.Add(island);
            }
            previewTick = tick;
        }

        /// <summary>Replays signed strip travel through the last completed frame, including the stationary first tick.</summary>
        internal static float GroundScrollAt(IStageCameraPath route, int tick)
        {
            float scroll = 0;
            float previous = route.PositionAt(0).X;
            for (int frame = 1; frame < tick; frame++)
            {
                float current = route.PositionAt(frame).X;
                scroll += GardenEncounter.RouteScrollStep(previous, current);
                previous = current;
            }
            return scroll;
        }

        /// <summary>Draws background strips, landmarks and solid platforms in gameplay sorting order.</summary>
        private void DrawSprites()
        {
            Handles.BeginGUI();
            var art = stage.scenery;
            var center = Center;
            SpriteAt(art.landscape, center + Vector2.left * (.11f * Mathf.Sin(skyPhase)), new Vector2(13.04f, 7.2f));
            Strip(art.farHills, 560, 220, .18f);
            Strip(art.midCanopy, 600, 220, .48f);
            for (int depth = 0; depth <= 2; depth++)
                foreach (var item in Route.landmarks)
                    if (item.layer == depth)
                        CenteredSprite(item.sprite, GardenField.ProjectLandmark(item.position, center), item.size);
            Strip(art.groundEdge, 675, 100, 1);
            foreach (var island in visibleIslands)
            {
                bool editing = editIsland == island.Data;
                CenteredSprite(art.island, editing ? editCenter : TerrainCenter(island),
                    editing ? editSize : new Vector2(island.Width, island.Height) / 100);
            }
            Handles.EndGUI();
        }

        /// <summary>Projects reused 640-pixel strip tiles with the game's parallax offset.</summary>
        private void Strip(Sprite sprite, int y, int height, float depth)
        {
            var center = Center;
            var offset = GardenField.StripOffset(y, depth, new Point(groundScroll / 100f, center.y));
            float wrapped = Mathf.Repeat(depth == 1 ? groundScroll : offset.x, 640);
            for (int i = 0; i < 4; i++)
            {
                float x = -320 + i * 640 - wrapped;
                SpriteAt(sprite, center + (Vector2)GardenField.At(x, offset.y), new Vector2(6.4f, height / 100f));
            }
        }

        /// <summary>Places a landmark or solid at its authored center regardless of the sprite import pivot.</summary>
        private static void CenteredSprite(Sprite sprite, Vector2 center, Vector2 size)
        {
            if (sprite) SpriteAt(sprite, center + GardenField.PivotOffset(sprite, size), size);
        }

        /// <summary>Draws an imported sprite rectangle at the same pivot, position and dimensions as its renderer.</summary>
        private static void SpriteAt(Sprite sprite, Vector2 position, Vector2 size)
        {
            if (!sprite) return;
            var rect = sprite.rect;
            var pivot = sprite.pivot / rect.size;
            Vector2 corner = position - size * pivot;
            var min = HandleUtility.WorldToGUIPoint(corner + Vector2.up * size.y);
            var max = HandleUtility.WorldToGUIPoint(corner + Vector2.right * size.x);
            var texture = sprite.texture;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(min.x, min.y, max.x, max.y), texture,
                Rect.MinMaxRect(uv.x, uv.y, uv.z, uv.w), true);
        }

        /// <summary>Projects a runtime solid's pixel center into route world coordinates.</summary>
        private Vector2 TerrainCenter(GardenIsland island) =>
            Center + (Vector2)GardenField.At(island.Position.X, island.Position.Y);

        /// <summary>Edits timed spline knots and draws the interpolated camera trajectory in either direction.</summary>
        private void DrawPath(int control, Vector2 mouse)
        {
            using var color = new Handles.DrawingScope(Color.cyan);
            for (int i = 0; i < Route.waypoints.Length; i++)
            {
                var waypoint = Route.waypoints[i];
                if (i > 0)
                {
                    var previous = Route.waypoints[i - 1];
                    var start = previous.position;
                    for (int sample = 1; sample <= 32; sample++)
                    {
                        var end = Route.Sample(Mathf.RoundToInt(Mathf.Lerp(previous.tick, waypoint.tick, sample / 32f)));
                        Handles.DrawLine(start, end);
                        start = end;
                    }
                }
                Handles.Label(waypoint.position + Vector2.up * .16f, waypoint.label);
                int id = GUIUtility.GetControlID(FocusType.Passive);
                var position = Slide(id, waypoint.position, Handles.DotHandleCap);
                if (GUIUtility.hotControl == id) { knot = i; Repaint(); }
                if (position == waypoint.position) continue;
                RecordRoute("Move camera knot");
                Route.waypoints[i].position = position;
            }
            if (!ClickedBackground(control)) return;
            PlaceKnot(Mathf.Min(tick, EndTick - 1), mouse);
            Event.current.Use();
        }

        /// <summary>Sets the camera center for a time, inserting a knot without retiming either neighbor.</summary>
        private void PlaceKnot(int time, Vector2 mouse)
        {
            int index = Array.FindIndex(Route.waypoints, point => point.tick >= time);
            RecordRoute("Place camera knot");
            if (Route.waypoints[index].tick == time) Route.waypoints[index].position = mouse;
            else ArrayUtility.Insert(ref Route.waypoints, index, new StageCameraPath.Waypoint
                { label = $"Frame {time}", position = mouse, tick = time });
            knot = index;
        }

        /// <summary>Handles sprite drops, selection and changes to a landmark or platform's rectangle.</summary>
        private void DrawObjects(int control, Vector2 mouse)
        {
            var e = Event.current;
            int hit = LandmarkAt(mouse);
            if (e.type is EventType.DragUpdated or EventType.DragPerform)
            {
                var asset = DragAndDrop.objectReferences.FirstOrDefault();
                var sprite = asset as Sprite;
                if (!sprite && asset is Texture2D)
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(asset));
                if (sprite)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    if (e.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        PlaceSprite(sprite, mouse, hit);
                    }
                    e.Use();
                }
            }
            foreach (var solid in visibleIslands)
            {
                bool editing = editIsland == solid.Data;
                var size = editing ? editSize : new Vector2(solid.Width, solid.Height) / 100;
                using var color = new Handles.DrawingScope(platform == solid.Data.id ? Color.yellow : Color.green);
                Handles.DrawWireCube(editing ? editCenter : TerrainCenter(solid), size - Vector2.one * .2f);
            }
            if (landmark >= 0)
            {
                var item = Route.landmarks[landmark];
                var original = GardenField.ProjectLandmark(item.position, Center);
                var center = original;
                if (RectHandles(ref center, ref item.size, .05f))
                {
                    RecordRoute("Transform Canyon landmark");
                    if (center != original) item.position = GardenField.UnprojectLandmark(center, Center);
                    Route.landmarks[landmark] = item;
                }
            }
            else
            {
                var solid = visibleIslands.Find(item => item.Data.id == platform);
                if (solid != null) EditSolid(solid);
            }
            if (!ClickedBackground(control)) return;
            var picked = visibleIslands.FindLast(item => Contains(TerrainCenter(item),
                new Vector2(item.Width, item.Height) / 100, mouse));
            platform = picked?.Data.id;
            landmark = picked == null ? hit : -1;
            e.Use();
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary>Inverts the position delta at the selected tick and writes one undoable edit on mouse release.</summary>
        private void EditSolid(GardenIsland solid)
        {
            bool released = Event.current.type == EventType.MouseUp;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                editIsland = null;
                return;
            }
            Vector2 center = editIsland == null ? TerrainCenter(solid) : editCenter;
            Vector2 size = editIsland == null ? new Vector2(solid.Width, solid.Height) / 100 : editSize;
            if (RectHandles(ref center, ref size, .22f))
            {
                if (editIsland == null) originalCenter = TerrainCenter(solid);
                editIsland = solid.Data;
                editCenter = center;
                editSize = size;
            }
            if (editIsland == null || (!released && GUIUtility.hotControl != 0)) return;
            var spec = editIsland;
            editIsland = null;
            Vector2 delta = (editCenter - originalCenter) * 100;
            int x = Mathf.Max(1, (spec.startX > 0 ? spec.startX : 1390) + Mathf.RoundToInt(delta.x));
            try
            {
                CanyonTerrainFile.instance.Commit(stage.timeline, spec, x, spec.y - Mathf.RoundToInt(delta.y),
                    Mathf.RoundToInt(editSize.x * 100), Mathf.RoundToInt(editSize.y * 100));
                Reload();
            }
            catch (Exception error) { message = error.Message; Repaint(); }
        }

        /// <summary>Replaces the topmost landmark under a sprite drop or places a new native-sized landmark.</summary>
        private void PlaceSprite(Sprite sprite, Vector2 mouse, int hit)
        {
            RecordRoute(hit >= 0 ? "Replace Canyon sprite" : "Place Canyon landmark");
            if (hit >= 0) Route.landmarks[hit].sprite = sprite;
            else
            {
                hit = Route.landmarks.Length;
                ArrayUtility.Add(ref Route.landmarks, new StageCameraPath.Landmark
                    { sprite = sprite, layer = 1, position = GardenField.UnprojectLandmark(mouse, Center),
                        size = sprite.rect.size / sprite.pixelsPerUnit });
            }
            landmark = hit;
            platform = null;
        }

        /// <summary>Finds the frontmost landmark, breaking equal-depth ties by authoring order.</summary>
        private int LandmarkAt(Vector2 mouse)
        {
            int best = -1;
            var center = Center;
            for (int i = 0; i < Route.landmarks.Length; i++)
            {
                var item = Route.landmarks[i];
                if (item.sprite && Contains(GardenField.ProjectLandmark(item.position, center), item.size, mouse) &&
                    (best < 0 || item.layer >= Route.landmarks[best].layer)) best = i;
            }
            return best;
        }

        /// <summary>Checks a centered world-space rectangle for a Scene click.</summary>
        private static bool Contains(Vector2 center, Vector2 size, Vector2 mouse) =>
            new Rect(center - size / 2, size).Contains(mouse);

        /// <summary>Distinguishes empty-space clicks from navigation and active transformation handles.</summary>
        private static bool ClickedBackground(int id) => Event.current.type == EventType.MouseDown &&
            Event.current.button == 0 && !Event.current.alt && HandleUtility.nearestControl == id;

        /// <summary>Moves the center or resizes about the center with a distinct corner grip.</summary>
        private static bool RectHandles(ref Vector2 center, ref Vector2 size, float minimum)
        {
            using var color = new Handles.DrawingScope(Color.yellow);
            Handles.DrawWireCube(center, size);
            var moved = Slide(GUIUtility.GetControlID(FocusType.Passive), center, Handles.DotHandleCap);
            var corner = center + size / 2;
            var resized = Slide(GUIUtility.GetControlID(FocusType.Passive), corner, Handles.RectangleHandleCap);
            if (moved == center && resized == corner) return false;
            if (resized != corner) size = Vector2.Max(Vector2.one * minimum, (resized - center) * 2);
            center = moved;
            return true;
        }

        /// <summary>Constrains a handle to the game's XY plane with constant screen size.</summary>
        private static Vector2 Slide(int id, Vector2 point, Handles.CapFunction cap) =>
            Handles.Slider2D(id, point, Vector3.forward, Vector3.right, Vector3.up,
                HandleUtility.GetHandleSize(point) * .08f, cap, Vector2.zero);
    }
}
