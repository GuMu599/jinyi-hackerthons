using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal readonly struct ChapterDisplaySize
    {
        internal readonly int Width;
        internal readonly int Height;

        internal ChapterDisplaySize(int width, int height)
        {
            Width = width;
            Height = height;
        }

        internal bool Matches(int width, int height) => Width == width && Height == height;

        public override string ToString() => $"{Width} × {Height}";
    }

    internal readonly struct ChapterPreferences
    {
        private const string PreferenceRoot = "Wancheng.ChapterOne.";
        internal const float MinimumSensitivity = 0.35f;
        internal const float MaximumSensitivity = 2f;

        internal readonly int Width;
        internal readonly int Height;
        internal readonly bool Fullscreen;
        internal readonly float Master;
        internal readonly float Ambience;
        internal readonly float Effects;
        internal readonly float Sensitivity;

        internal ChapterPreferences(int width, int height, bool fullscreen, float master, float ambience, float effects, float sensitivity)
        {
            Width = width;
            Height = height;
            Fullscreen = fullscreen;
            Master = ClampFinite(master, 0, 1);
            Ambience = ClampFinite(ambience, 0, 1);
            Effects = ClampFinite(effects, 0, 1);
            Sensitivity = ClampFinite(sensitivity, MinimumSensitivity, MaximumSensitivity);
        }

        internal static ChapterPreferences Defaults => new ChapterPreferences(1440, 810, false, 1, 1, 1, 1);

        internal static bool HasSavedDisplay => PlayerPrefs.HasKey(PreferenceRoot + "Width");

        internal static ChapterPreferences Load()
        {
            ChapterPreferences defaults = Defaults;
            return new ChapterPreferences(
                PlayerPrefs.GetInt(PreferenceRoot + "Width", defaults.Width),
                PlayerPrefs.GetInt(PreferenceRoot + "Height", defaults.Height),
                PlayerPrefs.GetInt(PreferenceRoot + "Fullscreen", defaults.Fullscreen ? 1 : 0) == 1,
                PlayerPrefs.GetFloat(PreferenceRoot + "Master", defaults.Master),
                PlayerPrefs.GetFloat(PreferenceRoot + "Ambience", defaults.Ambience),
                PlayerPrefs.GetFloat(PreferenceRoot + "Effects", defaults.Effects),
                PlayerPrefs.GetFloat(PreferenceRoot + "Sensitivity", defaults.Sensitivity));
        }

        internal void Save()
        {
            PlayerPrefs.SetInt(PreferenceRoot + "Width", Width);
            PlayerPrefs.SetInt(PreferenceRoot + "Height", Height);
            PlayerPrefs.SetInt(PreferenceRoot + "Fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetFloat(PreferenceRoot + "Master", Master);
            PlayerPrefs.SetFloat(PreferenceRoot + "Ambience", Ambience);
            PlayerPrefs.SetFloat(PreferenceRoot + "Effects", Effects);
            PlayerPrefs.SetFloat(PreferenceRoot + "Sensitivity", Sensitivity);
            PlayerPrefs.Save();
        }

        internal ChapterPreferences WithDisplay(int width, int height, bool fullscreen)
            => new ChapterPreferences(width, height, fullscreen, Master, Ambience, Effects, Sensitivity);

        internal ChapterPreferences WithAudio(float master, float ambience, float effects)
            => new ChapterPreferences(Width, Height, Fullscreen, master, ambience, effects, Sensitivity);

        internal ChapterPreferences WithSensitivity(float sensitivity)
            => new ChapterPreferences(Width, Height, Fullscreen, Master, Ambience, Effects, sensitivity);

        internal ChapterPreferences WithSupportedDisplay(ChapterDisplaySize[] options)
        {
            ChapterDisplaySize nearest = options[0];
            long nearestDistance = DisplayDistance(nearest);
            for (int i = 1; i < options.Length; i++)
            {
                long optionDistance = DisplayDistance(options[i]);
                if (optionDistance < nearestDistance)
                {
                    nearest = options[i];
                    nearestDistance = optionDistance;
                }
            }
            return WithDisplay(nearest.Width, nearest.Height, Fullscreen);
        }

        internal static ChapterDisplaySize[] AvailableDisplaySizes()
        {
            var result = new List<ChapterDisplaySize>();
            Resolution desktop = Screen.currentResolution;
            int maxWidth = Math.Max(640, Math.Max(Screen.width, desktop.width));
            int maxHeight = Math.Max(360, Math.Max(Screen.height, desktop.height));

            AddOption(result, 960, 540, maxWidth, maxHeight);
            AddOption(result, 1280, 720, maxWidth, maxHeight);
            AddOption(result, 1440, 810, maxWidth, maxHeight);
            AddOption(result, 1600, 900, maxWidth, maxHeight);
            AddOption(result, 1920, 1080, maxWidth, maxHeight);
            AddOption(result, 2560, 1440, maxWidth, maxHeight);
            AddOption(result, Screen.width, Screen.height, maxWidth, maxHeight);
            AddOption(result, desktop.width, desktop.height, maxWidth, maxHeight);
            if (result.Count == 0)
                result.Add(new ChapterDisplaySize(640, 360));

            result.Sort((first, second) => first.Width == second.Width
                ? first.Height.CompareTo(second.Height)
                : first.Width.CompareTo(second.Width));
            return result.ToArray();
        }

        private long DisplayDistance(ChapterDisplaySize option)
            => Math.Abs((long)option.Width - Width) + Math.Abs((long)option.Height - Height);

        private static void AddOption(List<ChapterDisplaySize> result, int width, int height, int maxWidth, int maxHeight)
        {
            if (width < 640 || height < 360 || width > maxWidth || height > maxHeight || width < height)
                return;
            foreach (ChapterDisplaySize size in result)
            {
                if (size.Matches(width, height))
                    return;
            }
            result.Add(new ChapterDisplaySize(width, height));
        }

        private static float ClampFinite(float value, float low, float high)
            => Mathf.Clamp(float.IsNaN(value) || float.IsInfinity(value) ? 1f : value, low, high);
    }
}
