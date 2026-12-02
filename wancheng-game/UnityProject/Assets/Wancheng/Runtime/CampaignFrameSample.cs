using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Wancheng
{
    internal sealed class CampaignFrameSample : MonoBehaviour
    {
        private string file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWhenRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-wancheng-sample-frames");
            if (index >= 0 && index + 1 < args.Length)
            {
                var runner = new GameObject("车边 · 帧时间采样").AddComponent<CampaignFrameSample>();
                runner.file = args[index + 1];
                DontDestroyOnLoad(runner.gameObject);
            }
        }

        private IEnumerator Start()
        {
            float end = Time.realtimeSinceStartup + 15f;
            CampaignChapterTwo game;
            while ((game = FindObjectOfType<CampaignChapterTwo>()) == null)
            {
                if (Time.realtimeSinceStartup >= end)
                {
                    File.WriteAllText(file, "Unable to open Chapter Two for the frame sample.");
                    Application.Quit(1);
                    yield break;
                }
                yield return null;
            }
            game.EnableQa();
            yield return new WaitForSecondsRealtime(2f);
            var frames = new List<float>(720);
            float start = Time.realtimeSinceStartup;
            float next = 0f;
            while (next < 12f)
            {
                float seconds = Time.unscaledDeltaTime;
                float lookRate = Mathf.Cos(next * 1.3f) * 30f;
                Vector2 walk = new Vector2(Mathf.Sin(next * 1.3f) * .30f, Mathf.Cos(next * .65f) * .19f);
                game.QaTick(Mathf.Min(seconds, .1f), new CampaignInput(walk, new Vector2(seconds * lookRate, 0f)));
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                next = Time.realtimeSinceStartup - start;
            }

            frames.Sort();
            float average = next > 0f ? frames.Count / next : 0f;
            float p95 = frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count * .95f) - 1, 0, frames.Count - 1)];
            string report = string.Format(CultureInfo.InvariantCulture,
                "{0} · {1}×{2} · {3} · {4} frames / {5:F2}s · average {6:F1} FPS · p95 {7:F1}ms",
                SystemInfo.graphicsDeviceName, Screen.width, Screen.height, BattlefieldImage.Label(BattlefieldImage.CurrentQuality),
                frames.Count, next, average, p95);
            File.WriteAllText(file, report + Environment.NewLine);
            Debug.Log(report);
            Application.Quit();
        }
    }
}
