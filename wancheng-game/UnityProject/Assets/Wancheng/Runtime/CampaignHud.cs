using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal sealed class CampaignHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(37, 28, 19, 255);
        private static readonly Color Paper = new Color32(231, 214, 183, 255);
        private static readonly Color Ivory = new Color32(248, 235, 208, 255);
        private static readonly Color Rust = new Color32(132, 54, 41, 255);
        private static readonly Color PlateRed = new Color32(122, 30, 24, 255);
        private static readonly Color Shade = new Color32(32, 27, 23, 209);
        private static readonly Color Line = new Color32(117, 96, 71, 173);
        private static readonly Rect[] FieldControlRects =
        {
            new Rect(217f, 675f, 26f, 30f), new Rect(245f, 675f, 27f, 30f), new Rect(273f, 675f, 27f, 30f),
            new Rect(301f, 675f, 29f, 30f), new Rect(336f, 676f, 45f, 28f), new Rect(413f, 677f, 11f, 28f),
            new Rect(494f, 675f, 49f, 29f), new Rect(549f, 675f, 50f, 29f), new Rect(662f, 677f, 12f, 28f),
            new Rect(745f, 675f, 40f, 29f), new Rect(793f, 675f, 46f, 29f), new Rect(904f, 677f, 11f, 28f),
            new Rect(985f, 675f, 40f, 30f), new Rect(1031f, 676f, 45f, 28f)
        };
        private static readonly string[] FieldControlKeys =
        {
            "W", "A", "S", "D", null, null, "Shift", null, null, "Tab", null, null, "Esc", null
        };
        private CampaignChapter game;
        private bool readingCompleted;
        private int selectedOrder = -1, chroniclePage;
        private bool settingsOpen, resolutionMenu;
        private ChapterPreferences settingsDraft;
        private ChapterDisplaySize[] settingsResolutions = Array.Empty<ChapterDisplaySize>();
        private int settingsQualityDraft;
        private float settingsAppliedUntil;
        private Texture2D paperTexture, paperBrush, brushTexture, focusDot;
        private Texture2D fieldControls, fieldInteraction, fieldObjectiveMark, fieldTargetMark;
        private Texture2D dialoguePaper, dialogueSpeakerPlate, dialogueRule, dialogueAnswerPlate;
        private Texture2D softButton;
        private Texture2D[] fieldControlPieces;
        private Texture2D interactionKey;
        private Texture2D keyCapTexture;
        private Texture2D ordersObjective, ordersRule, ordersReturn;
        private Texture2D pausePaper, pausePrimary, pauseRule;
        private Texture2D completePaper, completePrimary, completeSecondary, completeRule;
        private Texture2D completedPaper, completedStamp, completedRule;
        private readonly Dictionary<string, Texture2D> settingsArt = new Dictionary<string, Texture2D>();
        private GUIStyle settingsTrack, settingsThumb;
        private GUIStyle title, body, small, objective, action, center, button, primary;
        private GUIStyle dialogueText, dialogueName, dialogueNameSmall, dialogueAnswer, badge;
        private GUIStyle settingsFeedback;
        private GUIStyle keyCapStyle, keyCapLabel, keyCapLabelSmall;
        private Font serif, sans;
        internal bool SettingsOpen => settingsOpen;

        internal void Initialize(CampaignChapter chapter)
        {
            game = chapter;
            paperTexture = Resources.Load<Texture2D>("PaperUi/parchment");
            paperBrush = Resources.Load<Texture2D>("PaperUi/paper-brush");
            brushTexture = Resources.Load<Texture2D>("PaperUi/ink-brush");
            fieldControls = Resources.Load<Texture2D>("PaperUi/field-controls-strip");
            fieldInteraction = Resources.Load<Texture2D>("PaperUi/field-interaction-strip");
            fieldObjectiveMark = Resources.Load<Texture2D>("PaperUi/field-objective-mark");
            fieldTargetMark = Resources.Load<Texture2D>("PaperUi/field-target-mark");
            dialoguePaper = Resources.Load<Texture2D>("PaperUi/dialogue-plate");
            dialogueSpeakerPlate = Resources.Load<Texture2D>("PaperUi/speaker-plate");
            dialogueRule = Resources.Load<Texture2D>("PaperUi/dialogue-rule");
            dialogueAnswerPlate = Resources.Load<Texture2D>("PaperUi/answer-plate");
            softButton = Resources.Load<Texture2D>("PaperUi/soft-button");
            interactionKey = Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-interaction-key");
            keyCapTexture = Resources.Load<Texture2D>("PaperUi/key-cap");
            fieldControlPieces = new[]
            {
                null, // W 键由 key-cap 键帽绘制，下面 4/6/9/12 位同理
                null, // A
                null, // S
                null, // D
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-label-move"),
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-controls-divider-1"),
                null, // Shift
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-label-run"),
                Resources.Load<Texture2D>("PaperUi/field-controls-divider"),
                null, // Tab
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-label-orders"),
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-controls-divider-3"),
                null, // Esc
                Resources.Load<Texture2D>("PaperUi/ReferenceLayers/field-label-pause")
            };
            ordersObjective = Resources.Load<Texture2D>("PaperUi/orders-objective-plate");
            ordersRule = Resources.Load<Texture2D>("PaperUi/orders-title-rule");
            ordersReturn = Resources.Load<Texture2D>("PaperUi/orders-return-frame");
            pausePaper = Resources.Load<Texture2D>("PaperUi/pause-paper");
            pausePrimary = Resources.Load<Texture2D>("PaperUi/pause-primary");
            pauseRule = Resources.Load<Texture2D>("PaperUi/pause-title-rule");
            completePaper = Resources.Load<Texture2D>("PaperUi/complete-paper");
            completePrimary = Resources.Load<Texture2D>("PaperUi/complete-primary");
            completeSecondary = Resources.Load<Texture2D>("PaperUi/complete-secondary");
            completeRule = Resources.Load<Texture2D>("PaperUi/complete-title-rule");
            completedPaper = Resources.Load<Texture2D>("PaperUi/completed-orders-paper");
            completedStamp = Resources.Load<Texture2D>("PaperUi/completed-stamp");
            completedRule = Resources.Load<Texture2D>("PaperUi/completed-title-rule");
            LoadSettingsArt();
            focusDot = new Texture2D(24, 24, TextureFormat.RGBA32, false) { name = "交互白点" };
            for (int y = 0; y < focusDot.height; y++)
            for (int x = 0; x < focusDot.width; x++)
            {
                float radius = new Vector2(x - 11.5f, y - 11.5f).magnitude;
                float edge = Mathf.Clamp01(11.5f - radius);
                float fill = Mathf.Clamp01(8.5f - radius);
                focusDot.SetPixel(x, y, new Color(fill, fill, fill, edge));
            }
            focusDot.Apply(false, true);
        }

        private void OnDestroy() => Destroy(focusDot);

        private void OnGUI()
        {
            if (game == null)
                return;
            if (title == null)
                CreateStyles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0f)
                return;
            var viewport = new Rect(0, 0, Screen.width / scale, Screen.height / scale);
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * saved;
            try
            {
                if (!game.OrdersOpen)
                {
                    readingCompleted = false;
                    selectedOrder = -1;
                }
                if (game.ScreenFade > 0f)
                    Draw(viewport, new Color(0, 0, 0, game.ScreenFade));
                if (settingsOpen)
                    DrawSettings(viewport);
                else if (game.OrdersOpen)
                    DrawOrders(viewport);
                else if (game.IsPaused)
                    DrawPause(viewport);
                else if (game.IsFinished)
                    DrawFinished(viewport);
                else
                    DrawPlay(viewport);
            }
            finally
            {
                GUI.matrix = saved;
            }
        }

        private void DrawPlay(Rect viewport)
        {
            bool showFieldHud = !game.FieldHudSuppressed && game.ScreenFade < CampaignChapter.FieldHudFadeThreshold;
            if (showFieldHud)
            {
                DrawObjectiveNotice();
                DrawCampaignControls(viewport);
                if (game.DragProgress >= 0f)
                    DrawDragArc(viewport);
                else if (!game.AimHudSuppressed)
                {
                    Draw(new Rect(viewport.width * .5f - 1.4f, viewport.height * .5f - 1.4f, 2.8f, 2.8f), Ivory);
                    DrawFocus(viewport);
                }
                if (!float.IsNaN(game.BalanceDeflection))
                    DrawBalance(viewport);
                DrawCompletionNotice();
            }

            if (!string.IsNullOrEmpty(game.CurrentSubtitle))
            {
                bool hasSpeaker = !string.IsNullOrWhiteSpace(game.CurrentSpeaker);
                bool showAnswer = game.CurrentHint.IndexOf("E", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    game.CurrentHint.Contains("应答");
                float totalWidth = Mathf.Min(viewport.width * .945f, 1210f);
                float speakerWidth = hasSpeaker ? totalWidth * .086f : 0f;
                float answerWidth = showAnswer ? totalWidth * .088f : 0f;
                float answerGap = showAnswer ? 6f : 0f;
                float lineWidth = totalWidth - speakerWidth - answerWidth - answerGap;
                var line = new GUIContent(game.CurrentSubtitle);
                float height = Mathf.Max(68f, dialogueText.CalcHeight(line, lineWidth - 54f) + 18f);
                float x = (viewport.width - totalWidth) * .5f;
                float y = viewport.height - 76f - height;

                var dialogue = new Rect(x + speakerWidth, y, lineWidth, height);
                // 白底向左多铺一段压在发言牌下面，红底落在白底之上
                var paper = new Rect(x, y, speakerWidth + lineWidth, height);
                Draw(paper, dialoguePaper != null ? Color.white : Shade, dialoguePaper);

                if (hasSpeaker)
                {
                    // 红底压在纸带上：上下各内缩 8%，左边与纸带左缘齐平（照样图）
                    float plateInset = height * .11f;
                    var speaker = new Rect(x, y + plateInset, speakerWidth, height - plateInset * 2f);
                    Draw(speaker, Color.white, dialogueSpeakerPlate);
                    GUI.Label(new Rect(speaker.x, speaker.y - 4f, speaker.width, speaker.height), game.CurrentSpeaker,
                        game.CurrentSpeaker.IndexOf('\n') >= 0 ? dialogueNameSmall : dialogueName);
                }

                if (hasSpeaker)
                    Draw(new Rect(dialogue.x + 14f, y + (height - 34f) * .5f, 4f, 34f), PlateRed);
                else if (dialogueRule != null)
                    Draw(new Rect(dialogue.x + 8f, y + (height - 40f) * .5f, 6f, 40f), Color.white, dialogueRule);
                GUI.Label(new Rect(dialogue.x + 31f, y - 4f, lineWidth - 43f, height), line, dialogueText);

                if (showAnswer)
                {
                    float answerHeight = height * .64f;
                    var answer = new Rect(dialogue.xMax + answerGap, y + (height - answerHeight) * .5f, answerWidth, answerHeight);
                    Draw(answer, dialogueAnswerPlate != null ? Color.white : Paper, dialogueAnswerPlate);
                    var answerLabel = new GUIContent("应答");
                    float answerLabelWidth = dialogueAnswer.CalcSize(answerLabel).x;
                    const float keyWidth = 22f, keyHeight = 26f, keyGap = 10f;
                    float groupLeft = answer.x + Mathf.Max(6f, (answer.width - keyWidth - keyGap - answerLabelWidth) * .5f);
                    DrawKeyCap(new Rect(groupLeft, answer.y + (answer.height - keyHeight) * .5f, keyWidth, keyHeight), "E");
                    GUI.Label(new Rect(groupLeft + keyWidth + keyGap, answer.y - 3f, answerLabelWidth, answer.height), "应答", dialogueAnswer);
                }
            }

            if (showFieldHud && string.IsNullOrEmpty(game.CurrentSubtitle) && !string.IsNullOrEmpty(game.CurrentHint))
            {
                float width = Mathf.Min(viewport.width - 100f, Mathf.Max(170f, center.CalcSize(new GUIContent(game.CurrentHint)).x + 36f));
                var tip = new Rect(viewport.width * .5f - width * .5f, viewport.height - 105f, width, 37f);
                Draw(tip, fieldInteraction != null ? Color.white : Shade, fieldInteraction);
                GUI.Label(tip, game.CurrentHint, center);
                if (game.ActionProgress >= 0f)
                {
                    Draw(new Rect(tip.x, tip.yMax, tip.width, 4f), Line);
                    Draw(new Rect(tip.x, tip.yMax, tip.width * game.ActionProgress, 4f), Ivory);
                }
            }
        }

        private void DrawObjectiveNotice()
        {
            float opacity = game.ObjectiveNoticeOpacity;
            if (opacity <= 0f)
                return;

            var heading = new Rect(14f, 18f, 419f, 46f);
            Draw(new Rect(heading.x + 2f, heading.y + 3f, heading.width, heading.height), new Color(0, 0, 0, .28f * opacity));
            Draw(heading, WithOpacity(Color.white, opacity), paperBrush);
            Draw(new Rect(14f, 70f, 439f, 55f), WithOpacity(Shade, opacity), brushTexture);
            Color previous = GUI.color;
            GUI.color = WithOpacity(previous, opacity);
            GUI.Label(new Rect(29f, 19f, 385f, 42f), game.ChapterHeading, title);
            if (fieldObjectiveMark != null)
                Draw(new Rect(25f, 78f, 20f, 27f), Color.white, fieldObjectiveMark);
            else
                GUI.Label(new Rect(31f, 74f, 9f, 37f), "◆", badge);
            GUI.Label(new Rect(48f, 72f, 377f, 46f), game.CurrentObjective, objective);
            GUI.color = previous;
        }

        private void DrawCampaignControls(Rect viewport)
        {
            if (fieldControls == null)
                return;

            Vector2 anchor = new Vector2((viewport.width - 1280f) * .5f, viewport.height - 720f);
            float opacity = Mathf.Lerp(1f, .82f, Mathf.Clamp01((Time.unscaledTime - 6f) / 1.5f));
            Color tint = WithOpacity(Color.white, opacity);
            Draw(new Rect(anchor.x + 199f, anchor.y + 668f, 906f, 46f), tint, fieldControls);
            for (int index = 0; index < fieldControlPieces.Length; index++)
            {
                var piece = new Rect(anchor.x + FieldControlRects[index].x, anchor.y + FieldControlRects[index].y,
                    FieldControlRects[index].width, FieldControlRects[index].height);
                string key = FieldControlKeys[index];
                if (key == null)
                {
                    Draw(piece, tint, fieldControlPieces[index]);
                    continue;
                }
                Color saved = GUI.color;
                GUI.color = tint;
                DrawKeyCap(piece, key);
                GUI.color = saved;
            }
        }

        private void DrawBalance(Rect viewport)
        {
            float lean = game.BalanceDeflection;
            var bounds = new Rect(viewport.center.x - 122f, viewport.height - 242f, 244f, 43f);
            Draw(bounds, fieldInteraction != null ? Color.white : Shade, fieldInteraction);
            var track = new Rect(bounds.x + 42f, bounds.y + 19f, bounds.width - 84f, 6f);
            Draw(track, Line);
            Draw(new Rect(track.x, track.y, track.width * .14f, track.height), Rust);
            Draw(new Rect(track.xMax - track.width * .14f, track.y, track.width * .14f, track.height), Rust);
            Draw(new Rect(track.center.x - .8f, track.y - 3f, 1.6f, 12f), Ivory);
            float cursor = Mathf.Lerp(track.x, track.xMax, (lean + 1f) * .5f);
            Draw(new Rect(cursor - 3f, track.y - 5f, 6f, 16f), Ivory);
            GUI.Label(new Rect(bounds.x + 6f, bounds.y + 3f, 29f, 35f), "A", center);
            GUI.Label(new Rect(bounds.xMax - 35f, bounds.y + 3f, 29f, 35f), "D", center);
        }

        private void DrawDragArc(Rect viewport)
        {
            Vector2 start = new Vector2(viewport.center.x - 65f, viewport.center.y + 64f);
            Vector2 bend = start + new Vector2(24f, -142f);
            Vector2 end = start + new Vector2(163f, -182f);
            const int segments = 24;
            Vector2 previous = start;

            for (int segment = 1; segment <= segments; segment++)
            {
                float portion = segment / (float)segments;
                Vector2 next = Vector2.Lerp(Vector2.Lerp(start, bend, portion), Vector2.Lerp(bend, end, portion), portion);
                DrawStroke(previous, next, 8f, Shade);
                DrawStroke(previous, next, 3.2f, portion <= game.DragProgress ? Ivory : new Color(.88f, .77f, .62f, .48f));
                previous = next;
            }
            DrawStroke(end - new Vector2(18f, 7f), end, 3f, Ivory);
            DrawStroke(end - new Vector2(12f, -15f), end, 3f, Ivory);
            Draw(new Rect(start.x - 6f, start.y - 6f, 12f, 12f), Ivory, focusDot);
        }

        private static void DrawStroke(Vector2 start, Vector2 end, float width, Color color)
        {
            Matrix4x4 saved = GUI.matrix;
            Vector2 direction = end - start;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, start);
            Draw(new Rect(start.x, start.y - width * .5f, direction.magnitude + 1f, width), color);
            GUI.matrix = saved;
        }

        private void DrawCompletionNotice()
        {
            if (string.IsNullOrEmpty(game.CompletionNotice))
                return;

            float opacity = game.CompletionNoticeOpacity;
            float width = Mathf.Clamp(small.CalcSize(new GUIContent(game.CompletionNotice)).x + 34f, 220f, 418f);
            var ribbon = new Rect(15f, 130f, width, 38f);
            Draw(new Rect(ribbon.x + 2f, ribbon.y + 3f, ribbon.width, ribbon.height), new Color(0, 0, 0, .32f * opacity));
            Color paper = paperBrush == null ? Paper : Color.white;
            paper.a = opacity;
            Draw(ribbon, paper, paperBrush);
            Draw(new Rect(ribbon.x, ribbon.y, 4f, ribbon.height), new Color(Rust.r, Rust.g, Rust.b, opacity));
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * opacity);
            GUI.Label(new Rect(ribbon.x + 14f, ribbon.y, ribbon.width - 24f, ribbon.height), game.CompletionNotice, small);
            GUI.color = previous;
        }

        private void DrawFocus(Rect viewport)
        {
            if (!game.FocusPoint.HasValue)
                return;
            Vector3 point = game.ViewCamera.WorldToViewportPoint(game.FocusPoint.Value);
            if (point.z <= 0f || point.x < .015f || point.x > .985f || point.y < .025f || point.y > .985f)
                return;

            Vector2 anchor = new Vector2(point.x * viewport.width, (1f - point.y) * viewport.height);
            float size = game.FocusActionReady ? 12f : 9f;
            Texture2D targetMark = fieldTargetMark != null ? fieldTargetMark : focusDot;
            Draw(new Rect(anchor.x - size * .5f, anchor.y - size * .5f, size, size), Color.white, targetMark);
            if (!game.FocusActionReady || string.IsNullOrEmpty(game.FocusAction))
                return;

            float width = Mathf.Max(85f, action.CalcSize(new GUIContent(game.FocusAction)).x + 46f);
            float left = Mathf.Clamp(anchor.x - width * .5f, 10f, viewport.width - width - 10f);
            float top = Mathf.Min(anchor.y + 14f, viewport.height - 38f);
            var label = new Rect(left, top, width, 30f);
            Draw(label, fieldInteraction != null ? Color.white : Shade, fieldInteraction);
            var key = new Rect(label.x + 7f, label.y + 4f, 23f, 22f);
            Draw(key, interactionKey != null ? Color.white : Ivory, interactionKey);
            GUI.Label(key, "E", button);
            GUI.Label(new Rect(key.xMax + 8f, label.y, width - 41f, label.height), game.FocusAction, action);
        }

        private void DrawOrders(Rect viewport)
        {
            Draw(viewport, new Color(0, 0, 0, .11f));
            var paper = new Rect(viewport.width - 409f, 28f, 385f, viewport.height - 56f);
            var records = game.KnownOrders;
            if (string.IsNullOrEmpty(game.CurrentObjective) && records.Count > 0)
                readingCompleted = true;
            DrawLayer(paper, completedPaper);
            DrawPageHeader(paper, "军令", readingCompleted ? completedRule : ordersRule);
            var currentTab = new Rect(paper.x + 29f, paper.y + 101f, 149f, 38f);
            var completedTab = new Rect(paper.x + 195f, paper.y + 101f, 161f, 38f);
            if (!string.IsNullOrEmpty(game.CurrentObjective) && DrawButton(currentTab, "当前军令", !readingCompleted))
                readingCompleted = false;
            if (records.Count > 0 && DrawButton(completedTab, "已完成", readingCompleted))
                readingCompleted = true;
            if (readingCompleted && records.Count > 0)
            {
                if (selectedOrder < 0 || selectedOrder >= records.Count)
                    selectedOrder = records.Count - 1;
                for (int index = 0; index < records.Count; index++)
                {
                    var option = new Rect(paper.x + 29f + index % 2 * 166f, paper.y + 152f + index / 2 * 40f, 160f, 34f);
                    if (DrawButton(option, records[index].Title, selectedOrder == index))
                        selectedOrder = index;
                }
                float paragraphTop = paper.y + 164f + (records.Count + 1) / 2 * 40f;
                GUI.Label(new Rect(paper.x + 32f, paragraphTop, paper.width - 64f, paper.yMax - paragraphTop - 78f),
                    records[selectedOrder].Text, body);
            }
            else
            {
                DrawLayer(new Rect(paper.x + 32f, paper.y + 158f, paper.width - 64f, 68f), ordersObjective);
                GUI.Label(new Rect(paper.x + 46f, paper.y + 159f, paper.width - 92f, 66f), game.CurrentObjective, objective);
                GUI.Label(new Rect(paper.x + 32f, paper.y + 245f, paper.width - 64f, 189f), game.CurrentControls, body);
            }
            if (DrawButton(new Rect(paper.x + 29f, paper.yMax - 78f, paper.width - 58f, 64f), "返回", false, ordersReturn))
                game.SetOrders(false);
        }

        private void DrawPause(Rect viewport)
        {
            Draw(viewport, new Color(0, 0, 0, .26f));
            var paper = new Rect(viewport.center.x - 227f, viewport.center.y - 168f, 454f, 336f);
            DrawLayer(paper, pausePaper);
            DrawPageHeader(paper, "暂停", pauseRule);
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 95f, paper.width - 78f, 43f), "继续", true, pausePrimary))
                game.SetPause(false);
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 145f, paper.width - 78f, 43f), "设置", false))
                OpenSettings();
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 195f, paper.width - 78f, 43f), "重试本章", false))
                game.Replay();
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 245f, paper.width - 78f, 43f), "回到第一章", false))
                CampaignNavigation.Load(1);
        }

        private void DrawFinished(Rect viewport)
        {
            Draw(viewport, new Color(0, 0, 0, .29f));
            var paper = new Rect(viewport.center.x - 305f, viewport.center.y - 288f, 610f, 576f);
            DrawLayer(paper, completePaper);
            DrawPageHeader(paper, "皖城战史", completedRule ?? completeRule);
            if (completedStamp != null)
                Draw(new Rect(paper.xMax - 82f, paper.y + 17f, 48f, 48f), Color.white, completedStamp);
            float tabWidth = (paper.width - 56f - 24f) / Chronicle.Length;
            for (int index = 0; index < Chronicle.Length; index++)
            {
                var tab = new Rect(paper.x + 28f + index * (tabWidth + 8f), paper.y + 96f, tabWidth, 38f);
                if (DrawButton(tab, Chronicle[index].Title, chroniclePage == index))
                    chroniclePage = index;
            }
            var entry = Chronicle[chroniclePage];
            Draw(new Rect(paper.x + 28f, paper.y + 148f, paper.width - 56f, 1f), Line);
            GUI.Label(new Rect(paper.x + 32f, paper.y + 163f, paper.width - 64f, 43f), entry.Title, title);
            GUI.Label(new Rect(paper.x + 32f, paper.y + 216f, paper.width - 64f, 173f), entry.Text, body);
            GUI.Label(new Rect(paper.x + 32f, paper.y + 395f, paper.width - 64f, 42f), entry.Source, small);
            if (DrawButton(new Rect(paper.x + 28f, paper.yMax - 69f, 170f, 43f), "查阅军令", false, completeSecondary))
                game.SetOrders(true);
            if (DrawButton(new Rect(paper.x + 218f, paper.yMax - 69f, 160f, 43f), "重试本章", false, completeSecondary))
                game.Replay();
            if (DrawButton(new Rect(paper.x + 398f, paper.yMax - 69f, 184f, 43f), "回到第一章", true, completePrimary))
                game.Continue();
        }

        private static readonly (string Title, string Text, string Source)[] Chronicle =
        {
            ("皖城屯田", "朱光在皖经营屯田。吕蒙担心收成之后，守军粮足兵增，建议及早进攻。", "《三国志·吕蒙传》"),
            ("四面速攻", "诸将提出先修攻城设施。吕蒙认为拖久了可能引来援兵，主张四面同时攻城，孙权采纳。吴军清晨发起攻势，到吃早饭时攻下皖城。", "《三国志·吕蒙传》正文及裴注引《吴书》"),
            ("先登之功", "甘宁在前督攻、攀城，吕蒙擂鼓，率精锐接上。战后论功，史书记载吕蒙功劳最大，甘宁次之。", "《三国志·吕蒙传》《甘宁传》"),
            ("城破与退兵", "守将朱光被俘。张辽率兵来援，到了夹石，听闻皖城已经失守，随即退兵。", "《三国志·吕蒙传》《吴主传》")
        };

        private void DrawPageHeader(Rect page, string text, Texture2D rule = null)
        {
            var heading = new Rect(page.x + 27f, page.y + 17f, page.width - 54f, 51f);
            GUI.Label(heading, text, title);
            Draw(new Rect(heading.x, heading.yMax + 10f, heading.width, 1f), Line);
            if (rule != null)
            {
                float width = Mathf.Min(heading.width, rule.width / (float)rule.height * 10f);
                Draw(new Rect(heading.center.x - width * .5f, heading.yMax + 6f, width, 10f), Color.white, rule);
            }
        }

        private void DrawSheet(Rect bounds, float opacity = 1f)
        {
            Draw(new Rect(bounds.x + 2f, bounds.y + 3f, bounds.width, bounds.height), new Color(0, 0, 0, .28f * opacity));
            Draw(bounds, WithOpacity(paperTexture != null ? Color.white : Paper, opacity), paperTexture);
            Draw(new Rect(bounds.x, bounds.yMax - 2f, bounds.width, 2f), WithOpacity(Line, opacity));
        }

        private bool DrawButton(Rect bounds, string name, bool filled, Texture2D frame = null)
        {
            bool hover = bounds.Contains(Event.current.mousePosition);
            Texture2D art = frame != null ? frame : (filled ? completePrimary : (softButton != null ? softButton : completeSecondary));
            bool clicked = GUI.Button(bounds, GUIContent.none, GUIStyle.none);
            Draw(bounds, hover ? new Color(.93f, .89f, .82f) : Color.white, art);
            GUI.Label(bounds, name, filled ? primary : button);
            return clicked;
        }

        private void DrawLayer(Rect bounds, Texture2D texture)
        {
            if (texture != null)
                Draw(bounds, Color.white, texture);
            else
                DrawSheet(bounds);
        }

        private void OpenSettings()
        {
            settingsDraft = game.CurrentPreferences.WithSupportedDisplay(ChapterPreferences.AvailableDisplaySizes());
            settingsResolutions = ChapterPreferences.AvailableDisplaySizes();
            settingsQualityDraft = BattlefieldImage.CurrentQuality;
            settingsAppliedUntil = 0f;
            resolutionMenu = false;
            settingsOpen = true;
        }

        internal void CloseSettings() => settingsOpen = false;

        private void DrawSettings(Rect viewport)
        {
            Draw(viewport, new Color(0f, 0f, 0f, .42f));
            Rect canvas = new Rect((viewport.width - 1280f) * .5f, (viewport.height - 720f) * .5f, 1280f, 720f);
            GUI.BeginGroup(canvas);
            DrawSettingArt("paper", 448, 226, 2108, 1242);
            DrawSettingArt("title", 1166, 260, 1392, 364);
            DrawSettingArt("title-rule-left", 552, 306, 1106, 328);
            DrawSettingArt("title-rule-right", 1452, 306, 2010, 328);
            DrawSettingArt("separator", 548, 572, 2014, 590);
            DrawSettingArt("separator-audio", 548, 910, 2014, 930);
            DrawSettingArt("separator-mode", 1306, 460, 1330, 546);
            DrawSettingArt("display-heading", 578, 374, 696, 444);
            DrawSettingArt("audio-heading", 578, 600, 696, 670);
            DrawSettingArt("controls-heading", 578, 938, 696, 1008);
            DrawSettingArt("red-mark", 550, 378, 574, 438);
            DrawSettingArt("audio-mark", 550, 608, 574, 668);
            DrawSettingArt("controls-mark", 550, 944, 574, 1006);
            DrawSettingArt("display-label", 566, 468, 760, 532);
            DrawSettingArt("resolution-label", 1382, 470, 1540, 532);
            DrawSettingArt("master-label", 568, 690, 726, 750);
            GUI.Label(new Rect(284, 381, 119, 30), "环境声", small);
            DrawSettingArt("sfx-label", 568, 832, 676, 892);
            DrawSettingArt("mouse-label", 566, 1016, 802, 1080);

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !resolutionMenu;
            if (DrawSettingMode(true))
            {
                settingsDraft = settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, true);
                settingsAppliedUntil = 0f;
            }
            if (DrawSettingMode(false))
            {
                settingsDraft = settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, false);
                settingsAppliedUntil = 0f;
            }
            GUI.Label(new Rect(729, 190, 92, 30), "画质", small);
            for (int quality = 0; quality < 3; quality++)
            {
                Rect option = new Rect(807 + quality * 61, 192, 56, 26);
                if (DrawButton(option, BattlefieldImage.Label(quality), settingsQualityDraft == quality,
                    settingsArt[settingsQualityDraft == quality ? "selected-mode" : "mode-frame"]))
                {
                    settingsQualityDraft = quality;
                    settingsAppliedUntil = 0f;
                }
            }

            DrawSettingsSlider(361.5f, settingsDraft.Master, 0f, 1f,
                value => settingsDraft = settingsDraft.WithAudio(value, settingsDraft.Ambience, settingsDraft.Effects));
            DrawSettingsSlider(396.5f, settingsDraft.Ambience, 0f, 1f,
                value => settingsDraft = settingsDraft.WithAudio(settingsDraft.Master, value, settingsDraft.Effects));
            DrawSettingsSlider(432f, settingsDraft.Effects, 0f, 1f,
                value => settingsDraft = settingsDraft.WithAudio(settingsDraft.Master, settingsDraft.Ambience, value));
            DrawSettingsSlider(523.5f, settingsDraft.Sensitivity, ChapterPreferences.MinimumSensitivity,
                ChapterPreferences.MaximumSensitivity, value => settingsDraft = settingsDraft.WithSensitivity(value));

            DrawSettingArt("reset-frame", 592, 1110, 990, 1216);
            DrawSettingArt("secondary-frame", 1080, 1110, 1480, 1216);
            DrawSettingArt("primary", 1568, 1112, 1970, 1216);
            DrawSettingArt("reset-label", 696, 1134, 898, 1196);
            DrawSettingArt("return-label", 1230, 1134, 1340, 1196);
            DrawSettingArt("apply-label", 1718, 1134, 1822, 1192);
            if (GUI.Button(SettingsRect(592, 1110, 990, 1216), GUIContent.none, GUIStyle.none))
            {
                settingsDraft = ChapterPreferences.Defaults.WithSupportedDisplay(settingsResolutions);
                settingsQualityDraft = 1;
                settingsAppliedUntil = 0f;
            }
            if (GUI.Button(SettingsRect(1080, 1110, 1480, 1216), GUIContent.none, GUIStyle.none))
                CloseSettings();
            if (GUI.Button(SettingsRect(1568, 1112, 1970, 1216), GUIContent.none, GUIStyle.none))
            {
                settingsDraft = game.ApplyPreferences(settingsDraft);
                BattlefieldImage.Select(settingsQualityDraft);
                settingsAppliedUntil = Time.unscaledTime + 2.2f;
            }
            if (Time.unscaledTime < settingsAppliedUntil)
                GUI.Label(new Rect(1010, 190, 168, 30), "已应用", settingsFeedback);
            GUI.enabled = wasEnabled;

            Rect resolution = SettingsRect(1576, 460, 2000, 540);
            DrawSettingArt("resolution-frame", 1576, 460, 2000, 540);
            DrawSettingArt("resolution-arrow", 1938, 478, 1990, 526);
            GUI.Label(new Rect(799, 234, 150, 31), new ChapterDisplaySize(settingsDraft.Width, settingsDraft.Height).ToString(), small);
            if (GUI.Button(resolution, GUIContent.none, GUIStyle.none))
                resolutionMenu = !resolutionMenu;
            if (resolutionMenu)
            {
                Rect choices = new Rect(resolution.x, resolution.yMax + 2f, resolution.width, settingsResolutions.Length * 30f + 10f);
                if (Event.current.type == EventType.MouseDown && !resolution.Contains(Event.current.mousePosition) && !choices.Contains(Event.current.mousePosition))
                {
                    resolutionMenu = false;
                    Event.current.Use();
                }
                Draw(new Rect(choices.x + 2f, choices.y + 3f, choices.width, choices.height), new Color(0f, 0f, 0f, .3f));
                Draw(choices, Color.white, settingsArt["paper"]);
                for (int index = 0; index < settingsResolutions.Length; index++)
                {
                    ChapterDisplaySize size = settingsResolutions[index];
                    Rect option = new Rect(choices.x + 5f, choices.y + 5f + index * 30f, choices.width - 10f, 30f);
                    if (DrawButton(option, size.ToString(), size.Matches(settingsDraft.Width, settingsDraft.Height), settingsArt["mode-frame"]))
                    {
                        settingsDraft = settingsDraft.WithDisplay(size.Width, size.Height, settingsDraft.Fullscreen);
                        settingsAppliedUntil = 0f;
                        resolutionMenu = false;
                    }
                }
            }
            GUI.EndGroup();
        }

        private bool DrawSettingMode(bool fullscreen)
        {
            bool selected = settingsDraft.Fullscreen == fullscreen;
            Rect frame = SettingsRect(fullscreen ? 830 : 1066, 460, fullscreen ? 1014 : 1262, fullscreen ? 542 : 544);
            Draw(frame, Color.white, settingsArt[selected ? "selected-mode" : "mode-frame"]);
            Draw(SettingsRect(fullscreen ? 894 : 1130, fullscreen ? 472 : 470, fullscreen ? 994 : 1236, fullscreen ? 528 : 528),
                Color.white, settingsArt[fullscreen ? "fullscreen-label" : "window-label"]);
            Draw(SettingsRect(fullscreen ? 846 : 1088, 478, fullscreen ? 894 : 1136, 526), Color.white,
                settingsArt[selected ? "radio-light" : "radio-dark"]);
            return GUI.Button(SettingsRect(fullscreen ? 830 : 1066, 460, fullscreen ? 1014 : 1262, 544), GUIContent.none, GUIStyle.none);
        }

        private void DrawSettingsSlider(float centerY, float value, float min, float max, Action<float> set)
        {
            const float left = 416.5f;
            const float right = 950f;
            Rect hit = new Rect(left - 7f, centerY - 12f, right - left + 14f, 24f);
            float next = GUI.HorizontalSlider(hit, value, min, max, settingsTrack, settingsThumb);
            if (Mathf.Abs(next - value) > .005f)
            {
                next = Mathf.Clamp(Mathf.Round(next * 100f) / 100f, min, max);
                set(next);
                settingsAppliedUntil = 0f;
            }
            float fill = Mathf.InverseLerp(min, max, next) * (right - left);
            Draw(new Rect(left, centerY - 2f, right - left, 4f), new Color(.35f, .29f, .22f, .35f));
            Draw(new Rect(left, centerY - 2f, fill, 4f), Rust);
            DrawSettingArt("thumb", Mathf.RoundToInt((left + fill - 9f) * 2f), Mathf.RoundToInt((centerY - 8.5f) * 2f),
                Mathf.RoundToInt((left + fill + 9f) * 2f), Mathf.RoundToInt((centerY + 8.5f) * 2f));
            if (GUI.enabled && hit.Contains(Event.current.mousePosition))
                GUI.Label(new Rect(right + 12f, centerY - 15f, 53f, 30f), $"{Mathf.RoundToInt(Mathf.InverseLerp(min, max, next) * 100f)}%", small);
        }

        private void LoadSettingsArt()
        {
            string[] ids = { "paper", "title", "title-rule-left", "title-rule-right", "display-heading", "audio-heading", "controls-heading", "red-mark", "audio-mark", "controls-mark", "separator", "separator-audio", "separator-mode", "display-label", "selected-mode", "fullscreen-label", "radio-light", "mode-frame", "window-label", "radio-dark", "resolution-label", "resolution-frame", "resolution-arrow", "master-label", "sfx-label", "mouse-label", "thumb", "reset-frame", "reset-label", "secondary-frame", "return-label", "primary", "apply-label" };
            foreach (string id in ids)
                settingsArt[id] = Resources.Load<Texture2D>("PaperUi/settings-" + id);
        }

        private void DrawSettingArt(string id, int x0, int y0, int x1, int y1)
        {
            if (settingsArt[id] != null)
                Draw(SettingsRect(x0, y0, x1, y1), Color.white, settingsArt[id]);
        }

        private static Rect SettingsRect(int x0, int y0, int x1, int y1)
            => new Rect(x0 / 2f, y0 / 2f, (x1 - x0) / 2f, (y1 - y0) / 2f);

        private static void Draw(Rect bounds, Color color, Texture2D texture = null)
        {
            Color saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, texture != null ? texture : Texture2D.whiteTexture);
            GUI.color = saved;
        }

        private static GUIStyle SlicedCap(Texture2D texture, int border)
        {
            if (texture == null)
                return null;
            var style = new GUIStyle(GUIStyle.none)
            {
                border = new RectOffset(border, border, border, border),
                padding = new RectOffset(0, 0, 0, 0),
                stretchWidth = true,
                stretchHeight = true
            };
            style.normal.background = texture;
            return style;
        }

        private void DrawKeyCap(Rect bounds, string label)
        {
            if (keyCapTexture != null)
                Draw(bounds, Color.white, keyCapTexture);
            else
                Draw(bounds, Shade);
            GUI.Label(new Rect(bounds.x, bounds.y - 1f, bounds.width, bounds.height), label, label.Length > 1 ? keyCapLabelSmall : keyCapLabel);
        }

        private static Color WithOpacity(Color color, float opacity)
        {
            color.a *= opacity;
            return color;
        }

        private void CreateStyles()
        {
            serif = Resources.Load<Font>("WanchengSerif");
            sans = Resources.Load<Font>("WanchengSans");
            title = Style(serif, 28, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            body = Style(serif, 22, Ink, TextAnchor.UpperLeft, true);
            small = Style(sans, 19, Ink, TextAnchor.MiddleLeft, true);
            objective = Style(serif, 19, Ivory, TextAnchor.MiddleLeft, true);
            action = Style(sans, 17, Ivory, TextAnchor.MiddleLeft);
            center = Style(serif, 20, Ivory, TextAnchor.MiddleCenter);
            button = Style(serif, 22, Ink, TextAnchor.MiddleCenter);
            button.fontStyle = FontStyle.Bold;
            primary = Style(serif, 24, Ivory, TextAnchor.MiddleCenter);
            primary.fontStyle = FontStyle.Bold;
            dialogueText = Style(serif, 30, Ink, TextAnchor.MiddleLeft, true);
            dialogueName = Style(serif, 34, Ivory, TextAnchor.MiddleCenter, true);
            dialogueName.fontStyle = FontStyle.Bold;
            dialogueNameSmall = Style(serif, 23, Ivory, TextAnchor.MiddleCenter, true);
            dialogueNameSmall.fontStyle = FontStyle.Bold;
            dialogueAnswer = Style(serif, 26, Ink, TextAnchor.MiddleCenter, true);
            badge = Style(sans, 12, new Color32(194, 101, 67, 255), TextAnchor.MiddleCenter);
            settingsFeedback = Style(sans, 16, Rust, TextAnchor.MiddleLeft);
            keyCapLabel = Style(serif, 16, Ivory, TextAnchor.MiddleCenter);
            keyCapLabel.fontStyle = FontStyle.Bold;
            keyCapLabelSmall = Style(serif, 13, Ivory, TextAnchor.MiddleCenter);
            keyCapLabelSmall.fontStyle = FontStyle.Bold;
            keyCapStyle = SlicedCap(keyCapTexture, 10);
            settingsTrack = new GUIStyle { fixedHeight = 24 };
            settingsThumb = new GUIStyle { fixedWidth = 14, fixedHeight = 24 };
        }

        private static GUIStyle Style(Font font, int size, Color color, TextAnchor align, bool wrap = false)
        {
            var style = new GUIStyle
            {
                font = font, fontSize = size, alignment = align, wordWrap = wrap,
                normal = { textColor = color }, hover = { textColor = color }, active = { textColor = color }
            };
            return style;
        }
    }
}
