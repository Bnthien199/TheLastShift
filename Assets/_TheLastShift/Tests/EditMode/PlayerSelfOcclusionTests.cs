using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using TheLastShift.Inventory;
using TheLastShift.Interaction;

namespace TheLastShift.Tests
{
    public sealed class PlayerSelfOcclusionTests
    {
        [TestCase(false,true)]
        [TestCase(true,false)]
        public void OwnedCollider_IsIgnoredButNearestWallStillBlocks(bool addWall,bool expected)
        {
            var player=new GameObject("PlayerSelfFilterTest");player.transform.position=new Vector3(1200,1200,1200);
            var target=new GameObject("Target");target.transform.position=player.transform.position+Vector3.forward*2;
            var item=ScriptableObject.CreateInstance<ItemDefinition>();
            GameObject wall=null;
            try
            {
                var data=new SerializedObject(item);data.FindProperty("itemId").stringValue="self_filter_test";data.FindProperty("displayName").stringValue="Tài liệu thử";data.FindProperty("description").stringValue="Regression collider bản thân.";data.ApplyModifiedPropertiesWithoutUndo();
                var inventory=player.AddComponent<PlayerInventory>();
                var camObject=new GameObject("PlayerCamera");camObject.transform.SetParent(player.transform,false);var camera=camObject.AddComponent<Camera>();
                var self=new GameObject("OwnedBodyCollider");self.transform.SetParent(player.transform,false);self.transform.localPosition=Vector3.forward*.5f;self.AddComponent<BoxCollider>().size=Vector3.one*.3f;
                var pickup=target.AddComponent<PickupItem>();var pickupData=new SerializedObject(pickup);pickupData.FindProperty("item").objectReferenceValue=item;pickupData.ApplyModifiedPropertiesWithoutUndo();target.AddComponent<BoxCollider>().size=Vector3.one*.2f;
                var interaction=player.AddComponent<PlayerInteraction>();var settings=new SerializedObject(interaction);settings.FindProperty("playerCamera").objectReferenceValue=camera;settings.FindProperty("inventory").objectReferenceValue=inventory;settings.ApplyModifiedPropertiesWithoutUndo();
                if(addWall){wall=new GameObject("WorldWall");wall.transform.position=player.transform.position+Vector3.forward;wall.AddComponent<BoxCollider>().size=new Vector3(1,1,.1f);}
                Physics.SyncTransforms();
                Assert.That(interaction.TryInteract(),Is.EqualTo(expected));
                Assert.That(inventory.HasItem("self_filter_test"),Is.EqualTo(expected));
            }
            finally
            {
                if(wall!=null)Object.DestroyImmediate(wall);
                Object.DestroyImmediate(target);Object.DestroyImmediate(player);Object.DestroyImmediate(item);Physics.SyncTransforms();
            }
        }
    }
}
