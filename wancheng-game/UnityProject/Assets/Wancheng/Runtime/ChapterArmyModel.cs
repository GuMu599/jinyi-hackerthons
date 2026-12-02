using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterArmyModel : MonoBehaviour
    {
        private const string ResourceFolder = "ArmySoldiers/";
        private const string InfantryKey = "LineInfantry";
        private static readonly string[] MaterialSlots = { "Armor", "Cloth", "Skin", "Trim", "Boots" };
        private static Dictionary<string, Material> alliedMaterials, defenderMaterials;
        private static readonly Dictionary<string, Material> StoryClothes = new Dictionary<string, Material>();

        internal Renderer[] VisibleRenderers { get; private set; }
        internal Material ArmorMaterial { get; private set; }
        internal bool IsDefender { get; private set; }
        internal string AssetKey => InfantryKey;
        internal Renderer RightHand { get; private set; }

        internal void IncludeAccessory(Transform accessory)
        {
            if (accessory == null)
                return;

            Renderer[] parts = accessory.GetComponentsInChildren<Renderer>();
            int bodyCount = VisibleRenderers.Length;
            var complete = new Renderer[bodyCount + parts.Length];
            Array.Copy(VisibleRenderers, complete, bodyCount);
            Array.Copy(parts, 0, complete, bodyCount, parts.Length);
            VisibleRenderers = complete;
        }

        internal static bool Attach(Transform actor, bool defender, Transform torso, Transform head,
            Transform[] arms, Transform[] forearms = null, Transform[] legs = null, bool crested = false)
        {
            GameObject source = Resources.Load<GameObject>(ResourceFolder + InfantryKey);
            Dictionary<string, Material> palette = Palette(defender);
            if (source == null || palette == null)
                return false;

            Renderer[] original = actor.GetComponentsInChildren<Renderer>();
            var mount = new GameObject("军队士兵 · " + (defender ? "守军" : "我军")).transform;
            mount.SetParent(actor, false);
            mount.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var instance = Instantiate(source, mount, false);
            var pieces = instance.GetComponentsInChildren<MeshRenderer>();
            if (pieces.Length == 0)
            {
                Destroy(mount.gameObject);
                return false;
            }

            var model = actor.gameObject.AddComponent<ChapterArmyModel>();
            model.IsDefender = defender;
            model.ArmorMaterial = palette["Armor"];
            model.VisibleRenderers = pieces;
            Material cloth = defender ? palette["Cloth"] : StoryCloth(actor.name, palette["Cloth"]);
            foreach (MeshRenderer piece in pieces)
            {
                string section = piece.name;
                if (section == "Crest" && !crested)
                    piece.gameObject.SetActive(false);
                var materials = piece.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    string materialName = materials[slot] != null ? materials[slot].name : string.Empty;
                    if (palette.TryGetValue(materialName, out Material material))
                        materials[slot] = material == palette["Cloth"] ? cloth : material;
                }
                piece.sharedMaterials = materials;
                Transform driver = Driver(section, torso, head, arms, forearms, legs);
                piece.transform.SetParent(driver, true);
                if (section == "RightHand")
                    model.RightHand = piece;
            }

            Destroy(mount.gameObject);
            foreach (Renderer renderer in original)
                renderer.enabled = false;
            return true;
        }

        private static Transform Driver(string section, Transform torso, Transform head, Transform[] arms,
            Transform[] forearms, Transform[] legs)
        {
            if (section == "Head" || section == "Crest")
                return head;

            bool right = section.StartsWith("Right", StringComparison.Ordinal);
            if (!right && !section.StartsWith("Left", StringComparison.Ordinal))
                return torso;

            int side = right ? 0 : 1;
            string part = section.Substring(right ? 5 : 4);
            switch (part)
            {
                case "Arm": return arms[side];
                case "ForeArm":
                case "Hand": return forearms == null ? arms[side] : forearms[side];
                case "UpLeg": return legs == null ? torso.parent : legs[side];
                case "Leg":
                case "Foot": return legs == null ? torso.parent : legs[side].GetChild(1);
                default: return torso;
            }
        }

        private static Dictionary<string, Material> Palette(bool defender)
        {
            var cached = defender ? defenderMaterials : alliedMaterials;
            if (cached != null)
                return cached;

            Texture2D atlas = Resources.Load<Texture2D>(ResourceFolder + (defender ? "HostileAtlas" : "FriendlyAtlas"));
            Shader shader = Shader.Find("Standard");
            if (atlas == null || shader == null)
                return null;

            Color armorTint = defender ? new Color32(255, 235, 220, 255) : new Color32(223, 239, 255, 255);
            Texture2D surfaceNormal = Resources.Load<Texture2D>(ResourceFolder + "TactileNormal");
            Texture2D plateFinish = Resources.Load<Texture2D>(ResourceFolder + "PlateMetalSmooth");
            Texture2D textileFinish = Resources.Load<Texture2D>(ResourceFolder + "ClothMetalSmooth");
            var palette = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
            foreach (string slot in MaterialSlots)
            {
                bool armor = slot == "Armor";
                var material = new Material(shader)
                {
                    name = (defender ? "守军 · " : "我军 · ") + slot,
                    mainTexture = atlas,
                    color = armor ? armorTint : Color.white
                };
                material.SetFloat("_Metallic", armor ? .27f : slot == "Trim" ? .14f : 0f);
                material.SetFloat("_Glossiness", armor ? .33f : slot == "Skin" ? .22f : .16f);
                bool cloth = slot == "Cloth";
                if ((armor || cloth) && surfaceNormal != null)
                {
                    material.SetTexture("_BumpMap", surfaceNormal);
                    material.SetFloat("_BumpScale", armor ? .53f : .27f);
                    material.EnableKeyword("_NORMALMAP");
                }
                Texture2D finish = armor ? plateFinish : cloth ? textileFinish : null;
                if (finish != null)
                {
                    material.SetTexture("_MetallicGlossMap", finish);
                    material.SetFloat("_GlossMapScale", armor ? .88f : .75f);
                    material.EnableKeyword("_METALLICGLOSSMAP");
                }
                palette.Add(slot, material);
            }
            if (defender)
                defenderMaterials = palette;
            else
                alliedMaterials = palette;
            return palette;
        }

        private static Material StoryCloth(string role, Material ordinary)
        {
            if (StoryClothes.TryGetValue(role, out Material existing))
                return existing;

            Color32? dye = role switch
            {
                "吴成" => new Color32(109, 161, 193, 255),
                "赵平" => new Color32(247, 215, 159, 255),
                "伍长" => new Color32(203, 214, 222, 255),
                "推车兵" => new Color32(156, 151, 132, 255),
                "丁进" => new Color32(118, 162, 159, 255),
                "徐直" => new Color32(171, 182, 117, 255),
                "带队兵" => new Color32(215, 179, 126, 255),
                "本方弩手" => new Color32(193, 208, 158, 255),
                "第一名通过的搬运兵" => new Color32(205, 193, 153, 255),
                "别队士兵 · 喊人让开" => new Color32(173, 191, 170, 255),
                _ => null
            };
            if (!dye.HasValue)
                return ordinary;

            Texture2D textile = Resources.Load<Texture2D>(ResourceFolder + "StoryAtlas");
            if (textile == null)
                return ordinary;

            var cloth = new Material(ordinary) { name = role + " · 染布", mainTexture = textile, color = dye.Value };
            StoryClothes.Add(role, cloth);
            return cloth;
        }
    }
}
