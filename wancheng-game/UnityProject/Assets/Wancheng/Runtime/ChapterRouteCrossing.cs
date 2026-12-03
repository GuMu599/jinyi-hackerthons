using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterRouteCrossing
    {
        private const float West = -13.85f;
        private const float East = -8.15f;
        private const float NearEdge = 23.55f;
        private const float FarEdge = 25.15f;
        private const float Arrival = 18.4f;
        private const float CloseAfter = 0.85f;
        private const float ClearAfter = 5.2f;
        internal const string WaitHint = "横队正在过道。等队尾过去，或沿土埂侧边绕行。";
        private const string ClearHint = "队尾已过，土埂可以通行。";

        private readonly ChapterDistantMarch leader;
        private readonly ChapterDistantMarch tail;
        private float startedAt;

        internal ChapterRouteCrossing(ChapterStage stage)
        {
            foreach (var marcher in stage.Standing.parent.GetComponentsInChildren<ChapterDistantMarch>())
            {
                if (marcher.name == "从右翼跑回的同袍")
                    leader = marcher;
                else if (marcher.name == "沿外沿掉队的人影")
                    tail = marcher;
            }

            if (leader == null || tail == null)
                return;

            var passage = new Vector2((West + East) * 0.5f, (NearEdge + FarEdge) * 0.5f);
            leader.StageForPlayerCrossing(passage, 1.8f);
            tail.StageForPlayerCrossing(passage, 3.55f);
            Reset();
        }

        internal void Reset()
        {
            startedAt = float.PositiveInfinity;
            leader?.SetPlayerCrossingTime(startedAt);
            tail?.SetPlayerCrossingTime(startedAt);
        }

        internal void Observe(Vector3 feet, float time)
        {
            if (leader == null || tail == null || !float.IsPositiveInfinity(startedAt) ||
                feet.x < West - 1.1f || feet.x > East + 0.15f || feet.z < Arrival || feet.z > NearEdge)
                return;

            startedAt = time;
            leader.SetPlayerCrossingTime(time);
            tail.SetPlayerCrossingTime(time);
        }

        internal Vector3 LimitMovement(Vector3 position, Vector3 movement, float time)
        {
            if (!IsClosed(time) || Mathf.Approximately(movement.z, 0f))
                return movement;

            float edge = movement.z > 0f ? NearEdge : FarEdge;
            float fraction = (edge - position.z) / movement.z;
            if (fraction >= 0f && fraction < 1f)
            {
                float entry = position.x + movement.x * fraction;
                if (entry >= West && entry <= East)
                    movement.z *= fraction;
            }
            return movement;
        }

        internal string Hint(Vector3 feet, float time)
        {
            if (feet.x < West - 0.2f || feet.x > East + 0.2f || feet.z < NearEdge - 2f || feet.z > FarEdge + 0.7f)
                return null;
            if (IsClosed(time))
                return WaitHint;
            float age = time - startedAt;
            return age >= ClearAfter && age < ClearAfter + 1.45f ? ClearHint : null;
        }

        private bool IsClosed(float time)
        {
            float age = time - startedAt;
            return age >= CloseAfter && age < ClearAfter;
        }
    }
}
