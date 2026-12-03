using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Progression;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.UI;
using TheLastShift.Player;
namespace TheLastShift.Tests
{
    public sealed class ProgressionPuzzleTests
    {
        private const string Root="Assets/_TheLastShift/";
        private Scene scene; private Transform[] all;
        private GameProgressionManager progress;private PlayerInventory inventory;private FuseBoxController fuse;
        private UIStateManager ui;private KeypadController keypad;
        private T One<T>()where T:Component=>all.Select(t=>t.GetComponent<T>()).Single(x=>x!=null);
        private ItemDefinition Item(string id)=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root+"Settings/Items/"+id+".asset");
        private DoorController Door(string name){var d=all.Single(t=>t.name==name).GetComponent<DoorController>();Assert.That(d.Initialize(),Is.True);d.SetGameFlagProvider(progress);return d;}
        private void InstallBoth(){inventory.TryAdd(Item("fuse_01"));inventory.TryAdd(Item("fuse_02"));Assert.That(fuse.TryInstall("fuse_01",inventory),Is.True);Assert.That(fuse.TryInstall("fuse_02",inventory),Is.True);}
        private void Finish(DoorController d){for(int i=0;i<100;i++)d.TickMotion(1f/60f);}
        [SetUp]public void SetUp(){scene=EditorSceneManager.OpenPreviewScene(Root+"Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();progress=One<GameProgressionManager>();inventory=One<PlayerInventory>();fuse=One<FuseBoxController>();ui=One<UIStateManager>();keypad=One<KeypadController>();}
        [TearDown]public void TearDown(){ui?.CloseOverlay();if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
        [TestCase(GameProgressionManager.PowerRestored)][TestCase(GameProgressionManager.KeypadSolved)][TestCase(GameProgressionManager.IsolationUnlocked)]
        public void KnownFlag_ImplementsExistingProviderAndPublishesOnce(string flag){IGameFlagProvider provider=progress;int events=0;progress.FlagChanged+=id=>{Assert.That(id,Is.EqualTo(flag));events++;};Assert.That(provider.IsFlagSet(flag),Is.False);Assert.That(progress.SetFlag(flag),Is.True);Assert.That(progress.SetFlag(flag),Is.False);Assert.That(provider.IsFlagSet(flag),Is.True);Assert.That(events,Is.EqualTo(1));}
        [TestCase(null)][TestCase("")][TestCase("KEY PAD_SOLVED")][TestCase("escape_key")]
        public void UnknownFlag_CannotBeStored(string flag){Assert.That(progress.SetFlag(flag),Is.False);Assert.That(progress.IsFlagSet(flag),Is.False);}
        [Test]public void MissingFuse_IsRejectedWithApprovedFeedback(){Assert.That(fuse.TryInstall("fuse_01",inventory),Is.False);Assert.That(fuse.LastFeedback,Is.EqualTo("Chưa tìm thấy cầu chì cần thiết."));Assert.That(fuse.BothInstalled,Is.False);}
        [Test]public void CorrespondingFuseOnly_AndNoConsumption(){inventory.TryAdd(Item("fuse_01"));Assert.That(fuse.TryInstall("fuse_02",inventory),Is.False);Assert.That(fuse.TryInstall("fuse_01",inventory),Is.True);Assert.That(fuse.IsInstalled("fuse_02"),Is.False);Assert.That(inventory.HasItem("fuse_01"),Is.True);}
        [Test]public void DuplicateFuse_DoesNotPublishTwice(){inventory.TryAdd(Item("fuse_01"));int n=0;fuse.Changed+=()=>n++;Assert.That(fuse.TryInstall("fuse_01",inventory),Is.True);Assert.That(fuse.TryInstall("fuse_01",inventory),Is.False);Assert.That(fuse.TryInstall("escape_key",inventory),Is.False);Assert.That(n,Is.EqualTo(1));}
        [Test]public void Generator_RequiresInstallationNotJustOwnership(){inventory.TryAdd(Item("fuse_01"));inventory.TryAdd(Item("fuse_02"));var generator=One<GeneratorController>();Assert.That(generator.TryInteract(inventory),Is.False);fuse.TryInstall("fuse_01",inventory);Assert.That(generator.TryInteract(inventory),Is.False);fuse.TryInstall("fuse_02",inventory);int n=0;progress.FlagChanged+=_=>n++;Assert.That(generator.TryInteract(inventory),Is.True);Assert.That(generator.TryInteract(inventory),Is.False);Assert.That(n,Is.EqualTo(1));Assert.That(progress.IsFlagSet(GameProgressionManager.PowerRestored),Is.True);Assert.That(inventory.Items.Count,Is.EqualTo(2));}
        [TestCase("StairPowerGate_West")][TestCase("StairPowerGate_East")]
        public void StairLeaf_DeniesBeforePowerThenOpensAndNeverRelocks(string name){var d=Door(name);Assert.That(d.TryInteract(inventory),Is.False);InstallBoth();One<GeneratorController>().TryInteract(inventory);Assert.That(d.TryInteract(inventory),Is.True);Finish(d);Assert.That(d.State,Is.EqualTo(DoorState.Open));Assert.That(d.IsObstructed,Is.False);d.TryInteract(inventory);Finish(d);Assert.That(d.State,Is.EqualTo(DoorState.Closed));Assert.That(d.TryInteract(inventory),Is.True);Finish(d);Assert.That(d.State,Is.EqualTo(DoorState.Open));}
        [TestCase("")][TestCase("140")][TestCase("14080")][TestCase("14a8")][TestCase("0000")]
        public void InvalidKeypad_DoesNotUnlock(string code){Assert.That(keypad.TrySubmit(code),Is.False);Assert.That(progress.IsFlagSet(GameProgressionManager.KeypadSolved),Is.False);}
        [Test]public void CorrectKeypad_IsIdempotent_AndDoesNotUnlockIsolation(){int n=0;progress.FlagChanged+=_=>n++;Assert.That(keypad.TrySubmit("1408"),Is.True);Assert.That(keypad.TrySubmit("1408"),Is.True);Assert.That(n,Is.EqualTo(1));Assert.That(progress.IsFlagSet(GameProgressionManager.IsolationUnlocked),Is.False);}
        [Test]public void Puzzle_BlocksAllGameplayAndOverlayStacking_AndEscapeRestores(){var root=all.Single(t=>t.name=="PuzzleRoot").gameObject;var fps=One<FirstPersonController>();Assert.That(ui.TryOpenPuzzle(root),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Puzzle));Assert.That(fps.GameplayInputEnabled,Is.False);Assert.That(One<PlayerInteraction>().enabled,Is.False);Assert.That(One<FlashlightController>().enabled,Is.False);Assert.That(ui.HandleTab(),Is.False);Assert.That(ui.TryOpenInventory(),Is.False);Assert.That(ui.TryOpenPuzzle(root),Is.False);foreach(var d in all.Select(t=>t.GetComponent<DoorController>()).Where(d=>d!=null)){d.Initialize();Assert.That(d.TryInteract(inventory),Is.False);}Assert.That(ui.HandleCancel(),Is.True);Assert.That(root.activeSelf,Is.False);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(fps.GameplayInputEnabled,Is.True);Assert.That(One<PlayerInteraction>().enabled,Is.True);Assert.That(One<FlashlightController>().enabled,Is.True);}
        [Test]public void KeypadAndConsole_GateReal204And205WithoutConsumption(){var a=Door("ControlDoor_204");var b=Door("IsolationDoor_205");var console=One<IsolationConsole>();Assert.That(a.TryInteract(inventory),Is.False);Assert.That(b.TryInteract(inventory),Is.False);Assert.That(console.TryInteract(inventory),Is.False);keypad.TrySubmit("1408");Assert.That(a.TryInteract(inventory),Is.True);Finish(a);Assert.That(a.State,Is.EqualTo(DoorState.Open));Assert.That(b.TryInteract(inventory),Is.False);Assert.That(console.TryInteract(inventory),Is.True);Assert.That(console.TryInteract(inventory),Is.False);Assert.That(b.TryInteract(inventory),Is.True);Finish(b);Assert.That(b.State,Is.EqualTo(DoorState.Open));Assert.That(inventory.Items.Count,Is.Zero);}
        [Test]public void FinalExit_RequiresActualKeyAndPhysicalOpenBeforeEvent(){var exit=Door("MainExitDoor_101");typeof(GameProgressionManager).GetMethod("OnEnable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(progress,null);int n=0;progress.ExitReadyChanged+=()=>n++;Assert.That(exit.TryInteract(inventory),Is.False);Assert.That(progress.ExitReady,Is.False);inventory.TryAdd(Item("escape_key"));Assert.That(progress.ExitReady,Is.False);Assert.That(exit.TryInteract(inventory),Is.True);Assert.That(progress.ExitReady,Is.False);Finish(exit);Assert.That(exit.State,Is.EqualTo(DoorState.Open));Assert.That(progress.ExitReady,Is.True);Assert.That(n,Is.EqualTo(1));Assert.That(inventory.HasItem("escape_key"),Is.True);exit.TryInteract(inventory);Finish(exit);exit.TryInteract(inventory);Finish(exit);Assert.That(n,Is.EqualTo(1));}
        [Test]public void Existing104_StillRequiresSecurityKeycard(){var d=Door("EngineeringDoor_104");Assert.That(d.TryInteract(inventory),Is.False);inventory.TryAdd(Item("security_keycard"));Assert.That(d.TryInteract(inventory),Is.True);Finish(d);Assert.That(d.State,Is.EqualTo(DoorState.Open));Assert.That(inventory.HasItem("security_keycard"),Is.True);}
        [Test]public void AllSixDoors_ReuseFiveAuthoritativeAssetsAndExplicitProvider(){var doors=all.Select(t=>t.GetComponent<DoorController>()).Where(d=>d!=null).ToArray();Assert.That(doors.Length,Is.EqualTo(6));Assert.That(doors.Select(d=>d.AccessCondition).Distinct().Count(),Is.EqualTo(5));foreach(var d in doors){Assert.That(d.IsConfigurationValid,Is.True);Assert.That(AssetDatabase.GetAssetPath(d.AccessCondition),Does.StartWith(Root+"Settings/Doors/"));if(d.AccessCondition.Mode==DoorAccessMode.RequiresGameFlag)Assert.That(new SerializedObject(d).FindProperty("gameFlagSource").objectReferenceValue,Is.SameAs(progress));}Assert.That(all.Count(t=>t.name=="Door_StairFloor02"),Is.EqualTo(1));Assert.That(all.Single(t=>t.name=="Door_202").GetComponentInChildren<DoorController>(),Is.Null);}

        [Test]public void KeypadView_FourDigitLimitDeleteClearAndConfirmUseRealState()
        {
            var panel=One<PuzzlePanel>();Assert.That(panel.OpenKeypad(inventory),Is.True);
            panel.AppendDigit(1);panel.AppendDigit(4);panel.AppendDigit(0);panel.AppendDigit(9);panel.AppendDigit(8);
            Assert.That(panel.Digits,Is.EqualTo("1409"));panel.Delete();Assert.That(panel.Digits,Is.EqualTo("140"));
            panel.Confirm();Assert.That(progress.IsFlagSet(GameProgressionManager.KeypadSolved),Is.False);
            panel.AppendDigit(8);panel.Confirm();Assert.That(progress.IsFlagSet(GameProgressionManager.KeypadSolved),Is.True);
            panel.Clear();Assert.That(panel.Digits,Is.Empty);ui.HandleCancel();panel.AppendDigit(5);Assert.That(panel.Digits,Is.Empty);
        }
    }
}