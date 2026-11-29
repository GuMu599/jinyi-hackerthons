using System.Text;
using UnityEditor;
using UnityEngine;

namespace JinYi.AnimLab.EditorTools
{
    /// <summary>
    /// 按 Blender 定下的规则把长矛贴到右手：
    ///   握杆轴 = 手指方向 × 掌面法线（叉乘）
    ///   握点   = 手部网格顶点质心，再沿掌面法线偏移 -4 mm
    /// 另外两件事必须做对，否则「拿反」或「看着没握住」：
    ///   1) 矛头朝向：用网格两端截面宽度差判断矛头在哪一端，让它朝身体前方；
    ///   2) 杆身中点（不是网格原点）落在握点上。
    /// </summary>
    public static class GripAutoFit
    {
        const string PrefabPath = "Assets/Prefabs/Soldier_Spear.prefab";
        const string HandPath = "Armature/root/pelvis/spine_01/spine_02/spine_03/clavicle_r/upperarm_r/lowerarm_r/hand_r";
        const float PalmRadius = 0.12f;
        const float OffsetAlongPalmNormal = -0.004f;

        [MenuItem("AnimLab/6 · 自动贴合握点（掌内质心 -4mm）并重建键位预设", false, 6)]
        public static void Run()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var sb = new StringBuilder();
            try
            {
                Transform hand = root.transform.Find(HandPath);
                if (hand == null) { Debug.LogError("[Grip] 找不到 hand_r"); return; }
                Transform spear = hand.Find("SpearInHand");
                if (spear == null) { Debug.LogError("[Grip] 找不到 SpearInHand"); return; }

                // 1) 掌面质心（手骨本地）
                Vector3 palmLocal = ComputePalmCenter(root, hand, sb);

                // 2) 握杆轴（手骨本地）
                Transform idx = FindDeep(hand, "index_01_r");
                Transform idx2 = FindDeep(hand, "index_02_r");
                Transform pnk = FindDeep(hand, "pinky_01_r");
                if (idx == null || idx2 == null || pnk == null) { Debug.LogError("[Grip] 缺手指骨"); return; }

                Vector3 fingerLocal = (hand.InverseTransformPoint(idx2.position) - hand.InverseTransformPoint(idx.position)).normalized;
                Vector3 knuckleLocal = (hand.InverseTransformPoint(pnk.position) - hand.InverseTransformPoint(idx.position)).normalized;
                Vector3 palmNormalLocal = Vector3.Cross(knuckleLocal, fingerLocal).normalized;
                Vector3 shaftLocal = Vector3.Cross(fingerLocal, palmNormalLocal).normalized;
                if (Vector3.Dot(shaftLocal, knuckleLocal) < 0f) shaftLocal = -shaftLocal;

                Vector3 gripLocal = palmLocal + palmNormalLocal * OffsetAlongPalmNormal;

                // 3) 矛头端判定（网格本地）
                MeshFilter mf = spear.GetComponentInChildren<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { Debug.LogError("[Grip] 缺 MeshFilter"); return; }
                Mesh mesh = mf.sharedMesh;
                Bounds b = mesh.bounds;
                Vector3 size = b.size;
                int longest = 0;
                if (size.y > size[longest]) longest = 1;
                if (size.z > size[longest]) longest = 2;

                Vector3 headAxisLocal = BladeEndAxis(mesh, longest, b, sb);   // 指向矛头的单位向量（网格本地）
                Vector3 meshMidLocal = b.center;

                // 4) 世界空间：矛头朝「身体前方」
                Vector3 handWorld = hand.position;
                Vector3 shaftWorld = hand.TransformDirection(shaftLocal).normalized;
                Vector3 forward = root.transform.forward;
                // 若这条轴大致朝向身后，就翻过来（同时矛头端也会跟着翻）
                if (Vector3.Dot(shaftWorld, forward) < 0f) shaftWorld = -shaftWorld;

                Vector3 gripWorld = hand.TransformPoint(gripLocal);
                Vector3 headWorldDir = hand.TransformDirection(headAxisLocal).normalized;

                Quaternion worldRot = Quaternion.FromToRotation(headWorldDir, shaftWorld);
                Vector3 worldPos = gripWorld - worldRot * Vector3.Scale(meshMidLocal, spear.lossyScale);

                // 5) 转成 hand 本地
                spear.localRotation = Quaternion.Inverse(hand.rotation) * worldRot;
                spear.localPosition = hand.InverseTransformPoint(worldPos);

                sb.AppendLine("[Grip] 掌内顶点=" + palmVertexCount + " palmLocal=" + palmLocal.ToString("F4"));
                sb.AppendLine("[Grip] shaftLocal=" + shaftLocal.ToString("F4") + " (dot knuckle=" + Vector3.Dot(shaftLocal, knuckleLocal).ToString("F3") + ")");
                sb.AppendLine("[Grip] 矛头端轴(网格本地)=" + headAxisLocal.ToString("F3"));
                sb.AppendLine("[Grip] spear.localEuler=" + spear.localEulerAngles.ToString("F2") + " localPos=" + spear.localPosition.ToString("F4"));

                // 6) 校验：矛尖世界方向与身体前方的关系
                Vector3 tipDir = spear.TransformDirection(headAxisLocal).normalized;
                bool tipPointing = Vector3.Dot(tipDir, forward) > 0f;
                sb.AppendLine("[Grip] 校验 矛尖·身体前方 = " + Vector3.Dot(tipDir, forward).ToString("F3")
                              + (tipPointing ? "  (矛尖朝前 OK)" : "  (矛尖朝后 —— 仍是反的)"));

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log(sb.ToString());
                KeyPrefabBuilder.BuildAll();
                Debug.Log("[Grip] 已重建 12 个键位预设");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static int palmVertexCount;

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t;
            }
            return null;
        }

        /// <summary>比较长轴两端的截面宽度，宽的那一端是矛头（刃部）。</summary>
        static Vector3 BladeEndAxis(Mesh mesh, int axis, Bounds b, StringBuilder sb)
        {
            Vector3[] v = mesh.vertices;
            float lo = b.min[axis], hi = b.max[axis];
            float span = hi - lo;
            float edge = span * 0.18f;

            float widthLo = 0f, widthHi = 0f;
            int nLo = 0, nHi = 0;

            for (int i = 0; i < v.Length; i++)
            {
                float p = v[i][axis];
                int other1 = (axis + 1) % 3;
                int other2 = (axis + 2) % 3;
                float w = Mathf.Sqrt(v[i][other1] * v[i][other1] + v[i][other2] * v[i][other2]);
                if (p <= lo + edge) { widthLo += w; nLo++; }
                else if (p >= hi - edge) { widthHi += w; nHi++; }
            }
            float mLo = nLo > 0 ? widthLo / nLo : 0f;
            float mHi = nHi > 0 ? widthHi / nHi : 0f;
            sb.AppendLine("[Grip] 两端截面平均半径: 低端=" + mLo.ToString("F4") + " 高端=" + mHi.ToString("F4")
                          + " (n=" + nLo + "/" + nHi + ")");

            Vector3 dir = Vector3.zero;
            dir[axis] = mHi >= mLo ? 1f : -1f;    // 宽的一端 = 矛头
            return dir;
        }

        static Vector3 ComputePalmCenter(GameObject root, Transform hand, StringBuilder sb)
        {
            palmVertexCount = 0;
            SkinnedMeshRenderer smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null) { sb.AppendLine("[Grip] 无 SkinnedMeshRenderer"); return Vector3.zero; }

            Mesh baked = new Mesh();
            Vector3 sum = Vector3.zero;
            int n = 0;
            try
            {
                smr.BakeMesh(baked);
                Vector3[] verts = baked.vertices;
                Matrix4x4 toWorld = smr.transform.localToWorldMatrix;
                Vector3 handWorld = hand.position;
                float r2 = PalmRadius * PalmRadius;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 w = toWorld.MultiplyPoint3x4(verts[i]);
                    if ((w - handWorld).sqrMagnitude <= r2)
                    {
                        sum += hand.InverseTransformPoint(w);
                        n++;
                    }
                }
            }
            catch (System.Exception e) { sb.AppendLine("[Grip] BakeMesh 失败: " + e.Message); }
            finally { Object.DestroyImmediate(baked); }

            palmVertexCount = n;
            if (n == 0) return Vector3.zero;
            return sum / n;
        }
    }
}
