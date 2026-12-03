using System;
using UnityEngine;

namespace Wancheng
{
    internal sealed class CampaignHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(37, 28, 19, 255);
        private static readonly Color Paper = new Color32(231, 214, 183, 255);
        private static readonly Color Ivory = new Color32(248, 235, 208, 255);
        private static readonly Color Rust = new Color32(132, 54, 41, 255);
        private static readonly Color Shade = new Color32(32, 27, 23, 209);
        private static readonly Color Line = new Color32(117, 96, 71, 173);
        private CampaignChapter game;
        private bool readingCompleted;
        private int selectedOrder = -1, chroniclePage;
        private bool settingsOpen, resolutionMenu;
        private ChapterPreferences settingsDraft;
        private ChapterDisplaySize[] settingsResolutions = Array.Empty<ChapterDisplaySize>();
        private int settingsQualityDraft;
        private float settingsAppliedUntil;
        private Texture2D paperTexture, brushTexture, focusDot;
        private Texture2D dialogueBody, dialogueSpeaker, fieldControls, fieldInteraction, fieldObjectiveMark, fieldTargetMark;
        private Texture2D ordersObjective, ordersRule, ordersReturn;
        private Texture2D pausePaper, pausePrimary, pauseRule;
        private Texture2D completePaper, completePrimary, completeSecondary, completeRule;
        private Texture2D completedPaper, completedStamp, completedRule;
        private GUIStyle title, body, small, objective, action, center, button, primary, subtitle, badge;
        private GUIStyle controlsHint;
        private Font serif, sans;
        internal bool SettingsOpen => settingsOpen;

        internal void Initialize(CampaignChapter chapter)
        {
            game = chapter;
            paperTexture = Resources.Load<Texture2D>("PaperUi/parchment");
            brushTexture = Resources.Load<Texture2D>("PaperUi/ink-brush");
            dialogueBody = Resources.Load<Texture2D>("PaperUi/dialogue-body");
            dialogueSpeaker = Resources.Load<Texture2D>("PaperUi/dialogue-speaker");
            fieldControls = Resources.Load<Texture2D>("PaperUi/field-controls-strip");
            fieldInteraction = Resources.Load<Texture2D>("PaperUi/field-interaction-strip");
            fieldObjectiveMark = Resources.Load<Texture2D>("PaperUi/field-objective-mark");
            fieldTargetMark = Resources.Load<Texture2D>("PaperUi/field-target-mark");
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
                if (!string.IsNullOrEmpty(game.CurrentControls) && fieldControls != null)
                {
                    var controls = new Rect(viewport.width - 534f, 18f, 518f, 27f);
                    Draw(controls, Color.white, fieldControls);
                    GUI.Label(new Rect(controls.x + 13f, controls.y, controls.width - 26f, controls.height), game.CurrentControls, controlsHint);
                }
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
                float width = Mathf.Min(800, viewport.width * .78f);
                var band = new Rect(viewport.width * .5f - width * .5f, viewport.height - 179f, width, 58f);
                Draw(band, dialogueBody != null ? Color.white : Shade, dialogueBody);
                var speaker = new Rect(band.x + 8f, band.y + 8f, 93f, 42f);
                Draw(speaker, dialogueSpeaker != null ? Color.white : Rust, dialogueSpeaker);
                GUI.Label(speaker, game.CurrentSpeaker, center);
                GUI.Label(new Rect(speaker.xMax + 13f, band.y + 3f, band.width - 126f, 50f), game.CurrentSubtitle, subtitle);
            }

            if (showFieldHud && !string.IsNullOrEmpty(game.CurrentHint))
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

            DrawSheet(new Rect(14f, 18f, 419f, 46f), opacity);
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

        private void DrawBalance(Rect viewport)
        {
            float lean = game.BalanceDeflection;
            var bounds = new Rect(viewport.center.x - 122f, viewport.height - 242f, 244f, 43f);
            Draw(bounds, Shade);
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
            Color paper = paperTexture == null ? Paper : Color.white;
            paper.a = opacity;
            Draw(ribbon, paper, paperTexture);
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
            Draw(label, Shade);
            var key = new Rect(label.x + 7f, label.y + 4f, 23f, 22f);
            Draw(key, Ivory);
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
            DrawLayer(paper, readingCompleted ? completedPaper : pausePaper);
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
            var paper = new Rect(viewport.center.x - 202f, viewport.center.y - 168f, 404f, 336f);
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
            var paper = new Rect(viewport.center.x - 405f, viewport.center.y - 218f, 810f, 436f);
            DrawLayer(paper, completePaper);
            DrawPageHeader(paper, "皖城战史", completedRule ?? completeRule);
            if (completedStamp != null)
                Draw(new Rect(paper.xMax - 82f, paper.y + 17f, 48f, 48f), Color.white, completedStamp);
            for (int index = 0; index < Chronicle.Length; index++)
            {
                if (DrawButton(new Rect(paper.x + 28f, paper.y + 103f + index * 45f, 170f, 37f), Chronicle[index].Title, chroniclePage == index))
                    chroniclePage = index;
            }
            Draw(new Rect(paper.x + 216f, paper.y + 101f, 1f, 226f), Line);
            var entry = Chronicle[chroniclePage];
            GUI.Label(new Rect(paper.x + 244f, paper.y + 100f, 536f, 43f), entry.Title, title);
            GUI.Label(new Rect(paper.x + 244f, paper.y + 153f, 524f, 150f), entry.Text, body);
            GUI.Label(new Rect(paper.x + 244f, paper.y + 287f, 524f, 47f), entry.Source, small);
            if (DrawButton(new Rect(paper.x + 28f, paper.yMax - 69f, 170f, 43f), "查阅军令", false, completeSecondary))
                game.SetOrders(true);
            if (DrawButton(new Rect(paper.x + 419f, paper.yMax - 69f, 160f, 43f), "重试本章", false, completeSecondary))
                game.Replay();
            if (DrawButton(new Rect(paper.x + 597f, paper.yMax - 69f, 183f, 43f), "回到第一章", true, completePrimary))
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
            Color fill = filled ? Rust : Paper;
            if (hover)
                fill = filled ? new Color32(157, 71, 47, 255) : new Color32(207, 183, 146, 255);
            bool clicked = GUI.Button(bounds, GUIContent.none, GUIStyle.none);
            Draw(bounds, frame != null ? (hover ? new Color(.93f, .89f, .82f) : Color.white) : fill, frame);
            if (frame == null)
                Draw(new Rect(bounds.x, bounds.yMax - 1f, bounds.width, 1f), Line);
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
            Rect panel = new Rect(viewport.center.x - 415f, viewport.center.y - 254f, 830f, 508f);
            DrawLayer(panel, Resources.Load<Texture2D>("PaperUi/settings-paper"));
            GUI.Label(new Rect(panel.x + 36f, panel.y + 18f, panel.width - 72f, 52f), "设 置", title);
            DrawLayer(new Rect(panel.x + 36f, panel.y + 74f, panel.width - 72f, 5f), ordersRule);

            float left = panel.x + 50f;
            float right = panel.xMax - 50f;
            float row = panel.y + 126f;
            GUI.Label(new Rect(left, row, 150f, 34f), "画面", small);
            GUI.Label(new Rect(left + 165f, row, 108f, 34f), "显示模式", small);
            if (DrawButton(new Rect(left + 275f, row, 104f, 36f), "全屏", settingsDraft.Fullscreen))
                settingsDraft = settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, true);
            if (DrawButton(new Rect(left + 390f, row, 104f, 36f), "窗口", !settingsDraft.Fullscreen))
                settingsDraft = settingsDraft.WithDisplay(settingsDraft.Width, settingsDraft.Height, false);
            GUI.Label(new Rect(left + 510f, row, 86f, 34f), "画质", small);
            for (int quality = 0; quality < 3; quality++)
                if (DrawButton(new Rect(left + 588f + quality * 47f, row, 46f, 36f),
                    BattlefieldImage.Label(quality), settingsQualityDraft == quality))
                    settingsQualityDraft = quality;

            row += 57f;
            GUI.Label(new Rect(left + 165f, row, 108f, 34f), "分辨率", small);
            string resolution = new ChapterDisplaySize(settingsDraft.Width, settingsDraft.Height).ToString();
            if (DrawButton(new Rect(left + 275f, row, 220f, 36f), resolution + (resolutionMenu ? " ▲" : " ▼"), false))
                resolutionMenu = !resolutionMenu;
            float resolutionMenuTop = row + 39f;

            row = panel.y + 220f;
            GUI.Label(new Rect(left, row, 140f, 34f), "声音", small);
            DrawSettingSlider("主音量", ref row, left + 165f, settingsDraft.Master, 0f, 1f, (v) => settingsDraft = settingsDraft.WithAudio(v, settingsDraft.Ambience, settingsDraft.Effects));
            DrawSettingSlider("环境声", ref row, left + 165f, settingsDraft.Ambience, 0f, 1f, (v) => settingsDraft = settingsDraft.WithAudio(settingsDraft.Master, v, settingsDraft.Effects));
            DrawSettingSlider("音效", ref row, left + 165f, settingsDraft.Effects, 0f, 1f, (v) => settingsDraft = settingsDraft.WithAudio(settingsDraft.Master, settingsDraft.Ambience, v));
            row += 8f;
            GUI.Label(new Rect(left, row, 140f, 34f), "操作", small);
            DrawSettingSlider("鼠标灵敏度", ref row, left + 165f, settingsDraft.Sensitivity,
                ChapterPreferences.MinimumSensitivity, ChapterPreferences.MaximumSensitivity,
                (v) => settingsDraft = settingsDraft.WithSensitivity(v));

            if (Time.unscaledTime < settingsAppliedUntil)
                GUI.Label(new Rect(left, panel.yMax - 74f, 150f, 34f), "已应用", small);
            if (DrawButton(new Rect(left, panel.yMax - 58f, 155f, 40f), "恢复默认", false))
                settingsDraft = ChapterPreferences.Defaults.WithSupportedDisplay(settingsResolutions);
            if (DrawButton(new Rect(left + 290f, panel.yMax - 58f, 155f, 40f), "返回", false))
                CloseSettings();
            if (DrawButton(new Rect(right - 155f, panel.yMax - 58f, 155f, 40f), "应用", true, completePrimary))
            {
                ChapterPreferences applied = game.ApplyPreferences(settingsDraft);
                settingsDraft = applied;
                BattlefieldImage.Select(settingsQualityDraft);
                settingsAppliedUntil = Time.unscaledTime + 2.2f;
            }
            if (resolutionMenu)
            {
                int shown = Mathf.Min(settingsResolutions.Length, 8);
                for (int index = 0; index < shown; index++)
                {
                    ChapterDisplaySize choice = settingsResolutions[index];
                    if (DrawButton(new Rect(left + 275f, resolutionMenuTop + index * 31f, 220f, 30f), choice.ToString(), false))
                    {
                        settingsDraft = settingsDraft.WithDisplay(choice.Width, choice.Height, settingsDraft.Fullscreen);
                        resolutionMenu = false;
                    }
                }
            }
        }

        private void DrawSettingSlider(string label, ref float y, float x, float value, float min, float max, Action<float> set)
        {
            GUI.Label(new Rect(x, y, 112f, 30f), label, small);
            float next = GUI.HorizontalSlider(new Rect(x + 122f, y + 7f, 330f, 24f), value, min, max);
            GUI.Label(new Rect(x + 464f, y, 55f, 30f), $"{Mathf.RoundToInt(Mathf.InverseLerp(min, max, next) * 100f)}%", small);
            if (Mathf.Abs(next - value) > .005f)
                set(Mathf.Round(next * 100f) / 100f);
            y += 37f;
        }

        private static void Draw(Rect bounds, Color color, Texture2D texture = null)
        {
            Color saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, texture != null ? texture : Texture2D.whiteTexture);
            GUI.color = saved;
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
            title = Style(serif, 27, Ink, TextAnchor.MiddleLeft);
            body = Style(serif, 22, Ink, TextAnchor.UpperLeft, true);
            small = Style(sans, 19, Ink, TextAnchor.MiddleLeft, true);
            objective = Style(serif, 19, Ivory, TextAnchor.MiddleLeft, true);
            action = Style(sans, 17, Ivory, TextAnchor.MiddleLeft);
            center = Style(serif, 20, Ivory, TextAnchor.MiddleCenter);
            button = Style(serif, 21, Ink, TextAnchor.MiddleCenter);
            primary = Style(serif, 23, Ivory, TextAnchor.MiddleCenter);
            subtitle = Style(sans, 22, Ivory, TextAnchor.MiddleLeft, true);
            badge = Style(sans, 12, new Color32(194, 101, 67, 255), TextAnchor.MiddleCenter);
            controlsHint = Style(sans, 14, Ink, TextAnchor.MiddleCenter);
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
