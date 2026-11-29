using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JinYi.AnimLab.EditorTools
{
    /// <summary>把一套素材包里所有动作连续录成一条视频，用于挑动作。</summary>
    public static class PackVideoRun
    {
        const string Ual1Path = "Assets/Models/Animations/UAL1_Standard.fbx";
        const string Ual2Path = "Assets/Models/Animations/UAL2_Standard.fbx";
        const string PackCtrl = "Assets/Animations/KeyControllers/_PackPlay.controller";

        [MenuItem("AnimLab/4a · 录 UAL1 全部动作（挑片段用）", false, 4)]
        public static void RunUal1() { RunPack(Ual1Path, "UAL1_全部动作"); }

        [MenuItem("AnimLab/4b · 录 UAL2 全部动作（挑片段用）", false, 5)]
        public static void RunUal2() { RunPack(Ual2Path, "UAL2_全部动作"); }

        static void RunPack(string fbx, string outId)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[PackVideo] 已在 Play 模式"); return; }

            BuildPackController();
            var clips = CollectClips(fbx);
            if (clips.Count == 0) { Debug.LogError("[PackVideo] " + fbx + " 没有可用片段"); return; }

            string dir = Path.GetFullPath("Captures/pack");
            Directory.CreateDirectory(dir);
            var lines = new List<string>();
            lines.Add(outId);
            foreach (var c in clips) lines.Add(fbx + "@@" + c);
            File.WriteAllLines(Path.Combine(dir, "_pack.txt"), lines);

            string done = Path.Combine(dir, "_done.json");
            if (File.Exists(done)) File.Delete(done);

            BuildStage();
            Debug.Log("[PackVideo] " + outId + " clips=" + clips.Count + " 开始录制");
            EditorApplication.isPlaying = true;
        }

        static void BuildPackController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PackCtrl) != null) return;
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PackCtrl);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState st = sm.AddState("Play");
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(Ual1Path))
            {
                var c = a as AnimationClip;
                if (c != null && c.name == "Armature|Idle_Loop") { st.motion = c; break; }
            }
            sm.defaultState = st;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
        }

        static List<string> CollectClips(string fbx)
        {
            var list = new List<string>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var c = a as AnimationClip;
                if (c == null) continue;
                if (c.name.StartsWith("__preview__")) continue;
                string shortName = c.name.Replace("Armature|", "");
                if (shortName == "A_TPose") continue;
                list.Add(c.name);
            }
            list.Sort();
            return list;
        }

        static void BuildStage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.82f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<KeyVideoCam>();

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = KeyVideoRun.CheckerMaterial();

            GameObject sun = new GameObject("Sun");
            Light l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.95f, 0.88f);
            l.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -34f, 0f);

            GameObject rim = new GameObject("Rim");
            Light r = rim.AddComponent<Light>();
            r.type = LightType.Directional;
            r.intensity = 0.55f;
            r.color = new Color(0.65f, 0.75f, 0.95f);
            rim.transform.rotation = Quaternion.Euler(12f, 150f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.54f);

            GameObject rig = new GameObject("PackVideo_Rig");
            KeyVideoRecorder rec = rig.AddComponent<KeyVideoRecorder>();
            rec.captureCamera = cam;
            rec.outputRoot = "Captures/pack";
            PackVideoDirector dir = rig.AddComponent<PackVideoDirector>();
            dir.recorder = rec;
        }
    }
}
