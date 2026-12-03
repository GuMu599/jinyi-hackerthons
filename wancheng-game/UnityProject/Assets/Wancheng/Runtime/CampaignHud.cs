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
        private Texture2D paperTexture, brushTexture, focusDot;
        private GUIStyle title, body, small, objective, action, center, button, primary, subtitle, badge;

        internal void Initialize(CampaignChapter chapter)
        {
            game = chapter;
            paperTexture = Resources.Load<Texture2D>("PaperUi/settings-paper") ?? Resources.Load<Texture2D>("PaperUi/parchment");
            brushTexture = Resources.Load<Texture2D>("PaperUi/ink-brush");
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
                if (game.OrdersOpen)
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
                Draw(band, Shade);
                var speaker = new Rect(band.x + 8f, band.y + 8f, 93f, 42f);
                Draw(speaker, Rust);
                GUI.Label(speaker, game.CurrentSpeaker, center);
                GUI.Label(new Rect(speaker.xMax + 13f, band.y + 3f, band.width - 126f, 50f), game.CurrentSubtitle, subtitle);
            }

            if (showFieldHud && !string.IsNullOrEmpty(game.CurrentHint))
            {
                float width = Mathf.Min(viewport.width - 100f, Mathf.Max(170f, center.CalcSize(new GUIContent(game.CurrentHint)).x + 36f));
                var tip = new Rect(viewport.width * .5f - width * .5f, viewport.height - 105f, width, 37f);
                Draw(tip, Shade);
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
            Draw(new Rect(anchor.x - size * .5f, anchor.y - size * .5f, size, size), Color.white, focusDot);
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
            DrawSheet(paper);
            DrawPageHeader(paper, "军令");
            var records = game.KnownOrders;
            if (string.IsNullOrEmpty(game.CurrentObjective) && records.Count > 0)
                readingCompleted = true;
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
                Draw(new Rect(paper.x + 32f, paper.y + 158f, paper.width - 64f, 68f), Rust);
                GUI.Label(new Rect(paper.x + 46f, paper.y + 159f, paper.width - 92f, 66f), game.CurrentObjective, objective);
                GUI.Label(new Rect(paper.x + 32f, paper.y + 245f, paper.width - 64f, 189f), game.CurrentControls, body);
            }
            if (DrawButton(new Rect(paper.x + 29f, paper.yMax - 67f, paper.width - 58f, 44f), "返回", false))
                game.SetOrders(false);
        }

        private void DrawPause(Rect viewport)
        {
            Draw(viewport, new Color(0, 0, 0, .26f));
            var paper = new Rect(viewport.center.x - 202f, viewport.center.y - 168f, 404f, 336f);
            DrawSheet(paper);
            DrawPageHeader(paper, "暂停");
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 102f, paper.width - 78f, 47f), "继续", true))
                game.SetPause(false);
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 158f, paper.width - 78f, 47f), "重试本章", false))
                game.Replay();
            if (DrawButton(new Rect(paper.x + 39f, paper.y + 214f, paper.width - 78f, 47f), "回到第一章", false))
                CampaignNavigation.Load(1);
            GUI.Label(new Rect(paper.x + 39f, paper.y + 278f, 82f, 34f), "画质", small);
            for (int quality = 0; quality < 3; quality++)
                if (DrawButton(new Rect(paper.x + 133f + quality * 77f, paper.y + 278f, 70f, 34f),
                    BattlefieldImage.Label(quality), BattlefieldImage.CurrentQuality == quality))
                    BattlefieldImage.Select(quality);
        }

        private void DrawFinished(Rect viewport)
        {
            Draw(viewport, new Color(0, 0, 0, .29f));
            var paper = new Rect(viewport.center.x - 405f, viewport.center.y - 218f, 810f, 436f);
            DrawSheet(paper);
            DrawPageHeader(paper, "皖城战史");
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
            if (DrawButton(new Rect(paper.x + 28f, paper.yMax - 69f, 170f, 43f), "查阅军令", false))
                game.SetOrders(true);
            if (DrawButton(new Rect(paper.x + 419f, paper.yMax - 69f, 160f, 43f), "重试本章", false))
                game.Replay();
            if (DrawButton(new Rect(paper.x + 597f, paper.yMax - 69f, 183f, 43f), "回到第一章", true))
                game.Continue();
        }

        private static readonly (string Title, string Text, string Source)[] Chronicle =
        {
            ("皖城屯田", "朱光在皖经营屯田。吕蒙担心收成之后，守军粮足兵增，建议及早进攻。", "《三国志·吕蒙传》"),
            ("四面速攻", "诸将提出先修攻城设施。吕蒙认为拖久了可能引来援兵，主张四面同时攻城，孙权采纳。吴军清晨发起攻势，到吃早饭时攻下皖城。", "《三国志·吕蒙传》正文及裴注引《吴书》"),
            ("先登之功", "甘宁在前督攻、攀城，吕蒙擂鼓，率精锐接上。战后论功，史书记载吕蒙功劳最大，甘宁次之。", "《三国志·吕蒙传》《甘宁传》"),
            ("城破与退兵", "守将朱光被俘。张辽率兵来援，到了夹石，听闻皖城已经失守，随即退兵。", "《三国志·吕蒙传》《吴主传》")
        };

        private void DrawPageHeader(Rect page, string text)
        {
            var heading = new Rect(page.x + 27f, page.y + 17f, page.width - 54f, 51f);
            GUI.Label(heading, text, title);
            Draw(new Rect(heading.x, heading.yMax + 10f, heading.width, 1f), Line);
        }

        private void DrawSheet(Rect bounds, float opacity = 1f)
        {
            Draw(new Rect(bounds.x + 2f, bounds.y + 3f, bounds.width, bounds.height), new Color(0, 0, 0, .28f * opacity));
            Draw(bounds, WithOpacity(paperTexture != null ? Color.white : Paper, opacity), paperTexture);
            Draw(new Rect(bounds.x, bounds.yMax - 2f, bounds.width, 2f), WithOpacity(Line, opacity));
        }

        private bool DrawButton(Rect bounds, string name, bool filled)
        {
            bool hover = bounds.Contains(Event.current.mousePosition);
            Color fill = filled ? Rust : Paper;
            if (hover)
                fill = filled ? new Color32(157, 71, 47, 255) : new Color32(207, 183, 146, 255);
            Draw(bounds, fill);
            Draw(new Rect(bounds.x, bounds.yMax - 1f, bounds.width, 1f), Line);
            return GUI.Button(bounds, name, filled ? primary : button);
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
            Font font = Resources.Load<Font>("WanchengSerif") ?? Resources.Load<Font>("WanchengSans");
            title = Style(font, 27, Ink, TextAnchor.MiddleLeft);
            body = Style(font, 22, Ink, TextAnchor.UpperLeft, true);
            small = Style(font, 19, Ink, TextAnchor.MiddleLeft, true);
            objective = Style(font, 19, Ivory, TextAnchor.MiddleLeft, true);
            action = Style(font, 17, Ivory, TextAnchor.MiddleLeft);
            center = Style(font, 20, Ivory, TextAnchor.MiddleCenter);
            button = Style(font, 21, Ink, TextAnchor.MiddleCenter);
            primary = Style(font, 23, Ivory, TextAnchor.MiddleCenter);
            subtitle = Style(font, 22, Ivory, TextAnchor.MiddleLeft, true);
            badge = Style(font, 12, new Color32(194, 101, 67, 255), TextAnchor.MiddleCenter);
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
