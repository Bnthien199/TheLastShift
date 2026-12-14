using UnityEngine;
using TheLastShift.Audio;
namespace TheLastShift.AI
{
 // Steps/movement texture only. EnvironmentAudioController retains Alert/Chase-start/GameOver ownership.
 [DisallowMultipleComponent,DefaultExecutionOrder(110)]
 public sealed class WatcherAudioController : MonoBehaviour
 {
  [SerializeField] private WatcherVisualAnimator visual;
  [SerializeField] private WatcherContactAnimator contact;
  [SerializeField] private AudioSource movementSource;
  [SerializeField] private AudioClip[] footsteps=System.Array.Empty<AudioClip>();
  [SerializeField] private AudioClip patrolTexture,chaseTexture,searchTexture;
  // Bước chân nặng + tiếng thở phải nghe rõ từ xa để người chơi kịp phản ứng (trước đây 0.55 / 13 m gần như không nghe thấy).
  public const float SourceVolume=.9f, MinDistance=3f, MaxDistance=22f, StepGain=1f;
  private float nextStep;private int variant;private bool subscribed;
  private WatcherState current=(WatcherState)(-1);
  public int PlayedFootsteps {get;private set;}
  public int RequestedFootsteps {get;private set;}
  private void OnEnable(){AudioPreferences.Changed+=ConfigureSource;nextStep=0;variant=0;PlayedFootsteps=RequestedFootsteps=0;current=(WatcherState)(-1);if(!subscribed){if(contact!=null){contact.Footfall+=OnFootfall;subscribed=true;}else if(visual!=null){visual.Footfall+=OnFootfall;subscribed=true;}}ConfigureSource();}
  public void ConfigureSource()
  {if(movementSource==null)return;movementSource.playOnAwake=false;movementSource.spatialBlend=1;movementSource.dopplerLevel=0;movementSource.rolloffMode=AudioRolloffMode.Logarithmic;movementSource.minDistance=MinDistance;movementSource.maxDistance=MaxDistance;movementSource.volume=SourceVolume*AudioPreferences.SFX;}
  public bool TryPlayFootstep(float time)
  {
   RequestedFootsteps++;
   if(!Application.isPlaying||movementSource==null||!movementSource.isActiveAndEnabled||time<nextStep||footsteps.Length==0)return false;
   var clip=footsteps[variant%footsteps.Length];variant++;if(clip==null)return false;
   // Clip bước chân nặng dài ~0,4 s; cho phép chồng tiếng để khi rượt đuổi không bị mất nhịp.
   movementSource.PlayOneShot(clip,StepGain);nextStep=time+Mathf.Clamp(clip.length*.5f,.16f,.3f);PlayedFootsteps++;return true;
  }
  private void OnFootfall(int foot,float speed){if(speed>.05f)TryPlayFootstep(Time.unscaledTime);}
  public void ApplyVisualState(WatcherState state)
  {
   if(current==state)return;current=state;if(movementSource==null)return;
   var clip=state==WatcherState.Patrol?patrolTexture:state==WatcherState.Chase?chaseTexture:state==WatcherState.Search?searchTexture:null;
   movementSource.Stop();movementSource.clip=clip;movementSource.loop=clip!=null;
   if(clip!=null&&Application.isPlaying)movementSource.Play();
  }
  private void Update(){if(contact!=null)ApplyVisualState(contact.CurrentState);else if(visual!=null)ApplyVisualState(visual.CurrentState);}
  private void OnDisable(){AudioPreferences.Changed-=ConfigureSource;if(subscribed){if(contact!=null)contact.Footfall-=OnFootfall;else if(visual!=null)visual.Footfall-=OnFootfall;}subscribed=false;if(movementSource!=null)movementSource.Stop();}
 }
}

