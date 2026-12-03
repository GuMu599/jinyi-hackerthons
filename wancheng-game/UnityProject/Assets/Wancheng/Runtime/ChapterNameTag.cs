using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterNameTag : MonoBehaviour
    {
        private const float ShowDistance = 6.4f;
        private const float FadeDistance = 5.2f;

        private static readonly List<ChapterNameTag> Tags = new List<ChapterNameTag>();
        private static readonly List<VisibleName> VisibleNames = new List<VisibleName>();
        private static readonly List<Rect> Occupied = new List<Rect>();
        private static GUIStyle nameStyle;
        private static int drawnFrame = -1;

        private Transform head;
        private GUIContent content;
        private float headClearance;

        private struct VisibleName
        {
            public ChapterNameTag Tag;
            public Vector3 Viewport;
            public float Distance;
        }

        internal static void Attach(Transform actor, Transform head, string actorName)
        {
            string label = DisplayNameFor(actorName);
            if (label == null)
                return;

            var tag = actor.gameObject.AddComponent<ChapterNameTag>();
            tag.head = head;
            tag.content = new GUIContent(label);
            tag.headClearance = actor.GetComponent<ChapterArmyModel>() != null ? .38f : .28f;
        }

        private static string DisplayNameFor(string actorName)
        {
            switch (actorName)
            {
                case "吴成":
                case "赵平":
                case "伍长":
                case "推车兵":
                case "丁进":
                case "徐直":
                case "带队兵":
                case "近旁士兵":
                case "报信者":
                case "父亲":
                case "母亲":
                case "妹妹":
                    return actorName;
                case "别队士兵 · 喊人让开":
                    return "别队士兵";
                case "本方弩手":
                    return "弩手";
                case "待命地接应兵":
                case "左侧顶盾接应兵":
                case "右侧顶盾接应兵":
                    return "接应兵";
                case "第一名通过的搬运兵":
                    return "搬运兵";
                case "逼到车边的守军":
                case "逼近车边的守军":
                case "阻住狭口的守军":
                    return "守军";
                default:
                    return null;
            }
        }

        private void OnEnable() => Tags.Add(this);
        private void OnDisable() => Tags.Remove(this);

        internal bool TryProject(Camera camera, out Vector3 viewportPoint)
        {
            return TryProject(camera, out viewportPoint, out _);
        }

        private bool TryProject(Camera camera, out Vector3 viewportPoint, out float distance)
        {
            viewportPoint = default;
            distance = 0f;
            if (!isActiveAndEnabled || camera == null || head == null)
                return false;

            Vector3 eye = camera.transform.position;
            Vector3 sightPoint = head.position;
            distance = Vector3.Distance(eye, sightPoint);
            if (distance >= ShowDistance)
                return false;

            Vector3 anchor = sightPoint + Vector3.up * (headClearance * transform.lossyScale.y);
            viewportPoint = camera.WorldToViewportPoint(anchor);
            if (viewportPoint.z < camera.nearClipPlane ||
                viewportPoint.x < .05f || viewportPoint.x > .95f ||
                viewportPoint.y < .04f || viewportPoint.y > .94f)
                return false;

            // Keep the name hidden until the player has a clear view of the actor's head.
            if (Physics.Linecast(eye, sightPoint, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(transform);

            return true;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || drawnFrame == Time.frameCount)
                return;
            drawnFrame = Time.frameCount;

            Camera camera = Camera.main;
            if (camera == null || camera.GetComponentInParent<CampaignChapter>()?.FieldHudSuppressed == true)
                return;

            VisibleNames.Clear();
            foreach (ChapterNameTag tag in Tags)
            {
                if (tag.TryProject(camera, out Vector3 viewport, out float distance))
                    VisibleNames.Add(new VisibleName { Tag = tag, Viewport = viewport, Distance = distance });
            }
            if (VisibleNames.Count == 0)
                return;

            VisibleNames.Sort((first, second) => first.Distance.CompareTo(second.Distance));
            Occupied.Clear();
            if (nameStyle == null)
            {
                nameStyle = new GUIStyle
                {
                    font = Resources.Load<Font>("WanchengSerif"),
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Overflow,
                    fontStyle = FontStyle.Bold
                };
            }
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), .75f, 1.65f);
            nameStyle.fontSize = Mathf.RoundToInt(18f * scale);

            int oldDepth = GUI.depth;
            GUI.depth = 20;
            foreach (VisibleName name in VisibleNames)
            {
                Rect rect = camera.pixelRect;
                Vector2 size = nameStyle.CalcSize(name.Tag.content) + new Vector2(10f, 2f) * scale;
                rect = new Rect(rect.x + name.Viewport.x * rect.width - size.x * .5f,
                    Screen.height - rect.y - name.Viewport.y * rect.height - size.y * .5f, size.x, size.y);
                if (Occupied.Exists(other => other.Overlaps(rect)))
                    continue;
                Occupied.Add(rect);

                float opacity = 1f - Mathf.InverseLerp(FadeDistance, ShowDistance, name.Distance);
                Color oldColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, opacity);
                float outline = Mathf.Max(1f, scale * 1.25f);
                nameStyle.normal.textColor = new Color(.035f, .027f, .021f, 1f);
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0)
                        continue;
                    var outlineRect = new Rect(rect.x + x * outline, rect.y + y * outline, rect.width, rect.height);
                    GUI.Label(outlineRect, name.Tag.content, nameStyle);
                }
                nameStyle.normal.textColor = new Color(.97f, .92f, .81f, 1f);
                GUI.Label(rect, name.Tag.content, nameStyle);
                GUI.color = oldColor;
            }
            GUI.depth = oldDepth;
        }
    }
}
