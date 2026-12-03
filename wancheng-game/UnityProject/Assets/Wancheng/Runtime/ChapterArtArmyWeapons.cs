using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        internal static Transform ArmyWeapon(string key, string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var asset = Resources.Load<GameObject>("ArmySoldiers/Weapons/" + key);
            if (asset == null)
                return null;

            var weapon = Object.Instantiate(asset, parent, false).transform;
            weapon.name = name;
            weapon.localPosition = position;
            weapon.localRotation = rotation;
            return weapon;
        }

        private static bool GiveSpear(Transform soldier)
        {
            Renderer hand = soldier.GetComponent<ChapterArmyModel>()?.RightHand;
            if (hand == null)
                return false;

            Transform joint = hand.transform.parent;
            Vector3 grip = joint.InverseTransformPoint(hand.bounds.center);
            return ArmyWeapon("PoleSpear", "伍长 · 素材长矛", joint, grip, Quaternion.Euler(3f, 0f, -4f)) != null;
        }
    }
}
