using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class ChapterHud
    {
        internal event Action<ChapterPreferences> ApplySettingsRequested;
        internal event Action CloseSettingsRequested;

        private readonly struct SettingsLayer
        {
            internal readonly Rect Area;
            internal readonly Texture2D Texture;

            internal SettingsLayer(Rect area, Texture2D texture)
            {
                Area = area;
                Texture = texture;
            }
        }

        private ChapterPreferences settingsDraft;
        private ChapterDisplaySize[] settingsResolutions = Array.Empty<ChapterDisplaySize>();
        private Dictionary<string, SettingsLayer> settingsLayers;
        private bool resolutionMenu;
        private int renderQualityDraft;
        private float settingsAppliedUntil;
        private Texture2D settingsRoundedCap;
        private GUIStyle settingsHeading;
        private GUIStyle settingsLabel;
        private GUIStyle settingsValue;
        private GUIStyle settingsFeedback;
        private GUIStyle settingsButtonInk;
        private GUIStyle settingsButtonIvory;
        private GUIStyle settingsTrack;
        private GUIStyle settingsThumb;

        internal ChapterPreferences SettingsDraft => settingsDraft;

        internal void LoadSettings(ChapterPreferences current, ChapterDisplaySize[] resolutions)
        {
            settingsResolutions = resolutions;
            settingsDraft = current;
            renderQualityDraft = BattlefieldImage.CurrentQuality;
            resolutionMenu = false;
            settingsAppliedUntil = 0;
        }

        internal void MarkSettingsApplied(ChapterPreferences applied)
        {
            settingsDraft = applied;
            settingsAppliedUntil = Time.unscaledTime + 2.2f;
        }

        internal bool DismissResolutionChoices()
        {
            if (!resolutionMenu)
                return false;
            resolutionMenu = false;
            return true;
        }

        private void DrawSettings(Rect viewport)
        {
            if (settingsLayers == null)
                CreateSettingsStyles();

            Paint(viewport, Opacity(Color.black, 0.12f));
            var canvas = new Rect((viewport.width - 1280f) / 2, (viewport.height - 720f) / 2, 1280f, 720f);
            GUI.BeginGroup(canvas);
            try
            {
                SettingsLayer panel = settingsLayers["paper"];
                if (panel.Texture == null)
                    DrawPaper(panel.Area, true);
                else
                {
                    var shadow = new Rect(panel.Area.x + 4, panel.Area.y + 6, panel.Area.width, panel.Area.height);
                    Paint(shadow, Opacity(Color.black, 0.35f), panel.Texture);
                    Paint(panel.Area, Color.white, panel.Texture);
                }

                DrawSettingsLabel("title", "设 置", settingsHeading);
                DrawSettingsLayer("title-rule-left");
                DrawSettingsLayer("title-rule-right");
                DrawSettingsLayer("separator");
                DrawSettingsLayer("separator-audio");
                DrawSettingsLayer("separator-mode");
                Rect resolution = settingsLayers["resolution-frame"].Area;
                var choices = new Rect(resolution.x, resolution.yMax + 2f, resolution.width, settingsResolutions.Length * 30f + 10f);
                CloseResolutionOnOutsideClick(resolution, choices);

                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && !resolutionMenu;
                try
                {
                    DrawDisplaySettings();
                    DrawSoundSettings();
                    DrawControlSettings();
                    DrawSettingsFooter();
                }
                finally
                {
                    GUI.enabled = wasEnabled;
                }

                if (DrawResolutionSelector(resolution))
                    resolutionMenu = !resolutionMenu;
                if (resolutionMenu)
                    DrawResolutionChoices(choices);
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private void DrawDisplaySettings()
        {
            DrawSettingsLayer("red-mark");
            DrawSettingsLabel("display-heading", "画面", settingsLabel);
            DrawSettingsLabel("display-label", "显示模式", settingsLabel);
            DrawSettingsLabel("resolution-label", "分辨率", settingsLabel);
            GUI.Label(new Rect(729, 190, 92, 30), "画质", settingsLabel);
            for (int quality = 0; quality < 3; quality++)
            {
                var option = new Rect(807 + quality * 61, 192, 56, 26);
                bool selected = renderQualityDraft == quality;
                Paint(option, Opacity(selected ? Vermilion : Ink, selected ? .92f : .07f));
                if (GUI.Button(option, BattlefieldImage.Label(quality), selected ? settingsButtonIvory : settingsButtonInk))
                {
                    renderQualityDraft = quality;
                    settingsAppliedUntil = 0f;
                }
            }

            if (DrawModeChoice(true))
                SetSettingsDraft(settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, true));
            if (DrawModeChoice(false))
                SetSettingsDraft(settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, false));
        }

        private void DrawSoundSettings()
        {
            DrawSettingsLayer("audio-mark");
            DrawSettingsLabel("audio-heading", "声音", settingsLabel);
            DrawSettingsLabel("master-label", "主音量", settingsLabel);
            GUI.Label(SettingsDesignRect(568, 762, 776, 822), "环境声", settingsLabel);
            DrawSettingsLabel("sfx-label", "音效", settingsLabel);

            float master = DrawSettingsSlider(723 / 2f, settingsDraft.Master, 0f, 1f);
            float environment = DrawSettingsSlider(793 / 2f, settingsDraft.Ambience, 0f, 1f);
            float effects = DrawSettingsSlider(864 / 2f, settingsDraft.Effects, 0f, 1f);
            if (master != settingsDraft.Master || environment != settingsDraft.Ambience || effects != settingsDraft.Effects)
                SetSettingsDraft(settingsDraft.WithAudio(master, environment, effects));
        }

        private void DrawControlSettings()
        {
            DrawSettingsLayer("controls-mark");
            DrawSettingsLabel("controls-heading", "操作", settingsLabel);
            DrawSettingsLabel("mouse-label", "鼠标灵敏度", settingsLabel);
            float sensitivity = DrawSettingsSlider(1047 / 2f, settingsDraft.Sensitivity,
                ChapterPreferences.MinimumSensitivity, ChapterPreferences.MaximumSensitivity);
            if (sensitivity != settingsDraft.Sensitivity)
                SetSettingsDraft(settingsDraft.WithSensitivity(sensitivity));
        }

        private float DrawSettingsSlider(float centerY, float value, float min, float max)
        {
            const float left = 833 / 2f;
            const float right = 1900 / 2f;
            const float railHeight = 5f;
            float length = right - left;
            var hit = new Rect(left - 7, centerY - 12, length + 14, 24);
            float next = GUI.HorizontalSlider(hit, value, min, max, settingsTrack, settingsThumb);
            if (next != value)
                next = Mathf.Clamp(Mathf.Round(next * 100f) / 100f, min, max);

            float fill = Mathf.InverseLerp(min, max, next) * length;
            DrawSettingsRail(left, centerY, right, railHeight, Opacity(MutedInk, 0.33f));
            if (fill > 0.03f)
                DrawSettingsRail(left, centerY, left + fill, railHeight, Hex(0x8D4132));

            Texture2D thumb = settingsLayers["thumb"].Texture;
            if (thumb != null)
            {
                var knob = new Rect(left + fill - 9, centerY - 8.5f, 18, 17);
                Paint(knob, Color.white, thumb);
            }
            else
            {
                Paint(new Rect(left + fill - 8, centerY - 8, 16, 16), Ink, settingsRoundedCap);
                Paint(new Rect(left + fill - 6.3f, centerY - 6.3f, 12.6f, 12.6f), PaperLight, settingsRoundedCap);
            }

            if (GUI.enabled && hit.Contains(Event.current.mousePosition))
                GUI.Label(new Rect(right + 12, centerY - 15f, 53, 30), $"{Mathf.RoundToInt(next * 100)}%", settingsValue);
            return next;
        }

        private void DrawSettingsRail(float left, float y, float end, float height, Color color)
        {
            float radius = height / 2;
            Paint(new Rect(left, y - radius, end - left, height), color);
            Paint(new Rect(left - radius, y - radius, height, height), color, settingsRoundedCap);
            Paint(new Rect(end - radius, y - radius, height, height), color, settingsRoundedCap);
        }

        private void DrawSettingsFooter()
        {
            if (Time.unscaledTime < settingsAppliedUntil)
                GUI.Label(new Rect(550, 531, 180, 22), "已应用", settingsFeedback);

            if (DrawSettingsAction("reset-frame", "reset-label", "恢复默认", false))
            {
                renderQualityDraft = 1;
                SetSettingsDraft(ChapterPreferences.Defaults.WithSupportedDisplay(settingsResolutions));
            }
            if (DrawSettingsAction("secondary-frame", "return-label", "返回", false))
                CloseSettingsRequested?.Invoke();
            if (DrawSettingsAction("primary", "apply-label", "应用", true))
            {
                BattlefieldImage.Select(renderQualityDraft);
                ApplySettingsRequested?.Invoke(settingsDraft);
            }
        }

        private bool DrawModeChoice(bool fullscreen)
        {
            bool selected = settingsDraft.Fullscreen == fullscreen;
            Rect button = settingsLayers[fullscreen ? "selected-mode" : "mode-frame"].Area;
            SettingsLayer frame = settingsLayers[selected ? "selected-mode" : "mode-frame"];
            string label = fullscreen ? "全屏" : "窗口";
            if (frame.Texture == null)
                return DrawPaperButton(button, label, selected);

            bool clicked = DrawSettingsButtonArt(button, frame.Texture);
            Rect originalRadio = settingsLayers[fullscreen ? "radio-light" : "radio-dark"].Area;
            Texture2D radio = settingsLayers[selected ? "radio-light" : "radio-dark"].Texture;
            if (radio != null)
                Paint(originalRadio, Color.white, radio);

            SettingsLayer text = settingsLayers[fullscreen ? "fullscreen-label" : "window-label"];
            if (text.Texture != null && fullscreen)
                Paint(text.Area, selected ? Color.white : Ink, text.Texture);
            else if (text.Texture != null && !selected)
                Paint(text.Area, Color.white, text.Texture);
            else
                GUI.Label(text.Area, label, selected ? settingsButtonIvory : settingsButtonInk);
            return clicked;
        }

        private bool DrawResolutionSelector(Rect area)
        {
            string value = new ChapterDisplaySize(settingsDraft.Width, settingsDraft.Height).ToString();
            Texture2D frame = settingsLayers["resolution-frame"].Texture;
            SettingsLayer arrow = settingsLayers["resolution-arrow"];
            if (frame == null || arrow.Texture == null)
                return DrawPaperButton(area, value + (resolutionMenu ? "   ▲" : "   ▼"));

            bool clicked = DrawSettingsButtonArt(area, frame);
            GUI.Label(SettingsDesignRect(1598, 468, 1918, 530), value, settingsLabel);
            Matrix4x4 original = GUI.matrix;
            try
            {
                if (resolutionMenu)
                    GUIUtility.RotateAroundPivot(180, arrow.Area.center);
                Paint(arrow.Area, Color.white, arrow.Texture);
            }
            finally
            {
                GUI.matrix = original;
            }
            return clicked;
        }

        private bool DrawSettingsAction(string frameId, string labelId, string label, bool primary)
        {
            SettingsLayer frame = settingsLayers[frameId];
            if (frame.Texture == null)
                return DrawPaperButton(frame.Area, label, primary);
            bool clicked = DrawSettingsButtonArt(frame.Area, frame.Texture);
            DrawSettingsLabel(labelId, label, primary ? settingsButtonIvory : settingsButtonInk);
            return clicked;
        }

        private static bool DrawSettingsButtonArt(Rect rect, Texture2D art)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Paint(rect, hover ? new Color(0.94f, 0.92f, 0.89f) : Color.white, art);
            return clicked;
        }

        private void CloseResolutionOnOutsideClick(Rect trigger, Rect choices)
        {
            Event current = Event.current;
            if (!resolutionMenu || current.type != EventType.MouseDown
                || trigger.Contains(current.mousePosition) || choices.Contains(current.mousePosition))
                return;

            resolutionMenu = false;
            current.Use();
        }

        private void DrawResolutionChoices(Rect choices)
        {
            Paint(new Rect(choices.x + 2, choices.y + 3, choices.width, choices.height), Opacity(Color.black, 0.27f));
            Paint(choices, Ink);
            Paint(new Rect(choices.x + 1, choices.y + 1, choices.width - 2, choices.height - 2), PaperLight);
            for (int i = 0; i < settingsResolutions.Length; i++)
            {
                ChapterDisplaySize size = settingsResolutions[i];
                bool chosen = size.Matches(settingsDraft.Width, settingsDraft.Height);
                if (!DrawPaperButton(new Rect(choices.x + 5, choices.y + 5 + i * 30, choices.width - 10, 30), size.ToString(), chosen))
                    continue;

                SetSettingsDraft(settingsDraft.WithDisplay(size.Width, size.Height, settingsDraft.Fullscreen));
                resolutionMenu = false;
            }
        }

        private void SetSettingsDraft(ChapterPreferences value)
        {
            settingsDraft = value;
            settingsAppliedUntil = 0;
        }

        private void DrawSettingsLayer(string id)
        {
            SettingsLayer element = settingsLayers[id];
            if (element.Texture != null)
                Paint(element.Area, Color.white, element.Texture);
        }

        private void DrawSettingsLabel(string id, string fallback, GUIStyle style)
        {
            SettingsLayer element = settingsLayers[id];
            if (element.Texture != null)
                Paint(element.Area, Color.white, element.Texture);
            else
                GUI.Label(element.Area, fallback, style);
        }

        // Source coordinates come from the 2560 × 1440 design manifest. The game HUD uses a 1280 × 720 canvas.
        private static Rect SettingsDesignRect(int x0, int y0, int x1, int y1)
            => new Rect(x0 / 2f, y0 / 2f, (x1 - x0) / 2f, (y1 - y0) / 2f);

        private void AddSettingsLayer(string asset, int x0, int y0, int x1, int y1)
        {
            Texture2D texture = Resources.Load<Texture2D>("PaperUi/settings-" + asset);
            settingsLayers.Add(asset, new SettingsLayer(SettingsDesignRect(x0, y0, x1, y1), texture));
        }

        private void CreateSettingsStyles()
        {
            settingsHeading = Label(serif, 43, Ink, TextAnchor.MiddleCenter);
            settingsLabel = Label(serif, 22, Ink);
            settingsValue = Label(sans, 15, MutedInk, TextAnchor.MiddleLeft);
            settingsFeedback = Label(sans, 15, Vermilion, TextAnchor.MiddleCenter);
            settingsButtonInk = Label(serif, 20, Ink, TextAnchor.MiddleCenter);
            settingsButtonIvory = Label(serif, 20, Ivory, TextAnchor.MiddleCenter);
            settingsTrack = new GUIStyle { fixedHeight = 24 };
            settingsThumb = new GUIStyle { fixedWidth = 14, fixedHeight = 24 };
            settingsRoundedCap = MakeTexture("Wancheng settings rounded rail", 32, 32, (x, y) =>
                1 - Mathf.InverseLerp(14.3f, 15.7f, Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f))));

            settingsLayers = new Dictionary<string, SettingsLayer>();
            AddSettingsLayer("paper", 448, 226, 2108, 1242);
            AddSettingsLayer("title", 1166, 260, 1392, 364);
            AddSettingsLayer("title-rule-left", 552, 306, 1106, 328);
            AddSettingsLayer("title-rule-right", 1452, 306, 2010, 328);
            AddSettingsLayer("display-heading", 578, 374, 696, 444);
            AddSettingsLayer("audio-heading", 578, 600, 696, 670);
            AddSettingsLayer("controls-heading", 578, 938, 696, 1008);
            AddSettingsLayer("red-mark", 550, 378, 574, 438);
            AddSettingsLayer("audio-mark", 550, 608, 574, 668);
            AddSettingsLayer("controls-mark", 550, 944, 574, 1006);
            AddSettingsLayer("separator", 548, 572, 2014, 590);
            AddSettingsLayer("separator-audio", 548, 910, 2014, 930);
            AddSettingsLayer("separator-mode", 1306, 460, 1330, 546);
            AddSettingsLayer("display-label", 566, 468, 760, 532);
            AddSettingsLayer("selected-mode", 830, 460, 1014, 542);
            AddSettingsLayer("fullscreen-label", 894, 472, 994, 528);
            AddSettingsLayer("radio-light", 846, 478, 894, 526);
            AddSettingsLayer("mode-frame", 1066, 454, 1262, 544);
            AddSettingsLayer("window-label", 1130, 470, 1236, 528);
            AddSettingsLayer("radio-dark", 1088, 478, 1136, 526);
            AddSettingsLayer("resolution-label", 1382, 470, 1540, 532);
            AddSettingsLayer("resolution-frame", 1576, 460, 2000, 540);
            AddSettingsLayer("resolution-arrow", 1938, 478, 1990, 526);
            AddSettingsLayer("master-label", 568, 690, 726, 750);
            AddSettingsLayer("sfx-label", 568, 832, 676, 892);
            AddSettingsLayer("mouse-label", 566, 1016, 802, 1080);
            AddSettingsLayer("thumb", 1340, 708, 1376, 742);
            AddSettingsLayer("reset-frame", 592, 1110, 990, 1216);
            AddSettingsLayer("reset-label", 696, 1134, 898, 1196);
            AddSettingsLayer("secondary-frame", 1080, 1110, 1480, 1216);
            AddSettingsLayer("return-label", 1230, 1134, 1340, 1196);
            AddSettingsLayer("primary", 1568, 1112, 1970, 1216);
            AddSettingsLayer("apply-label", 1718, 1134, 1822, 1192);
        }

        private void DestroySettingsAssets()
        {
            if (settingsRoundedCap != null)
                Destroy(settingsRoundedCap);
        }

        internal void QaOpenSettings() => SettingsRequested?.Invoke();
        internal void QaSetSettingsDraft(ChapterPreferences value) => SetSettingsDraft(value);
        internal void QaApplySettings() => ApplySettingsRequested?.Invoke(settingsDraft);
        internal void QaCloseSettings() => CloseSettingsRequested?.Invoke();
    }
}
