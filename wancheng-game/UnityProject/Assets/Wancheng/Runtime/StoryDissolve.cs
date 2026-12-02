using UnityEngine;

namespace Wancheng
{
    internal static class StoryDissolve
    {
        internal const float FadeOut = .46f;
        internal const float BlackHold = .68f;
        internal const float FadeIn = .54f;
        internal const float SwapAt = FadeOut + BlackHold * .5f;
        internal const float Duration = FadeOut + BlackHold + FadeIn;

        internal static float Opacity(float time)
        {
            if (time < FadeOut)
                return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, FadeOut, time));
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeOut + BlackHold, Duration, time));
        }

        internal static float RoomTone(float opacity) => Mathf.Lerp(1f, .035f, opacity);
    }
}
