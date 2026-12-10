using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.AI;
using TheLastShift.Player;
using TheLastShift.UI;
using TheLastShift.Environment;
using TheLastShift.Progression;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class Survival013Tests
    {
        internal static IEnumerator Sample(string scenario,int maximum,Action motion=null,Func<bool> finished=null)
        {
            var frames=new List<double>(maximum);
            long peakGc=0;bool valid;
            using(var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame"))
            {
                double prev=Time.realtimeSinceStartupAsDouble;
                do
                {
                    motion?.Invoke();
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    frames.Add(1000*(now-prev));prev=now;
                    if(gc.Valid)peakGc=Math.Max(peakGc,gc.LastValue);
                }while(frames.Count<maximum && !(finished?.Invoke()??false));
                valid=gc.Valid;
            }
            frames.Sort();double sum=0,tail=0;int worst=Math.Max(1,(int)Math.Ceiling(frames.Count*.01));
            for(int i=0;i<frames.Count;i++){sum+=frames[i];if(i>=frames.Count-worst)tail+=frames[i];}
            Debug.Log(FormattableString.Invariant($"SURVIVAL013 {scenario} n={frames.Count} fps={1000*frames.Count/sum:F1} low1={1000*worst/tail:F1} meanMs={sum/frames.Count:F2} maxMs={frames[frames.Count-1]:F2} gcValid={valid} peakGC={peakGc}"));
        }
        private static T Find<T>() where T:Object => Object.FindFirstObjectByType<T>();
        private CharacterController player;
        private void Place(Vector3 point)
        {
            player.enabled=false;player.transform.position=point;player.enabled=true;Physics.SyncTransforms();
        }
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale=1;yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            player=Find<FirstPersonController>().GetComponent<CharacterController>();
        }
        [UnityTest] public IEnumerator WatcherPatrolChaseCatchAndRestart()
        {
            var watcher=Find<WatcherAI>();var ui=Find<UIStateManager>();var old=Find<GameProgressionManager>().Missions.RunId;
            Assert.That(watcher.TryActivate(),Is.True);
            Vector3 initial=watcher.transform.position;
            yield return Sample("patrol",140);
            Assert.That(watcher.State,Is.EqualTo(WatcherState.Patrol));
            Assert.That(watcher.DestinationRequests,Is.Positive);
            Assert.That(Vector3.Distance(initial,watcher.transform.position),Is.GreaterThan(.005f));
            Place(new Vector3(-3,4.03f,0));
            Assert.That(watcher.GetComponent<NavMeshAgent>().Warp(new Vector3(-9,4.013f,0)),Is.True);
            watcher.transform.rotation=Quaternion.Euler(0,90,0);
            double end=Time.realtimeSinceStartupAsDouble+12;
            while(watcher.State!=WatcherState.Chase && Time.realtimeSinceStartupAsDouble<end) yield return null;
            Assert.That(watcher.State,Is.EqualTo(WatcherState.Chase));
            yield return Sample("chase",360,null,()=>watcher.State==WatcherState.Caught);
            while(watcher.State!=WatcherState.Caught && Time.realtimeSinceStartupAsDouble<end)yield return null;
            Assert.That(ui.State,Is.EqualTo(UIState.GameOver));
            Find<WatcherGameOverView>().RetryFromBeginning();yield return null;
            while(watcher && Time.realtimeSinceStartupAsDouble<end+12)yield return null;
            yield return null;
            Assert.That(Find<WatcherAI>().State,Is.EqualTo(WatcherState.Dormant));
            Assert.That(Find<Subject017Encounter>().RevealCount,Is.Zero);
            Assert.That(Find<GameProgressionManager>().Missions.RunId,Is.Not.EqualTo(old));
            Assert.That(Find<GameProgressionManager>().Missions.LearningActions,Is.Empty);
            for(int i=0;i<3;i++)Assert.That(Find<HospitalHorrorEvents>().HasFired(i),Is.False);
        }
        [UnityTest] public IEnumerator UpperStairsEarlyRevealAndPause()
        {
            var subject=Find<Subject017Encounter>();var ui=Find<UIStateManager>();
            Find<FirstPersonController>().SetGameplayInputEnabled(false);
            Place(new Vector3(5,6.04f,-12.5f));yield return null;
            yield return Sample("stairs23",2000,()=>player.Move((Vector3.forward*3+Vector3.down*2)*Time.deltaTime),
                ()=>player.transform.position.y>7.95f);
            Assert.That(player.transform.position.y,Is.GreaterThan(7.95f));
            Place(new Vector3(10.5f,8.03f,2.8f));yield return null;yield return null;
            Assert.That(subject.State,Is.EqualTo(Subject017State.Dormant));
            yield return Sample("entry303",300,()=>player.Move((Vector3.forward*2+Vector3.down*2)*Time.deltaTime),()=>subject.RevealCount>0);
            Assert.That(subject.RevealCount,Is.EqualTo(1));Assert.That(subject.State,Is.EqualTo(Subject017State.Reveal));
            yield return Sample("reveal",100);
            Assert.That(ui.TryPause(),Is.True);var age=subject.StateAge;
            Assert.That(Find<WatcherGameOverView>().TryPresentCaught(GameOverCause.Subject017),Is.False);
            Assert.That(ui.OpenPauseSettings(),Is.True);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(subject.StateAge,Is.EqualTo(age));
            Assert.That(ui.ClosePauseSettings() && ui.Resume(),Is.True);
            yield return null;yield return null;
            Assert.That(subject.RevealCount,Is.EqualTo(1));Assert.That(subject.StateAge,Is.GreaterThan(age));
        }
    }
}