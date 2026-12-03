using UnityEngine;

namespace Wancheng
{
    internal static class CampaignContinuity
    {
        internal static void Begin(ChapterOneGame first)
        {
            ChapterStage rally = first.Stage;
            Transform world = rally.WorldRoot;
            Transform cart = rally.Cart.transform;
            Vector3 cartPosition = cart.position;
            // The wheel encounter is authored around its cart. Rebase the existing field and
            // the first-person pose together so that the player sees the same place at handoff.
            Quaternion rebase = Quaternion.Euler(0f, -cart.eulerAngles.y, 0f);
            Vector3 feet = rebase * (first.PlayerFeet - cartPosition);
            Transform view = first.ViewCamera.transform;
            Vector3 lookingAt = rebase * (view.position + view.forward * 8f - cartPosition);
            world.SetPositionAndRotation(rebase * (world.position - cartPosition), rebase * world.rotation);
            foreach (Light light in Object.FindObjectsOfType<Light>())
            {
                if (light.type == LightType.Directional && !light.transform.IsChildOf(world))
                    light.transform.rotation = rebase * light.transform.rotation;
            }

            int battleSample = first.BattleSample;
            first.gameObject.SetActive(false);
            var controller = new GameObject("第二章 · 原地接车");
            controller.SetActive(false);
            var next = controller.AddComponent<CampaignChapterTwo>();
            next.ConfigureContinuousEntry(rally, feet, lookingAt, first.Preferences, battleSample);
            controller.SetActive(true);
        }
    }
}
