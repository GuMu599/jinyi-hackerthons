using UnityEngine;

namespace JinYi.AnimLab
{
    /// <summary>
    /// 脚部贴地 + 重心起伏。
    ///
    /// 起伏只作用在**骨盆**（pelvis 的本地 Y），不是整条 Armature：
    /// 抬整条骨架会让脚一起离地，脚 IK 再把脚拉回来，两者每帧互相打架 →「突然上下颤一下」。
    /// 只抬骨盆时，脚的目标始终是地面，腿会自然伸屈，不会振荡。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FootGrounder : MonoBehaviour
    {
        [Header("脚")]
        public float soleOffset = 0.075f;
        public float lockHeight = 0.16f;
        public LayerMask groundMask = ~0;
        public bool enableLeft = true;
        public bool enableRight = true;

        [Header("重心起伏（骨盆）")]
        public float bobHeight = 0f;   // 程序化起伏会和脚 IK 互相拉扯 → 竖向颤，默认关
        public float bobHzPerSpeed = 1.5f;
        public float bobMinSpeed = 0.15f;
        [Range(0f, 0.9f)] public float pelvisDamp = 0f;

        Animator anim;
        Transform pelvis;
        Vector3 pelvisBase;
        Quaternion pelvisRef;
        float bobPhase;

        // 诊断：帧间骨盆 Y 的最大跳变（米），用来判断有没有「突然一颤」
        public static float maxPelvisJump;
        public static int sampleFrames;
        static float lastPelvisY;
        static int lastFrame;

        void Update()
        {
            if (pelvis == null) return;
            if (Time.frameCount != lastFrame && lastFrame != 0)
            {
                float dy = Mathf.Abs(pelvis.position.y - lastPelvisY);
                if (dy > maxPelvisJump) maxPelvisJump = dy;
                sampleFrames++;
                // 帧间跳变超过 2 cm 视为「突然一颤」，记日志便于事后核查
                if (dy > 0.02f)
                {
                    Debug.LogWarning("[Jitter] frame=" + Time.frameCount + " dy=" + dy.ToString("F4")
                        + " speed=" + anim.GetFloat("Speed").ToString("F2"));
                }
            }
            lastPelvisY = pelvis.position.y;
            lastFrame = Time.frameCount;
        }

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (anim != null && anim.avatar != null && anim.avatar.isHuman)
            {
                anim.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                anim.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                anim.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                anim.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
            }
            Transform armature = transform.Find("Armature");
            if (armature != null)
            {
                pelvis = armature.Find("root/pelvis");
                if (pelvis != null)
                {
                    pelvisBase = pelvis.localPosition;
                    pelvisRef = pelvis.localRotation;
                }
            }
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (anim == null || !anim.isHuman || pelvis == null) return;

            // 骨盆起伏（相对基准位置，不累积）
            float speed = anim.GetFloat("Speed");
            float amp = speed > bobMinSpeed ? Mathf.Clamp01(speed / 1.2f) : 0f;
            float hz = Mathf.Max(0.4f, bobHzPerSpeed * Mathf.Max(0.6f, speed));
            bobPhase += Time.deltaTime * Mathf.PI * 2f * hz * 2f;
            float bob = (Mathf.Sin(bobPhase) * 0.5f + 0.5f) * bobHeight * amp;
            pelvis.localPosition = pelvisBase + Vector3.up * bob;

            if (pelvisDamp > 0f)
            {
                pelvis.localRotation = Quaternion.Slerp(pelvis.localRotation, pelvisRef, pelvisDamp);
            }

            if (enableLeft) GroundOn(AvatarIKGoal.LeftFoot);
            if (enableRight) GroundOn(AvatarIKGoal.RightFoot);
        }

        void GroundOn(AvatarIKGoal goal)
        {
            Vector3 footPos = anim.GetIKPosition(goal);
            RaycastHit hit;
            if (!Physics.Raycast(footPos + Vector3.up * 0.6f, Vector3.down, out hit, 1.8f, groundMask, QueryTriggerInteraction.Ignore))
            {
                anim.SetIKPositionWeight(goal, 0f);
                anim.SetIKRotationWeight(goal, 0f);
                return;
            }

            float groundY = hit.point.y;
            float height = footPos.y - groundY;
            float w = Mathf.Clamp01(1f - (height - soleOffset) / Mathf.Max(0.01f, lockHeight));
            w = w * w * (3f - 2f * w);

            anim.SetIKPositionWeight(goal, w);
            anim.SetIKRotationWeight(goal, w * 0.8f);

            Vector3 target = new Vector3(footPos.x, groundY + soleOffset, footPos.z);
            anim.SetIKPosition(goal, target);
            anim.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, hit.normal) * anim.GetIKRotation(goal));
        }
    }
}
