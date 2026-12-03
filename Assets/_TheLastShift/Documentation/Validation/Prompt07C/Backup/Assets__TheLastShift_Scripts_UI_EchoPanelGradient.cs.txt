using UnityEngine;
using UnityEngine.UI;
namespace TheLastShift.UI
{
 [DisallowMultipleComponent]
 public sealed class EchoPanelGradient : BaseMeshEffect
 {
  private readonly UIVertex[] edge=new UIVertex[4];
  public override void ModifyMesh(VertexHelper helper)
  {
   if(!IsActive())return;var r=graphic.rectTransform.rect;UIVertex v=default;
   for(int i=0;i<helper.currentVertCount;i++){helper.PopulateUIVertex(ref v,i);float t=Mathf.InverseLerp(r.yMin,r.yMax,v.position.y);float s=Mathf.Lerp(.8f,1.13f,t);Color c=v.color;c.r*=s;c.g*=s;c.b*=s;v.color=c;helper.SetUIVertex(v,i);}
   Border(helper,r.xMin,r.yMin,r.xMax,r.yMin+1);Border(helper,r.xMin,r.yMax-1,r.xMax,r.yMax);Border(helper,r.xMin,r.yMin,r.xMin+1,r.yMax);Border(helper,r.xMax-1,r.yMin,r.xMax,r.yMax);
  }
  private void Border(VertexHelper helper,float x0,float y0,float x1,float y1)
  {
   for(int i=0;i<4;i++){edge[i]=UIVertex.simpleVert;edge[i].color=new Color(.47f,.77f,.85f,.35f);}
   edge[0].position=new Vector3(x0,y0);edge[1].position=new Vector3(x0,y1);edge[2].position=new Vector3(x1,y1);edge[3].position=new Vector3(x1,y0);helper.AddUIVertexQuad(edge);
  }
 }
}
