using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
namespace TheLastShift.Editor
{
 // Explicit QA utility only. Never auto-runs or changes gameplay; temporary sizes are removable.
 public static class Prompt07B2QA
 {
  const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.FlattenHierarchy;
  const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  static object Group(){var t=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizes");var sizes=t.GetProperty("instance",Static).GetValue(null);var m=t.GetMethod("GetGroup");return m.Invoke(sizes,new[]{Enum.Parse(m.GetParameters()[0].ParameterType,"Standalone")});}
  public static void SetResolution(int width,int height)
  {
   var group=Group();var gt=group.GetType();var get=gt.GetMethod("GetGameViewSize");int count=(int)gt.GetMethod("GetTotalCount").Invoke(group,null),index=-1;
   for(int i=0;i<count;i++){var size=get.Invoke(group,new object[]{i});var st=size.GetType();if((int)st.GetProperty("width").GetValue(size)==width&&(int)st.GetProperty("height").GetValue(size)==height){index=i;break;}}
   if(index<0){var t=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSize");var c=t.GetConstructors(Instance).First(x=>x.GetParameters().Length==4);var v=c.Invoke(new object[]{Enum.Parse(c.GetParameters()[0].ParameterType,"FixedResolution"),width,height,"TLS07B2 QA "+width+"x"+height});gt.GetMethod("AddCustomSize").Invoke(group,new[]{v});index=count;}
   var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));var property=view.GetType().GetProperty("selectedSizeIndex",Instance);
   if(!SessionState.GetBool("TLS07B2.SizeSaved",false)){SessionState.SetInt("TLS07B2.OldSize",(int)property.GetValue(view));SessionState.SetBool("TLS07B2.SizeSaved",true);}
   property.SetValue(view,index);view.Focus();view.Repaint();EditorApplication.QueuePlayerLoopUpdate();
  }
  public static void RestoreResolution()
  {
   if(!SessionState.GetBool("TLS07B2.SizeSaved",false))return;var group=Group();var gt=group.GetType();int total=(int)gt.GetMethod("GetTotalCount").Invoke(group,null),builtin=(int)gt.GetMethod("GetBuiltinCount").Invoke(group,null);
   for(int i=total-1;i>=builtin;i--){var size=gt.GetMethod("GetGameViewSize").Invoke(group,new object[]{i});string text=(string)size.GetType().GetProperty("baseText",Instance).GetValue(size);if(text!=null&&text.StartsWith("TLS07B2 QA"))gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{i});}
   var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.GetType().GetProperty("selectedSizeIndex",Instance).SetValue(view,SessionState.GetInt("TLS07B2.OldSize",0));SessionState.EraseBool("TLS07B2.SizeSaved");
  }
  public static string ValidateLayout()
  {
   Canvas.ForceUpdateCanvases();var issues=new List<string>();var corners=new Vector3[4];int texts=0,buttons=0;
   foreach(var t in UnityEngine.Object.FindObjectsByType<Text>())
   {
    if(!t.gameObject.activeInHierarchy||string.IsNullOrEmpty(t.text)||t.name=="DocumentContent")continue;texts++;t.rectTransform.GetWorldCorners(corners);
    foreach(var p in corners)if(p.x<-.5f||p.y<-.5f||p.x>Screen.width+.5f||p.y>Screen.height+.5f){issues.Add("outside screen "+t.name);break;}
    if(t.verticalOverflow==VerticalWrapMode.Truncate&&t.preferredHeight>t.rectTransform.rect.height+1)issues.Add("vertical overflow "+t.name+" need="+t.preferredHeight+" have="+t.rectTransform.rect.height);
   }
   foreach(var b in UnityEngine.Object.FindObjectsByType<Button>()){if(!b.gameObject.activeInHierarchy||!b.interactable)continue;buttons++;b.GetComponent<RectTransform>().GetWorldCorners(corners);if(Vector3.Distance(corners[0],corners[1])<32)issues.Add("small target "+b.name);}
   return "Resolution="+Screen.width+"x"+Screen.height+" texts="+texts+" buttons="+buttons+" issues="+issues.Count+" "+string.Join("; ",issues);
  }
 }
}
