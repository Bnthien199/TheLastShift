using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastShift.Navigation
{
    // Offline original-planner results, never an alternative movement authority.
    public static class Subject017VerifiedRoutes
    {
        [Serializable]public sealed class Entry{public Vector3 origin,goal;public float yaw;public int heading,zone;public Subject017PosePlanner.Waypoint[] points;}
        [Serializable]public sealed class Library{public int version=1,agentType;public string profile;public int[] geometry;public Entry[] entries;}
        static Library library;public static double LoadMilliseconds{get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Load()
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();var text=Resources.Load<TextAsset>("Subject017VerifiedRoutes");library=text==null?null:JsonUtility.FromJson<Library>(text.text);timer.Stop();LoadMilliseconds=timer.Elapsed.TotalMilliseconds;
        }
        public static string ProfileToken(Subject017ClearanceProfile p)
        {
            using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
            {
                writer.Write(p.padding);writer.Write(p.sampledPoses);writer.Write(p.sourceMesh==null?0:p.sourceMesh.vertexCount);
                writer.Write(p.phaseController==null?"":p.phaseController.name);
                foreach(var shapes in new[]{p.normal,p.narrow}){writer.Write(shapes.Length);foreach(var b in shapes){writer.Write(b.center.x);writer.Write(b.center.y);writer.Write(b.center.z);writer.Write(b.half.x);writer.Write(b.half.y);writer.Write(b.half.z);}}
                writer.Flush();using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(stream.ToArray()));
            }
        }
        static int Compare(Bounds a,Bounds b)
        {
            int n=a.center.x.CompareTo(b.center.x);if(n!=0)return n;n=a.center.y.CompareTo(b.center.y);if(n!=0)return n;n=a.center.z.CompareTo(b.center.z);if(n!=0)return n;
            n=a.extents.x.CompareTo(b.extents.x);if(n!=0)return n;n=a.extents.y.CompareTo(b.extents.y);return n!=0?n:a.extents.z.CompareTo(b.extents.z);
        }
        public static int[] GeometryToken(Bounds[] input)
        {
            var boxes=(Bounds[])input.Clone();Array.Sort(boxes,Compare);var token=new int[boxes.Length*6];int i=0;
            foreach(var b in boxes){token[i++]=b.center.x.GetHashCode();token[i++]=b.center.y.GetHashCode();token[i++]=b.center.z.GetHashCode();token[i++]=b.extents.x.GetHashCode();token[i++]=b.extents.y.GetHashCode();token[i++]=b.extents.z.GetHashCode();}return token;
        }
        public static int[] CaptureGeometry()
        {
            var rows=new List<Bounds>();foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>())if(c.enabled&&!c.isTrigger&&!(c is CharacterController)&&c.gameObject.activeInHierarchy&&c.bounds.max.y>8.003f&&c.bounds.min.y<9.65f)rows.Add(c.bounds);
            return GeometryToken(rows.ToArray());
        }
        public static bool Equal(int[] a,int[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        public static Entry Find(Subject017ClearanceProfile profile,int agentType,int[] geometry,Vector3 origin,float yaw,Vector3 goal,int heading,int zone,out bool rejected)
        {
            rejected=false;if(library==null)Load();if(library==null)return null;
            Entry candidate=null;foreach(var e in library.entries)if(e.heading==heading&&e.zone==zone&&Vector3.Distance(e.origin,origin)<.012f&&Mathf.Abs(Mathf.DeltaAngle(e.yaw,yaw))<.1f&&Vector3.Distance(e.goal,goal)<.001f){candidate=e;break;}
            if(candidate==null)return null;
            if(candidate.points==null||candidate.points.Length==0){rejected=true;return null;}
            if(library.version!=1||library.agentType!=agentType||!Equal(library.geometry,geometry)||library.profile!=ProfileToken(profile)){rejected=true;return null;}
            return candidate;
        }
        public sealed class Validation
        {
            readonly Subject017ProxyWorld world;readonly NavMeshQueryFilter filter;readonly Entry entry;readonly bool narrow;Vector3 position;float yaw;int cursor;
            public bool Finished{get;private set;}public bool Failed{get;private set;}
            public List<Subject017PosePlanner.Waypoint> Route=>new List<Subject017PosePlanner.Waypoint>(entry.points);
            public Validation(Subject017ProxyWorld w,int type,Entry e,Vector3 root,float heading,bool narrowPose){world=w;entry=e;position=root;yaw=heading;narrow=narrowPose;filter=new NavMeshQueryFilter{agentTypeID=type,areaMask=NavMesh.AllAreas};}
            public void Step()
            {
                if(Finished)return;if(cursor>=entry.points.Length){Failed=!world.Clear(position,yaw,false);Finished=true;return;}
                var point=entry.points[cursor++];NavMeshHit hit;
                if(Subject017PosePlanner.Zone(point.position)!=entry.zone||!NavMesh.SamplePosition(point.position,out hit,.025f,filter)||Vector3.Distance(hit.position,point.position)>.025f||NavMesh.Raycast(position,point.position,out hit,filter)||!world.TurnClear(position,yaw,Mathf.DeltaAngle(yaw,point.yaw),narrow)||!world.LineClear(position,point.position,point.yaw,narrow))
                {Failed=true;Finished=true;return;}position=point.position;yaw=point.yaw;
            }
        }
#if UNITY_EDITOR
        public static string Author(Subject017Floor3Motor actor)
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new InvalidOperationException("Editor-only precomputation");
            var world=new Subject017ProxyWorld(actor.ClearanceProfile);int type=actor.GetComponent<NavMeshAgent>().agentTypeID;var entries=new List<Entry>();
            foreach(int room in new[]{301,302,304})
            {
                var d=Subject017Floor3Motor.Travel(room,true);Add(entries,world,type,Subject017Floor3Motor.Portal(room)+d*1.5f,d,Subject017Floor3Motor.Portal(room)+d*2.8f,d.z>0?16:0);
            }
            int[,] pairs={{303,302},{302,301},{301,304},{304,303},{303,304},{304,301},{301,302},{302,303}};
            for(int i=0;i<pairs.GetLength(0);i++){int from=pairs[i,0],to=pairs[i,1];var exit=Subject017Floor3Motor.Travel(from,false);var into=Subject017Floor3Motor.Travel(to,true);Add(entries,world,type,Subject017Floor3Motor.Portal(from)+exit*1.5f,exit,Subject017Floor3Motor.Portal(to)-into*2.8f,into.z>0?0:16);}
            var data=new Library{agentType=type,profile=ProfileToken(actor.ClearanceProfile),geometry=CaptureGeometry(),entries=entries.ToArray()};
            const string path="Assets/_TheLastShift/Resources/Subject017VerifiedRoutes.json";File.WriteAllText(path,JsonUtility.ToJson(data,false),new System.Text.UTF8Encoding(false));library=data;UnityEditor.AssetDatabase.ImportAsset(path);return "Original-planner templates="+entries.Count+" colliderBounds="+data.geometry.Length/6+" bytes="+new FileInfo(path).Length;
        }
        static void Add(List<Entry> rows,Subject017ProxyWorld world,int type,Vector3 from,Vector3 facing,Vector3 goal,int heading)
        {
            var filter=new NavMeshQueryFilter{agentTypeID=type,areaMask=NavMesh.AllAreas};NavMeshHit a,b;
            if(!NavMesh.SamplePosition(from,out a,.05f,filter)||!NavMesh.SamplePosition(goal,out b,.05f,filter))throw new InvalidOperationException("Template endpoint unavailable");
            float yaw=Quaternion.LookRotation(facing).eulerAngles.y;int zone=Subject017PosePlanner.Zone(a.position);var planner=new Subject017PosePlanner(world,type,a.position,yaw,b.position,heading,zone,true);
            for(int i=0;i<100000&&!planner.Finished;i++)planner.Step(1);
            if(!planner.Finished||planner.Failure!=null)throw new InvalidOperationException("Original planner: "+from+" to "+goal+" "+planner.Failure);
            rows.Add(new Entry{origin=a.position,goal=b.position,yaw=yaw,heading=heading,zone=zone,points=planner.Route.ToArray()});
        }
#endif
    }
}
