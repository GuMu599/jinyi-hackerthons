using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;

namespace JinYi.AnimLab
{
    /// <summary>
    /// 把一个 FBX 里的所有片段连续录成一条视频，每段之间用字幕标出片段名，方便挑动作。
    /// 队列格式（_pack.txt 第一行是输出名，其余每行 "fbx路径|片段名"）。
    /// </summary>
    public class PackVideoDirector : MonoBehaviour
    {
        public KeyVideoRecorder recorder;
        public string queueFile = "Captures/pack/_pack.txt";
        public string doneFile = "Captures/pack/_done.json";
        public string modelPath = "Assets/Prefabs/Soldier_Spear.prefab";
        public string controllerPath = "Assets/Animations/KeyControllers/_PackPlay.controller";
        public string placeholderClip = "Armature|Idle_Loop";

        Camera cam;
        GameObject current;

        IEnumerator Start()
        {
            Application.runInBackground = true;
            cam = Camera.main;
            if (recorder == null) recorder = FindObjectOfType<KeyVideoRecorder>();

            string path = Path.GetFullPath(queueFile);
            if (!File.Exists(path)) { Debug.LogError("[PackVideo] 缺队列 " + path); yield break; }
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 2) { Debug.LogError("[PackVideo] 队列为空"); yield break; }
            string outId = lines[0].Trim();

            GameObject model = LoadAsset(modelPath);
            if (model == null) { Debug.LogError("[PackVideo] 模型缺失"); yield break; }

            current = Instantiate(model);
            current.transform.position = Vector3.zero;
            current.transform.rotation = Quaternion.identity;
            Animator anim = current.GetComponentInChildren<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            KeyVideoCam follow = cam.GetComponent<KeyVideoCam>();
            if (follow != null) { follow.target = current.transform; follow.Snap(); }

            yield return new WaitForSeconds(0.5f);
            recorder.Begin(outId);

            AnimatorOverrideController ov = null;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split(new string[] { "@@" }, System.StringSplitOptions.None);
                if (parts.Length < 2) continue;
                AnimationClip clip = LoadClip(parts[0], parts[1]);
                if (clip == null) { Debug.LogWarning("[PackVideo] 缺片段 " + line); continue; }

                recorder.Phase(Clean(parts[1]));
                if (ov == null)
                {
                    ov = new AnimatorOverrideController(anim.runtimeAnimatorController);
                    anim.runtimeAnimatorController = ov;
                }
                ov[placeholderClip] = clip;
                anim.Play("Play", 0, 0f);
                anim.Update(0f);
                yield return new WaitForSeconds(Mathf.Clamp(clip.length, 0.6f, 3.0f));
            }

            recorder.End();
            File.WriteAllText(Path.GetFullPath(doneFile), "{\"ok\":true,\"clips\":" + (lines.Length - 1) + "}");
            Debug.Log("[PackVideo] 完成 " + outId + " frames=" + recorder.FrameCount);
            yield return new WaitForSeconds(0.3f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        static string Clean(string name)
        {
            return name.Replace("Armature|", "").Replace("__preview__", "");
        }

        static GameObject LoadAsset(string p)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
#else
            return null;
#endif
        }

        static AnimationClip LoadClip(string fbx, string clipName)
        {
#if UNITY_EDITOR
            foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var c = a as AnimationClip;
                if (c != null && c.name == clipName) return c;
            }
#endif
            return null;
        }
    }
}
