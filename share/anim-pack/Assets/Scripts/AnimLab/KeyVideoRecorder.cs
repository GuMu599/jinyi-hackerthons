using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace JinYi.AnimLab
{
    /// <summary>逐帧录制器：把预览相机画面写成 PNG 序列，交给 tools/make_anim_videos.py 合成 1080p60 视频。</summary>
    public class KeyVideoRecorder : MonoBehaviour
    {
        public Camera captureCamera;
        public int width = 1920;
        public int height = 1080;
        public int fps = 60;
        public string outputRoot = "Captures/keys";

        RenderTexture rt;
        Texture2D tex;
        string actionDir;
        string actionId;
        int frameIndex;
        bool recording;
        Coroutine loop;
        readonly List<KeyValuePair<int, string>> phases = new List<KeyValuePair<int, string>>();

        public int FrameCount { get { return frameIndex; } }

        public void Begin(string id)
        {
            if (recording) End();
            actionId = id;
            actionDir = Path.Combine(Path.GetFullPath(outputRoot), id);
            if (Directory.Exists(actionDir)) Directory.Delete(actionDir, true);
            Directory.CreateDirectory(actionDir);

            rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            frameIndex = 0;
            phases.Clear();
            recording = true;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.captureFramerate = fps;

            if (captureCamera != null)
            {
                captureCamera.targetTexture = rt;
                captureCamera.enabled = true;
            }
            loop = StartCoroutine(CaptureLoop());
        }

        public void Phase(string text)
        {
            if (!recording) return;
            phases.Add(new KeyValuePair<int, string>(frameIndex, text));
        }

        IEnumerator CaptureLoop()
        {
            int lastFrame = -1;
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                if (!recording) break;

                // 同一个渲染帧里 WaitForEndOfFrame 可能被触发两次，会写出两张一模一样的图，
                // 合成出来就是「卡顿 / 一闪就没」。按 frameCount 去重。
                int f = Time.frameCount;
                if (f == lastFrame) continue;
                lastFrame = f;

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply(false, false);
                RenderTexture.active = prev;

                File.WriteAllBytes(Path.Combine(actionDir, "frame_" + frameIndex.ToString("D5") + ".png"), tex.EncodeToPNG());
                frameIndex++;
            }
        }

        public void End()
        {
            if (!recording) return;
            recording = false;
            Time.captureFramerate = 0;
            if (loop != null) { StopCoroutine(loop); loop = null; }
            if (captureCamera != null) captureCamera.targetTexture = null;
            WriteTimeline();
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            if (tex != null) { Destroy(tex); tex = null; }
        }

        void WriteTimeline()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"action\":\"").Append(actionId).Append("\",\"fps\":").Append(fps);
            sb.Append(",\"width\":").Append(width).Append(",\"height\":").Append(height);
            sb.Append(",\"frames\":").Append(frameIndex).Append(",\"phases\":[");
            for (int i = 0; i < phases.Count; i++)
            {
                int start = phases[i].Key;
                int end = (i + 1 < phases.Count) ? phases[i + 1].Key : frameIndex;
                if (i > 0) sb.Append(',');
                sb.Append("{\"startFrame\":").Append(start).Append(",\"endFrame\":").Append(end);
                sb.Append(",\"text\":\"").Append(phases[i].Value.Replace("\"", "")).Append("\"}");
            }
            sb.Append("]}");
            File.WriteAllText(Path.Combine(actionDir, "timeline.json"), sb.ToString());
        }
    }
}
