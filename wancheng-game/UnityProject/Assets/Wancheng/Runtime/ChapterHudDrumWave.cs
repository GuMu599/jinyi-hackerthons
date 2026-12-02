using UnityEngine;

namespace Wancheng
{
    public sealed partial class ChapterHud
    {
        private const int DrumWaveTextureSize = 256;
        private const float DrumWaveDuration = 1.35f;
        private static readonly Color DrumWaveLight = Hex(0xEED8AA);
        private static readonly Color DrumWaveBronze = Hex(0xBC9354);
        private static readonly Color DrumWaveShade = Hex(0x36281D);

        private Vector3 drumWaveSource;
        private float drumWaveStartedAt = float.NegativeInfinity;
        private Texture2D drumWaveTexture;
        private GUIStyle rearDrumLabel;

        internal bool DrumWaveIsVisible =>
            (Mode == ChapterView.Gameplay || Mode == ChapterView.DrumOnly) && sceneCamera != null
                && Time.time - drumWaveStartedAt < DrumWaveDuration;

        internal Vector2 DrumWaveScreenPosition => CurrentDrumWavePosition(out _);

        internal void PulseDrum(Vector3 sourceWorldPosition)
        {
            drumWaveSource = sourceWorldPosition;
            drumWaveStartedAt = Time.time;
        }

        internal void ClearDrumWave() => drumWaveStartedAt = float.NegativeInfinity;

        private void CreateDrumWaveStyles()
        {
            rearDrumLabel = Label(serif, 17, Ivory, TextAnchor.MiddleCenter);
            softShade = MakeTexture("Wancheng soft shade", 96, 24,
                (x, y) => SoftEdge(x / 95f, 0.17f) * SoftEdge(y / 23f, 0.30f));
            drumWaveTexture = MakeTexture("Wancheng drum wave", DrumWaveTextureSize, DrumWaveTextureSize, DrumWaveAlpha);
        }

        private void DrawDrumWave(Rect viewport)
        {
            if (Event.current.type != EventType.Repaint || !DrumWaveIsVisible)
                return;

            Vector2 position = CurrentDrumWavePosition(out bool behind);
            var center = new Vector2(position.x * viewport.width, (1 - position.y) * viewport.height);
            float age = Time.time - drumWaveStartedAt;
            float reach = Mathf.Min(viewport.height * 0.47f, viewport.width * 0.31f);
            DrawDrumCrest(center, age, reach, DrumWaveLight, 0.83f);
            DrawDrumCrest(center, age - 0.17f, reach * 0.84f, DrumWaveBronze, 0.55f);

            if (behind)
            {
                float alpha = Mathf.Clamp01(age / 0.11f) * (1 - Mathf.SmoothStep(0, 1, (age - 0.6f) / 0.61f));
                var label = new Rect(center.x - 52f, center.y - 14f, 104f, 28f);
                Paint(new Rect(label.x - 16f, label.y - 2f, label.width + 32f, label.height + 4f),
                    Opacity(Ink, alpha * 0.85f), softShade);
                Color old = SetGuiOpacity(alpha);
                GUI.Label(label, "身后鼓声", rearDrumLabel);
                GUI.color = old;
            }
        }

        private void DrawDrumCrest(Vector2 center, float age, float reach, Color color, float strength)
        {
            const float crestDuration = 1.18f;
            if (age <= 0f || age >= crestDuration)
                return;

            float progress = age / crestDuration;
            float alpha = strength * Mathf.SmoothStep(0, 1, age / 0.12f) *
                (1 - Mathf.SmoothStep(0, 1, (progress - 0.08f) / 0.92f));
            float radius = Mathf.Lerp(24f, reach, 1f - (1f - progress) * (1f - progress));
            float width = radius * 2.34f;
            float height = radius * 1.63f;
            var bounds = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
            Paint(new Rect(bounds.x, bounds.y + 2f, bounds.width, bounds.height),
                Opacity(DrumWaveShade, alpha * 0.67f), drumWaveTexture);
            Paint(bounds, Opacity(color, alpha), drumWaveTexture);
        }

        private Vector2 CurrentDrumWavePosition(out bool behind)
        {
            behind = false;
            if (sceneCamera == null)
                return new Vector2(0.5f, 0.5f);

            Transform eye = sceneCamera.transform;
            Vector3 delta = drumWaveSource - eye.position;
            Vector3 forward = Vector3.Cross(eye.right, Vector3.up);
            float bearing = Mathf.Atan2(Vector3.Dot(eye.right, delta), Vector3.Dot(forward, delta)) * Mathf.Rad2Deg;
            behind = Mathf.Abs(bearing) >= 153f;
            return LocateDrumWave(sceneCamera.WorldToViewportPoint(drumWaveSource), bearing);
        }

        private static Vector2 LocateDrumWave(Vector3 viewportPoint, float bearing)
        {
            var position = new Vector2(Mathf.Clamp(viewportPoint.x, 0.06f, 0.94f),
                Mathf.Clamp(viewportPoint.y, 0.34f, 0.74f));
            if (viewportPoint.z <= 0)
            {
                // A camera projection is mirrored behind the eye. Use the heading to choose the edge.
                float awayFromCenter = Mathf.SmoothStep(0f, 0.44f, Mathf.Abs(bearing) / 45f);
                position = new Vector2(0.5f + Mathf.Sign(bearing) * awayFromCenter, 0.53f);
            }

            // Merge both directions into a lower signal near 180° so it cannot jump across the frame.
            float rear = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(bearing) - 135f) / 40f);
            return Vector2.Lerp(position, new Vector2(0.5f, 0.27f), rear);
        }

        private static float DrumWaveAlpha(int x, int y)
        {
            const float lastPixel = DrumWaveTextureSize - 1f;
            var p = new Vector2(x / lastPixel - 0.5f, y / lastPixel - 0.5f);
            float rim = 0.42f + 0.018f * (Mathf.PerlinNoise(5f + p.x * 13f, 7f + p.y * 13f) - 0.5f);
            float distance = Mathf.Abs(p.magnitude - rim);
            float crest = 1 - Mathf.SmoothStep(0f, 1f, distance / 0.0105f);
            float dust = 1 - Mathf.SmoothStep(0f, 1f, distance / 0.041f);
            float grain = Mathf.PerlinNoise(25f + p.x * 74f, 29f + p.y * 74f);
            return crest * Mathf.Lerp(0.48f, 0.84f, grain) + dust * Mathf.SmoothStep(0.04f, 0.15f, grain);
        }
    }
}
