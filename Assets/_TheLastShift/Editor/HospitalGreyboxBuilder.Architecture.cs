using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastShift.Editor
{
    public static partial class HospitalGreyboxBuilder
    {
        static Transform Ensure(Transform parent,string name)
        {var t=parent.Find(name);return t!=null?t:Group(parent,name);}
        static GameObject Detail(Transform p,string n,Vector3 pos,Vector3 size,string mat,bool solid=false)
        {
            var existing=p.Find(n);
            var g=existing!=null?existing.gameObject:Box(p,n,pos,size,mat,solid);
            g.transform.SetPositionAndRotation(pos,Quaternion.identity);g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=Materials[mat];
            var collider=g.GetComponent<BoxCollider>();if(solid){if(collider==null)collider=g.AddComponent<BoxCollider>();collider.enabled=true;}else if(collider!=null)UnityEngine.Object.DestroyImmediate(collider);
            g.isStatic=true;return g;
        }
        static void Panel(Transform p,string n,float x0,float x1,float z0,float z1,float bottom,string mat)
        {Detail(p,n,new Vector3((x0+x1)/2,bottom+.05f,(z0+z1)/2),new Vector3(x1-x0,.1f,z1-z0),mat,true);}
        static void TextAt(Transform p,string n,string text,Vector3 pos,float width,float height,float yaw=0)
        {
            var t=p.Find(n);if(t==null){Label(p,n,text,pos,.08f);t=p.Find(n);}
            t.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            var mesh=t.GetComponent<TextMesh>();mesh.text=text;mesh.characterSize=.08f;
            mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
            var renderer=t.GetComponent<Renderer>();renderer.enabled=true;
            float w=renderer.bounds.size.x,h=renderer.bounds.size.y;
            // Text bounds are measured before the final yaw so width is a physical sign width.
            t.rotation=Quaternion.identity;w=renderer.bounds.size.x;h=renderer.bounds.size.y;
            mesh.characterSize*=Mathf.Min(1,width/Mathf.Max(.01f,w),height/Mathf.Max(.01f,h));
            t.rotation=Quaternion.Euler(0,yaw,0);
        }
        static void ExistingBox(Transform p,string n,Vector3 position,Vector3 size)
        {
            var t=p.Find(n);if(t==null)throw new InvalidOperationException("Missing baseline prop "+n);
            t.position=position;t.localScale=size;PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        static void Fixture(Transform p,string n,Vector3 pos,float width=1.2f)
        {
            Detail(p,n+"_Housing",pos,new Vector3(width,.09f,.34f),"Trim",false);
            Detail(p,n+"_Diffuser",pos+Vector3.down*.055f,new Vector3(width-.12f,.025f,.23f),"LightDiffuser",false);
        }
        static void InspectionLight(Transform p,string n,Vector3 position,float intensity,float range,bool cool)
        {
            var t=Ensure(p,n);t.position=position;
            var l=t.GetComponent<Light>();if(l==null)l=t.gameObject.AddComponent<Light>();
            l.type=LightType.Point;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
            l.color=cool?new Color(.83f,.91f,1):new Color(1,.94f,.84f);
        }
        static void Beam(Transform p,string n,Vector3 a,Vector3 b,float thickness,string mat)
        {
            var g=Detail(p,n,(a+b)/2,new Vector3(Vector3.Distance(a,b),thickness,thickness),mat);
            g.transform.rotation=Quaternion.FromToRotation(Vector3.right,b-a);
        }
        static Vector2[] Complement(float min,float max,params Vector2[] gaps)
        {
            var list=new List<Vector2>();float previous=min;
            foreach(var gap in gaps.OrderBy(g=>g.x)){if(gap.x>previous)list.Add(new Vector2(previous,gap.x));previous=gap.y;}
            if(previous<max)list.Add(new Vector2(previous,max));return list.ToArray();
        }
        static readonly string[] SignNames={"RECEPTION","SECURITY","ARCHIVE","ENGINEERING","OLD WARD","PATIENT WARD","OPERATING","LABORATORY","CONTROL","ISOLATION"};
        static void RefineArchitecture(Transform hospital)
        {
            Mat("Ceiling",new Color(.72f,.74f,.72f));Mat("Facade",new Color(.52f,.54f,.52f));
            Mat("Trim",new Color(.26f,.31f,.32f));Mat("SignBacking",new Color(.12f,.23f,.27f));
            Mat("GlassTint",new Color(.28f,.38f,.42f));Mat("CounterOak",new Color(.56f,.49f,.39f));
            Mat("LightDiffuser",new Color(.9f,.94f,.88f));
            var lightMat=Materials["LightDiffuser"];lightMat.EnableKeyword("_EMISSION");lightMat.SetColor("_EmissionColor",new Color(.7f,.75f,.68f));EditorUtility.SetDirty(lightMat);
            var owned=Ensure(hospital,"ArchitectureRefinement");Ensure(owned,"Ownership_Prompt02_1_Refinement");
            var ceilings1=Ensure(hospital,"Floor01_Ceilings");var ceilings2=Ensure(hospital,"Floor02_Ceilings");var roof=Ensure(hospital,"Roof");
            foreach(var r in Rooms)
            {
                float z1=r.id==105?-2.5f:r.z1;
                Panel(r.floor==1?ceilings1:ceilings2,"Ceiling_Room"+r.id,r.x0,r.x1,r.z0,z1,r.elevation+3.5f,"Ceiling");
                var room=hospital.Find("Floor0"+r.floor+"/Room"+r.id+"_"+r.name);
                var old=room.Find("RoomFloorLabel");if(old!=null)old.GetComponent<Renderer>().enabled=false;
                var debugSign=room.Find("RoomDoorSign");if(debugSign!=null)debugSign.GetComponent<Renderer>().enabled=false;
                if(r.id==101||r.id==105)continue;
                var sign=Ensure(owned,"RoomSigns");
                Detail(sign,"Plate_"+r.id,new Vector3(r.door,r.elevation+2.88f,2.455f),new Vector3(1.15f,.36f,.045f),"SignBacking");
                TextAt(sign,"Text_"+r.id,r.id+"  "+SignNames[Array.FindIndex(Rooms,v=>v.id==r.id)],new Vector3(r.door,r.elevation+2.88f,2.425f),1.02f,.27f);
            }
            for(int f=1;f<=2;f++)
            {
                float y=f==1?0:4;var ceil=f==1?ceilings1:ceilings2;
                Panel(ceil,"Ceiling_Corridor",f==1?-12:-20,30,-2.5f,2.5f,y+3.5f,"Ceiling");
                Panel(ceil,"Ceiling_ServiceWest",-10,-4,-6,-2.5f,y+3.5f,"Ceiling");
                Panel(ceil,"Ceiling_ServiceEast",10,16,-6,-2.5f,y+3.5f,"Ceiling");
                var details=Ensure(owned,"CorridorDetails0"+f);
                var northGaps=Rooms.Where(r=>r.floor==f&&r.id!=101&&r.id!=105).Select(r=>new Vector2(r.door-1.05f,r.door+1.05f)).ToArray();
                var southGaps=new List<Vector2>{f==1?new Vector2(-.7f,2.7f):new Vector2(3.3f,6.7f),new Vector2(-8.2f,-5.8f),new Vector2(11.8f,14.2f)};
                if(f==1)southGaps.Add(new Vector2(25.9f,28.1f));
                foreach(var side in new[]{-1,1})
                {
                    var segments=Complement(f==1?-12:-19.7f,29.7f,side==1?northGaps:southGaps.ToArray());
                    int i=0;
                    foreach(var seg in segments)
                    {
                        Detail(details,"Baseboard_"+side+"_"+i,new Vector3((seg.x+seg.y)/2,y+.1f,side*2.48f),new Vector3(seg.y-seg.x,.2f,.035f),"Trim");
                        Detail(details,"ProtectionRail_"+side+"_"+i,new Vector3((seg.x+seg.y)/2,y+.92f,side*2.465f),new Vector3(seg.y-seg.x,.12f,.055f),f==1?"ReceptionWarm":"FrameDark");i++;
                    }
                }
                int k=0;foreach(float x in new[]{-15f,-3f,9f,23f})
                {
                    if(f==1&&x<-12)continue;
                    Fixture(details,"Fixture_"+k,new Vector3(x,y+3.4f,0));
                    InspectionLight(Ensure(owned,"InspectionLighting"),"Corridor"+f+"_"+k,new Vector3(x,y+2.9f,0),2.1f,14,f==2);k++;
                }
                var floorLabel=hospital.Find("Floor0"+f+"/Corridor/CorridorDirection");if(floorLabel!=null)floorLabel.GetComponent<Renderer>().enabled=false;
                Detail(details,"DirectionBacking",new Vector3(8,y+2.85f,-2.44f),new Vector3(2.2f,.4f,.05f),"SignBacking");
                TextAt(details,"DirectionText",f==1?"CENTRAL STAIRS  /  RECEPTION":"RESTRICTED  /  ISOLATION 205",new Vector3(8,y+2.85f,-2.405f),2,.3f,180);
            }
            // The only ceiling over the stairwell is above the upper story, never at Y=3.5/4.
            Panel(ceilings2,"Ceiling_Stairwell",-1,7,-15,-2.5f,7.5f,"Ceiling");
            Panel(roof,"Roof_MainNorth",-20.25f,30.25f,2.5f,16.25f,7.65f,"Facade");
            Panel(roof,"Roof_MainCorridor",-20.25f,30.25f,-2.75f,2.5f,7.65f,"Facade");
            Panel(roof,"Roof_Reception",-26.2f,-12,-15.2f,7.15f,3.62f,"Facade");
            Panel(roof,"Roof_OldWard",23.85f,30.2f,-12.15f,-2.5f,3.62f,"Facade");
            Panel(roof,"Roof_Stairwell",-1.15f,7.15f,-15.15f,-2.75f,7.65f,"Facade");
            Panel(roof,"Roof_ServiceWest",-10.15f,-3.85f,-6.15f,-2.75f,7.65f,"Facade");
            Panel(roof,"Roof_ServiceEast",9.85f,16.15f,-6.15f,-2.75f,7.65f,"Facade");
            BuildFacade(Ensure(owned,"Facade"),hospital);
            RefineReception(Ensure(owned,"ReceptionDetails"),hospital);
            RefineStairs(Ensure(owned,"StairDetails"),hospital);
            RefineRooms(Ensure(owned,"RoomDetails"),hospital);
            var roots=SceneManager.GetActiveScene().GetRootGameObjects();
            var gameplayRoot=roots.Single(g=>g.name=="GameplayRoot");
            foreach(var t in gameplayRoot.GetComponentsInChildren<Transform>(true))
                if(t.name=="MarkerVisual"||t.name=="MarkerLabel")
                    foreach(var renderer in t.GetComponents<Renderer>())renderer.enabled=false;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.6f,.62f);
        }
        static void BuildFacade(Transform p,Transform hospital)
        {
            Detail(p,"BuildingFoundation",new Vector3(1.05f,-.375f,.55f),new Vector3(58.9f,.25f,31.9f),"Trim",true);
            // Rear wrap ties the measured offsets into one medical wing without moving rooms.
            Detail(p,"NorthEnvelope",new Vector3(5,3.75f,16.15f),new Vector3(50.5f,7.5f,.2f),"Facade",true);
            Detail(p,"WestRearEnvelope",new Vector3(-20.15f,3.75f,11.6f),new Vector3(.2f,7.5f,9.2f),"Facade",true);
            Detail(p,"WestUpperSetback",new Vector3(-20.15f,5.75f,2.15f),new Vector3(.2f,3.5f,9.7f),"Facade");
            Detail(p,"EastEnvelope",new Vector3(30.15f,3.75f,6.7f),new Vector3(.2f,7.5f,19.1f),"Facade",true);
            foreach(float y in new[]{.25f,3.65f,7.6f})
            {
                Detail(p,"NorthFascia_"+y,new Vector3(5,y,16.3f),new Vector3(50.8f,.25f,.2f),"Trim");
                Detail(p,"EastFascia_"+y,new Vector3(30.3f,y,6.7f),new Vector3(.2f,.25f,19.3f),"Trim");
                Detail(p,"WestRearFascia_"+y,new Vector3(-20.3f,y,11.6f),new Vector3(.2f,.25f,9.4f),"Trim");
            }
            foreach(float x in new[]{-20f,-10f,0f,10f,20f,30f})
                Detail(p,"GridPilaster_"+x,new Vector3(x,3.75f,16.32f),new Vector3(.35f,7.5f,.18f),"Trim");
            foreach(float x in new[]{-15f,-5f,5f,15f,25f})foreach(float y in new[]{1.9f,5.8f})
            {
                Detail(p,"WindowFrame_"+x+"_"+y,new Vector3(x,y,16.285f),new Vector3(3.2f,1.35f,.08f),"FrameDark");
                Detail(p,"WindowGlass_"+x+"_"+y,new Vector3(x,y,16.335f),new Vector3(2.95f,1.12f,.03f),"GlassTint");
            }
            var old=hospital.Find("ExteriorStructure");
            foreach(var t in old.Cast<Transform>().Where(t=>t.name=="StructuralPier"||t.name=="Floor_PierFooting"))
                t.GetComponent<Renderer>().enabled=false; // retain original collider and object identity.
            // Reception and stairwell are deliberate lower/taller wings with continuous edge bands.
            foreach(float z in new[]{-15.12f,7.12f})Detail(p,"ReceptionFasciaZ_"+z,new Vector3(-19,3.6f,z),new Vector3(14.4f,.24f,.18f),"Trim");
            Detail(p,"ReceptionWestFascia",new Vector3(-26.13f,3.6f,-4),new Vector3(.18f,.24f,22.4f),"Trim");
            foreach(float x in new[]{-1.03f,7.03f})foreach(float y in new[]{3.65f,7.6f})
                Detail(p,"StairFascia_"+x+"_"+y,new Vector3(x,y,-8.75f),new Vector3(.16f,.2f,12.5f),"Trim");
            Detail(p,"StairRearBand",new Vector3(3,7.6f,-15.05f),new Vector3(8.3f,.2f,.18f),"Trim");
            Detail(p,"EntranceCanopy",new Vector3(-27.05f,3.15f,0),new Vector3(2.5f,.18f,4.4f),"Ceiling",true);
            foreach(float z in new[]{-2.05f,2.05f})Detail(p,"CanopyPost_"+z,new Vector3(-27.7f,1.52f,z),new Vector3(.16f,3.04f,.16f),"Trim");
            Detail(p,"HospitalEntrancePlate",new Vector3(-27.9f,3.4f,0),new Vector3(.08f,.42f,3.3f),"SignBacking");
            TextAt(p,"HospitalEntranceText","AN BINH HOSPITAL",new Vector3(-27.95f,3.4f,0),3,.3f,90);
            foreach(float z in new[]{-1.28f,1.28f})
            {
                Detail(p,"OpenDoorFrame_"+z,new Vector3(-26.55f,1.2f,z),new Vector3(1.25f,2.35f,.065f),"FrameDark");
                Detail(p,"OpenDoorGlass_"+z,new Vector3(-26.55f,1.2f,z-Mathf.Sign(z)*.04f),new Vector3(1.05f,2.06f,.025f),"GlassTint");
            }
        }
        static void RefineReception(Transform p,Transform hospital)
        {
            var r=hospital.Find("Floor01/Room101_Reception");
            ExistingBox(r,"ReceptionCounter_Long",new Vector3(-18,.525f,-9),new Vector3(7,1.05f,1.1f));
            ExistingBox(r,"ReceptionCounter_Return",new Vector3(-15,.525f,-6.6f),new Vector3(1.1f,1.05f,4.8f));
            ExistingBox(r,"Countertop_Long",new Vector3(-18,1.09f,-9),new Vector3(7.16f,.08f,1.26f));
            ExistingBox(r,"Countertop_Return",new Vector3(-15,1.09f,-6.6f),new Vector3(1.26f,.08f,4.8f));
            ExistingBox(r,"DeskMonitor",new Vector3(-18,1.42f,-9),new Vector3(.58f,.45f,.1f));
            Detail(p,"MonitorFoot",new Vector3(-18,1.17f,-9),new Vector3(.18f,.08f,.15f),"FrameDark");
            Detail(p,"StaffWorkSurface",new Vector3(-18,.77f,-8.08f),new Vector3(5.6f,.08f,.74f),"CounterOak");
            foreach(float x in new[]{-20f,-16f})Detail(p,"StaffStorage_"+x,new Vector3(x,.38f,-8.05f),new Vector3(.72f,.72f,.65f),"ReceptionWarm");
            Detail(p,"StaffChairSeat",new Vector3(-18,.46f,-6.8f),new Vector3(.55f,.09f,.55f),"FrameDark");
            Detail(p,"StaffChairBack",new Vector3(-18,.8f,-6.56f),new Vector3(.55f,.62f,.08f),"FrameDark");
            Detail(p,"StaffChairBase",new Vector3(-18,.22f,-6.8f),new Vector3(.08f,.44f,.08f),"Trim");
            var benches=r.Cast<Transform>().Where(t=>t.name=="WaitingBench").OrderBy(t=>t.position.x).ToArray();
            var backs=r.Cast<Transform>().Where(t=>t.name=="BenchBack").OrderBy(t=>t.position.x).ToArray();
            var places=new[]{new Vector3(-21,.5f,-5.4f),new Vector3(-17.4f,.5f,-3.4f)};
            for(int i=0;i<benches.Length;i++){benches[i].position=new Vector3(places[i].x,.25f,places[i].z);backs[i].position=new Vector3(places[i].x,.75f,places[i].z+.35f);PrefabUtility.RecordPrefabInstancePropertyModifications(benches[i]);PrefabUtility.RecordPrefabInstancePropertyModifications(backs[i]);}
            Detail(p,"HangingDirectionPlate",new Vector3(-16,2.8f,-3.7f),new Vector3(.06f,.36f,2),"SignBacking");
            TextAt(p,"HangingDirectionText","CORRIDOR  /  STAIRS",new Vector3(-16.05f,2.8f,-3.7f),1.8f,.26f,90);
            Detail(p,"WaitingTable",new Vector3(-22,.35f,-7.2f),new Vector3(.6f,.7f,.6f),"ReceptionWarm");
            Detail(p,"NoticeBoard",new Vector3(-24,1.75f,6.72f),new Vector3(1.5f,.85f,.06f),"CounterOak");
            TextAt(p,"NoticeText","VISITING HOURS\nPLEASE WAIT TO BE CALLED",new Vector3(-24,1.75f,6.67f),1.3f,.6f);
            var sign=r.Find("HospitalSign");sign.GetComponent<Renderer>().enabled=false;
            Detail(p,"ReceptionSignPlate",new Vector3(-19,2.65f,6.72f),new Vector3(2.8f,.65f,.06f),"SignBacking");
            TextAt(p,"ReceptionSign","101  RECEPTION\nAN BINH HOSPITAL",new Vector3(-19,2.65f,6.67f),2.5f,.5f);
            Detail(p,"CorridorWayfinding",new Vector3(-12.3f,2.85f,0),new Vector3(.06f,.42f,3),"SignBacking");
            TextAt(p,"CorridorWayfindingText","ROOMS 102 - 105  /  STAIRS",new Vector3(-12.35f,2.85f,0),2.75f,.3f,90);
            TextAt(p,"Room101Sign","101  RECEPTION",new Vector3(-25.66f,2.85f,0),1.8f,.3f,-90);
            Fixture(p,"LobbyFixtureA",new Vector3(-21,3.4f,-6),1.8f);Fixture(p,"LobbyFixtureB",new Vector3(-18,3.4f,2),1.8f);
            InspectionLight(Ensure(hospital.Find("ArchitectureRefinement"),"InspectionLighting"),"Reception",new Vector3(-20,2.9f,-3),3.3f,19,false);
        }
        static void RefineStairs(Transform p,Transform hospital)
        {
            var stair=hospital.Find("CentralStaircase");
            for(int i=0;i<10;i++)
            {
                stair.Find("RailWest_"+i).GetComponent<Renderer>().enabled=false;
                stair.Find("RailEast_"+i).GetComponent<Renderer>().enabled=false;
                float z=-4-i*.8f;
                Detail(p,"WestNosing_"+i,new Vector3(1,(i+1)*.2f+.008f,z-.03f),new Vector3(2.95f,.015f,.06f),"Trim");
                Detail(p,"EastNosing_"+i,new Vector3(5,2+(i+1)*.2f+.008f,-12+i*.8f+.77f),new Vector3(2.95f,.015f,.06f),"Trim");
                if(i%2==0)
                {
                    Detail(p,"WestPost_"+i,new Vector3(2.65f,(i+1)*.2f+.45f,-4-(i+.5f)*.8f),new Vector3(.045f,.9f,.045f),"Trim");
                    Detail(p,"EastPost_"+i,new Vector3(3.35f,2+(i+1)*.2f+.45f,-12+(i+.5f)*.8f),new Vector3(.045f,.9f,.045f),"Trim");
                }
            }
            Beam(p,"HandrailWestInner",new Vector3(2.65f,1.1f,-4.4f),new Vector3(2.65f,2.9f,-11.6f),.055f,"Trim");
            Beam(p,"HandrailEastInner",new Vector3(3.35f,3.1f,-11.6f),new Vector3(3.35f,4.9f,-4.4f),.055f,"Trim");
            Beam(p,"HandrailWestWall",new Vector3(-.65f,1.1f,-4.4f),new Vector3(-.65f,2.9f,-11.6f),.055f,"Trim");
            Beam(p,"HandrailEastWall",new Vector3(6.65f,3.1f,-11.6f),new Vector3(6.65f,4.9f,-4.4f),.055f,"Trim");
            stair.Find("StairLabel").GetComponent<Renderer>().enabled=false;
            TextAt(p,"StairDirection","STAIRS  /  FLOOR 02",new Vector3(3,3.1f,-14.7f),2,.3f);
            Fixture(p,"LandingFixture",new Vector3(3,7.4f,-12),1.5f);
            InspectionLight(Ensure(hospital.Find("ArchitectureRefinement"),"InspectionLighting"),"Stairwell",new Vector3(3,6.8f,-9),3.3f,13,true);
        }
        static void RefineRooms(Transform p,Transform hospital)
        {
            foreach(var r in Rooms.Where(r=>r.id!=101))
            {
                float z=r.id==105?-7:(r.z0+r.z1)/2;Fixture(p,"FixtureRoom_"+r.id,new Vector3((r.x0+r.x1)/2,r.elevation+3.4f,z));
            }
            foreach(var room in Rooms.Where(r=>r.id==105||r.id==201||r.id==205))
            {
                var parent=hospital.Find("Floor0"+room.floor+"/Room"+room.id+"_"+room.name);
                foreach(var bed in parent.Cast<Transform>().Where(t=>t.name.StartsWith("Bed_")||t.name=="MetalIsolationBed"))
                {
                    var center=bed.Find("MetalFrame").position;float y=room.elevation;
                    ExistingBox(bed,"MetalFrame",new Vector3(center.x,y+.45f,center.z),new Vector3(1.12f,.12f,2.25f));
                    ExistingBox(bed,"Mattress",new Vector3(center.x,y+.62f,center.z),new Vector3(1.05f,.18f,2.12f));
                    ExistingBox(bed,"Headboard",new Vector3(center.x,y+.55f,center.z+1.1f),new Vector3(1.15f,1.1f,.1f));
                    var legs=bed.Cast<Transform>().Where(t=>t.name=="Leg").OrderBy(t=>t.position.x).ThenBy(t=>t.position.z).ToArray();
                    for(int i=0;i<legs.Length;i++){legs[i].position=new Vector3(center.x+(i<2?-.43f:.43f),y+.225f,center.z+(i%2==0?-.9f:.9f));legs[i].localScale=new Vector3(.07f,.45f,.07f);PrefabUtility.RecordPrefabInstancePropertyModifications(legs[i]);}
                }
            }
            ExistingBox(hospital.Find("Floor02/Room202_Operating"),"OperatingTable",new Vector3(-5.5f,4.45f,9),new Vector3(.8f,.9f,2.1f));
            ExistingBox(hospital.Find("Floor02/Room205_Isolation"),"RestraintEquipment",new Vector3(26,4.74f,10),new Vector3(1.05f,.06f,.22f));
            Detail(p,"IsolationMonitorMount",new Vector3(29.73f,5.7f,10),new Vector3(.04f,.75f,.9f),"Trim");
            Detail(p,"OperatingLampStem",new Vector3(-5.5f,7.15f,9),new Vector3(.05f,.7f,.05f),"Trim");
            hospital.Find("Floor02/Room202_Operating/MedicalLightingProxy").GetComponent<Renderer>().sharedMaterial=Materials["LightDiffuser"];
            Detail(p,"SecurityNoticeBoard",new Vector3(-3,1.8f,11.7f),new Vector3(1.5f,.8f,.07f),"CounterOak");
            Detail(p,"WardCurtain",new Vector3(24.7f,1.45f,-8.5f),new Vector3(.035f,2.1f,2.5f),"Mattress");
            Beam(p,"WardCurtainTrack",new Vector3(24.7f,2.6f,-9.8f),new Vector3(24.7f,2.6f,-7.2f),.06f,"Trim");
            Detail(p,"LabComputer",new Vector3(8.5f,5.25f,8),new Vector3(.65f,.5f,.1f),"Screen");
            Detail(p,"EngineeringNotice",new Vector3(18,2.5f,11.7f),new Vector3(2,.5f,.06f),"SignBacking");
            TextAt(p,"EngineeringText","ELECTRICAL  /  AUTHORIZED STAFF",new Vector3(18,2.5f,11.65f),1.8f,.35f);
            foreach(float x in new[]{13.5f,15.5f,17.5f})Detail(p,"ControlWallMonitor_"+x,new Vector3(x,6.3f,13.65f),new Vector3(1.4f,.85f,.12f),"Screen");
            var isolation=hospital.Find("Floor02/Room205_Isolation/IsolationSign");isolation.GetComponent<Renderer>().enabled=false;
            TextAt(p,"IsolationInteriorSign","205 ISOLATION\nAUTHORIZED STAFF ONLY",new Vector3(25.5f,6.7f,15.55f),2,.45f);
            Detail(p,"Room105Plate",new Vector3(27,2.88f,-2.425f),new Vector3(1.15f,.36f,.045f),"SignBacking");
            TextAt(p,"Room105Text","105  OLD WARD",new Vector3(27,2.88f,-2.39f),1.02f,.27f,180);
        }
    }
}
