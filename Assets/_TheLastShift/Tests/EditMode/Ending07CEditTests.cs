using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using TheLastShift.UI;
namespace TheLastShift.Tests
{
 public sealed class Ending07CEditTests
 {
  const string R="Assets/_TheLastShift/";
  [Test]public void CreditsHaveThreeVerifiedMembersAndPreserveAttribution()
  {
   var asset=Resources.Load<TextAsset>("EndingCredits");
   Assert.That(asset,Is.Not.Null);
   var data=JsonUtility.FromJson<EndingCreditsData>(asset.text);
   Assert.That(data.members,Is.EqualTo(new[]{"Cù Đức Khoa","Bùi Ngọc Thiện","Vũ Xuân Trường"}));
   Assert.That(data.BuildText(),Does.Contain("GAME DEVELOPMENT  /  UNITY · C#").And.Contain("ENVIRONMENT · UI  /  TESTING")
    .And.Contain("Lesser Cyclops Variant Rig — DM-913 — CC BY 4.0 (adapted)")
    .And.Contain("https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0")
    .And.Contain("https://creativecommons.org/licenses/by/4.0/").And.Contain("Chưa tích hợp")
    .And.Not.Contain("[ĐIỀN TÊN NHÓM]"));
  }
  [TestCase(null)][TestCase("")][TestCase("[ĐIỀN TÊN NHÓM]")]
  public void CreditsRemainReadableWithMissingTeamOrMembers(string team)
  {
   var data=new EndingCreditsData{team=team,members=null};
   Assert.That(data.BuildText(),Does.Contain("THÀNH VIÊN NHÓM").And.Contain("ĐIỀN THÀNH VIÊN").And.Not.Contain("[ĐIỀN TÊN NHÓM]"));
  }
  [Test]public void AllAcceptedBaselineTestSourcesRemainByteIdentical(){foreach(string p in Directory.GetFiles(R+"Tests","*.cs",SearchOption.AllDirectories)){string b=R+"Documentation/Validation/Prompt07C/Backup/"+p.Replace('/','_').Replace('\\','_')+".txt";if(new[]{"HospitalPresentationTests.cs","ContactAndUI07B2Tests.cs"}.Contains(System.IO.Path.GetFileName(p)))b=R+"Documentation/Validation/Prompt08C1/AcceptedTests/"+System.IO.Path.GetFileName(p)+".txt";if(File.Exists(b))Assert.That(File.ReadAllBytes(p),Is.EqualTo(File.ReadAllBytes(b)),p);}}
  [Test]public void ProtectedWorldAndRuntimeSourcesRemainAtAcceptedBaseline()
  {
   const string backup = R + "Documentation/Validation/Prompt07C/Backup/";
   var current = Directory.GetFiles(R + "Scripts", "*.cs", SearchOption.AllDirectories)
       .ToDictionary(path => path.Replace(Path.DirectorySeparatorChar, '_').Replace(Path.AltDirectorySeparatorChar, '_') + ".txt");
   var archived = Directory.GetFiles(backup, "Assets__TheLastShift_Scripts_*.cs.txt");
   Assert.That(archived.Length, Is.EqualTo(39), "07C runtime source inventory");
   foreach (var snapshot in archived)
   {
    string key = Path.GetFileName(snapshot);
    Assert.That(current.ContainsKey(key), Is.True, key);
    string path = current[key];
    string name = Path.GetFileName(path);
    if (name == "LevelCompletionView.cs" || name == "EchoEndingSequence.cs") continue;
    string expected = new[]{"UIStateManager.cs","HospitalHorrorEvents.cs","EnvironmentAudioController.cs","WatcherAudioController.cs"}.Contains(name)
        ? R + "Documentation/Validation/Prompt08C1/AcceptedRuntime/" + name + ".txt" : snapshot;
    Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes(expected)), path);
   }
   foreach(string p in new[]{"Scenes/HospitalLevel.unity","Scenes/MainMenu.unity","Prefabs/Enemies/TheWatcher.prefab","Settings/Navigation/WatcherFloor02.asset"})Assert.That(File.ReadAllBytes(R+p),Is.EqualTo(File.ReadAllBytes(R+"Documentation/Validation/Prompt07C/Backup/"+(R+p).Replace('/','_')+".txt")),p);}
  [Test]public void CompletionRetainsTheOnlyProgressionSubscription(){string source=File.ReadAllText(R+"Scripts/UI/LevelCompletionView.cs");Assert.That(source,Does.Contain("ExitReadyChanged+=OnExitReady").And.Contain("progression.ExitReady").And.Contain("Sequence.Begin()"));Assert.That(File.ReadAllText(R+"Scripts/UI/EchoEndingSequence.cs"),Does.Not.Contain("ExitReadyChanged+="));Assert.That(EchoEndingSequence.Duration,Is.InRange(60,90));}
 }
}
