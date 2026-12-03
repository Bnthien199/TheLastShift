using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.UI;
using TheLastShift.Player;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.Inspect;

namespace TheLastShift.Tests
{
    public sealed class UIInventoryInspectTests
    {
        private const string Root = "Assets/_TheLastShift/";
        private Scene scene;
        private UIStateManager manager;
        private InventoryPanel panel;
        private InspectPanel inspect;
        private PlayerInventory inventory;
        private FirstPersonController fps;
        private Transform[] all;
        private T[] Components<T>() where T:Component => all.SelectMany(t=>t.GetComponents<T>()).ToArray();
        private ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root+"Settings/Items/"+id+".asset");
        private DocumentDefinition Document(string id="security_shift_101") => AssetDatabase.LoadAssetAtPath<DocumentDefinition>(Root+"Settings/Documents/"+id+".asset");
        [SetUp] public void SetUp()
        {
            scene=EditorSceneManager.OpenPreviewScene(Root+"Scenes/HospitalLevel.unity");
            all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            manager=Components<UIStateManager>().Single();panel=Components<InventoryPanel>().Single();inspect=Components<InspectPanel>().Single();fps=Components<FirstPersonController>().Single();inventory=fps.GetComponent<PlayerInventory>();
        }
        [TearDown] public void TearDown()
        {
            if(manager!=null)manager.CloseOverlay();
            if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
        }
        [Test] public void GameplayToInventory_SuspendsInputsButPreservesControllerAndPose()
        {
            var position=fps.transform.position;var rotation=fps.GetComponentInChildren<Camera>().transform.rotation;
            Assert.That(manager.TryOpenInventory(),Is.True);
            Assert.That(manager.State,Is.EqualTo(UIState.Inventory));
            Assert.That(panel.IsVisible,Is.True);Assert.That(inspect.IsVisible,Is.False);
            Assert.That(fps.GameplayInputEnabled,Is.False);Assert.That(fps.enabled,Is.True);
            Assert.That(fps.GetComponent<CharacterController>().enabled,Is.True);
            Assert.That(fps.transform.position,Is.EqualTo(position));
            Assert.That(fps.GetComponentInChildren<Camera>().transform.rotation,Is.EqualTo(rotation));
        }
        [Test] public void InventoryTab_ReturnsToGameplayAndRestoresInputs()
        {
            Assert.That(manager.HandleTab(),Is.True);Assert.That(manager.HandleTab(),Is.True);
            Assert.That(manager.State,Is.EqualTo(UIState.Gameplay));Assert.That(panel.IsVisible,Is.False);
            Assert.That(fps.GameplayInputEnabled,Is.True);Assert.That(fps.GetComponent<PlayerInteraction>().enabled,Is.True);
            Assert.That(fps.GetComponent<FlashlightController>().enabled,Is.True);
        }
        [Test] public void GameplayToInspect_BindsTitleAndBody()
        {
            var doc=Document();Assert.That(manager.TryOpenInspect(doc),Is.True);
            Assert.That(manager.State,Is.EqualTo(UIState.Inspect));Assert.That(inspect.IsVisible,Is.True);
            Assert.That(inspect.DisplayedTitle,Is.EqualTo(doc.Title));Assert.That(inspect.DisplayedBody,Is.EqualTo(doc.Body));
            Assert.That(inspect.CurrentDocument,Is.SameAs(doc));
        }
        [Test] public void InspectEscape_ClosesOnlyTheActiveOverlay()
        {
            manager.TryOpenInspect(Document());Assert.That(manager.HandleCancel(),Is.True);
            Assert.That(manager.State,Is.EqualTo(UIState.Gameplay));Assert.That(inspect.IsVisible,Is.False);
            Assert.That(manager.HandleCancel(),Is.False);
        }
        [Test] public void ConflictingTransitions_AreRejected()
        {
            manager.TryOpenInventory();Assert.That(manager.TryOpenInspect(Document()),Is.False);
            Assert.That(manager.TryOpenInventory(),Is.False);Assert.That(inspect.IsVisible,Is.False);
            manager.CloseOverlay();manager.TryOpenInspect(Document());
            Assert.That(manager.TryOpenInventory(),Is.False);Assert.That(manager.TryOpenInspect(Document()),Is.False);
            Assert.That(panel.IsVisible,Is.False);
        }
        [Test] public void TabDuringInspect_IsIgnored()
        {
            manager.TryOpenInspect(Document());Assert.That(manager.HandleTab(),Is.False);
            Assert.That(manager.State,Is.EqualTo(UIState.Inspect));Assert.That(inspect.IsVisible,Is.True);
        }
        [Test] public void InventoryEscape_RestoresGameplay()
        {
            manager.TryOpenInventory();Assert.That(manager.HandleCancel(),Is.True);
            Assert.That(manager.State,Is.EqualTo(UIState.Gameplay));Assert.That(panel.IsVisible,Is.False);
        }
        [Test] public void Overlay_BlocksGameplayInteraction()
        {
            manager.TryOpenInventory();var interaction=fps.GetComponent<PlayerInteraction>();
            Assert.That(interaction.enabled,Is.False);Assert.That(interaction.TryInteract(),Is.False);
            Assert.That(inventory.Items.Count,Is.Zero);
        }
        [Test] public void Overlay_BlocksFlashlightToggleWithoutExtinguishingIt()
        {
            inventory.TryAdd(Item("flashlight"));var flashlight=fps.GetComponent<FlashlightController>();
            Assert.That(flashlight.TryToggle(),Is.True);Assert.That(flashlight.IsOn,Is.True);
            manager.TryOpenInventory();Assert.That(flashlight.TryToggle(),Is.False);Assert.That(flashlight.IsOn,Is.True);
            manager.CloseOverlay();Assert.That(flashlight.TryToggle(),Is.True);Assert.That(flashlight.IsOn,Is.False);
        }
        [Test] public void Inventory_DisplaysOnlyOwnedItems()
        {
            inventory.TryAdd(Item("flashlight"));inventory.TryAdd(Item("fuse_01"));manager.TryOpenInventory();
            Assert.That(panel.DisplayedCount,Is.EqualTo(2));
            var shown=Components<InventorySlotView>().Where(s=>s.gameObject.activeSelf).ToArray();
            Assert.That(shown.Select(s=>s.Item.Id),Is.EquivalentTo(new[]{"flashlight","fuse_01"}));
        }
        [Test] public void EmptyInventory_ShowsEmptyStateAndNoOwnedSlots()
        {
            manager.TryOpenInventory();Assert.That(panel.DisplayedCount,Is.Zero);
            Assert.That(all.Single(t=>t.name=="EmptyState").gameObject.activeSelf,Is.True);
            Assert.That(Components<InventorySlotView>().Any(s=>s.gameObject.activeSelf),Is.False);
            Assert.That(panel.SelectedIndex,Is.EqualTo(-1));
        }
        [Test] public void DocumentRepeatRead_GrantsRelatedItemAndFirstReadOnlyOnce()
        {
            var doc=Components<DocumentInteractable>().Single(d=>d.Document.Id=="patient_echo_017");int events=0;doc.FirstRead+=_=>events++;
            Assert.That(doc.TryInteract(inventory),Is.True);Assert.That(doc.HasBeenRead,Is.True);
            Assert.That(doc.gameObject.activeSelf,Is.True);Assert.That(doc.TryInteract(inventory),Is.False);
            manager.CloseOverlay();Assert.That(doc.TryInteract(inventory),Is.True);
            Assert.That(inventory.Items.Count,Is.EqualTo(1));Assert.That(inventory.HasItem("patient_record_017"),Is.True);
            Assert.That(events,Is.EqualTo(1));
        }
        [Test] public void VietnameseDocuments_PreserveApprovedStoryAndIncidentDatePuzzleClue()
        {
            Assert.That(Document().Body,Does.Contain("Bệnh viện An Bình"));
            Assert.That(Document("echo_research_105").Body,Does.Contain("14/08/2014"));
            var patient=Document("patient_echo_017");
            Assert.That(patient.Title,Is.EqualTo("HỒ SƠ BỆNH NHÂN 017"));
            Assert.That(patient.Body,Does.Contain("ECHO-017"));Assert.That(patient.Body,Does.Contain("14/08/2014"));Assert.That(patient.Body,Does.Contain("DDMM"));Assert.That(patient.Body,Does.Not.Contain("[SẼ ĐƯỢC XÁC ĐỊNH"));
            Assert.That(Document("photograph_017").Body,Does.Contain("SUBJECT 017 — MEMORY RECONSTRUCTION."));
            Assert.That(Components<DocumentInteractable>().Length,Is.EqualTo(4));
        }
        [Test] public void MissingIcon_UsesVisibleFallback()
        {
            inventory.TryAdd(Item("security_keycard"));manager.TryOpenInventory();
            var slot=Components<InventorySlotView>().Single(s=>s.gameObject.activeSelf);
            Assert.That(slot.Item.Icon,Is.Null);Assert.That(slot.UsesFallback,Is.True);
        }
        [Test] public void SlotButtonSelection_UpdatesNameAndDescription()
        {
            inventory.TryAdd(Item("flashlight"));inventory.TryAdd(Item("security_keycard"));manager.TryOpenInventory();
            var slot=Components<InventorySlotView>().Single(s=>s.Item!=null&&s.Item.Id=="security_keycard");
            var button=(Button)new SerializedObject(slot).FindProperty("button").objectReferenceValue;
            button.onClick.Invoke();
            Assert.That(panel.SelectedName,Is.EqualTo(Item("security_keycard").DisplayName));
            Assert.That(panel.SelectedDescription,Is.EqualTo(Item("security_keycard").Description));
            Assert.That(slot.IsSelected,Is.True);
        }
        [Test] public void SingleEventSystem_UsesPersistentInputSystemActionsAndTwoCanvases()
        {
            var es=Components<EventSystem>();Assert.That(es.Length,Is.EqualTo(1));
            Assert.That(Components<StandaloneInputModule>().Length,Is.Zero);
            var module=es[0].GetComponent<InputSystemUIInputModule>();Assert.That(module,Is.Not.Null);
            foreach(var reference in new[]{module.point,module.leftClick,module.scrollWheel,module.move,module.cancel,module.submit})
            {Assert.That(reference,Is.Not.Null);Assert.That(reference.action,Is.Not.Null);Assert.That(AssetDatabase.Contains(reference),Is.True);}
            Assert.That(Components<Canvas>().Length,Is.EqualTo(2));
            foreach(var scale in Components<CanvasScaler>())Assert.That(scale.referenceResolution,Is.EqualTo(new Vector2(1920,1080)));
        }
        [Test] public void NewUIBindings_PreserveGameplayEAndF()
        {
            var input=AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root+"Settings/TheLastShiftControls.inputactions");
            foreach(var pair in new[]{"UI/Inventory|<Keyboard>/tab","UI/Cancel|<Keyboard>/escape","Gameplay/Interact|<Keyboard>/e","Gameplay/ToggleFlashlight|<Keyboard>/f"})
            {var parts=pair.Split('|');Assert.That(input.FindAction(parts[0],true).bindings.Any(b=>b.path==parts[1]),Is.True);}
        }
        [Test] public void Photograph_UsesExplicitPlaceholderAndNoUnapprovedPortrait()
        {
            var photo=Document("photograph_017");Assert.That(photo.Illustration,Is.Null);
            manager.TryOpenInspect(photo);
            Assert.That(all.Single(t=>t.name=="PhotographPlaceholder").gameObject.activeSelf,Is.True);
            Assert.That(all.Single(t=>t.name=="PlaceholderText").GetComponent<Text>().text,Does.Contain("Chưa có chân dung"));
        }
        [Test] public void Overlay_PreservesPriorDisabledGameplayInputs()
        {
            fps.SetGameplayInputEnabled(false);fps.GetComponent<PlayerInteraction>().enabled=false;
            manager.TryOpenInventory();manager.CloseOverlay();
            Assert.That(fps.GameplayInputEnabled,Is.False);Assert.That(fps.GetComponent<PlayerInteraction>().enabled,Is.False);
        }
        [Test] public void TransparencyAndScrollRect_AreConfiguredWithinApprovedRanges()
        {
            var main=all.Single(t=>t.name=="InventoryPanel").GetComponent<Image>();
            Assert.That(main.color.a,Is.InRange(.7f,.8f));
            var overlay=all.Single(t=>t.name=="InspectRoot").Find("BackgroundOverlay").GetComponent<Image>();
            Assert.That(overlay.color.a,Is.InRange(.6f,.75f));
            var scroll=Components<ScrollRect>().Single();Assert.That(scroll.vertical,Is.True);Assert.That(scroll.horizontal,Is.False);
            Assert.That(scroll.content.GetComponent<ContentSizeFitter>().verticalFit,Is.EqualTo(ContentSizeFitter.FitMode.PreferredSize));
        }
    }
}
