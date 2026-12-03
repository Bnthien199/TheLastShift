#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TheLastShift.UI;
namespace TheLastShift.Tests
{
    public class PhaseSettingsTests
    {
        [Test]
        public void SliderChangesSavedLookMultiplierAndRestoresSelection()
        {
            const string key="TLS.Display.Sensitivity";
            bool existed=PlayerPrefs.HasKey(key);
            float saved=PlayerPrefs.GetFloat(key,1);
            var parent=new GameObject("SettingsFixture",typeof(RectTransform));
            try {
                var panel=new AudioSettingsPanel(parent.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),()=>{});
                panel.Show();
                panel.Root.transform.Find("SettingsPage").GetComponent<Button>().onClick.Invoke();
                var slider=panel.Root.transform.Find("MouseSensitivity").GetComponent<Slider>();
                slider.value=.5f;
                Assert.AreEqual(.5f,DisplayPreferences.Sensitivity);
                slider.value=1.75f;
                Assert.AreEqual(1.75f,PlayerPrefs.GetFloat(key));
                panel.Show();
                panel.Root.transform.Find("SettingsPage").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(1.75f,slider.value);
            }
            finally {
                Object.DestroyImmediate(parent);
                DisplayPreferences.SetSensitivity(saved);
                if(!existed)PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
#endif
