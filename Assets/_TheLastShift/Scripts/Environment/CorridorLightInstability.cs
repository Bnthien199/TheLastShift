using UnityEngine;
namespace TheLastShift.Environment
{
 // Presentation only. Observe authoritative resets instead of multiplying yesterday's result.
 [DisallowMultipleComponent,DefaultExecutionOrder(250)]
 public sealed class CorridorLightInstability : MonoBehaviour
 {
  [SerializeField] private Light[] fixtures=System.Array.Empty<Light>();
  private float[] steady,lastApplied;
  public int FixtureCount=>fixtures.Length;
  public static float SampleMultiplier(float seconds,int fixture)
  {
   float slow=Mathf.PerlinNoise(17.31f+fixture*19.71f,seconds*.17f);
   float drift=Mathf.PerlinNoise(5.7f+fixture*7.13f,seconds*.43f);
   float dip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.8f,slow));
   return Mathf.Clamp(1-.19f*dip-.03f*drift,.78f,1);
  }
  private void OnEnable(){steady=null;lastApplied=null;}
  public void TickAt(float seconds)
  {
   if(steady==null||steady.Length!=fixtures.Length)
   {steady=new float[fixtures.Length];lastApplied=new float[fixtures.Length];for(int i=0;i<fixtures.Length;i++)if(fixtures[i]!=null)steady[i]=lastApplied[i]=fixtures[i].intensity;}
   for(int i=0;i<fixtures.Length;i++)
   {
    var light=fixtures[i];if(light==null)continue;
    // Power transitions and horror restoration write a fresh configured value.
    if(Mathf.Abs(light.intensity-lastApplied[i])>.00001f)steady[i]=light.intensity;
    lastApplied[i]=steady[i]*SampleMultiplier(seconds,i);light.intensity=lastApplied[i];
   }
  }
  public void RestoreSteadyState()
  {if(steady==null)return;for(int i=0;i<fixtures.Length;i++)if(fixtures[i]!=null)fixtures[i].intensity=steady[i];steady=null;lastApplied=null;}
  private void LateUpdate(){TickAt(Time.unscaledTime);}
  private void OnDisable(){RestoreSteadyState();}
 }
}
