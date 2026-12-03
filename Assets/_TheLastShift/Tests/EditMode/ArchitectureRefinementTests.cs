using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastShift.Tests
{
    public sealed class ArchitectureRefinementTests
    {
        [Serializable] public sealed class Entry {public string path;public string id;public float[] position;public float[] scale;public bool active;}
        [Serializable] public sealed class Entries {public Entry[] items;}
        Scene scene;Transform hospital;Transform[] all;Entry[] baseline;
        [SetUp] public void Open()
        {
            scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
            all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            hospital=all.Single(t=>t.name=="EnvironmentRoot").Find("Hospital");
            var json=File.ReadAllText("Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/SceneBaseline.json");
            baseline=JsonUtility.FromJson<Entries>("{\"items\":"+json+"}").items;
        }
        [TearDown] public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
        Transform Path(string path)
        {
            var pieces=path.Split('/');var root=scene.GetRootGameObjects().SingleOrDefault(g=>g.name==pieces[0]);
            return root==null?null:pieces.Length==1?root.transform:root.transform.Find(string.Join("/",pieces.Skip(1)));
        }
        static Vector3 V(float[] v)=>new Vector3(v[0],v[1],v[2]);
        static Bounds BoundsOf(BoxCollider c)=>new Bounds(c.transform.TransformPoint(c.center),Vector3.Scale(c.size,c.transform.lossyScale));
        [Test] public void EveryBaselineObjectStillExists_AndStructuralTransformsAreUnchanged()
        {
            var byId=all.ToDictionary(t=>UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).ToString(),t=>t);
            foreach(var item in baseline)
            {
                Assert.That(byId.ContainsKey(item.id),Is.True,item.path+" / "+item.id);
                var t=byId[item.id];
                string n=t.name;
                if(n.StartsWith("Floor")||n.StartsWith("Wall")||n.StartsWith("StairWest_")||n.StartsWith("StairEast_"))
                {
                    Assert.That(Vector3.Distance(t.position,V(item.position)),Is.LessThan(.0001f),item.path);
                    Assert.That(Vector3.Distance(t.localScale,V(item.scale)),Is.LessThan(.0001f),item.path);
                }
            }
        }
        [TestCase(101,1)][TestCase(102,1)][TestCase(103,1)][TestCase(104,1)][TestCase(105,1)]
        [TestCase(201,2)][TestCase(202,2)][TestCase(203,2)][TestCase(204,2)][TestCase(205,2)]
        public void EveryRoomHasAnActiveCeilingAtThreePointFiveMetres(int id,int floor)
        {
            var c=hospital.Find("Floor0"+floor+"_Ceilings/Ceiling_Room"+id);
            Assert.That(c,Is.Not.Null);Assert.That(c.gameObject.activeInHierarchy,Is.True);
            Assert.That(c.GetComponent<Renderer>().enabled,Is.True);
            Assert.That(BoundsOf(c.GetComponent<BoxCollider>()).min.y,Is.EqualTo((floor==1?0:4)+3.5f).Within(.001f));
        }
        [Test] public void CorridorsAndStairwellHaveCeilingsAndRoofIsActive()
        {
            foreach(string n in new[]{"Floor01_Ceilings/Ceiling_Corridor","Floor02_Ceilings/Ceiling_Corridor","Floor02_Ceilings/Ceiling_Stairwell"})
                Assert.That(hospital.Find(n).GetComponent<BoxCollider>().enabled,Is.True,n);
            var roof=hospital.Find("Roof");Assert.That(roof,Is.Not.Null);
            Assert.That(roof.GetComponentsInChildren<Renderer>().Length,Is.EqualTo(7));
            Assert.That(roof.GetComponentsInChildren<Renderer>().All(r=>r.enabled&&r.gameObject.activeInHierarchy),Is.True);
        }
        [Test] public void StairFlightsRetainFullBodyClearance()
        {
            var colliders=hospital.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.gameObject.activeInHierarchy).ToArray();
            var stair=hospital.Find("CentralStaircase");
            foreach(string prefix in new[]{"StairWest_","StairEast_"})for(int i=0;i<10;i++)
            {
                var step=BoundsOf(stair.Find(prefix+i).GetComponent<BoxCollider>());
                var body=new Bounds(new Vector3(step.center.x,step.max.y+.93f,step.center.z),new Vector3(.6f,1.8f,.6f));
                Assert.That(colliders.Where(c=>BoundsOf(c).Intersects(body)).Select(c=>c.name).ToArray(),Is.Empty,prefix+i);
            }
        }
        [Test] public void MarkersKeepTheirOriginalPositionsParentsAndActivation()
        {
            var entries=baseline.Where(b=>b.path.Contains("/Prompt02Generated/")&&!b.path.EndsWith("/MarkerVisual")&&!b.path.EndsWith("/MarkerLabel")).ToArray();
            Assert.That(entries.Length,Is.EqualTo(32));
            foreach(var b in entries)
            {
                var t=Path(b.path);Assert.That(t,Is.Not.Null,b.path);Assert.That(t.gameObject.activeSelf,Is.EqualTo(b.active));
                Assert.That(Vector3.Distance(t.position,V(b.position)),Is.LessThan(.0001f),b.path);
            }
            var spawn=baseline.Single(b=>b.path.EndsWith("/PlayerSpawn_101"));
            Assert.That(Vector3.Distance(Path(spawn.path).position,V(spawn.position)),Is.LessThan(.0001f));
        }
        [Test] public void DeveloperGraphicsDoNotRenderButTheirObjectsRemainActive()
        {
            var graphics=all.Where(t=>t.name=="MarkerVisual"||t.name=="MarkerLabel").ToArray();
            Assert.That(graphics.Length,Is.EqualTo(64));
            foreach(var t in graphics){Assert.That(t.gameObject.activeSelf,Is.True);Assert.That(t.GetComponent<Renderer>().enabled,Is.False);}
            foreach(var t in all.Where(t=>t.name=="RoomFloorLabel"||t.name=="CorridorDirection"))
                Assert.That(t.GetComponent<Renderer>().enabled,Is.False);
        }
        [Test] public void RoomSignsAreCompactAndArchitectureHasNoRigidbodies()
        {
            var signs=hospital.Find("ArchitectureRefinement/RoomSigns");
            foreach(var t in signs.Cast<Transform>().Where(t=>t.name.StartsWith("Plate_")))
            {Assert.That(t.localScale.x,Is.LessThanOrEqualTo(1.2f));Assert.That(t.localScale.y,Is.LessThanOrEqualTo(.4f));}
            Assert.That(signs.Cast<Transform>().Count(t=>t.name.StartsWith("Plate_")),Is.EqualTo(8));
            Assert.That(hospital.GetComponentsInChildren<Rigidbody>(true),Is.Empty);
            var wing=all.SingleOrDefault(t=>t.name=="Floor03");var art=all.SingleOrDefault(t=>t.name=="EnvironmentArt_10B2");Assert.That(all.Count(t=>(wing==null||!t.IsChildOf(wing))&&(art==null||!t.IsChildOf(art))),Is.LessThan(1000),"Accepted lower-floor budget; Floor03 and 10B2 art have independent bounded budgets");
        }
    }
}
