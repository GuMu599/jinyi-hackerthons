using UnityEngine;

namespace Wancheng
{
    [RequireComponent(typeof(Camera))]
    internal sealed class BattlefieldImage : MonoBehaviour
    {
        private const string Preference = "Wancheng.BattlefieldQuality";
        private static readonly int Contact = Shader.PropertyToID("_ContactStrength");
        private static readonly int Blend = Shader.PropertyToID("_ContrastBlend");
        private static readonly int Eyelids = Shader.PropertyToID("_EyeOpening");
        private static readonly int Defocus = Shader.PropertyToID("_Defocus");
        private static int storedQuality = -1;
        private Camera view;
        private Material grade;

        internal float EyeOpening { get; private set; } = 1f;
        internal float FocusBlur { get; private set; }

        internal static int CurrentQuality => storedQuality >= 0 ? storedQuality : (storedQuality = Mathf.Clamp(PlayerPrefs.GetInt(Preference, 1), 0, 2));
        internal static string Label(int value) => value == 0 ? "流畅" : value == 2 ? "细致" : "均衡";

        internal static void Select(int value)
        {
            storedQuality = Mathf.Clamp(value, 0, 2);
            PlayerPrefs.SetInt(Preference, storedQuality);
            PlayerPrefs.Save();
            Camera active = Camera.main;
            if (active != null && active.TryGetComponent(out BattlefieldImage image))
                image.ApplyQuality();
        }

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            Shader shader = Resources.Load<Shader>("BattlefieldGrade");
            if (shader != null && shader.isSupported)
                grade = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            ApplyQuality();
        }

        private void ApplyQuality()
        {
            int value = CurrentQuality;
            if (grade != null && value >= 1)
                view.depthTextureMode |= DepthTextureMode.Depth;
            else
                view.depthTextureMode &= ~DepthTextureMode.Depth;
            QualitySettings.shadowDistance = value == 0 ? 43f : value == 1 ? 69f : 98f;
            QualitySettings.shadowCascades = value == 2 ? 4 : 2;
            if (grade != null)
            {
                grade.SetFloat(Contact, value == 0 ? 0f : value == 1 ? .46f : .64f);
                grade.SetFloat(Blend, value == 0 ? .72f : .87f);
            }
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (grade == null)
                Graphics.Blit(source, destination);
            else
                Graphics.Blit(source, destination, grade);
        }

        internal void Focus(float opening, float blur)
        {
            if (grade == null)
                return;
            EyeOpening = Mathf.Clamp01(opening);
            FocusBlur = Mathf.Clamp01(blur);
            grade.SetFloat(Eyelids, EyeOpening);
            grade.SetFloat(Defocus, FocusBlur);
        }

        private void OnDisable()
        {
            if (grade != null)
            {
                Destroy(grade);
                grade = null;
            }
        }
    }
}
