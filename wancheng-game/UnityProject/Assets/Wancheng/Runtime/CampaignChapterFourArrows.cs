using System;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private CampaignWallArrows wallArrows;
        private float incomingTime, nextVolleyArrow;
        private int volleyArrow;

        private void BuildArrowVolley()
        {
            wallArrows = CampaignWallArrows.GetOrCreate(Field, ladderTop, inward);
            arrows = wallArrows.VisualActors;
            balanceStone = Field.Box("由墙头滚落的石块", Vector3.zero, new Vector3(.36f, .26f, .29f), Field.Stone);
            balanceStone.gameObject.SetActive(false);
        }

        private void TickWallArrows(float dt)
        {
            wallArrows.TrackGround(Feet);
            wallArrows.Advance(dt);
            volleyClock = Mathf.Max(0f, volleyClock - dt);
            incomingTime = Mathf.Max(0f, incomingTime - dt);
            underFire = incomingTime > 0f;
            if (!underFire || volleyArrow >= 6)
                return;

            nextVolleyArrow -= dt;
            if (nextVolleyArrow <= 0f)
                ShootVolleyArrow();
        }

        private void ShootVolleyArrow()
        {
            int index = volleyArrow++;
            if (index < 3)
            {
                Transform shield = shieldPanels[index];
                Vector3 face = shield.position + Vector3.up * (.82f * (1.34f - shield.localPosition.y)) + inward * .085f;
                wallArrows.AimVolley(face, true);
            }
            else
            {
                float side = index % 2 == 0 ? 1f : -1f;
                Vector3 ground = Feet + currentCarryDirection * (2.35f + (index - 3) * .88f) + lateral * side * (.91f + index * .13f);
                wallArrows.AimVolley(Ground(ground, .03f), false);
            }
            nextVolleyArrow = .105f + index * .018f;
        }

        private void UpdateArrows(float dt, float trip)
        {
            if (trip > .08f)
                dangerClock += dt;
            if (dangerClock > .30f && volleyClock <= 0f)
            {
                incomingTime = 1.33f;
                underFire = true;
                volleyClock = carrySignals >= 4 ? 4.58f : 4.02f;
                volleyArrow = 0;
                ShootVolleyArrow();
            }

            for (int index = 0; index < shields.Length; index++)
            {
                Vector3 route = Vector3.Lerp(shieldReady[index], opening + inward * .40f + lateral * (index - 1) * .91f,
                    Mathf.Clamp01(trip * 1.33f));
                if (carrySignals >= 4)
                    route = Vector3.Lerp(route, ladderFoot - inward * (3.6f + .39f * index) + lateral * (2.9f + index * .63f),
                        Mathf.InverseLerp(.64f, .88f, trip));
                if (!underFire)
                    shields[index].position = Vector3.MoveTowards(shields[index].position, Ground(route, .045f), dt * 2.1f);
                shieldPanels[index].localPosition = Vector3.Lerp(shieldPanels[index].localPosition,
                    new Vector3(-.31f, underFire ? 1.34f : .97f, -.34f), Mathf.Clamp01(dt * 7f));
                shieldPanels[index].localRotation = Quaternion.Euler(underFire ? -29f : -6f, 0f, 4f);
            }
            if (carrySignals >= 1)
                flankFlag.position = Vector3.MoveTowards(flankFlag.position, signalStart - lateral * 12f + inward * 1.78f, dt * 1.28f);
            if (carrySignals >= 4)
                leadingFlag.position = Vector3.MoveTowards(leadingFlag.position,
                    Ground(ladderFoot + lateral * 2.23f - inward * .48f, .045f), dt * 1.68f);
        }

        private void StopArrows()
        {
            underFire = false;
            incomingTime = 0f;
        }

        private void LaunchWoundedArrow(Vector3 hitPoint, Action onImpact) => wallArrows.ShootStoryImpact(hitPoint, onImpact);
    }
}
