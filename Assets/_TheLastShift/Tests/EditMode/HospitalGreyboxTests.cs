using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastShift.Tests
{
    public sealed class HospitalGreyboxTests
    {
        private Scene scene;
        private Transform hospital;
        private Transform[] all;
        private static readonly int[] Ids={101,102,103,104,105,201,202,203,204,205};
        private static readonly string[] Markers={
            "FlashlightPickup_101","SecurityKeycard_102","Fuse01_103","Fuse02_104","Generator_104","FuseBox_104",
            "NarrativeNote_105","PlayerSpawn_101","FinalExit_101","PatientRecord_201","MonsterReveal_202",
            "Keypad_203","ControlConsole_204","AudioLog_204","IsolationUnlock_204","EscapeKey_205","Photograph017_205","FinalChaseTrigger_205",
            "Patrol_01","Patrol_02","Patrol_03","Patrol_04"
        };
        [SetUp] public void Open()
        {
            scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
            all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            hospital=all.Single(t=>t.name=="EnvironmentRoot").Find("Hospital");
            Assert.That(hospital,Is.Not.Null);
        }
        [TearDown] public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
        private static Bounds BoxBounds(BoxCollider c)
        {
            Vector3 half = c.size * .5f;
            Bounds bounds = new Bounds(c.transform.TransformPoint(c.center), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        bounds.Encapsulate(c.transform.TransformPoint(c.center + Vector3.Scale(half, new Vector3(x, y, z))));
            return bounds;
        }
        private BoxCollider[] Solids()=>all.Where(t=>t.gameObject.activeInHierarchy).SelectMany(t=>t.GetComponents<BoxCollider>()).Where(c=>c.enabled).ToArray();
        private void Clear(Bounds volume,string reason)
        {
            var blocked=Solids().Where(c=>BoxBounds(c).Intersects(volume)).Select(c=>c.name).ToArray();
            Assert.That(blocked,Is.Empty,reason+": "+string.Join(",",blocked));
        }
        [Test] public void TwoFloors_HaveExactlyTenUniqueNumberedRooms()
        {
            var floors=hospital.Cast<Transform>().Where(t=>t.name=="Floor01"||t.name=="Floor02").ToArray();
            Assert.That(floors.Length,Is.EqualTo(2));
            var rooms=floors.SelectMany(f=>f.Cast<Transform>()).Where(t=>t.name.StartsWith("Room")).ToArray();
            Assert.That(rooms.Length,Is.EqualTo(10));
            var actual=rooms.Select(t=>int.Parse(t.name.Substring(4,3))).ToArray();
            Assert.That(actual,Is.EquivalentTo(Ids));Assert.That(actual.Distinct().Count(),Is.EqualTo(10));
            foreach(var f in floors)Assert.That(f.Cast<Transform>().Count(t=>t.name.StartsWith("Room")),Is.EqualTo(5));
        }
        [Test] public void FloorSurfaces_AreAtZeroAndFour_AndRoomSlabsDoNotOverlap()
        {
            foreach(int floor in new[]{1,2})
            {
                var f=hospital.Find("Floor0"+floor);float elevation=floor==1?0:4;
                var slabs=f.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("Floor")).ToArray();
                foreach(var slab in slabs)Assert.That(BoxBounds(slab).max.y,Is.EqualTo(elevation).Within(.001f),slab.name);
                var roomSlabs=f.Cast<Transform>().Where(t=>t.name.StartsWith("Room")).Select(t=>t.GetComponentsInChildren<BoxCollider>().Single(c=>c.name.StartsWith("Floor"))).ToArray();
                for(int i=0;i<roomSlabs.Length;i++)for(int j=i+1;j<roomSlabs.Length;j++)
                {
                    var a=BoxBounds(roomSlabs[i]);var b=BoxBounds(roomSlabs[j]);
                    Assert.That(Mathf.Min(a.max.x,b.max.x)-Mathf.Max(a.min.x,b.min.x)>0.001f&&Mathf.Min(a.max.z,b.max.z)-Mathf.Max(a.min.z,b.min.z)>0.001f,Is.False);
                }
            }
            var reception=hospital.Find("Floor01/Room101_Reception/Floor_Reception");
            Assert.That(reception.localScale.x*reception.localScale.z,Is.EqualTo(308f).Within(.01f));
        }
        [Test] public void RequiredMarkers_AreUniqueAndPatrolsStayInFloorTwoCorridor()
        {
            foreach(string n in Markers)Assert.That(all.Count(t=>t.name==n),Is.EqualTo(1),n);
            foreach(var t in all.Where(t=>t.name.StartsWith("Patrol_")))
            {Assert.That(t.position.y,Is.InRange(4f,4.3f));Assert.That(t.position.x,Is.InRange(-19f,25f));Assert.That(Mathf.Abs(t.position.z),Is.LessThan(2f));}
        }
        [TestCase(102,-6f,0f,2.625f)]
        [TestCase(103,6f,0f,2.625f)]
        [TestCase(104,18f,0f,2.625f)]
        [TestCase(105,27f,0f,-2.625f)]
        [TestCase(201,-15.5f,4f,2.625f)]
        [TestCase(202,-5.5f,4f,2.625f)]
        [TestCase(203,5.5f,4f,2.625f)]
        [TestCase(204,15.5f,4f,2.625f)]
        [TestCase(205,25.5f,4f,2.625f)]
        public void Doorways_HaveAtLeastOnePointThreeByTwoPointThreeClearance(int id,float x,float y,float z)
        {
            var door=all.Single(t=>t.name=="Door_"+id);
            Assert.That(Vector3.Distance(door.position,new Vector3(x,y,z)),Is.LessThan(.001f));
            Clear(new Bounds(new Vector3(x,y+1.18f,z),new Vector3(1.3f,2.3f,.8f)),"Door "+id);
        }
        [Test] public void ReceptionEntranceAndCorridorConnection_AreRealOpenings()
        {
            Clear(new Bounds(new Vector3(-25.875f,1.18f,0),new Vector3(.8f,2.3f,1.3f)),"West entrance");
            Clear(new Bounds(new Vector3(-12.125f,1.18f,0),new Vector3(.8f,2.3f,4.6f)),"Lobby connection");
        }
        [Test] public void MainCorridorCenterline_IsUnobstructedOnBothFloors()
        {
            foreach(float y in new[]{0f,4f})for(float x=-19;x<=28;x+=.5f)
                Clear(new Bounds(new Vector3(x,y+.93f,0),new Vector3(.6f,1.8f,.6f)),"Corridor "+x+"/"+y);
        }
        [Test] public void Stairwell_IsCentralSouth_HasTwentyRisersAndNoUpperFloorOverItsVoid()
        {
            var stair=hospital.Find("CentralStaircase");Assert.That(stair,Is.Not.Null);
            foreach(var c in stair.GetComponentsInChildren<BoxCollider>())
            {
                var b=BoxBounds(c);Assert.That(b.min.x,Is.GreaterThanOrEqualTo(-1.01f));Assert.That(b.max.x,Is.LessThanOrEqualTo(7.01f));
                Assert.That(b.min.z,Is.GreaterThanOrEqualTo(-15.01f));Assert.That(b.max.z,Is.LessThanOrEqualTo(-2.4f));
            }
            for(int i=0;i<10;i++)
            {
                var w=stair.Find("StairWest_"+i).GetComponent<BoxCollider>();var e=stair.Find("StairEast_"+i).GetComponent<BoxCollider>();
                Assert.That(BoxBounds(w).max.y,Is.EqualTo((i+1)*.2f).Within(.001f));
                Assert.That(BoxBounds(e).max.y,Is.EqualTo(2+(i+1)*.2f).Within(.001f));
                Assert.That(BoxBounds(w).center.x,Is.EqualTo(1).Within(.001f));Assert.That(BoxBounds(e).center.x,Is.EqualTo(5).Within(.001f));
            }
            Assert.That(BoxBounds(stair.Find("Floor_MidLanding").GetComponent<BoxCollider>()).max.y,Is.EqualTo(2).Within(.001f));
            Assert.That(BoxBounds(stair.Find("Floor_UpperLanding").GetComponent<BoxCollider>()).max.y,Is.EqualTo(4).Within(.001f));
            foreach(var c in Solids().Where(c=>c.transform.IsChildOf(hospital.Find("Floor02"))))
                Assert.That(BoxBounds(c).Intersects(new Bounds(new Vector3(3,3.9f,-9),new Vector3(7.4f,.18f,9.5f))),Is.False,"Stairwell ceiling: "+c.name);
        }
        [Test] public void SingleActivePlayerCameraAndListener_AndPrototypeIsArchived()
        {
            var active=all.Where(t=>t.gameObject.activeInHierarchy).ToArray();
            Assert.That(active.Sum(t=>t.GetComponents<TheLastShift.Player.FirstPersonController>().Length),Is.EqualTo(1));
            Assert.That(active.Sum(t=>t.GetComponents<Camera>().Length),Is.EqualTo(1));
            Assert.That(active.Sum(t=>t.GetComponents<AudioListener>().Length),Is.EqualTo(1));
            Assert.That(all.Single(t=>t.name=="Prompt01Prototype_Archived").gameObject.activeSelf,Is.False);
        }
    }
}
