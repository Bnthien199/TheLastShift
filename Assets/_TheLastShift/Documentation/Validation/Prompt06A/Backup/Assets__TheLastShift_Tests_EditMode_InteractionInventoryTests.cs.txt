using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.Player;
using Object = UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class InteractionInventoryTests
    {
        private const string Root = "Assets/_TheLastShift/";
        private readonly List<Object> created = new List<Object>();
        private GameObject player;
        private PlayerInventory inventory;
        private Camera camera;
        private PlayerInteraction interaction;
        private readonly Vector3 origin = new Vector3(1000f, 1000f, 1000f);

        private T Track<T>(T obj) where T : Object { created.Add(obj); return obj; }
        private static void Set(Object obj, string property, Object value)
        {
            var so = new SerializedObject(obj);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private ItemDefinition Item(string id = "flashlight")
        {
            var item = Track(ScriptableObject.CreateInstance<ItemDefinition>());
            var so = new SerializedObject(item);
            so.FindProperty("itemId").stringValue = id;
            so.FindProperty("displayName").stringValue = "Vật phẩm thử nghiệm";
            so.FindProperty("description").stringValue = "Dữ liệu thử nghiệm độc lập.";
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }
        private PickupItem Pickup(float distance = 2f, ItemDefinition item = null)
        {
            var parent = Track(new GameObject("TestPickup"));
            parent.transform.position = origin + Vector3.forward * distance;
            var pickup = parent.AddComponent<PickupItem>();
            Set(pickup, "item", item != null ? item : Item());
            var child = new GameObject("ColliderChild");
            child.transform.SetParent(parent.transform, false);
            child.AddComponent<BoxCollider>().size = Vector3.one * .2f;
            Physics.SyncTransforms();
            return pickup;
        }
        private FlashlightController Flashlight(out Light light)
        {
            light = player.AddComponent<Light>();
            light.type = LightType.Spot;
            light.enabled = false;
            var flashlight = player.AddComponent<FlashlightController>();
            Set(flashlight, "inventory", inventory);
            Set(flashlight, "spotLight", light);
            return flashlight;
        }

        [SetUp]
        public void SetUp()
        {
            player = Track(new GameObject("TestPlayer"));
            inventory = player.AddComponent<PlayerInventory>();
            var cameraObject = new GameObject("ActualView");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.position = origin;
            camera = cameraObject.AddComponent<Camera>();
            interaction = player.AddComponent<PlayerInteraction>();
            Set(interaction, "inventory", inventory);
            Set(interaction, "playerCamera", camera);
        }
        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--) if (created[i] != null) Object.DestroyImmediate(created[i]);
            created.Clear();
            Physics.SyncTransforms();
        }

        [Test] public void UniqueItem_AddsOnceAndNotifiesListeners()
        {
            int added = 0, changed = 0;
            var item = Item();
            inventory.ItemAdded += received => { Assert.That(received, Is.SameAs(item)); added++; };
            inventory.Changed += () => changed++;
            Assert.That(inventory.TryAdd(item), Is.True);
            Assert.That(inventory.Items.Single(), Is.SameAs(item));
            Assert.That(added, Is.EqualTo(1));
            Assert.That(changed, Is.EqualTo(1));
        }
        [Test] public void DuplicateStableId_IsRejectedWithoutChangeEvent()
        {
            int events = 0;
            inventory.Changed += () => events++;
            Assert.That(inventory.TryAdd(Item()), Is.True);
            Assert.That(inventory.TryAdd(Item()), Is.False);
            Assert.That(inventory.Items.Count, Is.EqualTo(1));
            Assert.That(events, Is.EqualTo(1));
        }
        [Test] public void OwnershipQuery_UsesExactStableIds()
        {
            inventory.TryAdd(Item("security_keycard"));
            Assert.That(inventory.HasItem("security_keycard"), Is.True);
            Assert.That(inventory.HasItem("flashlight"), Is.False);
            Assert.That(inventory.HasItem(null), Is.False);
            Assert.That(inventory.HasItem("SECURITY_KEYCARD"), Is.False);
        }
        [Test] public void NullEmptyAndDestroyedItems_AreSafelyRejected()
        {
            Assert.That(inventory.TryAdd(null), Is.False);
            Assert.That(inventory.TryAdd(Item("")), Is.False);
            var destroyed = Item();
            Object.DestroyImmediate(destroyed);
            Assert.That(inventory.TryAdd(destroyed), Is.False);
            Assert.That(inventory.Items.Count, Is.Zero);
        }
        [Test] public void ReadOnlyItems_CannotBeMutatedAndRetainLiveUpdates()
        {
            var view = inventory.Items;
            Assert.Throws<NotSupportedException>(() => ((IList<ItemDefinition>)view).Add(Item()));
            inventory.TryAdd(Item());
            Assert.That(view.Count, Is.EqualTo(1));
        }
        [Test] public void Inventory_SurvivesComponentAndObjectSuspension()
        {
            inventory.TryAdd(Item());
            inventory.enabled = false;
            player.SetActive(false);
            player.SetActive(true);
            inventory.enabled = true;
            Assert.That(inventory.HasItem("flashlight"), Is.True);
        }
        [TestCase(2.4f, true)]
        [TestCase(2.59f, true)]
        [TestCase(2.61f, false)]
        [TestCase(3f, false)]
        public void Raycast_EnforcesMaximumRangeAtColliderSurface(float distance, bool expected)
        {
            Pickup(distance);
            var so = new SerializedObject(interaction);
            so.FindProperty("interactionDistance").floatValue = 20f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(interaction.TryInteract(), Is.EqualTo(expected));
            Assert.That(inventory.HasItem("flashlight"), Is.EqualTo(expected));
        }
        [Test] public void NearestWall_PreventsInteractionWithPickupBehindIt()
        {
            Pickup();
            var wall = Track(new GameObject("Wall"));
            wall.transform.position = origin + Vector3.forward;
            wall.AddComponent<BoxCollider>().size = new Vector3(2f, 2f, .2f);
            Physics.SyncTransforms();
            Assert.That(interaction.RefreshTarget(), Is.False);
            Assert.That(interaction.TryInteract(), Is.False);
            Assert.That(inventory.Items.Count, Is.Zero);
        }
        [Test] public void Pickup_ResolvesParentAndConsumesOnlyOnce()
        {
            var pickup = Pickup();
            Assert.That(interaction.CurrentTarget, Is.Null);
            Assert.That(interaction.RefreshTarget(), Is.True);
            Assert.That(interaction.CurrentTarget, Is.SameAs(pickup));
            Assert.That(interaction.TryInteract(), Is.True);
            Assert.That(pickup.IsConsumed, Is.True);
            Assert.That(pickup.gameObject.activeSelf, Is.False);
            Assert.That(pickup.TryInteract(inventory), Is.False);
            Assert.That(inventory.Items.Count, Is.EqualTo(1));
        }
        [Test] public void DuplicateWorldPickup_DoesNotConsumeOnFailedAdd()
        {
            inventory.TryAdd(Item());
            var pickup = Pickup();
            Assert.That(pickup.TryInteract(inventory), Is.False);
            Assert.That(pickup.IsConsumed, Is.False);
            Assert.That(pickup.gameObject.activeSelf, Is.True);
            Assert.That(inventory.Items.Count, Is.EqualTo(1));
        }
        [Test] public void FocusedTarget_IsRecheckedAfterMovingOutOfRange()
        {
            var pickup = Pickup();
            Assert.That(interaction.RefreshTarget(), Is.True);
            pickup.transform.position += Vector3.forward * 4f;
            Physics.SyncTransforms();
            Assert.That(interaction.TryInteract(), Is.False);
            Assert.That(inventory.Items.Count, Is.Zero);
        }
        [Test] public void DestroyedTargetAndMissingCamera_AreSafe()
        {
            var pickup = Pickup();
            Assert.That(interaction.RefreshTarget(), Is.True);
            Object.DestroyImmediate(pickup.gameObject);
            Assert.That(interaction.CurrentTarget, Is.Null);
            Assert.That(interaction.TryInteract(), Is.False);
            Object.DestroyImmediate(camera.gameObject);
            Assert.That(interaction.RefreshTarget(), Is.False);
        }
        [Test] public void Flashlight_RejectsToggleWithoutOwnership()
        {
            Light light;
            var flashlight = Flashlight(out light);
            Assert.That(flashlight.TryToggle(), Is.False);
            Assert.That(light.enabled, Is.False);
        }
        [Test] public void Flashlight_TogglesAfterOwnershipAndSuspendsInputWithoutLosingLight()
        {
            Light light;
            var flashlight = Flashlight(out light);
            inventory.TryAdd(Item());
            Assert.That(flashlight.TryToggle(), Is.True);
            Assert.That(light.enabled, Is.True);
            flashlight.enabled = false;
            Assert.That(flashlight.TryToggle(), Is.False);
            Assert.That(light.enabled, Is.True);
            flashlight.enabled = true;
            Assert.That(flashlight.TryToggle(), Is.True);
            Assert.That(light.enabled, Is.False);
        }
        [Test] public void DisabledInteraction_CannotCollect()
        {
            Pickup();
            interaction.enabled = false;
            Assert.That(interaction.TryInteract(), Is.False);
            Assert.That(inventory.Items.Count, Is.Zero);
        }
        [Test] public void RequiredDefinitionsAndNewInputBindings_AreConfigured()
        {
            var expected = new[]{"escape_key","flashlight","fuse_01","fuse_02","patient_record_017","security_keycard"};
            var items = AssetDatabase.FindAssets("t:ItemDefinition", new[]{Root+"Settings/Items"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Assert.That(items.Select(i=>i.Id).OrderBy(x=>x).ToArray(), Is.EqualTo(expected));
            Assert.That(items.All(i=>i.IsValid), Is.True);
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root+"Settings/TheLastShiftControls.inputactions");
            Assert.That(input.FindAction("Gameplay/Interact",true).bindings.Any(b=>b.path=="<Keyboard>/e"), Is.True);
            Assert.That(input.FindAction("Gameplay/ToggleFlashlight",true).bindings.Any(b=>b.path=="<Keyboard>/f"), Is.True);
        }
        [Test] public void HospitalScene_HasFiveOwnedPickupsAndExplicitPlayerWiring()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Root+"Scenes/HospitalLevel.unity");
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
                var mapping = new Dictionary<string,string>{
                    {"FlashlightPickup_101","flashlight"},{"SecurityKeycard_102","security_keycard"},
                    {"Fuse01_103","fuse_01"},{"Fuse02_104","fuse_02"},{"EscapeKey_205","escape_key"}};
                var pickups = all.Select(t=>t.GetComponent<PickupItem>()).Where(p=>p!=null).ToArray();
                Assert.That(pickups.Length, Is.EqualTo(5));
                foreach(var pair in mapping)
                {
                    var marker=all.Single(t=>t.name==pair.Key);
                    var pickup=pickups.Single(p=>p.Item.Id==pair.Value);
                    Assert.That(Vector3.Distance(marker.position,pickup.transform.position), Is.LessThan(.0001f));
                    Assert.That(pickup.transform.parent.name, Is.EqualTo("WorldPickups"));
                    Assert.That(pickup.transform.root.name, Is.EqualTo("GameplayRoot"));
                    Assert.That(pickup.GetComponentInChildren<Collider>(), Is.Not.Null);
                    Assert.That(pickup.GetComponentInChildren<Renderer>(), Is.Not.Null);
                }
                var fps=all.Select(t=>t.GetComponent<FirstPersonController>()).Single(c=>c!=null);
                Assert.That(fps.GetComponents<PlayerInventory>().Length, Is.EqualTo(1));
                var controller=fps.GetComponent<PlayerInteraction>();
                Assert.That(controller, Is.Not.Null);
                var so=new SerializedObject(controller);
                var actualCamera=fps.GetComponentInChildren<Camera>();
                Assert.That(so.FindProperty("playerCamera").objectReferenceValue, Is.SameAs(actualCamera));
                Assert.That(so.FindProperty("inventory").objectReferenceValue, Is.SameAs(fps.GetComponent<PlayerInventory>()));
                Assert.That(so.FindProperty("promptView").objectReferenceValue, Is.Not.Null);
                var flash=fps.GetComponent<FlashlightController>();
                Assert.That(flash, Is.Not.Null);
                var light=(Light)new SerializedObject(flash).FindProperty("spotLight").objectReferenceValue;
                Assert.That(light.type, Is.EqualTo(LightType.Spot));
                Assert.That(light.transform.parent, Is.SameAs(actualCamera.transform));
                Assert.That(light.enabled, Is.False);
                Assert.That(all.SelectMany(t=>t.GetComponents<PlayerInput>()).Count(), Is.Zero);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
