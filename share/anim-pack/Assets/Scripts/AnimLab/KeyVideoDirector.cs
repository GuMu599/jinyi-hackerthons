using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JinYi.AnimLab
{
    /// <summary>
    /// 逐个 prefab 录一段视频：读 Captures/keys/_queue.txt 里的 id，依次实例化、跟拍、录制。
    /// 相机挂在角色的子节点上，所以走/跑也不会跑出画面。
    /// </summary>
    public class KeyVideoDirector : MonoBehaviour
    {
        public KeyVideoRecorder recorder;
        public string queueFile = "Captures/keys/_queue.txt";
        public string doneFile = "Captures/keys/_done.json";

        Camera cam;
        GameObject current;

        IEnumerator Start()
        {
            Application.runInBackground = true;
            cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[KeyVideo] 没有 Main Camera");
                yield break;
            }
            if (recorder == null) recorder = FindObjectOfType<KeyVideoRecorder>();

            string queuePath = Path.GetFullPath(queueFile);
            if (!File.Exists(queuePath))
            {
                Debug.LogError("[KeyVideo] 队列文件不存在: " + queuePath);
                yield break;
            }
            string[] ids = File.ReadAllLines(queuePath);
            yield return new WaitForSeconds(0.4f);

            int done = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i].Trim();
                if (id.Length == 0) continue;
                string prefabPath = "Assets/AnimLab/Keys/" + id + ".prefab";
                GameObject prefab = UnityEditorAsset(prefabPath);
                if (prefab == null) { Debug.LogWarning("[KeyVideo] 找不到 " + prefabPath); continue; }

                current = Instantiate(prefab);
                current.transform.position = Vector3.zero;
                current.transform.rotation = Quaternion.identity;

                KeyActionDemo demo = current.GetComponent<KeyActionDemo>();
                float seconds = Duration(demo);

                // 机位：软跟随（不挂在角色下），角色会向前漂、地面明显后退
                KeyVideoCam follow = cam.GetComponent<KeyVideoCam>();
                if (follow != null)
                {
                    follow.target = current.transform;
                    follow.Snap();
                }
                cam.fieldOfView = 40f;

                yield return new WaitForSeconds(0.5f);
                recorder.Begin(id);
                recorder.Phase(Title(id, demo));
                yield return new WaitForSeconds(seconds);
                recorder.End();
                Debug.Log("[KeyVideo] " + id + " frames=" + recorder.FrameCount);

                cam.transform.SetParent(null, false);
                Destroy(current);
                current = null;
                done++;            }

            File.WriteAllText(Path.GetFullPath(doneFile), "{\"ok\":true,\"count\":" + done + "}");
            Debug.Log("[KeyVideo] 全部完成 " + done);
            yield return new WaitForSeconds(0.3f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        static GameObject UnityEditorAsset(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
            return null;
#endif
        }

        static float Duration(KeyActionDemo demo)
        {
            if (demo == null) return 4f;
            switch (demo.mode)
            {
                case KeyActionDemo.Mode.Walk: return 6.0f;
                case KeyActionDemo.Mode.Strafe: return 4.6f;
                case KeyActionDemo.Mode.Run: return 8.2f;
                case KeyActionDemo.Mode.Interact: return 4.2f;
                case KeyActionDemo.Mode.Exert: return 3.8f;
                case KeyActionDemo.Mode.Shove: return 5.2f;
                case KeyActionDemo.Mode.Block: return 4.0f;
                case KeyActionDemo.Mode.Dodge: return 3.4f;
                case KeyActionDemo.Mode.Combo: return 7.0f;
            }
            return 4f;
        }

        static string Title(string id, KeyActionDemo demo)
        {
            string mode = demo == null ? "" : demo.mode.ToString();
            return id.Replace("_", " ") + "   (" + mode + ")";
        }
    }
}
