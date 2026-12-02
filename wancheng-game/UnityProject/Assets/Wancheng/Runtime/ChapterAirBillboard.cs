using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterAirBillboard : MonoBehaviour
    {
        private Transform observer;

        private void LateUpdate()
        {
            if (observer == null)
            {
                var view = Camera.main;
                if (view == null)
                    return;
                observer = view.transform;
            }
            var facing = observer.position - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(facing);
        }
    }
}
