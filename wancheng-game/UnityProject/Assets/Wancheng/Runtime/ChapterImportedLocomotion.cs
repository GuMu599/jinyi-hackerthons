using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal static class ChapterImportedLocomotion
    {
        internal const int DirectionsPerFrame = 9;
        private const int ValuesPerFrame = DirectionsPerFrame * 3;

        [Serializable]
        private sealed class Library
        {
            public string sourceCommit = string.Empty;
            public Clip[] clips = Array.Empty<Clip>();
        }

        [Serializable]
        internal sealed class Clip
        {
            public string name = string.Empty;
            public float duration = 0f, stride = 0f;
            public bool looping = false;
            public float[] samples = Array.Empty<float>();

            internal bool IsUsable()
            {
                if (samples == null || samples.Length < ValuesPerFrame * 2 || samples.Length % ValuesPerFrame != 0 ||
                    !IsFinite(duration) || duration <= 0f || !IsFinite(stride) || stride < 0f)
                    return false;
                for (int i = 0; i < samples.Length; i += 3)
                {
                    float lengthSquared = new Vector3(samples[i], samples[i + 1], samples[i + 2]).sqrMagnitude;
                    if (!IsFinite(lengthSquared) || lengthSquared < .6f || lengthSquared > 1.4f)
                        return false;
                }
                return true;
            }

            internal void Sample(float cycle, Vector3[] result)
            {
                int frames = samples.Length / ValuesPerFrame;
                bool wraps = looping || name.EndsWith("_Loop", StringComparison.Ordinal);
                float frame = wraps ? Mathf.Repeat(cycle, 1f) * frames : Mathf.Clamp01(cycle) * (frames - 1);
                int lower = Mathf.Min(Mathf.FloorToInt(frame), frames - 1);
                int a = lower * ValuesPerFrame;
                int following = wraps ? (lower + 1) % frames : Mathf.Min(lower + 1, frames - 1);
                int b = following * ValuesPerFrame;
                float blend = frame - Mathf.Floor(frame);
                for (int i = 0; i < DirectionsPerFrame; i++, a += 3, b += 3)
                {
                    var from = new Vector3(samples[a], samples[a + 1], samples[a + 2]);
                    var to = new Vector3(samples[b], samples[b + 1], samples[b + 2]);
                    result[i] = Vector3.Slerp(from, to, blend).normalized;
                }
            }
        }

        private static readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
        private static bool loaded;

        internal static Clip Find(string name)
        {
            if (!loaded)
            {
                loaded = true;
                var resource = Resources.Load<TextAsset>("TeammateLocomotion");
                if (resource != null)
                {
                    try
                    {
                        var library = JsonUtility.FromJson<Library>(resource.text);
                        if (library?.clips != null)
                        {
                            foreach (Clip clip in library.clips)
                            {
                                if (clip != null && !string.IsNullOrEmpty(clip.name) && clip.IsUsable())
                                    Clips[clip.name] = clip;
                            }
                        }
                    }
                    catch (ArgumentException ex)
                    {
                        Debug.LogWarning("Locomotion resource could not be read. " + ex.Message);
                    }
                }
            }
            return Clips.TryGetValue(name, out Clip result) ? result : null;
        }

        internal static Clip FindMovement(float speed)
        {
            string name = speed < 1.85f ? "Walk_Loop" : speed < 2.35f ? "Jog_Fwd_Loop" : "Sprint_Loop";
            Clip clip = Find(name);
            return clip != null && clip.stride > .01f ? clip : null;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
