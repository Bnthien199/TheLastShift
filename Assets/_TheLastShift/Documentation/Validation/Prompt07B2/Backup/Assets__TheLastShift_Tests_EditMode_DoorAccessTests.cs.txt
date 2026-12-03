using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.UI;
using TheLastShift.Inspect;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class DoorAccessTests
    {
        private readonly List<Object> owned=new List<Object>();
        private GameObject root;
        private DoorController door;
        private PlayerInventory inventory;
        private DoorAccessCondition condition;
        private const string Base="Assets/_TheLastShift/";
        private T Track<T>(T o) where T:Object {owned.Add(o);return o;}
        private static void Ref(Object o,string key,Object value){var s=new SerializedObject(o);s.FindProperty(key).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        private ItemDefinition Keycard => AssetDatabase.LoadAssetAtPath<ItemDefinition>(Base+"Settings/Items/security_keycard.asset");
        private void Mode(DoorAccessMode mode,ItemDefinition item=null,string flag="")
        {
            var s=new SerializedObject(condition);s.FindProperty("mode").enumValueIndex=(int)mode;s.FindProperty("requiredItem").objectReferenceValue=item;s.FindProperty("requiredFlag").stringValue=flag;s.ApplyModifiedPropertiesWithoutUndo();
        }
        [SetUp] public void SetUp()
        {
            root=Track(new GameObject("DoorFixture"));root.transform.position=new Vector3(2000,0,2000);
            inventory=root.AddComponent<PlayerInventory>();
            var hinge=new GameObject("Hinge");hinge.transform.SetParent(root.transform,false);
            var leaf=new GameObject("Leaf");leaf.transform.SetParent(hinge.transform,false);leaf.transform.localPosition=new Vector3(.82f,1.24f,0);
            var box=leaf.AddComponent<BoxCollider>();box.size=new Vector3(1.64f,2.38f,.08f);
            condition=Track(ScriptableObject.CreateInstance<DoorAccessCondition>());
            door=root.AddComponent<DoorController>();Ref(door,"hinge",hinge.transform);Ref(door,"leafCollider",box);Ref(door,"accessCondition",condition);
        }
        [TearDown] public void TearDown(){for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)Object.DestroyImmediate(owned[i]);owned.Clear();Physics.SyncTransforms();}
        private void FinishMotion(){for(int i=0;i<70;i++)door.TickMotion(1f/60f);}
        [Test] public void UnlockedDoor_AllowsOpening()
        { Assert.That(door.Initialize(),Is.True);Assert.That(door.TryInteract(inventory),Is.True);FinishMotion();Assert.That(door.State,Is.EqualTo(DoorState.Open));Assert.That(door.CurrentAngle,Is.EqualTo(-90).Within(.01f)); }
        [Test] public void MissingKeycard_DeniesWithoutAnimationAndGivesReason()
        { Mode(DoorAccessMode.RequiresItem,Keycard);door.Initialize();Assert.That(door.CanInteract(inventory),Is.True);Assert.That(door.TryInteract(inventory),Is.False);FinishMotion();Assert.That(door.State,Is.EqualTo(DoorState.Closed));Assert.That(door.LastFeedback,Does.Contain("Thẻ bảo vệ")); }
        [Test] public void OwnedKeycard_UnlocksOpensAndIsNotConsumed()
        { Mode(DoorAccessMode.RequiresItem,Keycard);door.Initialize();inventory.TryAdd(Keycard);Assert.That(door.TryInteract(inventory),Is.True);FinishMotion();Assert.That(door.State,Is.EqualTo(DoorState.Open));Assert.That(door.IsUnlocked,Is.True);Assert.That(inventory.HasItem("security_keycard"),Is.True);Assert.That(inventory.Items.Count,Is.EqualTo(1)); }
        [Test] public void RepeatedInputWhileMoving_DoesNotRestartTransition()
        { door.Initialize();int events=0;door.StateChanged+=_=>events++;door.TryInteract(inventory);for(int i=0;i<12;i++){Assert.That(door.TryInteract(inventory),Is.False);door.TickMotion(1f/60f);}Assert.That(events,Is.EqualTo(1));FinishMotion();Assert.That(events,Is.EqualTo(2));Assert.That(door.State,Is.EqualTo(DoorState.Open)); }
        [Test] public void CompleteCycle_UsesConsistentStatesAndPrompts()
        { door.Initialize();Assert.That(door.InteractionPrompt,Is.EqualTo("Mở cửa"));door.TryInteract(inventory);Assert.That(door.State,Is.EqualTo(DoorState.Opening));FinishMotion();Assert.That(door.InteractionPrompt,Is.EqualTo("Đóng cửa"));door.TryInteract(inventory);Assert.That(door.State,Is.EqualTo(DoorState.Closing));FinishMotion();Assert.That(door.State,Is.EqualTo(DoorState.Closed));Assert.That(door.CurrentAngle,Is.Zero); }
        [Test] public void ComponentSuspension_RetainsAndResumesDoorState()
        { door.Initialize();door.TryInteract(inventory);door.TickMotion(.05f);float angle=door.CurrentAngle;door.enabled=false;door.TickMotion(.1f);Assert.That(door.CurrentAngle,Is.EqualTo(angle));door.enabled=true;Assert.That(door.Initialize(),Is.True);Assert.That(door.CurrentAngle,Is.EqualTo(angle));FinishMotion();Assert.That(door.State,Is.EqualTo(DoorState.Open)); }
        [Test] public void InvalidItemRequirement_FailsClosed()
        { Mode(DoorAccessMode.RequiresItem);string reason;Assert.That(condition.IsValid,Is.False);Assert.That(condition.Evaluate(inventory,null,out reason),Is.False);Assert.That(reason,Does.Contain("chưa hợp lệ"));Assert.That(door.Initialize(),Is.False); }
        [Test] public void EmptyFlagRequirement_IsInvalid()
        { Mode(DoorAccessMode.RequiresGameFlag,null," ");Assert.That(condition.IsValid,Is.False); }
        private sealed class Flags:IGameFlagProvider {public bool Value;public string LastId;public bool IsFlagSet(string id){LastId=id;return Value;}}
        [Test] public void InjectedFlagProvider_WorksWithoutGlobalFramework()
        { Mode(DoorAccessMode.RequiresGameFlag,null,"POWER_RESTORED");door.Initialize();Assert.That(door.TryInteract(inventory),Is.False);var flags=new Flags();door.SetGameFlagProvider(flags);Assert.That(door.TryInteract(inventory),Is.False);flags.Value=true;Assert.That(door.TryInteract(inventory),Is.True);FinishMotion();Assert.That(flags.LastId,Is.EqualTo("POWER_RESTORED"));Assert.That(door.State,Is.EqualTo(DoorState.Open)); }
        [TestCase(false)]
        [TestCase(true)]
        public void PlayerInSwingPath_PausesWithoutMovingPlayerThenResumes(bool closing)
        {
            door.Initialize();if(closing){door.TryInteract(inventory);FinishMotion();}
            var player=Track(new GameObject("ObstructionPlayer"));player.transform.position=root.transform.position+new Vector3(.8f,.03f,.8f);
            var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.3f;cc.center=Vector3.up*.9f;Physics.SyncTransforms();
            var position=player.transform.position;door.TryInteract(inventory);FinishMotion();
            Assert.That(door.IsObstructed,Is.True);Assert.That(door.IsMoving,Is.True);Assert.That(player.transform.position,Is.EqualTo(position));
            var leaf=door.GetComponentInChildren<BoxCollider>();Vector3 separation;float penetration;
            Assert.That(Physics.ComputePenetration(leaf,leaf.transform.position,leaf.transform.rotation,cc,cc.transform.position,cc.transform.rotation,out separation,out penetration)&&penetration>.001f,Is.False);
            player.SetActive(false);Physics.SyncTransforms();FinishMotion();
            Assert.That(door.IsObstructed,Is.False);Assert.That(door.State,Is.EqualTo(closing?DoorState.Closed:DoorState.Open));
        }
        [TestCase(UIState.Inventory)]
        [TestCase(UIState.Inspect)]
        public void Overlay_BlocksBothRaycastEntryAndDirectDoorInteraction(UIState state)
        {
            var scene=EditorSceneManager.OpenPreviewScene(Base+"Scenes/HospitalLevel.unity");
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var d=all.Select(t=>t.GetComponent<DoorController>()).Single(c=>c!=null && c.AccessCondition.RequiredItem!=null && c.AccessCondition.RequiredItem.Id=="security_keycard");Assert.That(d.Initialize(),Is.True);
                var ui=all.Single(t=>t.name=="UIRoot").GetComponent<UIStateManager>();var inv=all.Select(t=>t.GetComponent<PlayerInventory>()).Single(c=>c!=null);inv.TryAdd(Keycard);
                if(state==UIState.Inventory)ui.TryOpenInventory();else ui.TryOpenInspect(AssetDatabase.LoadAssetAtPath<DocumentDefinition>(Base+"Settings/Documents/security_shift_101.asset"));
                Assert.That(d.TryInteract(inv),Is.False);Assert.That(d.State,Is.EqualTo(DoorState.Closed));
                Assert.That(all.Select(t=>t.GetComponent<PlayerInteraction>()).Single(c=>c!=null).TryInteract(),Is.False);
                ui.CloseOverlay();Assert.That(d.TryInteract(inv),Is.True);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void SavedDoor_AuthorsOpenButInitializesClosedAndHasExplicitSceneReferences()
        {
            var scene=EditorSceneManager.OpenPreviewScene(Base+"Scenes/HospitalLevel.unity");
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();var doors=all.Select(t=>t.GetComponent<DoorController>()).Where(c=>c!=null).ToArray();Assert.That(doors.Length,Is.EqualTo(6));foreach(var added in doors){Assert.That(added.IsConfigurationValid,Is.True);var config=new SerializedObject(added);Assert.That(config.FindProperty("uiStateManager").objectReferenceValue,Is.Not.Null);Assert.That(config.FindProperty("feedbackView").objectReferenceValue,Is.Not.Null);}
                var d=doors.Single(x=>x.AccessCondition.RequiredItem!=null&&x.AccessCondition.RequiredItem.Id=="security_keycard");Assert.That(d.transform.parent.name,Is.EqualTo("Doors"));Assert.That(d.transform.root.name,Is.EqualTo("GameplayRoot"));
                var s=new SerializedObject(d);var hinge=(Transform)s.FindProperty("hinge").objectReferenceValue;
                Assert.That(Mathf.DeltaAngle(0,hinge.localEulerAngles.y),Is.EqualTo(-90).Within(.01));
                Assert.That(d.AccessCondition.Mode,Is.EqualTo(DoorAccessMode.RequiresItem));Assert.That(d.AccessCondition.RequiredItem.Id,Is.EqualTo("security_keycard"));
                Assert.That(s.FindProperty("uiStateManager").objectReferenceValue,Is.Not.Null);Assert.That(s.FindProperty("feedbackView").objectReferenceValue,Is.Not.Null);
                Assert.That(d.Initialize(),Is.True);Assert.That(d.State,Is.EqualTo(DoorState.Closed));Assert.That(Mathf.DeltaAngle(0,hinge.localEulerAngles.y),Is.Zero.Within(.01));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void FutureConditions_AreValidDataOnlyAndDoNotCreateActiveLocks()
        {
            var names=new[]{"Staircase_POWER_RESTORED","Room204_KEYPAD_SOLVED","Room205_ISOLATION_UNLOCKED","Exit101_EscapeKey"};
            foreach(var n in names){var c=AssetDatabase.LoadAssetAtPath<DoorAccessCondition>(Base+"Settings/Doors/"+n+".asset");Assert.That(c,Is.Not.Null);Assert.That(c.IsValid,Is.True);if(n.StartsWith("Exit"))Assert.That(c.RequiredItem.Id,Is.EqualTo("escape_key"));else Assert.That(c.Mode,Is.EqualTo(DoorAccessMode.RequiresGameFlag));}
            Assert.That(AssetDatabase.LoadAssetAtPath<DoorAccessCondition>(Base+"Settings/Doors/Staircase_POWER_RESTORED.asset").RequiredFlag,Is.EqualTo("POWER_RESTORED"));
        }
    }
}
