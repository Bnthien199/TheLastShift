using NUnit.Framework;
using UnityEngine;
using TheLastShift.Audio;
namespace TheLastShift.Tests
{
 public sealed class AudioPreferences08C1EditTests
 {
  [TestCase(-1f)][TestCase(2f)][TestCase(float.NaN)][TestCase(float.PositiveInfinity)]
  public void InvalidStoredVolumeFallsBackToDefault(float invalid)
  {
   const string key=AudioPreferences.Prefix+"Master";bool had=PlayerPrefs.HasKey(key);float old=PlayerPrefs.GetFloat(key,1);
   try{PlayerPrefs.SetFloat(key,invalid);AudioPreferences.Load();Assert.That(AudioPreferences.Master,Is.EqualTo(1));}
   finally{if(had)PlayerPrefs.SetFloat(key,old);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();AudioPreferences.Load();}
  }
  [Test]public void MissingSavedSettingUsesFullApprovedMix()
  {
   const string key=AudioPreferences.Prefix+"Ambience";bool had=PlayerPrefs.HasKey(key);float old=PlayerPrefs.GetFloat(key,1);
   try{PlayerPrefs.DeleteKey(key);AudioPreferences.Load();Assert.That(AudioPreferences.Ambience,Is.EqualTo(1));}
   finally{if(had)PlayerPrefs.SetFloat(key,old);PlayerPrefs.Save();AudioPreferences.Load();}
  }
 }
}
