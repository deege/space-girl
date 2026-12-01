using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SpaceGirl.Tests
{
    /// <summary>Uses the enabled build scene and physical button bindings for both visits to the Garden.</summary>
    internal sealed class GardenMenuFlowTests
    {
        private Scene boot;
        private Keyboard keyboard;
        private Gamepad gamepad;
        private VisualElement root;

        [UnitySetUp]
        public IEnumerator OpenBoot()
        {
            if (!Application.isEditor)
            {
                float deadline = Time.realtimeSinceStartup + 25;
                while (!Application.isFocused && Time.realtimeSinceStartup < deadline) yield return null;
            }
            keyboard = InputSystem.AddDevice<Keyboard>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Additive);
            boot = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            root = boot.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<UIDocument>())
                .Single().rootVisualElement;
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CloseBoot()
        {
            if (boot.IsValid() && boot.isLoaded) yield return SceneManager.UnloadSceneAsync(boot);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (gamepad != null) InputSystem.RemoveDevice(gamepad);
        }

        [UnityTest]
        public IEnumerator KeyboardStartsASecondRun() => TwoRuns(false);

        [UnityTest]
        public IEnumerator GamepadStartsASecondRun() => TwoRuns(true);

        /// <summary>Checks the imported flight art and that the cape follows steering and freezes on pause.</summary>
        [UnityTest]
        public IEnumerator CapeFollowsTheCollarAndFreezesOnPause()
        {
            var game = boot.GetRootGameObjects().Single(go => go.GetComponent<UIDocument>());
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Flight art/Flight pose").GetComponent<SpriteRenderer>();
            var trail = game.GetComponentInChildren<TrailRenderer>();
            Assert.That(trail.transform.parent, Is.EqualTo(pose.transform.parent));
            Assert.That(pose.sprite.name, Is.EqualTo("HeroineFlight_00"));
            Assert.That(pose.sprite.rect.size, Is.EqualTo(new Vector2(228, 112)));
            Assert.That(Vector2.Distance(pose.sprite.pivot, new Vector2(144, 56)), Is.LessThan(.01f));
            Assert.That(trail.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(trail.sortingOrder, Is.LessThan(pose.sortingOrder));
            yield return Tap(false, Key.Enter, GamepadButton.South);
            AssertFreshHud();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            Assert.That(hitbox.enabled, Is.True);
            Assert.That(hitbox.transform.position, Is.EqualTo(pilot.position));
            Assert.That(pose.transform.position, Is.EqualTo(hitbox.transform.position));
            float low = float.MaxValue, high = float.MinValue, deepestFold = float.MaxValue;
            float until = Time.realtimeSinceStartup + 1.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                AssertCapeAlongBack(trail);
                float hem = Vector3.Dot(trail.GetPosition(0) - trail.transform.position, trail.transform.up);
                low = Mathf.Min(low, hem);
                high = Mathf.Max(high, hem);
                var middle = trail.GetPosition(trail.positionCount / 2);
                deepestFold = Mathf.Min(deepestFold, Vector3.Dot(middle - trail.transform.position, trail.transform.up));
            }
            Assert.That(high - low, Is.GreaterThan(.12f), "The hem should flutter even in level flight.");
            Assert.That(deepestFold, Is.LessThan(0), "A fold can brush the body below the collar.");
            var start = pilot.position;
            var startFrame = pose.sprite;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return CheckCapeDuringSteering(trail);
            Assert.That(pilot.position.y, Is.GreaterThan(start.y));
            Assert.That(pose.sprite, Is.Not.EqualTo(startFrame));
            float climbHeight = pilot.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow));
            yield return CheckCapeDuringSteering(trail);
            Assert.That(pilot.position.y, Is.LessThan(climbHeight));
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            var tip = trail.GetPosition(0);
            var pausedFrame = pose.sprite;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(trail.GetPosition(0), Is.EqualTo(tip));
            Assert.That(pose.sprite, Is.EqualTo(pausedFrame));
        }

        [UnityTest]
        public IEnumerator LiveRigBanksAroundTheExistingHurtbox()
        {
            var game = boot.GetRootGameObjects().Single(go => go.GetComponent<UIDocument>());
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            var figure = pilot.Find("Flight art");
            var rig = figure.Find("Garden 3D flight rig");
            Assert.That(rig, Is.Not.Null);
            Assert.That(figure.Find("Flight pose").GetComponent<SpriteRenderer>().enabled, Is.False);
            Assert.That(rig.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(10));
            yield return Tap(false, Key.Enter, GamepadButton.South);
            AssertFreshHud();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            Assert.That(hitbox.enabled, Is.True);
            Assert.That(rig.position, Is.EqualTo(hitbox.transform.position));
            var start = pilot.position;
            var shoulder = rig.Find("Reach shoulder");
            var rest = shoulder.localRotation;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(pilot.position.y, Is.GreaterThan(start.y));
            Assert.That(Quaternion.Angle(shoulder.localRotation, rest), Is.GreaterThan(.25f));
            Assert.That(Quaternion.Angle(pilot.localRotation, Quaternion.identity), Is.GreaterThan(1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            var paused = shoulder.localRotation;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(shoulder.localRotation, Is.EqualTo(paused));
        }

        private static IEnumerator CheckCapeDuringSteering(TrailRenderer trail)
        {
            float until = Time.realtimeSinceStartup + .25f;
            do
            {
                yield return null;
                AssertCapeAlongBack(trail);
            } while (Time.realtimeSinceStartup < until);
        }

        private static void AssertCapeAlongBack(TrailRenderer trail)
        {
            Assert.That(trail.positionCount, Is.GreaterThan(1));
            var collar = trail.transform.position;
            var previous = trail.GetPosition(0);
            Assert.That(Vector3.Dot(previous - collar, trail.transform.up), Is.GreaterThan(-.045f));
            Assert.That(Vector3.Distance(trail.GetPosition(trail.positionCount - 1), collar), Is.LessThan(.01f));
            float length = 0;
            for (int i = 1; i < trail.positionCount; i++)
            {
                var section = trail.GetPosition(i);
                var offset = section - collar;
                float aft = Vector3.Dot(offset, -trail.transform.right);
                float lowest = aft > .72f ? -.055f : -.15f;
                Assert.That(Vector3.Dot(offset, trail.transform.up), Is.GreaterThan(lowest));
                Assert.That(Vector3.Dot(section - previous, trail.transform.right), Is.GreaterThan(0));
                length += Vector3.Distance(previous, section);
                previous = section;
            }
            Assert.That(length, Is.EqualTo(.968f).Within(.01f));
        }

        private IEnumerator TwoRuns(bool pad)
        {
            Assert.That(root.Q<Label>("title").text, Is.EqualTo("Space Girl"));
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            AssertFreshHud();
            yield return Tap(pad, Key.Escape, GamepadButton.Start);
            Assert.That(root.Q<Label>("title").text, Is.EqualTo("Paused"));
            yield return Tap(pad, Key.DownArrow, GamepadButton.DpadDown);
            yield return Tap(pad, Key.DownArrow, GamepadButton.DpadDown);
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(root.Q<Label>("title").text, Is.EqualTo("Space Girl"));
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            AssertFreshHud();
        }

        private void AssertFreshHud()
        {
            Assert.That(root.Q("overlay").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Q<Label>("hearts").text, Does.Contain("3 / 3"));
            Assert.That(root.Q<Label>("power").text, Does.Contain("1 / 3"));
            Assert.That(root.Q<Label>("score").text, Does.Contain("000000"));
        }

        private IEnumerator Tap(bool pad, Key key, GamepadButton button)
        {
            if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(button));
            else InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState());
            else InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.15f);
            yield return null;
        }
    }
}
