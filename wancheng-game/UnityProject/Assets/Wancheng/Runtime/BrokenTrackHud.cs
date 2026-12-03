using System;
using UnityEngine;

namespace Wancheng
{
    internal sealed class BrokenTrackHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(33, 28, 22, 255);
        private static readonly Color Paper = new Color32(225, 212, 184, 255);
        private static readonly Color Ivory = new Color32(245, 234, 211, 255);
        private static readonly Color Rust = new Color32(133, 61, 47, 255);
        private static readonly Color Rule = new Color32(128, 108, 80, 255);
        private static readonly Color Overlay = new Color32(25, 24, 21, 221);
        private static readonly Color Shadow = new Color32(21, 19, 16, 87);
        private const float Margin = 24f;
        private const float CardWidth = 354f;
        private const float ButtonWidth = 162f;
        private const float ButtonTop = Margin + 12f;
        private const float ButtonHeight = 34f;

        private ChapterHud drumOverlay;
        private Action<int> selectScenario;
        private Action replay;
        private int scenario = 1;
        private string contextTip;
        private string latestHead;
        private string latestTail;
        private string elapsedLabel = "0.0 秒";
        private int displayedTenth;
        private bool finished;
        private GUIStyle heading;
        private GUIStyle objective;
        private GUIStyle button;
        private GUIStyle activeButton;
        private GUIStyle result;
        private GUIStyle time;
        private GUIStyle context;
        private GUIStyle controls;
        private GUIStyle completion;

        internal bool WaveVisible => drumOverlay != null && drumOverlay.DrumWaveIsVisible;
        internal Vector2 WaveScreenPosition => drumOverlay != null
            ? drumOverlay.DrumWaveScreenPosition : new Vector2(.5f, .5f);

        internal void Initialize(Camera eye, Action<int> selectScenario, Action replay)
        {
            this.selectScenario = selectScenario;
            this.replay = replay;
            drumOverlay = gameObject.AddComponent<ChapterHud>();
            drumOverlay.Initialize(eye);
            drumOverlay.Mode = ChapterView.DrumOnly;
        }

        internal void PulseDrum(Vector3 source) => drumOverlay.PulseDrum(source);
        internal void ClearWave() => drumOverlay.ClearDrumWave();

        internal void SetStatus(int scenario, string contextTip, bool finished, float elapsedSeconds,
                                string latestHead, string latestTail)
        {
            this.scenario = scenario;
            this.contextTip = contextTip;
            this.finished = finished;
            this.latestHead = latestHead;
            this.latestTail = latestTail;

            int tenth = Mathf.RoundToInt(elapsedSeconds * 10f);
            if (tenth != displayedTenth)
            {
                displayedTenth = tenth;
                elapsedLabel = $"{tenth / 10f:0.0} 秒";
            }
        }

        internal bool PointerOverControls(Vector2 screenPosition)
        {
            float scale = ViewScale();
            if (scale <= 0f)
                return false;

            var guiPosition = new Vector2(screenPosition.x / scale, (Screen.height - screenPosition.y) / scale);
            float width = Screen.width / scale;
            return ScenarioButton(width, 1).Contains(guiPosition)
                || ScenarioButton(width, 2).Contains(guiPosition)
                || (finished && ReplayButton(width, Screen.height / scale).Contains(guiPosition));
        }

        private static float ViewScale() => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

        private static Rect ScenarioButton(float width, int number)
        {
            float left = width - Margin - CardWidth + 10f;
            return new Rect(left + (number - 1) * (ButtonWidth + 10f), ButtonTop, ButtonWidth, ButtonHeight);
        }

        private static Rect ReplayButton(float width, float height) =>
            new Rect(width * .5f + 96f, height - 126f, 108f, 36f);

        private void OnGUI()
        {
            if (selectScenario == null)
                return;

            float scale = ViewScale();
            if (scale <= 0f)
                return;
            if (heading == null)
                CreateStyles();

            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 savedMatrix = GUI.matrix;
            int savedDepth = GUI.depth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * savedMatrix;
            GUI.depth = -50;
            try
            {
                DrawMission();
                DrawScenarios(width);
                if (Cursor.lockState == CursorLockMode.Locked && !finished)
                    Paint(new Rect(width * .5f - 1.5f, height * .5f - 1.5f, 3f, 3f), Ivory);
                DrawFooter(width, height);
            }
            finally
            {
                GUI.depth = savedDepth;
                GUI.matrix = savedMatrix;
            }
        }

        private void DrawMission()
        {
            var sheet = new Rect(Margin, Margin, 352f, 84f);
            DrawSheet(sheet);
            Paint(new Rect(sheet.x, sheet.y, 4f, sheet.height), Rust);
            GUI.Label(new Rect(sheet.x + 16f, sheet.y + 7f, 315f, 36f), "断车道", heading);
            Paint(new Rect(sheet.x + 16f, sheet.y + 49f, 318f, 1f), Rule);
            GUI.Label(new Rect(sheet.x + 16f, sheet.y + 54f, 330f, 24f),
                finished ? "已归队" : "辨认宽横纹旗，靠近吴成按 E 应答", objective);
        }

        private void DrawScenarios(float width)
        {
            var sheet = new Rect(width - CardWidth - Margin, Margin, CardWidth, 103f);
            DrawSheet(sheet);
            if (DrawButton(ScenarioButton(width, 1), "1   队头刚进", scenario == 1))
                selectScenario.Invoke(1);
            if (DrawButton(ScenarioButton(width, 2), "2   队尾快过", scenario == 2))
                selectScenario.Invoke(2);
            Paint(new Rect(sheet.x + 12f, sheet.y + 53f, sheet.width - 24f, 1f), Rule);
            GUI.Label(new Rect(sheet.x + 12f, sheet.y + 58f, 160f, 21f),
                string.IsNullOrEmpty(latestHead) ? "队头  ·  待试" : latestHead, result);
            GUI.Label(new Rect(sheet.x + 182f, sheet.y + 58f, 160f, 21f),
                string.IsNullOrEmpty(latestTail) ? "队尾  ·  待试" : latestTail, result);
            GUI.Label(new Rect(sheet.x + 12f, sheet.y + 78f, sheet.width - 24f, 19f),
                finished ? "本轮 " + elapsedLabel : elapsedLabel, time);
        }

        private void DrawFooter(float width, float height)
        {
            var bar = new Rect(width * .5f - 390f, height - 49f, 780f, 31f);
            Paint(bar, Overlay);
            GUI.Label(bar, "WASD 移动   鼠标 观察   Shift 快跑   C 俯身   E 应答   R 重试   Esc 释放鼠标", controls);

            if (finished)
            {
                var sheet = new Rect(width * .5f - 218f, height - 137f, 436f, 58f);
                DrawSheet(sheet);
                GUI.Label(new Rect(sheet.x + 14f, sheet.y + 8f, 290f, 43f),
                    string.IsNullOrEmpty(contextTip) ? "已归队   " + elapsedLabel : contextTip, completion);
                if (DrawButton(ReplayButton(width, height), "R   再试", true))
                    replay?.Invoke();
            }
            else if (!string.IsNullOrEmpty(contextTip))
            {
                var message = new GUIContent(contextTip);
                float measured = context.CalcSize(message).x + 38f;
                float fittingWidth = Mathf.Min(width - 64f, Mathf.Max(220f, measured));
                var notice = new Rect((width - fittingWidth) * .5f, height - 105f, fittingWidth, 38f);
                Paint(notice, Overlay);
                GUI.Label(notice, message, context);
            }
        }

        private bool DrawButton(Rect rect, string text, bool selected)
        {
            bool hover = Cursor.lockState != CursorLockMode.Locked && rect.Contains(Event.current.mousePosition);
            Paint(rect, selected ? Rust : Rule);
            if (!selected)
            {
                var face = new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f);
                Paint(face, hover ? Ivory : Paper);
            }
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.Label(rect, text, selected ? activeButton : button);
            return pressed;
        }

        private static void DrawSheet(Rect rect)
        {
            Paint(new Rect(rect.x + 2f, rect.y + 4f, rect.width, rect.height), Shadow);
            Paint(rect, Paper);
        }

        private void CreateStyles()
        {
            Font serif = Resources.Load<Font>("WanchengSerif");
            Font sans = Resources.Load<Font>("WanchengSans");
            heading = Label(serif, 28, Ink, TextAnchor.MiddleLeft);
            objective = Label(sans, 16, Ink, TextAnchor.MiddleLeft);
            button = Label(sans, 17, Ink, TextAnchor.MiddleCenter);
            activeButton = Label(sans, 17, Ivory, TextAnchor.MiddleCenter);
            result = Label(sans, 13, Ink, TextAnchor.MiddleLeft);
            result.clipping = TextClipping.Clip;
            time = Label(sans, 13, Ink, TextAnchor.MiddleRight);
            context = Label(sans, 19, Ivory, TextAnchor.MiddleCenter);
            controls = Label(sans, 15, Ivory, TextAnchor.MiddleCenter);
            completion = Label(serif, 19, Ink, TextAnchor.MiddleLeft);
            completion.clipping = TextClipping.Clip;
        }

        private static GUIStyle Label(Font font, int size, Color color, TextAnchor alignment)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = font != null ? font : GUI.skin.font,
                fontSize = size,
                alignment = alignment,
                wordWrap = false,
                normal = { textColor = color }
            };
        }

        private static void Paint(Rect rect, Color color)
        {
            Color saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }
    }
}
