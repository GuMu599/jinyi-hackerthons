using UnityEngine;

namespace JinYi.AnimLab
{
    /// <summary>
    /// 录制机位：软跟随。跟着角色但故意留滞后，角色会在画面里向前漂、地面明显往后走，
    /// 这样既能一直拍到人，也能一眼看出角色真的在位移。
    /// </summary>
    public class KeyVideoCam : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(3.4f, 1.45f, 2.8f);   // 前侧 3/4：能看清正面与两腿交替
        public float lookHeight = 1.05f;
        public float followSharpness = 1.6f;

        public void Snap()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation((target.position + Vector3.up * lookHeight) - transform.position, Vector3.up);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, target.position + offset, k);
            Vector3 aim = target.position + Vector3.up * lookHeight;
            Quaternion want = Quaternion.LookRotation(aim - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, Mathf.Min(1f, k * 2f));
        }
    }
}
