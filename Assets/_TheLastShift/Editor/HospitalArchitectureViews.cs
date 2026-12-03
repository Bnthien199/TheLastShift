using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace TheLastShift.Editor
{
    public static class HospitalArchitectureViews
    {
        const string Key="TheLastShift.ArchitectureCutaway";
        static Transform Hospital()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=HospitalGreyboxBuilder.ScenePath)throw new InvalidOperationException("HospitalLevel required.");
            return scene.GetRootGameObjects().Single(g=>g.name=="EnvironmentRoot").transform.Find("Hospital");
        }
        static IEnumerable<Renderer> HiddenForFloor(int floor)
        {
            var h=Hospital();var names=new[]{"Roof","Floor01_Ceilings","Floor02_Ceilings",floor==1?"Floor02":"Floor01","ArchitectureRefinement/Facade"};
            var basic=names.Select(n=>h.Find(n)).Where(t=>t!=null).SelectMany(t=>t.GetComponentsInChildren<Renderer>(true));
            var stair=h.Find("CentralStaircase");var trim=h.Find("ArchitectureRefinement/StairDetails");
            var remaining=h.GetComponentsInChildren<Renderer>(true).Where(r=>!r.transform.IsChildOf(stair)&&(trim==null||!r.transform.IsChildOf(trim))&&(floor==1?r.bounds.min.y>=3.7f:r.bounds.max.y<3.75f));
            return basic.Concat(remaining).Distinct();
        }
        [MenuItem("The Last Shift/Architecture/Cutaway Floor 01")]
        public static void Floor01(){SetCutaway(1);}
        [MenuItem("The Last Shift/Architecture/Cutaway Floor 02")]
        public static void Floor02(){SetCutaway(2);}
        static void SetCutaway(int floor)
        {
            Restore();
            var manager=SceneVisibilityManager.instance;var ids=new List<string>();
            foreach(var renderer in HiddenForFloor(floor))
            {
                if(manager.IsHidden(renderer.gameObject))continue;
                ids.Add(GlobalObjectId.GetGlobalObjectIdSlow(renderer.gameObject).ToString());
                manager.Hide(renderer.gameObject,false);
            }
            SessionState.SetString(Key,string.Join("\n",ids));SceneView.RepaintAll();
        }
        [MenuItem("The Last Shift/Architecture/Restore Cutaway")]
        public static void Restore()
        {
            foreach(var line in SessionState.GetString(Key,"").Split('\n'))
                if(GlobalObjectId.TryParse(line,out var id))
                {
                    var obj=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as GameObject;
                    if(obj!=null)SceneVisibilityManager.instance.Show(obj,false);
                }
            SessionState.SetString(Key,"");SceneView.RepaintAll();
        }
        [MenuItem("The Last Shift/Architecture/Toggle Developer Markers")]
        public static void ToggleMarkers()
        {EditorPrefs.SetBool("TheLastShift.ShowMarkerGizmos",!EditorPrefs.GetBool("TheLastShift.ShowMarkerGizmos",true));SceneView.RepaintAll();}
        [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
        static void DrawMarker(Transform t,GizmoType type)
        {
            if(!EditorPrefs.GetBool("TheLastShift.ShowMarkerGizmos",true)||t.parent==null||t.parent.name!="Prompt02Generated"||t.Find("MarkerVisual")==null)return;
            var old=Gizmos.color;
            Gizmos.color=t.name.StartsWith("Patrol")||t.name.Contains("Trigger")?Color.red:t.name.Contains("Checkpoint")?Color.green:Color.yellow;
            Gizmos.DrawWireSphere(t.position,.13f);Handles.Label(t.position+Vector3.up*.2f,t.name);Gizmos.color=old;
        }
        public static string Capture(int index)
        {
            if(index<1||index>8)throw new ArgumentOutOfRangeException(nameof(index));
            var names=new[]{"01_Exterior.png","02_Floor01_Overview.png","03_Floor02_Overview.png","04_Reception_PlayerView.png","05_Floor01_Corridor.png","06_Floor02_Corridor.png","07_CentralStaircase.png","08_Isolation205.png"};
            var positions=new[]{new Vector3(-46,16,34),new Vector3(2,38,1),new Vector3(2,42,1),Vector3.zero,new Vector3(-10,1.65f,0),new Vector3(-18,5.65f,0),new Vector3(1,1.7f,-3),new Vector3(25.5f,5.65f,4.4f)};
            var targets=new[]{new Vector3(-2,3,1),new Vector3(2,0,1),new Vector3(2,4,1),Vector3.zero,new Vector3(25,1.65f,0),new Vector3(26,5.65f,0),new Vector3(1,2.4f,-12.5f),new Vector3(26,5.2f,11)};
            var hidden=new Dictionary<Renderer,bool>();
            var h=Hospital();var scene=SceneManager.GetActiveScene();bool dirtyBefore=scene.isDirty;
            RenderTexture previous=RenderTexture.active,rt=null;Texture2D image=null;GameObject temp=null;Camera cam=null;RenderTexture oldTarget=null;
            try
            {
                if(index==2||index==3)foreach(var r in HiddenForFloor(index==2?1:2)){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
                if(index==4)
                {
                    cam=scene.GetRootGameObjects().Single(g=>g.name=="PlayerRoot").GetComponentInChildren<Camera>();
                    oldTarget=cam.targetTexture;
                }
                else
                {
                    temp=new GameObject("ArchitectureEvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};cam=temp.AddComponent<Camera>();
                    cam.transform.position=positions[index-1];cam.transform.LookAt(targets[index-1]);cam.fieldOfView=index==1?55:60;
                    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.14f,.17f,.19f);cam.nearClipPlane=.05f;cam.farClipPlane=180;
                }
                if(index==2||index==3)
                {
                    var caption=new GameObject("CutawayCaption");caption.transform.SetParent(cam.transform,false);caption.transform.localPosition=new Vector3(-.97f,.53f,1);
                    var text=caption.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=40;text.characterSize=.01f;text.anchor=TextAnchor.UpperLeft;text.color=Color.white;text.text=index==2?"CUTAWAY - FLOOR 01 | ROOF AND CEILINGS HIDDEN":"CUTAWAY - FLOOR 02 | ROOF AND CEILINGS HIDDEN";
                    caption.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
                }
                rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);
                cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
                string path=HospitalGreyboxBuilder.AssetRoot+"Documentation/Validation/Prompt02_1/"+names[index-1];
                System.IO.File.WriteAllBytes(path,image.EncodeToPNG());return path;
            }
            finally
            {
                if(cam!=null)cam.targetTexture=oldTarget;RenderTexture.active=previous;
                foreach(var pair in hidden)if(pair.Key!=null)pair.Key.forceRenderingOff=pair.Value;
                if(rt!=null)RenderTexture.ReleaseTemporary(rt);if(image!=null)Object.DestroyImmediate(image);if(temp!=null)Object.DestroyImmediate(temp);
                if(!dirtyBefore&&scene.isDirty)Debug.LogWarning("Evidence capture unexpectedly dirtied scene; review before save.");
            }
        }
    }
}
