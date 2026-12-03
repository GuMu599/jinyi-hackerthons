using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private Texture2D photographicSoilNormal;

        private void ApplyPhotographicSurfaces()
        {
            Texture2D soilColor = Resources.Load<Texture2D>("FrontlineSurfaces/SoilColor");
            Texture2D soilNormal = Resources.Load<Texture2D>("FrontlineSurfaces/SoilNormal");
            if (soilColor != null && soilNormal != null)
            {
                soilGrain = soilColor;
                photographicSoilNormal = soilNormal;
            }

            Texture2D woodColor = Resources.Load<Texture2D>("FrontlineSurfaces/WoodColor");
            if (woodColor != null)
            {
                timber.mainTexture = woodColor;
                timber.color = ColorOf("#cbbcaa");
                timberDark.mainTexture = woodColor;
                timberDark.color = ColorOf("#978778");
            }
        }
    }
}
