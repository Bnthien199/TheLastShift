#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.Navigation;
namespace TheLastShift.Tests{
    public sealed class Subject017OriginalProxyWorld10C2D1

    {

        readonly Bounds[] obstacles;readonly Subject017ClearanceProfile profile; readonly Subject017ProxyBox[] projectedNarrow,projectedNormal;readonly float minY,maxY;

        public long PoseQueries,BoxQueries;

        public Subject017OriginalProxyWorld10C2D1(Subject017ClearanceProfile p)

        {

            profile=p;projectedNarrow=Project(p.narrow);projectedNormal=Project(p.normal);minY=999;maxY=-999;foreach(var box in p.normal){minY=Mathf.Min(minY,box.center.y-box.half.y);maxY=Mathf.Max(maxY,box.center.y+box.half.y);}foreach(var box in p.narrow){minY=Mathf.Min(minY,box.center.y-box.half.y);maxY=Mathf.Max(maxY,box.center.y+box.half.y);}var rows=new List<Bounds>();foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>())if(c.enabled&&!c.isTrigger&&!(c is CharacterController)&&c.gameObject.activeInHierarchy&&c.bounds.max.y>8.003f&&c.bounds.min.y<9.65f)rows.Add(c.bounds);obstacles=rows.ToArray();

        }

        static Subject017ProxyBox[] Project(Subject017ProxyBox[] input)

        {

            var cells=new Dictionary<int,Bounds>();foreach(var box in input){int key=Mathf.FloorToInt((box.center.z+.85f)/.1f);var b=new Bounds(new Vector3(box.center.x,0,box.center.z),new Vector3(box.half.x*2,0,box.half.z*2));Bounds old;if(cells.TryGetValue(key,out old)){old.Encapsulate(b);cells[key]=old;}else cells.Add(key,b);}var rows=new List<Subject017ProxyBox>();foreach(var b in cells.Values)rows.Add(new Subject017ProxyBox{center=b.center,half=b.extents});return rows.ToArray();

        }

        public bool Clear(Vector3 root,float yaw,bool narrow,float sweepPad=0)

        {

            PoseQueries++;float angle=yaw*Mathf.Deg2Rad,co=Mathf.Cos(angle),si=Mathf.Sin(angle),ac=Mathf.Abs(co),asin=Mathf.Abs(si);

            var shapes=narrow?profile.narrow:profile.normal;

            foreach(var b in obstacles)

            {

                if(root.x<b.min.x-2.4f||root.x>b.max.x+2.4f||root.z<b.min.z-2.4f||root.z>b.max.z+2.4f)continue;

                // A wall spanning the complete skin height only needs the exact XZ projection.

                bool fullHeight=b.min.y<=root.y+minY&&b.max.y>=root.y+maxY;

                foreach(var s in fullHeight?(narrow?projectedNarrow:projectedNormal):shapes)

                {

                    float cy=root.y+s.center.y;if(!fullHeight&&(cy+s.half.y<b.min.y||cy-s.half.y>b.max.y))continue;

                    float x=root.x+s.center.x*co+s.center.z*si,z=root.z-s.center.x*si+s.center.z*co,dx=b.center.x-x,dz=b.center.z-z;

                    float ex=s.half.x+sweepPad,ez=s.half.z+sweepPad,bx=b.extents.x,bz=b.extents.z;BoxQueries++;

                    if(Mathf.Abs(dx)>ex*ac+ez*asin+bx||Mathf.Abs(dz)>ex*asin+ez*ac+bz)continue;

                    if(Mathf.Abs(dx*co-dz*si)>ex+bx*ac+bz*asin||Mathf.Abs(dx*si+dz*co)>ez+bx*asin+bz*ac)continue;

                    return false;

                }

            }return true;

        }

        public bool TurnClear(Vector3 root,float from,float delta,bool narrow)

        {

            int count=Mathf.CeilToInt(Mathf.Abs(delta));float step=count==0?0:delta/count;

            // 2.4 m bounds every local point. Padding covers each continuous angular interval between samples.

            float pad=2.4f*Mathf.Sin(Mathf.Abs(step)*Mathf.Deg2Rad*.5f);

            for(int i=0;i<=count;i++)if(!Clear(root,from+step*i,narrow,pad))return false;return true;

        }

        public bool LineClear(Vector3 from,Vector3 to,float yaw,bool narrow)

        {

            float d=Vector3.Distance(from,to);int count=Mathf.Max(1,Mathf.CeilToInt(d/.04f));float pad=d/count*.5f;

            for(int i=0;i<=count;i++)if(!Clear(Vector3.Lerp(from,to,(float)i/count),yaw,narrow,pad))return false;return true;

        }

        public bool Contains(Vector3 local,bool narrow,float epsilon=.0001f)

        {

            foreach(var b in narrow?profile.narrow:profile.normal){var d=local-b.center;if(Mathf.Abs(d.x)<=b.half.x+epsilon&&Mathf.Abs(d.y)<=b.half.y+epsilon&&Mathf.Abs(d.z)<=b.half.z+epsilon)return true;}return false;

        }

    }


public sealed class Subject017Planning10C2D1EditTests{
[Test]public void ExactCacheAndBroadphaseMatchOriginalClearance(){
Assert.That(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty,Is.False,"Preserve unsaved user scene");
EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
var profile=AssetDatabase.LoadAssetAtPath<Subject017ClearanceProfile>("Assets/_TheLastShift/Settings/Navigation/Subject017Clearance10C2C1.asset");
Assert.That(profile,Is.Not.Null);var legacy=new Subject017OriginalProxyWorld10C2D1(profile);var world=new Subject017ProxyWorld(profile);var random=new System.Random(17261);
for(int i=0;i<800;i++){
var root=new Vector3(-8+(float)random.NextDouble()*23,8.005f,-6+(float)random.NextDouble()*18);float yaw=(float)random.NextDouble()*360,pad=i%3==0?.025f:0;bool narrow=i%2==0;
bool expected=legacy.Clear(root,yaw,narrow,pad);Assert.That(world.Clear(root,yaw,narrow,pad),Is.EqualTo(expected),"indexed clear "+i);Assert.That(world.Clear(root,yaw,narrow,pad),Is.EqualTo(expected),"cached clear "+i);
if(i%10==0){float turn=-90+(float)random.NextDouble()*180;bool expectedTurn=legacy.TurnClear(root,yaw,turn,narrow);Assert.That(world.TurnClear(root,yaw,turn,narrow),Is.EqualTo(expectedTurn));Assert.That(world.TurnClear(root,yaw,turn,narrow),Is.EqualTo(expectedTurn));var to=root+new Vector3(.2f,0,.13f);bool expectedLine=legacy.LineClear(root,to,yaw,narrow);Assert.That(world.LineClear(root,to,yaw,narrow),Is.EqualTo(expectedLine));Assert.That(world.LineClear(root,to,yaw,narrow),Is.EqualTo(expectedLine));}
}Assert.That(world.SharedCacheHits,Is.GreaterThanOrEqualTo(160));
}
}}
#endif
