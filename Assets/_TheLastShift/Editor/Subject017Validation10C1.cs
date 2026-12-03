using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TheLastShift.Presentation;

namespace TheLastShift.EditorTools
{
    public static class Subject017Validation10C1
    {
        static EditorApplication.CallbackFunction tick;
        static int oldCapture, frame, lastFrame;
        static bool oldBackground;
        static string folder;
        static Subject017PreviewDriver driver;
        static readonly List<string> rows = new List<string>();
        static TextMesh caption;
        static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
        public static void StartCapture(string frameDirectory)
        {
            if (!EditorApplication.isPlaying || tick != null) throw new Exception("Start one native PlayMode capture at a time");
            driver = UnityEngine.Object.FindAnyObjectByType<Subject017PreviewDriver>(); if (driver == null) throw new Exception("Isolated preview is required");
            folder = frameDirectory; Directory.CreateDirectory(folder); frame = 0; lastFrame = -1;
            oldCapture = Time.captureFramerate; oldBackground = Application.runInBackground; Time.captureFramerate = 24; Application.runInBackground = true;
            driver.autoCycle = false; driver.showControls = false; driver.actor.transform.position = Vector3.zero; driver.SetState("Idle", true);
            var g = new GameObject("CaptureLabel"); g.transform.SetParent(driver.previewCamera.transform, false); g.transform.localPosition = new Vector3(-.65f, .33f, 1);
            caption = g.AddComponent<TextMesh>(); caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); caption.fontSize = 40; caption.characterSize = .0036f; caption.anchor = TextAnchor.UpperLeft; caption.color = Color.white;
            g.GetComponent<Renderer>().sharedMaterial = caption.font.material;
            rows.Clear(); rows.Add("Frame,NativeFrame,Time,State,StateTime,RootZ,LeftWristY,RightWristY,LeftAnkleY,RightAnkleY");
            tick = Tick; EditorApplication.update += tick; EditorApplication.QueuePlayerLoopUpdate();
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || driver == null) { Finish("Interrupted"); return; }
            if (Time.frameCount == lastFrame) { EditorApplication.QueuePlayerLoopUpdate(); return; } lastFrame = Time.frameCount;
            try
            {
                int state = frame / 108;
                if (state >= 6) { Finish("Complete"); return; }
                if (frame > 0 && frame % 108 == 0) driver.SetState(Subject017PreviewDriver.States[state]);
                caption.text = "SUBJECT 017 / " + driver.CurrentState + "\nNATIVE UNITY PLAYMODE / ISOLATED PREVIEW\nLesser Cyclops Variant Rig / DM-913 / CC BY 4.0";
                caption.font.RequestCharactersInTexture(caption.text, 40);
                Subject017Authoring10C1.Capture(driver.previewCamera, Path.Combine(folder, frame.ToString("D4") + ".png"), 960, 540);
                var bones = driver.actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Func<string, string> y = name => bones.Single(b => b.name == name).position.y.ToString("R", C);
                rows.Add(frame + "," + Time.frameCount + "," + Time.time.ToString("R", C) + "," + driver.CurrentState + "," + driver.StateTime.ToString("R", C) + "," + driver.actor.transform.position.z.ToString("R", C) + "," + y("Hand.L_90") + "," + y("Hand.R_69") + "," + y("Foot.L_93") + "," + y("Foot.R_96"));
                if (frame % 108 == 48) Subject017Authoring10C1.Capture(driver.previewCamera, Subject017Authoring10C1.E + "Native_" + driver.CurrentState + ".png", 1920, 1080);
                frame++; if (frame % 24 == 0) File.WriteAllText(Subject017Authoring10C1.E + "CaptureProgress.txt", frame + "/648 frames");
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch (Exception e) { Finish("ERROR " + e); }
        }
        static void Finish(string result)
        {
            if (tick != null) EditorApplication.update -= tick; tick = null;
            Time.captureFramerate = oldCapture; Application.runInBackground = oldBackground;
            if (driver != null) driver.showControls = true;
            if (caption != null) UnityEngine.Object.DestroyImmediate(caption.gameObject);
            File.WriteAllLines(Subject017Authoring10C1.E + "NativeCaptureSamples.csv", rows);
            File.WriteAllText(Subject017Authoring10C1.E + "CaptureResult.txt", result + "; frames=" + frame + "; output 960x540 at 24 FPS using Time.captureFramerate; native PlayerLoop/Animator; NOT a realtime FPS benchmark; no audio.");
        }
    }
}
