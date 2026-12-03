using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastShift.Player;

namespace TheLastShift.Tests
{
    public sealed class FoundationTests
    {
        private const string Root = "Assets/_TheLastShift/";

        [Test]
        public void InputAsset_HasRequiredKeyboardAndMouseBindings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Settings/TheLastShiftControls.inputactions");
            Assert.That(asset, Is.Not.Null);
            var move = asset.FindAction("Gameplay/Move", true);
            Assert.That(move.expectedControlType, Is.EqualTo("Vector2"));
            foreach (var key in new[] { "w", "a", "s", "d" })
                Assert.That(move.bindings.Any(b => b.isPartOfComposite && b.path == "<Keyboard>/" + key), Is.True, key);
            Assert.That(asset.FindAction("Gameplay/Look", true).bindings.Any(b => b.path == "<Mouse>/delta"), Is.True);
            Assert.That(asset.FindAction("Gameplay/Sprint", true).bindings.Any(b => b.path == "<Keyboard>/leftShift"), Is.True);
            Assert.That(asset.FindAction("Gameplay/ReleaseCursor", true).bindings.Any(b => b.path == "<Keyboard>/escape"), Is.True);
            Assert.That(asset.FindAction("Gameplay/CaptureCursor", true).bindings.Any(b => b.path == "<Mouse>/leftButton"), Is.True);
        }

        [Test]
        public void PlayerPrefab_HasExplicitLocalReferencesAndHumanScale()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Player/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            var controller = prefab.GetComponent<FirstPersonController>();
            Assert.That(controller, Is.Not.Null);
            var so = new SerializedObject(controller);
            var cc = prefab.GetComponent<CharacterController>();
            Assert.That(so.FindProperty("characterController").objectReferenceValue, Is.EqualTo(cc));
            Assert.That(cc.height, Is.EqualTo(1.8f).Within(.001f));
            Assert.That(cc.radius, Is.EqualTo(.3f).Within(.001f));
            Assert.That(so.FindProperty("view").objectReferenceValue, Is.EqualTo(prefab.GetComponentInChildren<Camera>().transform));
            Assert.That(so.FindProperty("inputActions").objectReferenceValue, Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<Camera>(true).Length, Is.EqualTo(1));
            Assert.That(prefab.GetComponentsInChildren<AudioListener>(true).Length, Is.EqualTo(1));
        }

        [TestCase("MainMenu")]
        [TestCase("HospitalLevel")]
        public void SavedScenes_HaveNoMissingScriptsOrBrokenObjectReferences(string sceneName)
        {
            var scene = EditorSceneManager.OpenPreviewScene(Root + "Scenes/" + sceneName + ".unity");
            try
            {
                foreach (var go in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
                {
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go), Is.Zero, go.name);
                    foreach (var component in go.GetComponents<Component>())
                    {
                        var property = new SerializedObject(component).GetIterator();
                        while (property.Next(true))
                            if (property.propertyType == SerializedPropertyType.ObjectReference)
                                Assert.That(property.objectReferenceValue == null && property.objectReferenceEntityIdValue.IsValid(), Is.False, go.name + "/" + property.propertyPath);
                    }
                }
                Assert.That(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Count(), Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void HospitalSpawn_IsInsideFloorAndOutsideSolidObstacles()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Root + "Scenes/HospitalLevel.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var environment = roots.Single(g => g.name == "EnvironmentRoot");
                var floor = environment.transform.Find("Hospital/Floor01/Room101_Reception/Floor_Reception").GetComponent<BoxCollider>();
                var spawn = roots.Single(g => g.name == "GameplayRoot").transform.Find("PlayerSpawn");
                Assert.That(floor.transform.position.y + floor.transform.localScale.y / 2f, Is.EqualTo(0f).Within(.001f));
                Assert.That(spawn.position.y, Is.InRange(0.03f, 0.1f));
                Assert.That(spawn.position.x, Is.InRange(-25.4f, -12.6f));
                Assert.That(spawn.position.z, Is.InRange(-14.4f, 6.4f));
                var player = roots.Single(g => g.name == "PlayerRoot").transform.GetChild(0);
                Assert.That(Vector3.Distance(player.position, spawn.position), Is.LessThan(.001f));
                foreach (var obstacle in environment.GetComponentsInChildren<BoxCollider>().Where(c => c != floor))
                {
                    var bounds = new Bounds(obstacle.transform.position, Vector3.Scale(obstacle.size, obstacle.transform.lossyScale));
                    bounds.Expand(new Vector3(.6f, 0f, .6f));
                    Assert.That(bounds.Contains(spawn.position + Vector3.up * .9f), Is.False, obstacle.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ActiveBuildSceneList_StartsWithMenuThenHospital()
        {
            var profile = UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile();
            var scenes = profile == null ? EditorBuildSettings.scenes : profile.GetScenesForBuild();
            var enabled = scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.That(enabled.Take(2), Is.EqualTo(new[] { Root + "Scenes/MainMenu.unity", Root + "Scenes/HospitalLevel.unity" }));
        }
    }
}
