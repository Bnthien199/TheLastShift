using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastShift.Navigation
{
    [Serializable] public struct Subject017ProxyBox { public Vector3 center,half; }
    public sealed class Subject017ClearanceProfile:ScriptableObject
    {
        public Subject017ProxyBox[] narrow,normal;
        public RuntimeAnimatorController phaseController;
        public Mesh sourceMesh;
        public int sampledPoses;
        public float padding=.015f;
    }
    // Static scene bounds deliberately enclose the original colliders, never replace or resize them.
    public sealed class Subject017ProxyWorld
    {
        readonly Bounds[] obstacles;readonly Subject017ClearanceProfile profile; readonly Subject017ProxyBox[] projectedNarrow,projectedNormal;readonly float minY,maxY;readonly Bounds narrowBounds,normalBounds;
        public long PoseQueries,BoxQueries,SharedCacheHits,SharedCacheMisses;
        int[] geometryToken;public bool MatchesGeometry(int[] current){if(geometryToken==null)geometryToken=Subject017VerifiedRoutes.GeometryToken(obstacles);return Subject017VerifiedRoutes.Equal(geometryToken,current);}
        // Exact keys only: no quantization, tolerance widening or reuse between scene worlds.
        struct Query:IEquatable<Query>{public Vector3 from,to;public float yaw,pad;public bool narrow;public int kind;
            public bool Equals(Query q){return from.Equals(q.from)&&to.Equals(q.to)&&yaw.Equals(q.yaw)&&pad.Equals(q.pad)&&narrow==q.narrow&&kind==q.kind;}
            public override bool Equals(object obj){return obj is Query&&Equals((Query)obj);}
            public override int GetHashCode(){unchecked{return (((((from.GetHashCode()*397)^to.GetHashCode())*397^yaw.GetHashCode())*397^pad.GetHashCode())*397^(narrow?1:0))*397^kind;}}}
        readonly Dictionary<Query,bool> verified=new Dictionary<Query,bool>();
        readonly Dictionary<Vector2Int,Bounds[]> nearby=new Dictionary<Vector2Int,Bounds[]>();
        bool Cached(Query q,out bool value){if(verified.TryGetValue(q,out value)){SharedCacheHits++;return true;}SharedCacheMisses++;return false;}
        bool Remember(Query q,bool value){if(verified.Count>=32768)verified.Clear();verified[q]=value;return value;}
        Bounds[] Nearby(Vector3 root){var key=new Vector2Int(Mathf.FloorToInt(root.x/2),Mathf.FloorToInt(root.z/2));Bounds[] result;if(nearby.TryGetValue(key,out result))return result;
            var rows=new List<Bounds>();float x=key.x*2,z=key.y*2;
            foreach(var b in obstacles)if(b.max.x>=x-2.4f&&b.min.x<=x+4.4f&&b.max.z>=z-2.4f&&b.min.z<=z+4.4f)rows.Add(b);
            result=rows.ToArray();if(nearby.Count>=256)nearby.Clear();nearby[key]=result;return result;}

        public Subject017ProxyWorld(Subject017ClearanceProfile p)
        {
            profile=p;narrowBounds=ShapeBounds(p.narrow);normalBounds=ShapeBounds(p.normal);projectedNarrow=Project(p.narrow);projectedNormal=Project(p.normal);minY=999;maxY=-999;foreach(var box in p.normal){minY=Mathf.Min(minY,box.center.y-box.half.y);maxY=Mathf.Max(maxY,box.center.y+box.half.y);}foreach(var box in p.narrow){minY=Mathf.Min(minY,box.center.y-box.half.y);maxY=Mathf.Max(maxY,box.center.y+box.half.y);}var rows=new List<Bounds>();foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>())if(c.enabled&&!c.isTrigger&&!(c is CharacterController)&&c.gameObject.activeInHierarchy&&c.bounds.max.y>8.003f&&c.bounds.min.y<9.65f)rows.Add(c.bounds);obstacles=rows.ToArray();
        }
        static Bounds ShapeBounds(Subject017ProxyBox[] input)
        {
            var bounds=new Bounds(input[0].center,input[0].half*2);
            foreach(var box in input){bounds.Encapsulate(box.center-box.half);bounds.Encapsulate(box.center+box.half);}bounds.Expand(.0002f);return bounds;
        }
        static Subject017ProxyBox[] Project(Subject017ProxyBox[] input)
        {
            var cells=new Dictionary<int,Bounds>();foreach(var box in input){int key=Mathf.FloorToInt((box.center.z+.85f)/.1f);var b=new Bounds(new Vector3(box.center.x,0,box.center.z),new Vector3(box.half.x*2,0,box.half.z*2));Bounds old;if(cells.TryGetValue(key,out old)){old.Encapsulate(b);cells[key]=old;}else cells.Add(key,b);}var rows=new List<Subject017ProxyBox>();foreach(var b in cells.Values)rows.Add(new Subject017ProxyBox{center=b.center,half=b.extents});return rows.ToArray();
        }
        public bool Clear(Vector3 root,float yaw,bool narrow,float sweepPad=0)
        {
            PoseQueries++;float angle=yaw*Mathf.Deg2Rad,co=Mathf.Cos(angle),si=Mathf.Sin(angle),ac=Mathf.Abs(co),asin=Mathf.Abs(si);
            var shapes=narrow?profile.narrow:profile.normal;var bounds=narrow?narrowBounds:normalBounds;
            // Conservative union of every original proxy box. Only disjoint obstacles are skipped;
            // all overlapping obstacles retain the unchanged per-box SAT and continuous sweep padding.
            float cx=root.x+bounds.center.x*co+bounds.center.z*si,cz=root.z-bounds.center.x*si+bounds.center.z*co;
            float exAll=(bounds.extents.x+sweepPad)*ac+(bounds.extents.z+sweepPad)*asin,ezAll=(bounds.extents.x+sweepPad)*asin+(bounds.extents.z+sweepPad)*ac;
            foreach(var b in Nearby(root))
            {
                if(root.x<b.min.x-2.4f||root.x>b.max.x+2.4f||root.z<b.min.z-2.4f||root.z>b.max.z+2.4f)continue;
                if(root.y+bounds.max.y<b.min.y||root.y+bounds.min.y>b.max.y||Mathf.Abs(b.center.x-cx)>exAll+b.extents.x||Mathf.Abs(b.center.z-cz)>ezAll+b.extents.z)continue;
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
            var query=new Query{from=root,yaw=from,pad=delta,narrow=narrow,kind=1};bool cached;if(Cached(query,out cached))return cached;
            int count=Mathf.CeilToInt(Mathf.Abs(delta));float step=count==0?0:delta/count;
            // 2.4 m bounds every local point. Padding covers each continuous angular interval between samples.
            float pad=2.4f*Mathf.Sin(Mathf.Abs(step)*Mathf.Deg2Rad*.5f);
            for(int i=0;i<=count;i++)if(!Clear(root,from+step*i,narrow,pad))return Remember(query,false);return Remember(query,true);
        }
        public bool LineClear(Vector3 from,Vector3 to,float yaw,bool narrow)
        {
            var query=new Query{from=from,to=to,yaw=yaw,narrow=narrow,kind=2};bool cached;if(Cached(query,out cached))return cached;
            float d=Vector3.Distance(from,to);int count=Mathf.Max(1,Mathf.CeilToInt(d/.04f));float pad=d/count*.5f;
            for(int i=0;i<=count;i++)if(!Clear(Vector3.Lerp(from,to,(float)i/count),yaw,narrow,pad))return Remember(query,false);return Remember(query,true);
        }
        public bool Contains(Vector3 local,bool narrow,float epsilon=.0001f)
        {
            foreach(var b in narrow?profile.narrow:profile.normal){var d=local-b.center;if(Mathf.Abs(d.x)<=b.half.x+epsilon&&Mathf.Abs(d.y)<=b.half.y+epsilon&&Mathf.Abs(d.z)<=b.half.z+epsilon)return true;}return false;
        }
    }
    // Thirty-two integer-lattice headings, forward AND reverse steps, safe in-place turns; no Transform position writes.
    public sealed class Subject017PosePlanner
    {
        [Serializable] public struct Waypoint {public Vector3 position;public float yaw;}
        sealed class Node {public int x,z,h,parent;public float g,f;}
        readonly List<Node> nodes=new List<Node>();readonly List<int> heap=new List<int>();readonly Dictionary<int,float> best=new Dictionary<int,float>();
        readonly Dictionary<int,bool> poseCache=new Dictionary<int,bool>(),navCache=new Dictionary<int,bool>(),turnCache=new Dictionary<int,bool>();
        readonly Subject017ProxyWorld world;readonly NavMeshQueryFilter filter;readonly int zone;readonly Vector3 start,goal;readonly int goalHeading;readonly float startYaw;readonly bool narrow;
        public const int HeadingCount=32;
        static readonly int[] DX={0,1,1,2,1,3,2,3,1,3,2,3,1,2,1,1,0,-1,-1,-2,-1,-3,-2,-3,-1,-3,-2,-3,-1,-2,-1,-1};
        static readonly int[] DZ={1,3,2,3,1,2,1,1,0,-1,-1,-2,-1,-3,-2,-3,-1,-3,-2,-3,-1,-2,-1,-1,0,1,1,2,1,3,2,3};
        public static float Yaw(int heading){return Mathf.Repeat(Mathf.Atan2(DX[heading],DZ[heading])*Mathf.Rad2Deg,360);}
        static int Closest(float yaw){int best=0;float distance=999;for(int i=0;i<HeadingCount;i++){float d=Mathf.Abs(Mathf.DeltaAngle(yaw,Yaw(i)));if(d<distance){best=i;distance=d;}}return best;}
        public bool Finished {get;private set;}public string Failure {get;private set;}public List<Waypoint> Route {get;private set;}
        public int Expanded {get;private set;}public int Rejected {get;private set;}
        public int CacheHits{get;private set;}public int CacheMisses{get;private set;}
        public Subject017PosePlanner(Subject017ProxyWorld w,int type,Vector3 origin,float yaw,Vector3 destination,int endHeading,int room,bool narrowPose=true)
        {
            world=w;filter=new NavMeshQueryFilter{agentTypeID=type,areaMask=NavMesh.AllAreas};zone=room;narrow=narrowPose;start=origin;startYaw=yaw;goal=destination;goalHeading=endHeading;
            if(zone==0&&TryCorridorLane(yaw))return;
            int x=Mathf.RoundToInt(origin.x*10),z=Mathf.RoundToInt(origin.z*10),h=Closest(yaw);var p=Pos(x,z);
            if(!world.LineClear(origin,p,yaw,narrow)||!world.TurnClear(p,yaw,Mathf.DeltaAngle(yaw,Yaw(h)),narrow)){Finished=true;Failure="Unsafe initial pose/grid connector";return;}
            Add(new Node{x=x,z=z,h=h,parent=-1,g=0,f=1.35f*Heuristic(p)});
        }
        bool TryCorridorLane(float yaw)
        {
            if(Mathf.Abs(goal.x-start.x)<.1f)return false;
            // Prefer a proven straight lane over expanding thousands of equivalent corridor lattice poses.
            // Every turn and both segments still use the full swept skin-derived envelope and real NavMesh raycasts.
            var corner=new Vector3(goal.x,start.y,start.z);float horizontal=goal.x>start.x?90:270;
            float final=goalHeading>=0?Yaw(goalHeading):(goal.z>=start.z?0:180);
            var f=filter;NavMeshHit hit;
            if(Zone(corner)!=zone||!NavMesh.SamplePosition(corner,out hit,.025f,f)||Vector3.Distance(hit.position,corner)>.025f||NavMesh.Raycast(start,corner,out hit,f)||NavMesh.Raycast(corner,goal,out hit,f))return false;
            if(!world.TurnClear(start,yaw,Mathf.DeltaAngle(yaw,horizontal),narrow)||!world.LineClear(start,corner,horizontal,narrow)||!world.TurnClear(corner,horizontal,Mathf.DeltaAngle(horizontal,final),narrow)||!world.LineClear(corner,goal,final,narrow)||!world.Clear(goal,final,false))return false;
            Route=new List<Waypoint>{new Waypoint{position=start,yaw=yaw},new Waypoint{position=start,yaw=horizontal},new Waypoint{position=corner,yaw=horizontal},new Waypoint{position=corner,yaw=final},new Waypoint{position=goal,yaw=final}};Finished=true;return true;
        }
        public static int Zone(Vector3 p){if(p.z>1.5f&&p.z<13&&p.x>-9&&p.x<15)return p.x< -1?(p.z<8.5f?301:-1):p.x<6?(p.z<8.5f?302:-1):303;if(p.z< -2.5f&&p.z> -7&&p.x> -8&&p.x< -2)return 304;return p.z>=-2.5f&&p.z<=1.5f&&p.x> -9&&p.x<15?0:-1;}
        Vector3 Pos(int x,int z){return new Vector3(x*.1f,start.y,z*.1f);}int Key(int x,int z,int h){return ((x+100)*210+(z+80))*HeadingCount+h;}
        float Heuristic(Vector3 p){return Vector2.Distance(new Vector2(p.x,p.z),new Vector2(goal.x,goal.z));}
        bool Nav(int x,int z){int k=Key(x,z,0);bool v;if(navCache.TryGetValue(k,out v)){CacheHits++;return v;}CacheMisses++;var p=Pos(x,z);NavMeshHit hit;v=Zone(p)==zone&&NavMesh.SamplePosition(p,out hit,.025f,filter)&&Vector2.Distance(new Vector2(hit.position.x,hit.position.z),new Vector2(p.x,p.z))<.012f&&Mathf.Abs(hit.position.y-start.y)<.05f;navCache[k]=v;return v;}
        bool Pose(int x,int z,int h){int k=Key(x,z,h);bool v;if(poseCache.TryGetValue(k,out v)){CacheHits++;return v;}CacheMisses++;v=world.Clear(Pos(x,z),Yaw(h),narrow);poseCache[k]=v;return v;}
        bool Turn(int x,int z,int h,int turn){int edge=turn>0?h:(h+HeadingCount-1)%HeadingCount;int k=Key(x,z,edge);bool result;if(turnCache.TryGetValue(k,out result)){CacheHits++;return result;}CacheMisses++;result=world.TurnClear(Pos(x,z),Yaw(h),Mathf.DeltaAngle(Yaw(h),Yaw((h+turn+HeadingCount)%HeadingCount)),narrow);turnCache[k]=result;return result;}
        public void Step(int budget=8)
        {
            while(!Finished&&budget-->0)
            {
                if(heap.Count==0||Expanded>=32000){Finished=true;Failure=heap.Count==0?"No proxy-safe pose route":"Pose planning expansion limit (32000)";break;}
                int index=Pop();var n=nodes[index];float known;if(best.TryGetValue(Key(n.x,n.z,n.h),out known)&&n.g>known+.0001f)continue;Expanded++;var p=Pos(n.x,n.z);
                if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(goal.x,goal.z))<.051f&&(goalHeading<0||n.h==goalHeading)&&world.LineClear(p,goal,Yaw(n.h),narrow)&&world.Clear(goal,Yaw(n.h),false)){Finish(index);break;}
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int x=n.x+DX[n.h]*sign,z=n.z+DZ[n.h]*sign;if(!Nav(x,z)||!Pose(x,z,n.h)){Rejected++;continue;}var q=Pos(x,z);
                    if(!world.LineClear(p,q,Yaw(n.h),narrow)){Rejected++;continue;}NavMeshHit hit;if(NavMesh.Raycast(p,q,out hit,filter)){Rejected++;continue;}
                    float g=n.g+Vector3.Distance(p,q)*(sign<0?1.12f:1);PushIfBetter(new Node{x=x,z=z,h=n.h,g=g,f=g+1.35f*Heuristic(q),parent=index});
                }
                for(int turn=-1;turn<=1;turn+=2)
                {
                    int h=(n.h+turn+HeadingCount)%HeadingCount;if(!Pose(n.x,n.z,h)||!Turn(n.x,n.z,n.h,turn)){Rejected++;continue;}float g=n.g+.17f;PushIfBetter(new Node{x=n.x,z=n.z,h=h,g=g,f=g+1.35f*Heuristic(p),parent=index});
                }
            }
        }
        void Finish(int index)
        {
            var raw=new List<Waypoint>();for(int i=index;i>=0;i=nodes[i].parent){var n=nodes[i];raw.Add(new Waypoint{position=Pos(n.x,n.z),yaw=Yaw(n.h)});}raw.Reverse();if(raw.Count>0&&Vector3.Distance(raw[0].position,start)>.0001f)raw.Insert(0,new Waypoint{position=raw[0].position,yaw=startYaw});
            var result=new List<Waypoint>();foreach(var w in raw)
            {
                if(result.Count>=2){var a=result[result.Count-2];var b=result[result.Count-1];var ab=b.position-a.position;var bc=w.position-b.position;if(Mathf.Abs(Mathf.DeltaAngle(a.yaw,b.yaw))<.01f&&Mathf.Abs(Mathf.DeltaAngle(b.yaw,w.yaw))<.01f&&ab.sqrMagnitude>.0001f&&bc.sqrMagnitude>.0001f&&Vector3.Dot(ab.normalized,bc.normalized)>.9999f){result[result.Count-1]=w;continue;}}
                result.Add(w);
            }
            result.Add(new Waypoint{position=goal,yaw=Yaw(nodes[index].h)});Route=result;Finished=true;
        }
        void PushIfBetter(Node n){float old;int k=Key(n.x,n.z,n.h);if(best.TryGetValue(k,out old)&&old<=n.g)return;Add(n);}
        void Add(Node n){int index=nodes.Count;nodes.Add(n);best[Key(n.x,n.z,n.h)]=n.g;heap.Add(index);int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(nodes[heap[p]].f<=n.f)break;heap[i]=heap[p];i=p;}heap[i]=index;}
        int Pop(){int first=heap[0],last=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return first;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&nodes[heap[c+1]].f<nodes[heap[c]].f)c++;if(nodes[last].f<=nodes[heap[c]].f)break;heap[i]=heap[c];i=c;}heap[i]=last;return first;}
    }
}
