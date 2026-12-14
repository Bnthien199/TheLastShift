#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Audio;
using TheLastShift.Environment;
using TheLastShift.Inventory;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class DossierPolish10D10PlayTests
    {
        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
        static Button ButtonNamed(Component view, string name) =>
            view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private static IEnumerator ApplyInput<TState>(InputDevice device, TState state) where TState : struct
        {
            bool applied = false;
            void Apply()
            {
                if (applied || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                InputState.Change(device, state, InputUpdateType.Dynamic);
                applied = true;
            }

            InputSystem.onAfterUpdate += Apply;
            try
            {
                float deadline = Time.realtimeSinceStartup + 2f;
                while (!applied && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(applied, Is.True, "Expected a dynamic input update");
                yield return null;
            }
            finally
            {
                InputSystem.onAfterUpdate -= Apply;
            }
        }

        static IEnumerator Press(Keyboard keyboard, Key key)
        {
            yield return ApplyInput(keyboard, new KeyboardState(key));
            yield return ApplyInput(keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator InventoryAndKeypadHandleUiNavigationEvents()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            var ui = Find<UIStateManager>();
            var inventory = Find<PlayerInventory>();
            var panel = Find<InventoryPanel>();
            var itemGuid = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_TheLastShift/Settings/Items" }).First();
            Assert.That(inventory.TryAdd(AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(itemGuid))), Is.True);
            Assert.That(ui.TryOpenInventory(), Is.True);
            var events = EventSystem.current;
            var slot = panel.GetComponentsInChildren<InventorySlotView>(false).Single();
            Assert.That(events.currentSelectedGameObject, Is.SameAs(panel.CloseButton.gameObject));
            SendMove(MoveDirection.Down);
            Assert.That(events.currentSelectedGameObject, Is.SameAs(slot.gameObject));
            ExecuteEvents.Execute(slot.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            Assert.That(slot.IsSelected, Is.True);
            SendMove(MoveDirection.Up);
            Assert.That(events.currentSelectedGameObject, Is.SameAs(panel.CloseButton.gameObject));
            Assert.That(ui.HandleCancel(), Is.True);
            Assert.That(events.currentSelectedGameObject, Is.Null);
            Assert.That(ui.TryOpenInventory(), Is.True);
            Assert.That(events.currentSelectedGameObject, Is.SameAs(panel.CloseButton.gameObject));
            Assert.That(ui.HandleCancel(), Is.True);

            var puzzle = Find<PuzzlePanel>();
            Assert.That(puzzle.OpenKeypad(inventory), Is.True);
            ui.GetComponentsInChildren<Button>(false).Single(button =>
                button.GetComponentInChildren<Text>()?.text == "Dùng bàn phím").onClick.Invoke();
            var digit1 = ButtonNamed(ui, "Digit1");
            var digit4 = ButtonNamed(ui, "Digit4");
            events.SetSelectedGameObject(digit1.gameObject);
            ExecuteEvents.Execute(digit1.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            SendMove(MoveDirection.Down);
            Assert.That(events.currentSelectedGameObject, Is.SameAs(digit4.gameObject));
            ExecuteEvents.Execute(digit4.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            Assert.That(puzzle.Digits, Is.EqualTo("14"));
            Assert.That(ui.HandleCancel(), Is.True);
            Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));
            Assert.That(events.currentSelectedGameObject, Is.Null);
        }

        private static void SendMove(MoveDirection direction)
        {
            var events = EventSystem.current;
            var data = new AxisEventData(events)
            {
                moveDir = direction,
                moveVector = direction == MoveDirection.Up ? Vector2.up : Vector2.down
            };
            ExecuteEvents.Execute(events.currentSelectedGameObject, data, ExecuteEvents.moveHandler);
        }

        [UnityTest, Timeout(45000)]
        public IEnumerator InventoryFocusAndKeypadPointerUseRealInput()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            var ui = Find<UIStateManager>();
            var inventory = Find<PlayerInventory>();
            var panel = Find<InventoryPanel>();
            Assert.That(ui.TryOpenInventory(), Is.True);
            Assert.That(panel.DisplayedCount, Is.Zero);
            Assert.That(panel.CloseButton.FindSelectableOnDown(), Is.SameAs(panel.CloseButton));
            Assert.That(panel.GetComponentsInChildren<RectTransform>().Count(r => r.name.StartsWith("D10_EmptySlot")), Is.EqualTo(6));
            Assert.That(ui.CloseOverlay(), Is.True);

            var items = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_TheLastShift/Settings/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(item => item.Description.Length).ToArray();
            var shortItem = items.First();
            var longItem = items.Last();
            Assert.That(shortItem.Description.Length, Is.LessThan(longItem.Description.Length));
            Assert.That(inventory.TryAdd(shortItem), Is.True);
            Assert.That(inventory.TryAdd(longItem), Is.True);
            Assert.That(ui.TryOpenInventory(), Is.True);
            Assert.That(panel.SelectedDescription, Is.EqualTo(shortItem.Description));
            var slots = panel.GetComponentsInChildren<InventorySlotView>(false);
            var first = slots.Single(slot => slot.Item == shortItem);
            var second = slots.Single(slot => slot.Item == longItem);
            Assert.That(panel.CloseButton.FindSelectableOnDown(), Is.SameAs(first.GetComponent<Button>()));
            Assert.That(first.GetComponent<Button>().FindSelectableOnUp(), Is.SameAs(panel.CloseButton));
            Assert.That(second.GetComponent<Button>().FindSelectableOnDown(), Is.SameAs(panel.CloseButton));
            var settings = InputSystem.settings;
            var previousBehavior = settings.backgroundBehavior;
            var routing = typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");
            var previousRouting = routing?.GetValue(settings);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                if (routing != null) routing.SetValue(settings, Enum.Parse(routing.PropertyType, "AllDeviceInputAlwaysGoesToGameView"));
                yield return null;
                yield return Press(keyboard, Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(first.gameObject));
                yield return Press(keyboard, Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(second.gameObject));
                yield return Press(keyboard, Key.Enter);
                Assert.That(second.IsSelected, Is.True);
                Assert.That(first.IsSelected, Is.False);
                Assert.That(panel.SelectedDescription, Is.EqualTo(longItem.Description));
                Canvas.ForceUpdateCanvases();
                var description = panel.GetComponentsInChildren<Text>().Single(label => label.name == "DetailDescription");
                Assert.That(description.preferredHeight, Is.LessThanOrEqualTo(description.rectTransform.rect.height));
                yield return Press(keyboard, Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(panel.CloseButton.gameObject), "Skip unoccupied rows");
                yield return Press(keyboard, Key.Escape);
                Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));

                Assert.That(ui.TryOpenInventory(), Is.True);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(panel.CloseButton.gameObject));
                yield return Press(keyboard, Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(first.gameObject));
                yield return Press(keyboard, Key.Escape);
                Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));

                var puzzle = Find<PuzzlePanel>();
                Assert.That(puzzle.OpenKeypad(inventory), Is.True);
                var manualEntry = ui.GetComponentsInChildren<Button>(false).Single(button =>
                    button.GetComponentInChildren<Text>()?.text == "Dùng bàn phím");
                manualEntry.onClick.Invoke();
                yield return null;
                var digit1 = ButtonNamed(ui, "Digit1");
                var digit4 = ButtonNamed(ui, "Digit4");
                var digit0 = ButtonNamed(ui, "Digit0");
                EventSystem.current.SetSelectedGameObject(digit1.gameObject);
                yield return Press(keyboard, Key.Enter);
                yield return Press(keyboard, Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(digit4.gameObject));
                yield return Press(keyboard, Key.Enter);
                Assert.That(puzzle.Digits, Is.EqualTo("14"));
                Canvas.ForceUpdateCanvases();
                var point = RectTransformUtility.WorldToScreenPoint(null, digit0.transform.position);
                var normal = digit0.targetGraphic.canvasRenderer.GetColor();
                yield return ApplyInput(mouse, new MouseState { position = point });
                yield return new WaitForSecondsRealtime(.2f);
                var hover = digit0.targetGraphic.canvasRenderer.GetColor();
                Assert.That(hover, Is.Not.EqualTo(normal));
                yield return ApplyInput(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(digit0.targetGraphic.canvasRenderer.GetColor(), Is.Not.EqualTo(hover));
                yield return ApplyInput(mouse, new MouseState { position = point });
                yield return null;
                yield return null;
                Assert.That(puzzle.Digits, Is.EqualTo("140"));
                yield return Press(keyboard, Key.Escape);
                Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = previousBehavior;
                if (routing != null) routing.SetValue(settings, previousRouting);
            }
        }

        static readonly string[] AudioKeys = { AudioPreferences.Prefix + "Master", AudioPreferences.Prefix + "Ambience", AudioPreferences.Prefix + "SFX" };

        static AudioSource Source(Component owner, string field) =>
            (AudioSource)owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        static void AssertVolumes(float master, float ambience, float sfx, bool hospital)
        {
            Assert.That(AudioPreferences.Master, Is.EqualTo(master).Within(.0001f));
            Assert.That(AudioPreferences.Ambience, Is.EqualTo(ambience).Within(.0001f));
            Assert.That(AudioPreferences.SFX, Is.EqualTo(sfx).Within(.0001f));
            Assert.That(AudioListener.volume, Is.EqualTo(master).Within(.0001f));
            if (!hospital) return;
            var env = Find<EnvironmentAudioController>();
            Assert.That(Source(env, "ambienceSource").volume, Is.EqualTo(.145f * ambience).Within(.0001f));
            Assert.That(Source(env, "generatorSource").volume, Is.EqualTo(.5f * sfx).Within(.0001f));
            Assert.That(Source(Find<WatcherAudioController>(), "movementSource").volume, Is.EqualTo(.55f * sfx).Within(.0001f));
        }

        static IEnumerator WaitForFreshScene(string name, ulong oldHandle)
        {
            float end = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < end &&
                (SceneManager.GetActiveScene().name != name || SceneManager.GetActiveScene().handle.GetRawData() == oldHandle)) yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            Assert.That(SceneManager.GetActiveScene().handle.GetRawData(), Is.Not.EqualTo(oldHandle));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator FreshPreferenceLoadAndSavedVolumesThroughRetryAndNewGame()
        {
            bool[] present = AudioKeys.Select(PlayerPrefs.HasKey).ToArray();
            float[] previous = AudioKeys.Select(key => PlayerPrefs.GetFloat(key, 1)).ToArray();
            try
            {
                foreach (var key in AudioKeys) PlayerPrefs.DeleteKey(key);
                Assert.That(AudioKeys.Any(PlayerPrefs.HasKey), Is.False);
                AudioPreferences.Load();
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var preferences = Find<PauseSettingsView>();
                preferences.SettingsButton.onClick.Invoke();
                Assert.That(preferences.Settings.Master.value, Is.EqualTo(1));
                Assert.That(preferences.Settings.Ambience.value, Is.EqualTo(1));
                Assert.That(preferences.Settings.SFX.value, Is.EqualTo(1));
                AssertVolumes(1, 1, 1, false);
                preferences.Settings.Back.onClick.Invoke();
                ulong handle = SceneManager.GetActiveScene().handle.GetRawData();
                Find<MainMenuView>().StartButton.onClick.Invoke();
                yield return WaitForFreshScene("HospitalLevel", handle);
                AssertVolumes(1, 1, 1, true);

                Assert.That(Find<UIStateManager>().TryPause(), Is.True);
                preferences = Find<PauseSettingsView>();
                preferences.SettingsButton.onClick.Invoke();
                preferences.Settings.Master.value = .63f;
                preferences.Settings.Ambience.value = .42f;
                preferences.Settings.SFX.value = .31f;
                yield return null;
                AssertVolumes(.63f, .42f, .31f, true);
                Assert.That(AudioKeys.Select(key => PlayerPrefs.GetFloat(key)).ToArray(), Is.EqualTo(new[] { .63f, .42f, .31f }));
                AudioPreferences.Load();
                AssertVolumes(.63f, .42f, .31f, true);
                Find<UIStateManager>().HandleCancel();
                Assert.That(Find<UIStateManager>().Resume(), Is.True);

                var gameOver = Find<WatcherGameOverView>();
                Assert.That(gameOver.TryPresentCaught(GameOverCause.Watcher), Is.True);
                handle = SceneManager.GetActiveScene().handle.GetRawData();
                ButtonNamed(gameOver, "RetryHospital").onClick.Invoke();
                yield return WaitForFreshScene("HospitalLevel", handle);
                AssertVolumes(.63f, .42f, .31f, true);
                gameOver = Find<WatcherGameOverView>();
                Assert.That(gameOver.TryPresentCaught(GameOverCause.Subject017), Is.True);
                handle = SceneManager.GetActiveScene().handle.GetRawData();
                ButtonNamed(gameOver, "ReturnMainMenu").onClick.Invoke();
                yield return WaitForFreshScene("MainMenu", handle);
                AudioPreferences.Load();
                preferences = Find<PauseSettingsView>();
                preferences.SettingsButton.onClick.Invoke();
                Assert.That(preferences.Settings.Master.value, Is.EqualTo(.63f));
                Assert.That(preferences.Settings.Ambience.value, Is.EqualTo(.42f));
                Assert.That(preferences.Settings.SFX.value, Is.EqualTo(.31f));
                preferences.Settings.Back.onClick.Invoke();
                handle = SceneManager.GetActiveScene().handle.GetRawData();
                Find<MainMenuView>().StartButton.onClick.Invoke();
                yield return WaitForFreshScene("HospitalLevel", handle);
                AssertVolumes(.63f, .42f, .31f, true);
            }
            finally
            {
                for (int i = 0; i < AudioKeys.Length; i++)
                {
                    if (present[i]) PlayerPrefs.SetFloat(AudioKeys[i], previous[i]);
                    else PlayerPrefs.DeleteKey(AudioKeys[i]);
                }
                PlayerPrefs.Save();
                AudioPreferences.Load();
                Time.timeScale = 1;
            }
        }
    }
}
#endif
