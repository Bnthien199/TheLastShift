using System;
using System.Collections.Generic;
using UnityEngine;
namespace TheLastShift.Audio
{
 public static class AudioPreferences
 {
  public const string Prefix="TLS.Audio.";
  public static float Master {get;private set;}=1;
  public static float Ambience {get;private set;}=1;
  public static float SFX {get;private set;}=1;
  public static event Action Changed;
  static readonly Dictionary<AudioSource,float> baseVolumes=new Dictionary<AudioSource,float>();
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){Changed=null;baseVolumes.Clear();}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] public static void Load()
  {Master=Read("Master");Ambience=Read("Ambience");SFX=Read("SFX");if(Application.isPlaying)AudioListener.volume=Master;Changed?.Invoke();}
  static float Read(string name){float v=PlayerPrefs.GetFloat(Prefix+name,1);return float.IsNaN(v)||float.IsInfinity(v)||v<0||v>1?1:v;}
  public static void Set(float master,float ambience,float sfx)
  {
   Master=Safe(master);Ambience=Safe(ambience);SFX=Safe(sfx);
   PlayerPrefs.SetFloat(Prefix+"Master",Master);PlayerPrefs.SetFloat(Prefix+"Ambience",Ambience);PlayerPrefs.SetFloat(Prefix+"SFX",SFX);PlayerPrefs.Save();
   if(Application.isPlaying)AudioListener.volume=Master;Changed?.Invoke();
  }
  static float Safe(float v)=>float.IsNaN(v)||float.IsInfinity(v)?1:Mathf.Clamp01(v);
  public static void ApplySFX(AudioSource source)
  {if(source==null)return;float baseline;if(!baseVolumes.TryGetValue(source,out baseline)){baseline=source.volume;baseVolumes[source]=baseline;}source.volume=Mathf.Clamp01(baseline*SFX);}
  public static void Prune(){var dead=new List<AudioSource>();foreach(var item in baseVolumes)if(item.Key==null)dead.Add(item.Key);foreach(var item in dead)baseVolumes.Remove(item);}
 }
}
