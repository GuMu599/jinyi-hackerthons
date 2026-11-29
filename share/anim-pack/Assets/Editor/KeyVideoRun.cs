using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JinYi.AnimLab.EditorTools
{
    /// <summary>一键把 11 个键位 prefab 各录一段 1080p60 视频。</summary>
    public static class KeyVideoRun
    {
        const string QueueRel = "Captures/keys/_queue.txt";
        const string DoneRel = "Captures/keys/_done.json";

        [MenuItem("AnimLab/3 · 录制全部键位视频", false, 3)]
        public static void RunAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[KeyVideo] 已在 Play 模式"); return; }

            string[] ids = CollectIds();
            if (ids.Length == 0) { Debug.LogError("[KeyVideo] Assets/AnimLab/Keys 下没有 prefab"); return; }

            string queuePath = Path.GetFullPath(QueueRel);
            Directory.CreateDirectory(Path.GetDirectoryName(queuePath));
            File.WriteAllLines(queuePath, ids);
            string donePath = Path.GetFullPath(DoneRel);
            if (File.Exists(donePath)) File.Delete(donePath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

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

            // 带棋盘贴图的地面：能看出是地面，也能看出角色在相对移动
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(8f, 1f, 8f);   // 80 × 80 m
            ground.GetComponent<MeshRenderer>().sharedMaterial = CheckerMaterial();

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

            GameObject rig = new GameObject("KeyVideo_Rig");
            KeyVideoRecorder rec = rig.AddComponent<KeyVideoRecorder>();
            rec.captureCamera = cam;
            rec.outputRoot = "Captures/keys";
            KeyVideoDirector dir = rig.AddComponent<KeyVideoDirector>();
            dir.recorder = rec;

            Debug.Log("[KeyVideo] 进入 Play 录制 " + ids.Length + " 个动作");
            EditorApplication.isPlaying = true;
        }

        /// <summary>棋盘地面材质：1 m 一格，方便看出角色在动。</summary>
        public static Material CheckerMaterial()
        {
            const string texPath = "Assets/Terrain/CheckFloor.png";
            const string matPath = "Assets/Terrain/CheckFloorMat.mat";

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = new Texture2D(256, 256, TextureFormat.RGB24, false);
                Color a = new Color(0.58f, 0.62f, 0.55f);
                Color b = new Color(0.46f, 0.50f, 0.44f);
                for (int y = 0; y < 256; y++)
                {
                    for (int x = 0; x < 256; x++)
                    {
                        bool on = ((x / 128) + (y / 128)) % 2 == 0;
                        tex.SetPixel(x, y, on ? a : b);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null)
                {
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = 256;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                }
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetTextureScale("_BaseMap", new Vector2(40f, 40f));   // 80 m 地面 → 2 m 一张图 → 1 m 一格
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static string[] CollectIds()        {
            var list = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new string[] { "Assets/AnimLab/Keys" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                list.Add(Path.GetFileNameWithoutExtension(p));
            }
            list.Sort();
            return list.ToArray();
        }
    }
}
