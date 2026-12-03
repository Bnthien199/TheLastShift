using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using TheLastShift.Player;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Progression;
using TheLastShift.Environment;
using TheLastShift.UI;
namespace TheLastShift.Tests
{
 public sealed class CriticalGameplay07B1PlayTests
 {
  const string Hospital="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  GameObject player; PlayerInventory inventory;
  [UnitySetUp] public IEnumerator Fresh(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital,LoadSceneMode.Single);yield return null;player=GameObject.Find("Player");inventory=player.GetComponent<PlayerInventory>();player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);}
  [UnityTearDown] public IEnumerator Reset(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital,LoadSceneMode.Single);}
  void Pickup(string name){Assert.That(GameObject.Find(name).GetComponent<PickupItem>().TryInteract(inventory),Is.True);}
  bool Interact(string name,Vector3 from){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=from;cc.enabled=true;var cam=player.GetComponentInChildren<Camera>();var target=GameObject.Find(name).GetComponentInChildren<Collider>().bounds.center;var d=target-cam.transform.position;player.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);cam.transform.rotation=Quaternion.LookRotation(d);Physics.SyncTransforms();return player.GetComponent<PlayerInteraction>().TryInteract();}
  [UnityTest] public IEnumerator RealGeneratorPowersEveryCorridorAndEmissiveSurface()
  {
   var lc=Object.FindAnyObjectByType<LightingStateController>();var flicker=Object.FindAnyObjectByType<CorridorLightInstability>();
   var lights=Object.FindObjectsByType<Light>().Where(l=>l.name.StartsWith("Corridor")).ToArray();var before=lights.Select(l=>l.intensity).ToArray();
   Assert.That(Interact("Generator_104_Interaction",new Vector3(19,0,6.7f)),Is.False);Assert.That(lc.IsPowered,Is.False);
   Pickup("Pickup_Fuse01_103");Pickup("Pickup_Fuse02_104");var fuse=Object.FindAnyObjectByType<FuseBoxController>();Assert.That(fuse.TryInstall("fuse_01",inventory),Is.True);Assert.That(fuse.TryInstall("fuse_02",inventory),Is.True);
   Assert.That(Interact("Generator_104_Interaction",new Vector3(19,0,6.7f)),Is.True);yield return null;
   var diffusers=Object.FindObjectsByType<Renderer>().Where(r=>r.sharedMaterial!=null&&r.sharedMaterial.name=="PoweredFixture").ToArray();Assert.That(diffusers.Length,Is.EqualTo(7));foreach(var r in diffusers){var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);Assert.That(r.sharedMaterial.IsKeywordEnabled("_EMISSION"),Is.True);Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(2));}Assert.That(lc.IsPowered,Is.True);for(int i=0;i<lights.Length;i++)Assert.That(lights[i].intensity,Is.GreaterThan(before[i]*40),lights[i].name);
   yield return new WaitForSeconds(.3f);foreach(var l in lights)Assert.That(l.intensity,Is.GreaterThan(1));Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().IsFlagSet(GameProgressionManager.PowerRestored),Is.True);
  }
  [UnityTest] public IEnumerator MainExitRejectsMissingKeyThroughSceneRaycast()
  {
   Assert.That(Interact("MainExitDoor_101",new Vector3(-23.6f,0,-.8f)),Is.False);yield return null;
   Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().ExitReady,Is.False);Assert.That(Object.FindAnyObjectByType<LevelCompletionView>().IsCompleted,Is.False);Assert.That(Object.FindAnyObjectByType<UIStateManager>().State,Is.EqualTo(UIState.Gameplay));
  }
  [UnityTest] public IEnumerator SceneExitWithCollectedKeyOpensCompletionAndBlocksGameplay()
  {
   Pickup("Pickup_EscapeKey_205");Assert.That(Interact("MainExitDoor_101",new Vector3(-23.6f,0,-.8f)),Is.True);
   var completion=Object.FindAnyObjectByType<LevelCompletionView>();float timeout=Time.realtimeSinceStartup+5;while(!completion.IsCompleted&&Time.realtimeSinceStartup<timeout)yield return null;
   Assert.That(completion.IsCompleted,Is.True);Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().ExitReady,Is.True);Assert.That(completion.Root.activeInHierarchy,Is.True);Assert.That(completion.Root.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text=="THE LAST SHIFT"),Is.True);
   var ui=Object.FindAnyObjectByType<UIStateManager>();Assert.That(ui.State,Is.EqualTo(UIState.Completion));Assert.That(ui.HandleCancel()||ui.HandleTab()||ui.CloseOverlay(),Is.False);Assert.That(player.GetComponent<PlayerInteraction>().enabled,Is.False);Assert.That(Time.timeScale,Is.Zero);
  }
 }
}

