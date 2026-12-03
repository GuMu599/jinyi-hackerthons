using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class ChapterHud
    {
        private const float AuthoredScale = 0.5f;
        private const float CanvasWidth = 1280f;
        private const float CanvasHeight = 720f;
        private const string AuthoredLayoutPath = "PaperUi/ReferenceLayers/layout";

        private static readonly string[] FieldTop = { "chapter-strip", "chapter-title" };
        private static readonly string[] FieldOrder = { "objective-strip", "objective-mark", "objective-label" };
        private static readonly string[] FieldResponse = { "interaction-strip", "interaction-key", "interaction-label" };
        private static readonly string[] FieldGuide =
        {
            "controls-strip", "key-w", "key-a", "key-s", "key-d", "label-move",
            "controls-divider-1", "key-shift", "label-run", "controls-divider-2",
            "key-tab", "label-orders", "controls-divider-3", "key-esc", "label-pause"
        };
        private static readonly string[] HomeHeading =
        {
            "eyebrow", "eyebrow-rule-left", "eyebrow-rule-right", "title",
            "name", "name-rule-left", "name-rule-right", "start-left", "start-right"
        };
        private static readonly string[] HomeFooter =
        {
            "footer-move", "footer-look", "footer-answer", "footer-orders",
            "footer-divider-1", "footer-divider-2", "footer-divider-3"
        };
        private static readonly string[] OpenOrderHeading = { "orders-title", "title-rule", "current-label", "objective-plate", "objective-text" };
        private static readonly string[] ClosedOrderHeading = { "orders-title", "title-rule-left", "title-rule-right", "completed-stamp", "rule-stamp" };
        private static readonly string[] ClosedOrderArticle = { "quotation", "attribution", "rule-intro", "description" };

        [Serializable]
        private sealed class AuthoredCatalog
        {
            public AuthoredPiece[] pieces = Array.Empty<AuthoredPiece>();
        }

        [Serializable]
        private sealed class AuthoredPiece
        {
            public string id = string.Empty;
            public string texture = string.Empty;
            public int x = 0;
            public int y = 0;
            public int width = 0;
            public int height = 0;
            [NonSerialized] public Texture2D Image;
        }

        private Dictionary<string, Dictionary<string, AuthoredPiece>> authoredPages;
        private bool authoredUiReady;
        internal bool QaUsesAuthoredUi => authoredUiReady;

        private void LoadAuthoredUi()
        {
            TextAsset layout = Resources.Load<TextAsset>(AuthoredLayoutPath);
            if (layout == null)
                return;

            // Rectangles are the author's element coordinates in a 2560 × 1440 composition.
            AuthoredCatalog catalog = JsonUtility.FromJson<AuthoredCatalog>(layout.text);
            if (catalog?.pieces == null || catalog.pieces.Length == 0)
                return;

            var available = new Dictionary<string, Dictionary<string, AuthoredPiece>>(StringComparer.Ordinal);
            foreach (AuthoredPiece piece in catalog.pieces)
            {
                piece.Image = Resources.Load<Texture2D>(piece.texture);
                if (piece.Image == null)
                    return;
                int separator = piece.id.IndexOf('/');
                if (separator < 1)
                    return;
                string page = piece.id.Substring(0, separator);
                string layer = piece.id.Substring(separator + 1);
                if (!available.TryGetValue(page, out Dictionary<string, AuthoredPiece> elements))
                {
                    elements = new Dictionary<string, AuthoredPiece>(StringComparer.Ordinal);
                    available.Add(page, elements);
                }
                elements.Add(layer, piece);
            }
            authoredPages = available;
            authoredUiReady = true;
        }

        private void DrawAuthoredTitle(Rect viewport)
        {
            Vector2 right = RightAnchor(viewport);

            // 纸质底不再是固定矩形：按标题、开始键、设置键的实际占位算出覆盖范围，
            // 这样 4:3、21:9 这类非 16:9 屏上按钮不会掉到纸外。
            Rect eyebrow = ReferenceRect("home", "eyebrow", right);
            Rect begin = ReferenceRect("home", "start", right);
            var settings = new Rect(begin.x + 54, begin.yMax + 14, begin.width - 108, 43);
            float washLeft = Mathf.Min(eyebrow.x, Mathf.Min(begin.x, settings.x)) - 120f * AuthoredScale;
            float washBottom = Mathf.Min(viewport.height - 8f, settings.yMax + 80f * AuthoredScale);
            var wash = new Rect(washLeft, 0f, viewport.width - washLeft, washBottom);
            Paint(wash, Color.white, ReferenceImage("home", "paper-wash"));

            DrawReferenceGroup("home", HomeHeading, right);

            if (DrawReferenceButton("home", "start", "start-label", begin, right))
                StartRequested?.Invoke();

            bool hover = settings.Contains(Event.current.mousePosition);
            if (hover)
                Paint(settings, Opacity(PaperLine, 0.16f));
            DrawOutline(settings, Opacity(Ink, hover ? 0.65f : 0.37f));
            Texture2D label = ReferenceImage("pause", "settings-label");
            var name = new Rect(settings.center.x - 38, settings.center.y - 18, 76, 36);
            GUI.DrawTexture(name, label, ScaleMode.ScaleToFit, true);
            if (GUI.Button(settings, GUIContent.none, GUIStyle.none))
                SettingsRequested?.Invoke();

            Vector2 footer = BottomCenterAnchor(viewport);
            Rect footerBackground = ReferenceRect("home", "footer", footer);
            Paint(new Rect(0, footerBackground.y, viewport.width, footerBackground.height), Color.white, ReferenceImage("home", "footer"));
            DrawReferenceGroup("home", HomeFooter, footer);
        }

        private void DrawAuthoredPause(Rect viewport)
        {
            Paint(viewport, Opacity(Ink, 0.37f));
            Vector2 center = CenterAnchor(viewport);
            DrawReferencePanel("pause", "pause-panel", center);
            DrawReference("pause", "pause-title", center);
            DrawReference("pause", "title-rule", center);

            Rect continueButton = ReferenceRect("pause", "continue-plate", center);
            if (DrawReferenceButton("pause", "continue-plate", "continue-label", continueButton, center))
                ResumeRequested?.Invoke();

            var settingsButton = new Rect(continueButton.x, 367 + center.y, continueButton.width, 51);
            if (DrawReferenceButton("pause", null, "settings-label", settingsButton, center))
                SettingsRequested?.Invoke();

            var replayButton = new Rect(continueButton.x, 423 + center.y, continueButton.width, 52);
            if (DrawReferenceButton("pause", null, "replay-label", replayButton, center))
                RestartRequested?.Invoke();
        }

        private void DrawAuthoredFinish(Rect viewport)
        {
            Paint(viewport, Opacity(Ink, 0.13f));
            Vector2 right = RightAnchor(viewport);
            DrawReferencePanel("finish", "complete-panel", right);
            DrawReference("finish", "chapter-title", right);
            DrawReference("finish", "title-rule", right);
            DrawReference("finish", "complete-title", right);

            Rect orders = ReferenceRect("finish", "open-orders-plate", right);
            if (DrawReferenceButton("finish", "open-orders-plate", "open-orders-label", orders, right))
                OpenOrdersRequested?.Invoke();

            Rect replay = ReferenceRect("finish", "replay-frame", right);
            if (DrawReferenceButton("finish", "replay-frame", "replay-label", replay, right))
                RestartRequested?.Invoke();
        }

        private void DrawAuthoredAnswer(Rect viewport, Vector3 point)
        {
            float x = point.x * viewport.width;
            float y = (1 - point.y) * viewport.height;
            float centerX = Mathf.Clamp(x - 14, 41, viewport.width - 95);
            float bandBottom = Mathf.Clamp(y - 13, 180, viewport.height - 156);
            var anchor = new Vector2(centerX - 756.5f, bandBottom - 274);
            if (y > bandBottom + 1 && y - bandBottom <= 18)
                Paint(new Rect(x, bandBottom, 1, y - bandBottom), Opacity(Ivory, 0.65f));
            DrawReference("field", "target-mark", anchor + new Vector2(0f, 19f));
            DrawReferenceGroup("field", FieldResponse, anchor);
        }

        private void DrawAuthoredOrders(Rect viewport)
        {
            Paint(viewport, Opacity(Ink, 0.09f));
            Vector2 right = RightAnchor(viewport);
            if (OrderComplete)
            {
                DrawAuthoredCompletedOrders(right);
                return;
            }

            DrawReference("orders", "chapter-strip", Vector2.zero);
            DrawReference("orders", "chapter-title", Vector2.zero);
            DrawReferencePanel("orders", "orders-panel", right);
            DrawReferenceGroup("orders", OpenOrderHeading, right);
            Rect flag = ReferenceRect("orders", "squad-banner", right);
            GUI.DrawTexture(flag, ReferenceImage("orders", "squad-banner"), ScaleMode.ScaleToFit, true);
            DrawReference("orders", "orders-copy", right);

            Rect back = ReferenceRect("orders", "return-frame", right);
            if (DrawReferenceButton("orders", "return-frame", "return-label", back, right))
                CloseOrdersRequested?.Invoke();
        }

        private void DrawAuthoredCompletedOrders(Vector2 right)
        {
            DrawReferencePanel("closed", "orders-panel", right);
            DrawReferenceGroup("closed", ClosedOrderHeading, right);

            Rect topic = ReferenceRect("closed", "topic", right);
            if (DrawReferenceButton("closed", null, "topic", topic, right))
                ToggleOrderDetails();
            if (expanded)
            {
                DrawReferenceGroup("closed", ClosedOrderArticle, right);
                Rect article = ReferenceRect("closed", "description", right);
                GUI.Label(new Rect(article.x, article.yMax + 16f, article.width, 27f), FlagFootnote, orderFootnote);
            }
            else
            {
                Paint(new Rect(topic.xMax + 6, topic.center.y, 11, 1), MutedInk);
                Paint(new Rect(topic.xMax + 11, topic.center.y - 5, 1, 11), MutedInk);
            }

            DrawReference("closed", "rule-footer", right);
            var back = new Rect(914 + right.x, 621 + right.y, 324, 59);
            if (DrawReferenceButton("closed", null, "return-label", back, right))
                CloseOrdersRequested?.Invoke();
        }

        private void DrawReferencePanel(string page, string layer, Vector2 anchor)
        {
            Rect panel = ReferenceRect(page, layer, anchor);
            Paint(new Rect(panel.x + 3, panel.y + 4, panel.width, panel.height), Opacity(Ink, 0.27f));
            DrawReference(page, layer, anchor);
        }

        private bool DrawReferenceButton(string page, string plate, string caption, Rect bounds, Vector2 anchor)
        {
            if (plate != null)
                DrawReference(page, plate, anchor);
            if (bounds.Contains(Event.current.mousePosition))
                Paint(bounds, Opacity(plate != null ? PaperLight : PaperLine, 0.17f));
            DrawReference(page, caption, anchor);
            return GUI.Button(bounds, GUIContent.none, GUIStyle.none);
        }

        private void DrawReferenceGroup(string page, string[] layers, Vector2 anchor)
        {
            foreach (string layer in layers)
                DrawReference(page, layer, anchor);
        }

        private void DrawReference(string page, string layer, Vector2 anchor)
        {
            AuthoredPiece piece = authoredPages[page][layer];
            Paint(PieceRect(piece, anchor), Color.white, piece.Image);
        }

        private Rect ReferenceRect(string page, string layer, Vector2 anchor) =>
            PieceRect(authoredPages[page][layer], anchor);

        private Texture2D ReferenceImage(string page, string layer) => authoredPages[page][layer].Image;

        private static Rect PieceRect(AuthoredPiece piece, Vector2 anchor) =>
            new Rect(anchor.x + piece.x * AuthoredScale, anchor.y + piece.y * AuthoredScale,
                piece.width * AuthoredScale, piece.height * AuthoredScale);

        private static Vector2 RightAnchor(Rect viewport) =>
            new Vector2(viewport.width - CanvasWidth, (viewport.height - CanvasHeight) * 0.5f);

        private static Vector2 CenterAnchor(Rect viewport) =>
            new Vector2((viewport.width - CanvasWidth) * 0.5f, (viewport.height - CanvasHeight) * 0.5f);

        private static Vector2 BottomCenterAnchor(Rect viewport) =>
            new Vector2((viewport.width - CanvasWidth) * 0.5f, viewport.height - CanvasHeight);
    }
}
