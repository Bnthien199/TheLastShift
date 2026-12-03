using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace TheLastShift.Tests
{
 public sealed class AudioAcquisition08A1EditTests
 {
  const string Root="Assets/_TheLastShift/";
  [Test] public void ManifestMatchesEveryImportedFileAndVerifiedChecksum()
  {
   var rows=File.ReadAllLines(Root+"Documentation/AudioAssetManifest.csv").Skip(1).Where(s=>!string.IsNullOrWhiteSpace(s)).ToArray();
   Assert.That(rows.Length,Is.EqualTo(20));
   var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{Root+"Audio"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
   Assert.That(paths.Length,Is.EqualTo(20));
   foreach(var row in rows){var parts=row.Split(',');string path=parts[0];Assert.That(paths,Does.Contain(path));Assert.That(row,Does.Contain("CC0 1.0 Universal"));Assert.That(row,Does.Contain("VERIFIED"));using(var sha=SHA256.Create()){var hash=System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();Assert.That(hash,Is.EqualTo(parts.Last()));}}
  }
  [Test] public void LibraryReferencesAllTwentyAuthorizedClipsWithoutMissingSlots()
  {
   var asset=AssetDatabase.LoadMainAssetAtPath(Root+"Resources/HospitalAudioLibrary.asset");Assert.That(asset,Is.Not.Null);
   var so=new SerializedObject(asset);var iterator=so.GetIterator();var clips=new System.Collections.Generic.HashSet<AudioClip>();
   while(iterator.NextVisible(true))if(iterator.propertyType==SerializedPropertyType.ObjectReference && iterator.type.Contains("AudioClip")){Assert.That(iterator.objectReferenceValue,Is.Not.Null,iterator.propertyPath);clips.Add((AudioClip)iterator.objectReferenceValue);}
   Assert.That(clips.Count,Is.EqualTo(20));
  }
  [Test] public void ImportedAudioHasUsableMetadataAndShortContactFootfalls()
  {
   foreach(var guid in AssetDatabase.FindAssets("t:AudioClip",new[]{Root+"Audio"}))
   {
    string path=AssetDatabase.GUIDToAssetPath(guid);var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);Assert.That(clip.samples,Is.GreaterThan(0),path);Assert.That(clip.frequency,Is.InRange(22050,96000));Assert.That(clip.channels,Is.InRange(1,2));
    if(path.Contains("ConcreteStep")){Assert.That(clip.length,Is.LessThan(.16f));Assert.That(clip.channels,Is.EqualTo(1));}
    var settings=((AudioImporter)AssetImporter.GetAtPath(path)).defaultSampleSettings;
    Assert.That(settings.loadType,Is.EqualTo(path.Contains("PsychologicalDrone")?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad));
   }
  }
 }
}

