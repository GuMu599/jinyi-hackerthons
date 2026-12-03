using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private const float CarryHeight = 1.09f;
        private const float CarryRearOffset = .46f;
        private const float LaydownSeconds = .64f;
        private readonly Collider[] ladderContacts = new Collider[32];
        private Transform[] routeMarks;
        private Transform laydownMarks, assemblyMarks;
        private Material plainGuide, readyGuide;
        private Renderer[] laydownBands;
        private BoxCollider ladderSolid;
        private Vector3 assemblyFeet, initialLadderHandler, laydownFrom, laydownHeading;
        private bool layingDown, blockedWithLadder;
        private int visibleRoute = -1;
        private bool visibleReady;

        private static Vector3 CarryRear(Vector3 handler, Vector3 heading) =>
            handler + heading * CarryRearOffset + Vector3.up * CarryHeight;

        private Quaternion LadderRotation(Vector3 direction)
        {
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            if (right.sqrMagnitude < .2f)
                right = lateral;
            return Quaternion.LookRotation(Vector3.Cross(right, direction).normalized, direction);
        }

        private bool LadderFits(Vector3 rear, Vector3 heading)
        {
            float length = ladderLength * PackedScale;
            Quaternion rotation = LadderRotation(heading);
            Vector3 halfSize = new Vector3(.50f, (length + .13f) * .5f, .093f);
            Vector3 middle = rear + heading * (length * .5f + .015f);
            Vector3 front = rear + heading * (length + .06f);
            float widthTowardWall = Mathf.Abs(Vector3.Dot(rotation * Vector3.right, inward)) * halfSize.x;
            if (Mathf.Max(Vector3.Dot(front - ladderTop, inward), Vector3.Dot(rear - ladderTop, inward)) + widthTowardWall > -.045f)
                return false;
            int count = Physics.OverlapBoxNonAlloc(middle, halfSize, ladderContacts, rotation, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (count == ladderContacts.Length)
                return false;
            for (int index = 0; index < count; index++)
            {
                var contact = ladderContacts[index];
                if (contact != terrain && contact != ladderSolid && !(contact is CharacterController))
                    return false;
            }
            return true;
        }

        private void SteerLadder(Vector3 desired, float dt)
        {
            Vector3 start = currentCarryDirection;
            float turn = Vector3.SignedAngle(start, desired, Vector3.up);
            float increment = Mathf.Sign(turn) * Mathf.Min(Mathf.Abs(turn), dt * 108f);
            float covered = 0f;
            while (Mathf.Abs(covered) + .01f < Mathf.Abs(increment))
            {
                covered += Mathf.Sign(increment) * Mathf.Min(4f, Mathf.Abs(increment - covered));
                Vector3 heading = Quaternion.AngleAxis(covered, Vector3.up) * start;
                if (!LadderFits(CarryRear(Feet, heading), heading))
                    break;
                currentCarryDirection = heading;
            }
        }

        private bool AllowCarryStep(Vector3 nextFeet)
        {
            Vector3 delta = Horizontal(nextFeet - Feet);
            Vector3 rear = CarryRear(nextFeet, currentCarryDirection);
            bool fitsMidpoint = LadderFits(CarryRear(Feet + delta * .5f, currentCarryDirection), currentCarryDirection);
            bool fits = fitsMidpoint && LadderFits(rear, currentCarryDirection);
            blockedWithLadder |= !fits && delta.sqrMagnitude > .0001f;
            return fits;
        }

        private void BuildLadderGuidance()
        {
            plainGuide = Field.Tint("#d9c597", .10f);
            readyGuide = Field.Tint("#ecd48d", .14f);
            Material earthEdge = Field.Tint("#4b3929", .10f);
            Material flag = Field.Tint("#a45c43", .14f);
            routeMarks = new Transform[3];
            Vector3[] points = { introFeet, opening, clearingTurn, layTarget };
            for (int leg = 0; leg < routeMarks.Length; leg++)
            {
                Transform group = Field.Group("抬梯进路 · 第" + (leg + 1) + "段白箭头", Vector3.zero);
                routeMarks[leg] = group;
                Vector3 direction = Horizontal(points[leg + 1] - points[leg]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, direction);
                float distance = Horizontal(points[leg + 1] - points[leg]).magnitude;
                int arrows = Mathf.Clamp(Mathf.CeilToInt(distance / 1.9f), 1, 9);
                for (int index = 0; index < arrows; index++)
                {
                    Vector3 center = Vector3.Lerp(points[leg], points[leg + 1], (index + 1f) / (arrows + 1f));
                    for (int flank = -1; flank <= 1; flank += 2)
                    {
                        Vector3 tip = center + side * (.77f * flank);
                        Vector3 tail = tip - direction * .42f;
                        RouteStroke(tail - side * .19f, tip, .101f, earthEdge, group);
                        RouteStroke(tail + side * .19f, tip, .101f, earthEdge, group);
                        RouteStroke(tail - side * .19f, tip, .042f, plainGuide, group, .071f);
                        RouteStroke(tail + side * .19f, tip, .042f, plainGuide, group, .071f);
                    }
                }
                group.gameObject.SetActive(false);
            }

            laydownMarks = Field.Group("放梯处 · 双端横框", Vector3.zero);
            laydownBands = new Renderer[6];
            for (int end = 0; end < 2; end++)
            {
                Vector3 at = laidRear + laidDirection * (end * ladderLength * PackedScale);
                Vector3 near = at - inward * .70f;
                Vector3 far = at + inward * .70f;
                Vector3 cap = laidDirection * (end == 0 ? .51f : -.51f);
                laydownBands[end * 3] = RouteStroke(near, far, .084f, plainGuide, laydownMarks);
                laydownBands[end * 3 + 1] = RouteStroke(near, near + cap, .075f, plainGuide, laydownMarks);
                laydownBands[end * 3 + 2] = RouteStroke(far, far + cap, .075f, plainGuide, laydownMarks);
            }
            Vector3 stake = Ground(dropCenter + inward * .83f, .04f);
            Field.Beam("放梯处旗杆", stake, stake + Vector3.up * 1.65f,
                new Vector2(.076f, .076f), Field.DarkWood, false, laydownMarks);
            Field.Beam("放梯处赭布", stake + Vector3.up * 1.45f,
                stake + Vector3.up * 1.09f + lateral * .46f, new Vector2(.24f, .049f), flag, false, laydownMarks);
            laydownMarks.gameObject.SetActive(false);

            assemblyMarks = Field.Group("立梯处 · 梯脚与操作者脚位", Vector3.zero);
            assemblyFeet = Ground(ladderFoot - inward * 1.32f - lateral * .69f, .035f);
            Vector3 left = ladderFoot - lateral * .54f;
            Vector3 right = ladderFoot + lateral * .54f;
            RouteStroke(left - inward * .36f, left + inward * .36f, .095f, readyGuide, assemblyMarks);
            RouteStroke(left + inward * .36f, right + inward * .36f, .095f, readyGuide, assemblyMarks);
            RouteStroke(right + inward * .36f, right - inward * .36f, .095f, readyGuide, assemblyMarks);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = assemblyFeet + lateral * (.14f * side);
                RouteStroke(foot - inward * .18f, foot + inward * .20f, .115f, plainGuide, assemblyMarks);
            }
            assemblyMarks.gameObject.SetActive(false);
        }

        private Renderer RouteStroke(Vector3 from, Vector3 to, float width, Material material, Transform parent, float height = .052f)
        {
            from.y = to.y = 0f;
            Vector3 a = Ground(from, height);
            Vector3 b = Ground(to, height);
            return Field.Beam("地面方向标", a, b, new Vector2(width, .033f), material, false, parent).GetComponent<Renderer>();
        }

        private void ShowLadderRoute(int leg, bool ready)
        {
            if (leg == visibleRoute && ready == visibleReady)
                return;
            visibleRoute = leg;
            visibleReady = ready;
            for (int index = 0; index < routeMarks.Length; index++)
                routeMarks[index].gameObject.SetActive(index == leg);
            laydownMarks.gameObject.SetActive(leg == 2);
            foreach (Renderer band in laydownBands)
                band.sharedMaterial = ready ? readyGuide : plainGuide;
        }

        private void PlayLaydown(float dt, Vector2 look)
        {
            Walk(dt, new CampaignInput(Vector2.zero, look));
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(beat / LaydownSeconds));
            SetLadderPose(Vector3.Lerp(laydownFrom, laidRear, t),
                Vector3.Slerp(laydownHeading, laidDirection, t), PackedScale);
            if (t >= 1f)
            {
                layingDown = false;
                ladderSolid.enabled = true;
                ShowLadderRoute(-1, false);
                assemblyMarks.gameObject.SetActive(true);
            }
        }

        private bool MarkedBayClear()
        {
            foreach (Transform guard in shields)
                if (OccupiesDropZone(guard.position) || Horizontal(guard.position - assemblyFeet).sqrMagnitude < 1.40f * 1.40f)
                    return false;
            return true;
        }

        private bool OccupiesDropZone(Vector3 position)
        {
            Vector3 offset = position - dropCenter;
            return Mathf.Abs(Vector3.Dot(offset, laidDirection)) < ladderLength * PackedScale * .5f + .46f &&
                Mathf.Abs(Vector3.Dot(offset, inward)) < .98f;
        }

        private string MarkerDirection(Vector3 point)
        {
            Vector3 direction = Horizontal(point - Feet);
            float angle = Vector3.SignedAngle(Horizontal(Eye.transform.forward), direction, Vector3.up);
            if (Mathf.Abs(angle) > 145f)
                return "身后";
            if (Mathf.Abs(angle) < 25f)
                return "前方";
            return angle > 0f ? "右侧" : "左侧";
        }
    }
}
