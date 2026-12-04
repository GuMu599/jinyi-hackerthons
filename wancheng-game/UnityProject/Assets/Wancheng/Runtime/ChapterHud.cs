using System;
using UnityEngine;

namespace Wancheng
{
    public enum ChapterView { Title, Cinematic, Gameplay, Paused, Orders, Finished, Settings, DrumOnly }

    public sealed partial class ChapterHud : MonoBehaviour
    {
        public ChapterView Mode;
        public bool OrderVisible;
        public bool OrderComplete;
        public string Subtitle;
        public string Speaker;
        public string SoundDirection;
        public string Status;
        internal string SearchHint;
        public Transform AnswerAnchor;
        public float CinematicFade;
        internal Texture MemoryFrame;
        internal bool ShowsCurrentOrder => Mode == ChapterView.Gameplay && OrderVisible && !OrderComplete;

        public event Action StartRequested;
        public event Action ResumeRequested;
        public event Action RestartRequested;
        public event Action OpenOrdersRequested;
        public event Action CloseOrdersRequested;
        public event Action SettingsRequested;

        private const string ChapterLine = "皖城之战 · 第一章 陈安";
        private const string OrderTitle = "循横纹旗归队";
        private const string OrderHint = "看旗纹和队伍去向。\n运送队的旗有一道宽横纹。";
        private const string KnowledgeTitle = "金鼓旌旗";
        private const string KnowledgeQuote = "“言不相闻，故为金鼓；\n视不相见，故为旌旗。”";
        private const string KnowledgeExplanation = "喊话未必传得到每个人，\n金鼓与旌旗帮助军队统一行动。\n你循旗归队，体验的就是这种作用。";
        private const string FlagFootnote = "本队旗纹为游戏设定。";

        private static readonly Color Paper = Hex(0xDFCBA7);
        private static readonly Color PaperLight = Hex(0xEBDBC0);
        private static readonly Color Ink = Hex(0x211A12);
        private static readonly Color MutedInk = Hex(0x65523D);
        private static readonly Color Vermilion = Hex(0x8C3326);
        private static readonly Color PlateRed = Hex(0x7A1E18);
        private static readonly Color PaperLine = Hex(0x897254);
        private static readonly Color Ivory = Hex(0xF1E5CF);
        private static readonly string[] MovementKeys = { "W", "A", "S", "D" };

        private Camera sceneCamera;
        private Font serif;
        private Font sans;
        private Texture2D parchment;
        private Texture2D paperBrush;
        private Texture2D inkBrush;
        private Texture2D sealInk;
        private Texture2D flagSketch;
        private Texture2D objectiveMark;
        private Texture2D targetMark;
        private Texture2D interactionStrip;
        private Texture2D controlsStrip;
        private Texture2D controlsDivider;
        private Texture2D dialogueBody;
        private Texture2D dialogueSpeaker;
        private Texture2D dialogueRule;
        private Texture2D dialogueAnswerPlate;
        private Texture2D keyCapTexture;
        private Texture2D orderPlate;
        private Texture2D orderTitleRule;
        private Texture2D orderReturnFrame;
        private Texture2D completedPaper;
        private Texture2D completedStamp;
        private Texture2D completedLandscape;
        private Texture2D completedTitleRule;
        private Texture2D completedRule;
        private Texture2D pausePaper;
        private Texture2D pausePrimary;
        private Texture2D pauseTitleRule;
        private Texture2D finishPaper;
        private Texture2D finishPrimary;
        private Texture2D finishSecondary;
        private Texture2D finishTitleRule;
        private Texture2D softShade;
        private Texture2D edgeShade;
        private Texture2D diamond;
        private GUIStyle gameTitle;
        private GUIStyle menuChapter;
        private GUIStyle pageTitle;
        private GUIStyle menuKicker;
        private GUIStyle headerLabel;
        private GUIStyle taskLabel;
        private GUIStyle hintLabel;
        private GUIStyle buttonInk;
        private GUIStyle buttonIvory;
        private GUIStyle orderLabel;
        private GUIStyle redOrderLabel;
        private GUIStyle activeOrderBody;
        private GUIStyle orderBody;
        private GUIStyle articleName;
        private GUIStyle quoteLabel;
        private GUIStyle sourceLabel;
        private GUIStyle orderFootnote;
        private GUIStyle contextVerb;
        private GUIStyle keyLabel;
        private GUIStyle keyCapStyle, keyCapLabel, keyCapLabelSmall;
        private GUIStyle controlLabel;
        private GUIStyle subtitleLabel;
        private GUIStyle subtitleShadow;
        private GUIStyle dialogueInk;
        private GUIStyle dialogueName;
        private GUIStyle dialogueNameSmall;
        private GUIStyle dialogueAnswer;
        private bool stylesReady;
        private bool expanded;
        private ChapterView previousMode;
        private bool previousOrderVisible;
        private float controlsShownAt;

        public void Initialize(Camera camera)
        {
            sceneCamera = camera;
        }

        internal void QaExpandOrder()
        {
            ObserveState();
            if (Mode == ChapterView.Orders && OrderComplete && !expanded)
                ToggleOrderDetails();
        }

        private void OnGUI()
        {
            if (!stylesReady)
                CreateStyles();

            ObserveState();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0)
                return;

            var viewport = new Rect(0, 0, Screen.width / scale, Screen.height / scale);
            Matrix4x4 oldMatrix = GUI.matrix;
            int oldDepth = GUI.depth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * oldMatrix;
            GUI.depth = -40;

            try
            {
                if (MemoryFrame != null)
                {
                    Paint(viewport, Color.black);
                    GUI.DrawTexture(viewport, MemoryFrame, ScaleMode.ScaleToFit, false);
                }

                if (CinematicFade > 0 && (MemoryFrame != null || Mode == ChapterView.Cinematic || Mode == ChapterView.Gameplay))
                    Paint(viewport, Opacity(Color.black, Mathf.Clamp01(CinematicFade)));

                switch (Mode)
                {
                    case ChapterView.Title:
                        DrawTitle(viewport);
                        DrawCampaignChapters(viewport);
                        break;
                    case ChapterView.Cinematic:
                        DrawSubtitle(viewport, false);
                        break;
                    case ChapterView.Gameplay:
                        DrawGameplay(viewport);
                        break;
                    case ChapterView.Paused:
                        DrawPause(viewport);
                        break;
                    case ChapterView.Orders:
                        DrawOrders(viewport);
                        break;
                    case ChapterView.Finished:
                        DrawFinish(viewport);
                        break;
                    case ChapterView.Settings:
                        DrawSettings(viewport);
                        break;
                    case ChapterView.DrumOnly:
                        DrawDrumWave(viewport);
                        break;
                }
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.depth = oldDepth;
            }
        }

        private void ObserveState()
        {
            if (Mode == ChapterView.Orders && previousMode != ChapterView.Orders)
                expanded = OrderComplete;

            if (OrderVisible && !previousOrderVisible)
                controlsShownAt = Time.unscaledTime;
            else if (Mode == ChapterView.Gameplay && previousMode == ChapterView.Orders)
            {
                controlsShownAt = Time.unscaledTime;
            }

            previousMode = Mode;
            previousOrderVisible = OrderVisible;
        }

        private void DrawTitle(Rect viewport)
        {
            if (authoredUiReady)
            {
                DrawAuthoredTitle(viewport);
                return;
            }
            Rect menu = DrawMenu(viewport, 388, finishPaper);
            GUI.Label(new Rect(menu.x + 32, menu.y + 24, menu.width - 64, 24), "速攻 · 第一章", menuKicker);
            GUI.Label(new Rect(menu.x + 29, menu.y + 47, menu.width - 58, 81), "皖城之战", gameTitle);
            GUI.Label(new Rect(menu.x + 32, menu.y + 126, menu.width - 64, 46), "陈安", menuChapter);
            DrawRule(menu.x + 32, menu.y + 189, menu.width - 64);
            if (DrawPaperButton(MenuButton(menu, 211), "开始本章", true))
                StartRequested?.Invoke();
            if (DrawPaperButton(MenuButton(menu, 269), "设置"))
                SettingsRequested?.Invoke();
            GUI.Label(new Rect(menu.x + 32, menu.y + 332, menu.width - 64, 27), "键鼠操作 · 第一人称", menuKicker);
        }

        private void DrawCampaignChapters(Rect viewport)
        {
            if (!CampaignNavigation.CanLoad(2))
                return;
            const float buttonWidth = 224f;
            const float gap = 11f;
            float left = viewport.width - 32f - buttonWidth * 2f - gap;
            float top = viewport.height - (CampaignNavigation.CanLoad(4) ? 147f : 99f);
            for (int index = 0; index < CampaignChapters.Length; index++)
            {
                int chapter = index + 2;
                if (!CampaignNavigation.CanLoad(chapter))
                    break;
                var bounds = new Rect(left + index % 2 * (buttonWidth + gap), top + index / 2 * 48f, buttonWidth, 41f);
                Paint(bounds, Paper);
                if (DrawPaperButton(bounds, CampaignChapters[index], false, parchment))
                    CampaignNavigation.Load(chapter);
            }
        }

        private static readonly string[] CampaignChapters =
            { "第二章 · 车轮", "第三章 · 送过去", "第四章 · 城下接力", "第五章 · 先登" };

        private void DrawPause(Rect viewport)
        {
            if (authoredUiReady)
            {
                DrawAuthoredPause(viewport);
                return;
            }
            Rect menu = DrawMenu(viewport, 360, pausePaper);
            DrawMenuHeader(menu, "暂停", pauseTitleRule);
            if (DrawPaperButton(MenuButton(menu, 144), "继续游戏", true, pausePrimary))
                ResumeRequested?.Invoke();
            if (DrawPaperButton(MenuButton(menu, 202), "设置"))
                SettingsRequested?.Invoke();
            if (DrawPaperButton(MenuButton(menu, 260), "重玩本章"))
                RestartRequested?.Invoke();
        }

        private void DrawFinish(Rect viewport)
        {
            if (authoredUiReady)
            {
                DrawAuthoredFinish(viewport);
                return;
            }
            Rect menu = DrawMenu(viewport, 310, finishPaper);
            DrawMenuHeader(menu, "已归队", finishTitleRule);
            if (DrawPaperButton(MenuButton(menu, 144), "查看军令", true, finishPrimary))
                OpenOrdersRequested?.Invoke();
            if (DrawPaperButton(MenuButton(menu, 202), "重玩本章", false, finishSecondary))
                RestartRequested?.Invoke();
        }

        private Rect DrawMenu(Rect viewport, float height, Texture2D surface = null)
        {
            Paint(viewport, Opacity(Ink, 0.32f));
            var menu = new Rect(viewport.width * 0.065f, (viewport.height - height) * 0.48f, 402, height);
            DrawPaper(menu, surface == null, surface);
            return menu;
        }

        private void DrawMenuHeader(Rect menu, string title, Texture2D line)
        {
            GUI.Label(new Rect(menu.x + 32, menu.y + 24, menu.width - 64, 26), "第一章 · 陈安", menuKicker);
            GUI.Label(new Rect(menu.x + 32, menu.y + 52, menu.width - 64, 63), title, gameTitle);
            DrawAssetRule(menu.x + 32, menu.y + 124, menu.width - 64, line);
        }

        private static Rect MenuButton(Rect menu, float offset) =>
            new Rect(menu.x + 32, menu.y + offset, menu.width - 64, 47);

        private void DrawGameplay(Rect viewport)
        {
            DrawDrumWave(viewport);
            bool searching = ShowsCurrentOrder;
            if (searching)
            {
                DrawChapterRibbon();
                DrawTaskBrush("认旗归队");
                DrawSearchHint(string.IsNullOrEmpty(SearchHint) ? "找宽横纹旗，靠近并看向吴成，按 E 应答。" : SearchHint);
                DrawControls(viewport);
            }
            else if (!string.IsNullOrEmpty(Status))
            {
                DrawChapterRibbon();
                DrawTaskBrush(Status);
            }

            if (AnswerAnchor != null && string.IsNullOrWhiteSpace(Subtitle))
                DrawAnswer(viewport);
            DrawSubtitle(viewport, searching);
        }

        private void DrawChapterRibbon()
        {
            if (authoredUiReady)
            {
                DrawReferenceGroup("field", FieldTop, Vector2.zero);
                return;
            }
            var ribbon = new Rect(0, 22, 445, 46);
            DrawBrush(ribbon, paperBrush, PaperLight, 0.96f);
            GUI.Label(new Rect(27, 22, 382, 45), ChapterLine, headerLabel);
        }

        private void DrawTaskBrush(string title)
        {
            if (authoredUiReady && title == "认旗归队")
            {
                DrawReferenceGroup("field", FieldOrder, Vector2.zero);
                return;
            }
            var label = new GUIContent(title);
            float width = Mathf.Max(177f, taskLabel.CalcSize(label).x + 8f);
            DrawBrush(new Rect(0, 72, 101f + width, 35), inkBrush, Ink, 0.82f);
            DrawDiamond(new Rect(29, 81, 15, 15), objectiveMark);
            GUI.Label(new Rect(52, 72, width, 35), label, taskLabel);
        }

        private void DrawSearchHint(string hint)
        {
            var content = new GUIContent(hint);
            float width = hintLabel.CalcSize(content).x;
            var strip = new Rect(19, 112, width + 74, 35);
            if (inkBrush != null)
                Paint(strip, Color.white, inkBrush);
            else
                DrawBrush(strip, inkBrush, Ink, 0.72f);
            GUI.Label(new Rect(38, 112, width + 8, 35), content, hintLabel);
        }

        private void DrawAnswer(Rect viewport)
        {
            if (sceneCamera == null)
                return;

            Vector3 point = sceneCamera.WorldToViewportPoint(AnswerAnchor.position);
            if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1)
                return;
            if (authoredUiReady)
            {
                DrawAuthoredAnswer(viewport, point);
                return;
            }

            const float width = 118;
            const float height = 34;
            float anchorX = point.x * viewport.width;
            float anchorY = (1 - point.y) * viewport.height;
            float x = Mathf.Clamp(anchorX - width / 2 - 12, 27, viewport.width - width - 27);
            float y = Mathf.Clamp(anchorY - height - 14, 174, viewport.height - 175);
            float center = x + width / 2;
            float stem = Mathf.Min(16, anchorY - y - height);
            if (stem >= 1)
                Paint(new Rect(Mathf.Clamp(anchorX, x + 12, x + width - 12), y + height - 1, 1, stem), Opacity(Ivory, 0.70f));

            DrawDiamond(new Rect(center - 8, y - 24, 16, 16), targetMark);
            DrawBrush(new Rect(x, y, width, height), interactionStrip ?? inkBrush, Ink, 0.98f);
            DrawKey(new Rect(x + 17, y + 5, 25, 24), "E");
            GUI.Label(new Rect(x + 44, y, 57, height), "应答", contextVerb);
        }

        private void DrawSubtitle(Rect viewport, bool hasControls)
        {
            if (string.IsNullOrWhiteSpace(Subtitle))
                return;

            if (dialogueBody != null && dialogueSpeaker != null)
            {
                DrawDialoguePlates(viewport);
                return;
            }

            string name = Speaker;
            if (!string.IsNullOrWhiteSpace(SoundDirection))
                name = string.IsNullOrWhiteSpace(name) ? SoundDirection : name + "（" + SoundDirection + "）";
            string line = string.IsNullOrWhiteSpace(name) ? Subtitle : name + "：" + Subtitle;
            var content = new GUIContent(line);
            float width = Mathf.Min(viewport.width - 128, 868);
            float height = Mathf.Clamp(subtitleLabel.CalcHeight(content, width), 35, 72);
            float bottom = hasControls ? 77 : 42;
            var rect = new Rect((viewport.width - width) / 2, viewport.height - bottom - height, width, height);
            float shadeWidth = Mathf.Clamp(subtitleLabel.CalcSize(content).x + 128, 272, width + 128);
            var shadeRect = new Rect((viewport.width - shadeWidth) / 2, rect.y - 9, shadeWidth, height + 19);
            Paint(shadeRect, Opacity(Color.black, 0.86f), softShade);
            GUI.Label(new Rect(rect.x, rect.y + 2, rect.width, rect.height), content, subtitleShadow);
            GUI.Label(rect, content, subtitleLabel);
        }

        private void DrawDialoguePlates(Rect viewport)
        {
            string name = Speaker;
            if (!string.IsNullOrWhiteSpace(SoundDirection))
                name = string.IsNullOrWhiteSpace(name) ? SoundDirection : name + "\n" + SoundDirection;

            bool hasName = !string.IsNullOrEmpty(name);
            bool showAnswer = AnswerAnchor != null;
            float totalWidth = Mathf.Min(viewport.width * .945f, 1210f);
            float speakerWidth = hasName ? totalWidth * .086f : 0f;
            float answerWidth = showAnswer ? totalWidth * .088f : 0f;
            float answerGap = showAnswer ? 6f : 0f;
            float lineWidth = totalWidth - speakerWidth - answerWidth - answerGap;
            var line = new GUIContent(Subtitle);
            float height = Mathf.Max(68f, dialogueInk.CalcHeight(line, lineWidth - 54f) + 18f);
            float x = (viewport.width - totalWidth) * .5f;
            float y = viewport.height - 76f - height;

            var linePlate = new Rect(x + speakerWidth, y, lineWidth, height);
            // 白底向左多铺一段压在发言牌下面，红底落在白底之上
            Paint(new Rect(x, y, speakerWidth + lineWidth, height), Color.white, dialogueBody);

            if (hasName)
            {
                // 红底压在纸带上：上下各内缩 8%，左边与纸带左缘齐平（照样图）
                float plateInset = height * .11f;
                var namePlate = new Rect(x, y + plateInset, speakerWidth, height - plateInset * 2f);
                Paint(namePlate, Color.white, dialogueSpeaker);
                GUI.Label(new Rect(namePlate.x, namePlate.y - 4f, namePlate.width, namePlate.height), name,
                    name.IndexOf('\n') >= 0 ? dialogueNameSmall : dialogueName);
            }
            if (hasName)
                Paint(new Rect(linePlate.x + 14f, y + (height - 34f) * .5f, 4f, 34f), PlateRed);
            else if (dialogueRule != null)
                Paint(new Rect(linePlate.x + 8f, y + (height - 40f) * .5f, 6f, 40f), Color.white, dialogueRule);
            GUI.Label(new Rect(linePlate.x + 31f, y - 4f, lineWidth - 43f, height), line, dialogueInk);

            if (showAnswer)
            {
                float answerHeight = height * .64f;
                var answer = new Rect(linePlate.xMax + answerGap, y + (height - answerHeight) * .5f, answerWidth, answerHeight);
                Paint(answer, dialogueAnswerPlate != null ? Color.white : Paper, dialogueAnswerPlate);
                var answerLabel = new GUIContent("应答");
                float answerLabelWidth = dialogueAnswer.CalcSize(answerLabel).x;
                const float keyWidth = 22f, keyHeight = 26f, keyGap = 10f;
                float groupLeft = answer.x + Mathf.Max(6f, (answer.width - keyWidth - keyGap - answerLabelWidth) * .5f);
                DrawKey(new Rect(groupLeft, answer.y + (answer.height - keyHeight) * .5f, keyWidth, keyHeight), "E");
                GUI.Label(new Rect(groupLeft + keyWidth + keyGap, answer.y - 3f, answerLabelWidth, answer.height), "应答", dialogueAnswer);
            }
        }

        private void DrawControls(Rect viewport)
        {
            float y = viewport.height - 51;
            const float width = 790;
            float x = (viewport.width - width) / 2;
            float age = Time.unscaledTime - controlsShownAt;
            float opacity = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((age - 6f) / 1.5f));
            Color previous = SetGuiOpacity(opacity);
            if (authoredUiReady)
            {
                DrawReferenceGroup("field", FieldGuide, BottomCenterAnchor(viewport));
                GUI.color = previous;
                return;
            }
            var strip = new Rect(x - 83, y - 8, width + 166, 49);
            if (controlsStrip != null)
                Paint(strip, Color.white, controlsStrip);
            else
                Paint(strip, Opacity(Ink, 0.79f), softShade);
            for (int i = 0; i < MovementKeys.Length; i++)
                DrawKey(new Rect(x + i * 28, y + 5, 24, 24), MovementKeys[i]);
            GUI.Label(new Rect(x + 116, y, 55, 34), "移动", controlLabel);
            DrawControlSeparator(x + 190, y);
            DrawControl(x + 222, y, "Shift", 55, "快跑");
            DrawControlSeparator(x + 388, y);
            DrawControl(x + 420, y, "Tab", 43, "军令");
            DrawControlSeparator(x + 585, y);
            DrawControl(x + 617, y, "Esc", 42, "暂停");
            GUI.color = previous;
        }

        private void DrawControl(float x, float y, string key, float keyWidth, string verb)
        {
            DrawKey(new Rect(x, y + 5, keyWidth, 24), key);
            GUI.Label(new Rect(x + keyWidth + 11, y, 62, 34), verb, controlLabel);
        }

        private void DrawControlSeparator(float x, float y)
        {
            if (controlsDivider != null)
                Paint(new Rect(x - 1, y + 6, 3, 21), Color.white, controlsDivider);
            else
                Paint(new Rect(x, y + 7, 1, 19), Opacity(Ivory, 0.55f));
        }

        private void DrawKey(Rect rect, string label)
        {
            if (keyCapTexture != null)
            {
                Paint(rect, Color.white, keyCapTexture);
                GUI.Label(new Rect(rect.x, rect.y - 1f, rect.width, rect.height), label, label.Length > 1 ? keyCapLabelSmall : keyCapLabel);
                return;
            }
            Paint(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Opacity(Ink, 0.65f));
            Paint(rect, Paper);
            DrawOutline(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Opacity(Ivory, 0.68f));
            GUI.Label(rect, label, keyLabel);
        }

        private void DrawOrders(Rect viewport)
        {
            if (authoredUiReady)
            {
                DrawAuthoredOrders(viewport);
                return;
            }
            Paint(viewport, Opacity(Ink, 0.12f));
            if (!OrderComplete)
                DrawChapterRibbon();

            var page = new Rect(viewport.width - 394, 19, 378, viewport.height - 38);
            DrawPaper(page, false, OrderComplete ? completedPaper : null);
            float x = page.x + 28;
            float width = page.width - 56;
            if (OrderComplete)
                DrawCompletedOrder(page, x, width);
            else
                DrawCurrentOrder(page, x, width);

            var back = new Rect(x + 8, page.yMax - 86, width - 16, 54);
            if (OrderComplete)
                DrawAssetRule(x, back.y - 19, width, completedRule);
            if (DrawPaperButton(back, "返回", false, OrderComplete ? null : orderReturnFrame))
                CloseOrdersRequested?.Invoke();
        }

        private void DrawCurrentOrder(Rect page, float x, float width)
        {
            GUI.Label(new Rect(x, page.y + 19, width, 58), "军令", pageTitle);
            DrawAssetRule(x, page.y + 86, width, orderTitleRule);
            GUI.Label(new Rect(x, page.y + 101, width, 49), "当前军令", orderLabel);
            var strip = new Rect(x, page.y + 157, width, 57);
            Paint(strip, orderPlate != null ? Color.white : Vermilion, orderPlate);
            GUI.Label(strip, OrderTitle, redOrderLabel);

            float divider = page.y + page.height * 0.66f;
            float flagHeight = Mathf.Clamp(divider - page.y - 234, 190, 255);
            Rect flag = new Rect(x + 29, page.y + 222, width - 54, flagHeight);
            DrawFlag(flag);
            if (parchment == null)
                DrawAssetRule(x, divider, width, orderTitleRule);
            GUI.Label(new Rect(x + 4, divider + 21, width - 8, 82), OrderHint, activeOrderBody);
        }

        private void DrawFlag(Rect rect)
        {
            if (flagSketch != null)
            {
                GUI.DrawTexture(rect, flagSketch, ScaleMode.ScaleToFit, true);
                return;
            }

            float x = rect.x + rect.width * 0.17f;
            float y = rect.y + rect.height * 0.12f;
            float w = rect.width * 0.71f;
            float h = rect.height * 0.67f;
            Paint(new Rect(x - 4, y - 7, 4, h + 41), MutedInk);
            Paint(new Rect(x, y, w, h), Hex(0x5E625B));
            Paint(new Rect(x, y + h * .39f, w, h * .23f), PaperLight);
            DrawOutline(new Rect(x, y, w, h), Opacity(Ink, 0.6f));
        }

        private void DrawCompletedOrder(Rect page, float x, float width)
        {
            float titleY = page.y + 19;
            GUI.Label(new Rect(x, titleY, width, 61), "军令", pageTitle);
            DrawAssetRule(x, titleY + 30, width * 0.24f, completedTitleRule);
            DrawAssetRule(x + width * 0.76f, titleY + 30, width * 0.24f, completedTitleRule);
            DrawCompletionSeal(new Rect(page.center.x - 67, page.y + 91, 134, 70));
            DrawAssetRule(x, page.y + 173, width, completedRule);

            var heading = new Rect(x + 4, page.y + 189, width - 8, 57);
            if (GUI.Button(heading, GUIContent.none, GUIStyle.none))
                ToggleOrderDetails();
            GUI.Label(heading, KnowledgeTitle, articleName);
            if (completedPaper == null && completedLandscape != null)
                Paint(new Rect(page.xMax - 190, page.yMax - 159, 174, 63), Opacity(Color.white, 0.67f), completedLandscape);

            if (!expanded)
            {
                Paint(new Rect(heading.xMax - 13, heading.center.y, 12, 1), MutedInk);
                Paint(new Rect(heading.xMax - 8, heading.center.y - 5, 1, 11), MutedInk);
                return;
            }

            GUI.Label(new Rect(x + 8, page.y + 259, width - 16, 77), KnowledgeQuote, quoteLabel);
            GUI.Label(new Rect(x + 4, page.y + 340, width - 8, 30), "《孙子·军争》", sourceLabel);
            DrawAssetRule(x, page.y + 388, width, completedRule);
            GUI.Label(new Rect(x + 4, page.y + 412, width - 8, 103), KnowledgeExplanation, orderBody);
            GUI.Label(new Rect(x + 4, page.y + 523, width - 8, 27), FlagFootnote, orderFootnote);
        }

        private void DrawCompletionSeal(Rect rect)
        {
            if (completedStamp != null)
            {
                Paint(rect, Color.white, completedStamp);
                return;
            }

            rect.y += 10;
            rect.height -= 20;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(-8f, rect.center);
            if (sealInk != null)
            {
                Paint(rect, Color.white, sealInk);
            }
            else
            {
                DrawOutline(rect, Vermilion, 2);
                Paint(new Rect(rect.x + 5, rect.y + 5, rect.width - 10, rect.height - 10), Vermilion);
            }
            GUI.Label(rect, "已完成", redOrderLabel);
            GUI.matrix = oldMatrix;
        }

        private void ToggleOrderDetails() => expanded = !expanded;

        private void DrawPaper(Rect rect, bool decorated = false, Texture2D surface = null)
        {
            Paint(new Rect(rect.x + 4, rect.y + 5, rect.width + 2, rect.height + 2), Opacity(Ink, 0.36f));
            Texture2D stock = surface != null ? surface : parchment;
            if (stock != null)
                Paint(rect, Color.white, stock);
            else
            {
                Paint(rect, Paper);
                Paint(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), PaperLight);
                DrawOutline(rect, Opacity(MutedInk, 0.64f));
            }

            if (!decorated)
                return;

            var line = new Rect(rect.x + 10, rect.y + 10, rect.width - 20, rect.height - 20);
            DrawOutline(line, Opacity(PaperLine, .74f));
            DrawOutline(new Rect(line.x - 1, line.y - 1, 8, 8), PaperLine);
            DrawOutline(new Rect(line.xMax - 7, line.y - 1, 8, 8), PaperLine);
            DrawOutline(new Rect(line.x - 1, line.yMax - 7, 8, 8), PaperLine);
            DrawOutline(new Rect(line.xMax - 7, line.yMax - 7, 8, 8), PaperLine);
        }

        private bool DrawPaperButton(Rect rect, string text, bool primary = false, Texture2D surface = null)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (surface != null)
            {
                Paint(rect, Color.white, surface);
                if (hover)
                    Paint(rect, Opacity(primary ? PaperLight : PaperLine, 0.16f));
            }
            else if (primary)
            {
                Paint(rect, hover ? Hex(0xA14331) : Vermilion);
                DrawOutline(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), Opacity(PaperLight, 0.67f));
            }
            else
            {
                if (hover)
                    Paint(rect, Opacity(PaperLine, 0.21f));
                DrawOutline(rect, Opacity(MutedInk, hover ? 0.92f : 0.69f));
                DrawOutline(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), Opacity(PaperLine, 0.26f));
            }
            GUI.Label(rect, text, primary ? buttonIvory : buttonInk);
            return clicked;
        }

        private static void DrawRule(float x, float y, float width) =>
            Paint(new Rect(x, y, width, 1), Opacity(MutedInk, 0.72f));

        private static void DrawAssetRule(float x, float y, float width, Texture2D surface)
        {
            if (surface != null)
                Paint(new Rect(x, y - 1, width, 3), Color.white, surface);
            else
                DrawRule(x, y, width);
        }

        private static void DrawOutline(Rect rect, Color color, float width = 1)
        {
            Paint(new Rect(rect.x, rect.y, rect.width, width), color);
            Paint(new Rect(rect.x, rect.yMax - width, rect.width, width), color);
            Paint(new Rect(rect.x, rect.y, width, rect.height), color);
            Paint(new Rect(rect.xMax - width, rect.y, width, rect.height), color);
        }

        private void DrawDiamond(Rect rect, Texture2D surface)
        {
            if (surface != null)
            {
                Paint(rect, Color.white, surface);
                return;
            }

            Paint(rect, Vermilion, diamond);
            Paint(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), Ivory, diamond);
        }

        private void DrawBrush(Rect rect, Texture texture, Color fallback, float alpha)
        {
            Paint(rect, texture != null ? Opacity(Color.white, alpha) : Opacity(fallback, alpha),
                texture != null ? texture : edgeShade);
        }

        private static Color SetGuiOpacity(float alpha)
        {
            Color old = GUI.color;
            GUI.color = Opacity(old, old.a * alpha);
            return old;
        }

        private void CreateStyles()
        {
            sans = Resources.Load<Font>("WanchengSans");
            serif = Resources.Load<Font>("WanchengSerif") ?? sans;
            CreateDrumWaveStyles();
            if (Mode == ChapterView.DrumOnly)
            {
                stylesReady = true;
                return;
            }

            gameTitle = Label(serif, 54, Ink);
            menuChapter = Label(serif, 34, Vermilion);
            pageTitle = Label(serif, 51, Ink, TextAnchor.MiddleCenter);
            menuKicker = Label(sans, 16, MutedInk);
            headerLabel = Label(serif, 28, Ink);
            taskLabel = Label(serif, 24, Ivory);
            hintLabel = Label(sans, 18, Ivory);
            buttonInk = Label(serif, 25, Ink, TextAnchor.MiddleCenter);
            buttonIvory = Label(serif, 25, Ivory, TextAnchor.MiddleCenter);
            orderLabel = Label(serif, 27, Ink);
            redOrderLabel = Label(serif, 33, Ivory, TextAnchor.MiddleCenter);
            activeOrderBody = Label(serif, 22, Ink, TextAnchor.UpperLeft, true);
            orderBody = Label(serif, 19, Ink, TextAnchor.UpperLeft, true);
            articleName = Label(serif, 34, Ink, TextAnchor.MiddleCenter);
            quoteLabel = Label(serif, 26, Ink, TextAnchor.MiddleCenter, true);
            sourceLabel = Label(serif, 18, MutedInk, TextAnchor.MiddleRight);
            orderFootnote = Label(sans, 15, MutedInk);
            contextVerb = Label(serif, 19, Ivory, TextAnchor.MiddleCenter);
            keyLabel = Label(serif, 17, Ink, TextAnchor.MiddleCenter);
            keyCapLabel = Label(serif, 16, Ivory, TextAnchor.MiddleCenter);
            keyCapLabel.fontStyle = FontStyle.Bold;
            keyCapLabelSmall = Label(serif, 13, Ivory, TextAnchor.MiddleCenter);
            keyCapLabelSmall.fontStyle = FontStyle.Bold;
            controlLabel = Label(serif, 18, Ivory);
            subtitleLabel = Label(sans, 23, Ivory, TextAnchor.MiddleCenter, true);
            subtitleShadow = Label(sans, 23, Opacity(Color.black, 0.92f), TextAnchor.MiddleCenter, true);
            dialogueInk = Label(serif, 30, Ink, TextAnchor.MiddleLeft, true);
            dialogueName = Label(serif, 34, Ivory, TextAnchor.MiddleCenter, true);
            dialogueNameSmall = Label(serif, 23, Ivory, TextAnchor.MiddleCenter, true);
            dialogueAnswer = Label(serif, 26, Ink, TextAnchor.MiddleCenter, true);

            gameTitle.fontStyle = FontStyle.Bold;
            pageTitle.fontStyle = FontStyle.Bold;
            headerLabel.fontStyle = FontStyle.Bold;
            taskLabel.fontStyle = FontStyle.Bold;
            buttonInk.fontStyle = FontStyle.Bold;
            buttonIvory.fontStyle = FontStyle.Bold;
            orderLabel.fontStyle = FontStyle.Bold;
            redOrderLabel.fontStyle = FontStyle.Bold;
            articleName.fontStyle = FontStyle.Bold;
            contextVerb.fontStyle = FontStyle.Bold;
            dialogueName.fontStyle = FontStyle.Bold;
            dialogueNameSmall.fontStyle = FontStyle.Bold;

            parchment = PaperTexture("parchment");
            paperBrush = PaperTexture("paper-brush");
            inkBrush = PaperTexture("ink-brush");
            sealInk = PaperTexture("seal-ink");
            flagSketch = PaperTexture("flag-sketch");
            objectiveMark = PaperTexture("field-objective-mark");
            targetMark = PaperTexture("field-target-mark");
            interactionStrip = PaperTexture("field-interaction-strip");
            controlsStrip = PaperTexture("field-controls-strip");
            controlsDivider = PaperTexture("field-controls-divider");
            dialogueBody = PaperTexture("dialogue-plate");
            dialogueSpeaker = PaperTexture("speaker-plate");
            dialogueRule = PaperTexture("dialogue-rule");
            dialogueAnswerPlate = PaperTexture("answer-plate");
            keyCapTexture = PaperTexture("key-cap");
            keyCapStyle = new GUIStyle(GUIStyle.none)
            {
                border = new RectOffset(10, 10, 10, 10),
                padding = new RectOffset(0, 0, 0, 0),
                stretchWidth = true,
                stretchHeight = true
            };
            if (keyCapTexture != null)
                keyCapStyle.normal.background = keyCapTexture;
            orderPlate = PaperTexture("orders-objective-plate");
            orderTitleRule = PaperTexture("orders-title-rule");
            orderReturnFrame = PaperTexture("orders-return-frame");
            completedPaper = PaperTexture("completed-orders-paper");
            completedStamp = PaperTexture("completed-stamp");
            completedLandscape = PaperTexture("completed-landscape");
            completedTitleRule = PaperTexture("completed-title-rule");
            completedRule = PaperTexture("completed-rule");
            pausePaper = PaperTexture("pause-paper");
            pausePrimary = PaperTexture("pause-primary");
            pauseTitleRule = PaperTexture("pause-title-rule");
            finishPaper = PaperTexture("complete-paper");
            finishPrimary = PaperTexture("complete-primary");
            finishSecondary = PaperTexture("complete-secondary");
            finishTitleRule = PaperTexture("complete-title-rule");

            edgeShade = MakeTexture("Wancheng brush fallback", 96, 16,
                (x, y) => Mathf.SmoothStep(0, 1, (95 - x) / 18f) * SoftEdge(y / 15f, 0.09f));
            diamond = MakeTexture("Wancheng diamond", 21, 21,
                (x, y) => Mathf.Clamp01(10.5f - Mathf.Abs(x - 10) - Mathf.Abs(y - 10)));
            LoadAuthoredUi();
            stylesReady = true;
        }

        private static Texture2D PaperTexture(string key) => Resources.Load<Texture2D>("PaperUi/" + key);

        private static GUIStyle Label(Font font, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var style = new GUIStyle
            {
                font = font,
                fontSize = size,
                alignment = anchor,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = color;
            return style;
        }

        private static float SoftEdge(float value, float width) =>
            Mathf.SmoothStep(0, 1, Mathf.Min(value, 1 - value) / width);

        private static Texture2D MakeTexture(string name, int width, int height, Func<int, int, float> alphaAt)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    colors[y * width + x] = Opacity(Color.white, alphaAt(x, y));
            texture.SetPixels(colors);
            texture.Apply(false, true);
            return texture;
        }

        private static void Paint(Rect rect, Color color, Texture texture = null)
        {
            Color old = GUI.color;
            GUI.color = old * color;
            GUI.DrawTexture(rect, texture == null ? Texture2D.whiteTexture : texture, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        private static Color Opacity(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void OnDestroy()
        {
            DestroySettingsAssets();
            Destroy(softShade);
            Destroy(edgeShade);
            Destroy(diamond);
            Destroy(drumWaveTexture);
        }
    }
}
