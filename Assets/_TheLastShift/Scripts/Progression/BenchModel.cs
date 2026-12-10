using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TheLastShift.UI;

namespace TheLastShift.Progression
{
    // A small inspection rig rendered only while the operator is using the bench.
    internal sealed class BenchModel
    {
        private readonly GameObject rig;
        private readonly Camera lens;
        private readonly RenderTexture surface;
        private readonly RawImage preview;
        private readonly List<Material> materials=new List<Material>();
        private readonly Transform cell, supply, output, lever, lamp;
        private readonly Material ready;
        private Material Finish(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color=color; materials.Add(material); return material;
        }
        private Transform Part(string name,PrimitiveType shape,Vector3 pos,Vector3 scale,Material mat,Transform parent=null)
        {
            var obj=GameObject.CreatePrimitive(shape); obj.name=name;
            obj.transform.SetParent(parent ? parent : rig.transform,false);
            obj.transform.localPosition=pos; obj.transform.localScale=scale;
            obj.GetComponent<Collider>().enabled=false;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            return obj.transform;
        }
        public BenchModel(Transform panel)
        {
            rig=new GameObject("ECHO 204 · inspection");
            rig.transform.position=new Vector3(600,0,600);
            var steel=Finish("687D79"); var black=Finish("293538"); var copper=Finish("BA804E");
            var red=Finish("A44C42"); ready=Finish("93D795");
            Part("Case",PrimitiveType.Cube,new Vector3(0,-.18f,0),new Vector3(3,.36f,1.55f),steel);
            Part("Battery cradle",PrimitiveType.Cube,new Vector3(-.66f,.03f,.24f),new Vector3(1.15f,.1f,.43f),black);
            Part("Positive contact",PrimitiveType.Cube,new Vector3(-.12f,.18f,.24f),new Vector3(.08f,.28f,.4f),copper);
            cell=new GameObject("AA").transform;cell.SetParent(rig.transform,false);
            Part("Jacket",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.27f,.43f,.27f),copper,cell).localRotation=Quaternion.Euler(0,0,90);
            Part("Positive terminal",PrimitiveType.Cylinder,new Vector3(.45f,0,0),new Vector3(.13f,.05f,.13f),steel,cell).localRotation=Quaternion.Euler(0,0,90);
            supply=Part("Supply jumper",PrimitiveType.Cube,new Vector3(.29f,.13f,.25f),new Vector3(.61f,.06f,.065f),red);
            output=Part("Return jumper",PrimitiveType.Cube,new Vector3(.03f,.13f,-.15f),new Vector3(1.15f,.06f,.065f),black);
            foreach(float x in new[]{-.54f,.0f,.58f})
                Part("Terminal",PrimitiveType.Cylinder,new Vector3(x,.1f,-.15f),new Vector3(.14f,.085f,.14f),copper);
            lever=Part("Toggle",PrimitiveType.Cube,new Vector3(.86f,.22f,.25f),new Vector3(.16f,.42f,.16f),black);
            lamp=Part("Polarized indicator",PrimitiveType.Sphere,new Vector3(1.18f,.12f,.22f),Vector3.one*.23f,red);
            Part("Access card",PrimitiveType.Cube,new Vector3(-1.08f,.06f,-.56f),new Vector3(.63f,.04f,.36f),steel);
            Part("Flashlight",PrimitiveType.Cylinder,new Vector3(.98f,.16f,-.53f),new Vector3(.2f,.26f,.2f),black).localRotation=Quaternion.Euler(0,0,90);
            Part("Flashlight head",PrimitiveType.Cylinder,new Vector3(.70f,.16f,-.53f),new Vector3(.28f,.09f,.28f),steel).localRotation=Quaternion.Euler(0,0,90);
            Part("Key bow",PrimitiveType.Cylinder,new Vector3(.0f,.07f,-.57f),new Vector3(.22f,.04f,.22f),copper);
            Part("Key blade",PrimitiveType.Cube,new Vector3(.20f,.07f,-.57f),new Vector3(.34f,.06f,.08f),copper);
            Part("USB cable",PrimitiveType.Cube,new Vector3(-.45f,.07f,-.45f),new Vector3(.42f,.05f,.045f),black);
            Part("USB plug",PrimitiveType.Cube,new Vector3(-.21f,.07f,-.45f),new Vector3(.13f,.08f,.12f),steel);
            lens=new GameObject("Inspection camera").AddComponent<Camera>();
            lens.transform.SetParent(rig.transform,false);lens.transform.localPosition=new Vector3(0,2.5f,-2.6f);
            lens.transform.LookAt(rig.transform);lens.orthographic=true;lens.orthographicSize=.94f;
            lens.nearClipPlane=.05f;lens.farClipPlane=6;lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new Color(.06f,.085f,.08f);
            var light=new GameObject("Bench lamp").AddComponent<Light>(); light.transform.SetParent(rig.transform,false);
            light.transform.localPosition=new Vector3(-1,2,-1);light.type=LightType.Point;light.range=5;light.intensity=4;
            surface=new RenderTexture(540,230,16);lens.targetTexture=surface;
            preview=EchoDossierLayout.Rect(panel,"Device",455,172,253,139).gameObject.AddComponent<RawImage>();
            preview.texture=surface;preview.raycastTarget=false;
        }
        public void Show(RepairCircuit state)
        {
            rig.SetActive(true); preview.enabled=true;
            lamp.GetComponent<Renderer>().sharedMaterial=materials[3];
            cell.localPosition=state.InSupplyBay?new Vector3(-.67f,.23f,.24f):new Vector3(-.76f,.19f,-.22f);
            cell.localRotation=Quaternion.Euler(0,state.PositiveAligned?0:180,0);
            supply.gameObject.SetActive(state.SupplyLead);output.gameObject.SetActive(state.ReturnLead);
            lever.localRotation=Quaternion.Euler(state.Closed?38:-38,0,0);
        }
        public void PreparePreview()
        {
            Show(new RepairCircuit());
            try
            {
                var previewRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = surface };
                if (RenderPipeline.SupportsRenderRequest(lens, previewRequest))
                    RenderPipeline.SubmitRenderRequest(lens, previewRequest);
            }
            finally
            {
                Hide();
            }
        }

        public void IndicateSuccess()=>lamp.GetComponent<Renderer>().sharedMaterial=ready;
        public void Hide()
        {
            if (rig != null) rig.SetActive(false);
            if (preview != null) preview.enabled = false;
        }
        public void Dispose()
        {
            Object.Destroy(rig); surface.Release(); Object.Destroy(surface);
            foreach(var material in materials) Object.Destroy(material);
        }
    }
}
