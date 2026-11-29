using System.Collections;
using UnityEngine;

namespace JinYi.AnimLab
{
    /// <summary>
    /// 单个键位的自动演示：把 prefab 拖进任意场景按 Play，就能看到这个键对应的动作，
    /// 而且是从静到动、动回静的完整循环。每个 prefab 只配一种 mode。
    /// </summary>
    public class KeyActionDemo : MonoBehaviour
    {
        public enum Mode
        {
            Walk, Strafe, Run, Interact, Exert, Shove, Block, Dodge, Combo
        }

        public Mode mode = Mode.Walk;

        [Header("移动参数（docs/09 §4.2）")]
        public float walkSpeed = 1.0f;   // 实测步幅 0.664 m × 2 ÷ 1.333 s
        public float runSpeed = 3.3f;   // 实测步幅 1.106 m × 2 ÷ 0.667 s
        public float accel = 9.0f;
        public float turnDegPerSec = 540.0f;

        Animator animator;
        float speed;

        void Awake()
        {
            // 编辑器不聚焦时默认不跑播放循环（frame 一直停在 1），演示就会「看着不动」。
            Application.runInBackground = true;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            speed = 0f;
        }

        void Start()
        {
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            yield return new WaitForSeconds(0.3f);
            while (true)
            {
                switch (mode)
                {
                    case Mode.Walk: yield return WalkCycle(); break;
                    case Mode.Strafe: yield return StrafeCycle(); break;
                    case Mode.Run: yield return RunCycle(); break;
                    case Mode.Interact: yield return InteractCycle(); break;
                    case Mode.Exert: yield return ExertCycle(); break;
                    case Mode.Shove: yield return ShoveCycle(); break;
                    case Mode.Block: yield return BlockCycle(); break;
                    case Mode.Dodge: yield return DodgeCycle(); break;
                    case Mode.Combo: yield return ComboCycle(); break;
                }
            }
        }

        // ——— 各键位的一轮演示 ———

        IEnumerator WalkCycle()
        {
            yield return Idle(0.6f);
            yield return Move(4.2f, 1f);      // 连续走 4.2 s ≈ 3 个步态周期，能看清左右交替
            yield return Idle(0.8f);          // 动 → 静
        }

        IEnumerator StrafeCycle()
        {
            yield return Idle(0.6f);
            yield return Move(1.0f, -1f);     // A
            yield return Idle(0.4f);
            yield return Move(1.0f, 1f);      // D
            yield return Idle(0.8f);
        }

        IEnumerator RunCycle()
        {
            yield return Idle(0.6f);
            yield return Move(1.8f, 1f, false);   // 走
            yield return Move(3.6f, 1f, true);    // 跑 ≈ 5 个周期
            yield return Move(1.4f, 1f, false);   // 回落
            yield return Idle(0.8f);
        }

        IEnumerator InteractCycle()
        {
            yield return Idle(0.6f);
            SetTrigger("Interact");
            yield return new WaitForSeconds(2.1f);
            yield return Idle(0.8f);
        }

        IEnumerator ExertCycle()
        {
            yield return Idle(0.6f);
            SetBool("Exert", true);
            yield return new WaitForSeconds(1.8f);
            SetBool("Exert", false);
            yield return Idle(0.9f);
        }

        IEnumerator ShoveCycle()
        {
            yield return Idle(0.6f);
            SetTrigger("Shove");
            yield return new WaitForSeconds(1.6f);
            SetTrigger("Shove");
            yield return new WaitForSeconds(1.6f);
            yield return Idle(0.6f);
        }

        IEnumerator BlockCycle()
        {
            yield return Idle(0.6f);
            SetBool("Block", true);
            yield return new WaitForSeconds(1.6f);
            SetBool("Block", false);
            yield return Idle(0.9f);
        }

        IEnumerator DodgeCycle()
        {
            yield return Idle(0.6f);
            SetTrigger("Dodge");
            yield return new WaitForSeconds(1.5f);
            yield return Idle(0.8f);
        }

        IEnumerator ComboCycle()
        {
            yield return Idle(0.5f);
            yield return Move(0.8f, 1f, false);
            yield return Move(1.2f, 1f, true);
            yield return Idle(0.4f);
            SetBool("Block", true);
            yield return new WaitForSeconds(1.2f);
            SetBool("Block", false);
            yield return new WaitForSeconds(0.3f);
            SetTrigger("Shove");
            yield return new WaitForSeconds(1.4f);
            yield return Idle(0.6f);
        }

        // ——— 基础动作 ———

        IEnumerator Idle(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                speed = Mathf.MoveTowards(speed, 0f, accel * Time.deltaTime);
                Apply();
                t += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator Move(float seconds, float side, bool run = false)
        {
            float target = run ? runSpeed : walkSpeed;
            float t = 0f;
            while (t < seconds)
            {
                speed = Mathf.MoveTowards(speed, target, accel * Time.deltaTime);
                if (Mathf.Abs(side) > 0.01f)
                {
                    Quaternion want = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                    // A/D 用侧向偏航演示"转向再走"
                    if (mode == Mode.Strafe) want = Quaternion.Euler(0f, side > 0f ? 70f : -70f, 0f);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnDegPerSec * Time.deltaTime);
                }
                transform.position += transform.forward * (speed * Time.deltaTime);
                Apply();
                t += Time.deltaTime;
                yield return null;
            }
        }

        void Apply()
        {
            if (animator == null) return;
            animator.SetFloat("Speed", speed);
        }

        void SetTrigger(string name)
        {
            if (animator != null) animator.SetTrigger(name);
        }

        void SetBool(string name, bool value)
        {
            if (animator != null) animator.SetBool(name, value);
        }
    }
}
