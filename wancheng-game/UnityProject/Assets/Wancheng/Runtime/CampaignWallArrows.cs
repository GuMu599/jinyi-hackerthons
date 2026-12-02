using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed class CampaignWallArrows : MonoBehaviour
    {
        private const int PoolSize = 28;
        private const int ArcherCount = 5;
        private static readonly float[] Offsets = { -9.4f, -5.9f, -2.4f, 2.9f, 6.9f };

        private enum Impact { Sand, Shield, Soldier }

        private sealed class Bowman
        {
            internal Transform Body, Bow, LeftShoulder, RightShoulder, LeftElbow, RightElbow;
            internal Renderer LeftHand;
            internal AudioSource Audio;
            internal float NextRelease, Kick;
            internal Vector3 WithdrawalPoint;
            internal bool Withdrawing;
        }

        private sealed class Arrow
        {
            internal Transform Body, Shaft;
            internal LineRenderer Trail, Flecks;
            internal AudioSource Audio;
            internal Vector3 Start, Goal, Previous, ImpactPoint, ImpactNormal;
            internal float Age, Flight, Arc, MarkAge;
            internal Impact Contact;
            internal bool BlockedByScenery;
            internal Action OnImpact;
        }

        private readonly RaycastHit[] rayHits = new RaycastHit[8];
        private Bowman[] bowmen;
        private Arrow[] flight;
        private Transform[] visuals;
        private Transform effectRoot;
        private Material trailMaterial;
        private AudioClip bowRelease, shieldImpact, dirtImpact;
        private float effectsGain;
        private Vector3 inward, lateral, lip, groundTarget;
        private int nockedArrow, aimIndex, launched, impacted;
        private bool ceased;

        internal Transform[] VisualActors => visuals;
        internal int Launched => launched;
        internal int Impacted => impacted;
        internal int VisibleBowmen => Array.FindAll(bowmen, bowman => bowman.Bow.gameObject.activeInHierarchy).Length;

        internal static CampaignWallArrows GetOrCreate(CampaignFieldArt field, Vector3 wallLip, Vector3 wallInward)
        {
            if (field.Root.TryGetComponent(out CampaignWallArrows existing))
                return existing;
            var created = field.Root.gameObject.AddComponent<CampaignWallArrows>();
            created.Build(field, wallLip, wallInward);
            return created;
        }

        internal void TrackGround(Vector3 point)
        {
            float depth = Mathf.Max(3.1f, Vector3.Dot(lip - point, inward));
            groundTarget = lip - inward * depth + lateral * Vector3.Dot(point - lip, lateral);
            groundTarget.y = point.y;
        }

        internal void Advance(float dt)
        {
            for (int index = 0; index < bowmen.Length; index++)
            {
                Bowman bowman = bowmen[index];
                if (bowman.Withdrawing)
                    bowman.Body.position = Vector3.MoveTowards(bowman.Body.position, bowman.WithdrawalPoint, dt * 1.55f);
                bowman.NextRelease -= dt;
                bowman.Kick = Mathf.MoveTowards(bowman.Kick, 0f, dt * 5f);
                AnimateBowman(bowman, dt);
                if (ceased || bowman.Withdrawing || bowman.NextRelease > 0f)
                    continue;
                Vector3 offset = lateral * ((index % 2 == 0 ? -1f : 1f) * (2.15f + aimIndex % 4 * .68f));
                Vector3 range = inward * ((aimIndex % 5 - 2) * .91f);
                Fire(bowman, FindGround(groundTarget + offset + range), Impact.Sand, false, null);
                bowman.NextRelease = 2.85f + (aimIndex % 6) * .22f;
            }
            foreach (Arrow arrow in flight)
                if (arrow.Body.gameObject.activeSelf)
                    AdvanceFlight(arrow, dt);
        }

        internal void AimVolley(Vector3 point, bool atShield)
        {
            if (!ceased)
                Fire(BestBowman(point), point, atShield ? Impact.Shield : Impact.Sand, true, null);
        }

        internal void ShootStoryImpact(Vector3 point, Action onImpact) =>
            Fire(BestBowman(point), point, Impact.Soldier, true, onImpact);

        internal void DivertFlank()
        {
            for (int index = 3; index < bowmen.Length; index++)
            {
                Bowman bowman = bowmen[index];
                bowman.Withdrawing = true;
                bowman.WithdrawalPoint = bowman.Body.position + lateral * (5.4f + (index - 3) * 2.5f) + inward * .17f;
            }
        }

        internal void CeaseFire() => ceased = true;

        private void Build(CampaignFieldArt field, Vector3 wallLip, Vector3 wallInward)
        {
            lip = wallLip;
            inward = Vector3.ProjectOnPlane(wallInward, Vector3.up).normalized;
            if (inward == Vector3.zero)
                inward = Vector3.forward;
            lateral = Vector3.Cross(Vector3.up, inward);
            TrackGround(lip - inward * 9f - Vector3.up * 6f);

            effectRoot = field.Group("城墙 · 守军射击与箭痕", Vector3.zero);
            Shader shader = Resources.Load<Shader>("WallArrowTrail") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            trailMaterial = new Material(shader) { name = "飞箭与盾木碎屑" };
            if (trailMaterial.HasProperty("_Color"))
                trailMaterial.color = Color.white;
            bowRelease = Resources.Load<AudioClip>("WorldAudio/bow-release");
            shieldImpact = Resources.Load<AudioClip>("WorldAudio/shield-contact");
            dirtImpact = Resources.Load<AudioClip>("WorldAudio/arrow-impact");
            effectsGain = ChapterPreferences.Load().Effects;

            bowmen = new Bowman[ArcherCount];
            for (int index = 0; index < bowmen.Length; index++)
                bowmen[index] = BuildBowman(field, index);

            flight = new Arrow[PoolSize];
            visuals = new Transform[PoolSize];
            for (int index = 0; index < flight.Length; index++)
            {
                Transform body = field.Group("守军射出的箭", Vector3.zero, effectRoot);
                Transform weapon = field.Weapon("CrossbowBolt", "木杆羽箭", body, Vector3.back * .28f, Quaternion.identity);
                if (weapon == null)
                    weapon = field.Box("木杆羽箭", Vector3.back * .31f, new Vector3(.025f, .025f, .62f), field.Wood, false, body);
                else
                    weapon.localScale = new Vector3(1.20f, 1.20f, 1.09f);
                LineRenderer trail = Line(body, 4, .018f, .006f);
                LineRenderer flecks = Line(body, 3, .035f, .007f);
                flecks.enabled = false;
                flight[index] = new Arrow { Body = body, Shaft = weapon, Trail = trail, Flecks = flecks, Audio = PointSound(body, 22f) };
                visuals[index] = body;
                body.gameObject.SetActive(false);
            }
        }

        private Bowman BuildBowman(CampaignFieldArt field, int index)
        {
            Vector3 position = lip + lateral * Offsets[index] + inward * .66f;
            var body = field.Figure("城墙守弓手 " + (index + 1), field.Root.InverseTransformPoint(position),
                Quaternion.LookRotation(inward).eulerAngles.y - field.Root.eulerAngles.y,
                index % 2 == 0 ? "#654a3c" : "#715942", 1 + index % 3, defender: true);
            var shoulders = Array.FindAll(body.Find("布衣与甲").GetComponentsInChildren<Transform>(),
                joint => joint.name == "袖肩");
            Renderer[] wear = body.GetComponent<ChapterArmyModel>()?.VisibleRenderers ?? Array.Empty<Renderer>();
            var leftHand = Array.Find(wear, renderer => renderer.name == "LeftHand");
            if (body.TryGetComponent(out ChapterFigureMotion motion))
                motion.enabled = false;

            Transform bow = field.Group("反曲木弓", Vector3.zero, body);
            if (field.Weapon("RecurveBow", "素材反曲弓", bow, Vector3.zero, Quaternion.identity) == null)
            {
                field.Beam("弓臂上端", Vector3.zero, new Vector3(0, .56f, -.21f), new Vector2(.055f,.067f), field.Wood, false, bow);
                field.Beam("弓臂下端", Vector3.zero, new Vector3(0, -.56f, -.21f), new Vector2(.055f,.067f), field.Wood, false, bow);
                field.Beam("弓弦", new Vector3(0, .56f, -.21f), new Vector3(0, -.56f, -.21f),
                    new Vector2(.014f, .014f), field.Rope, false, bow);
            }

            return new Bowman
            {
                Body = body, Bow = bow, Audio = PointSound(body, 38f), LeftHand = leftHand,
                LeftShoulder = shoulders.Length > 1 ? shoulders[1] : null,
                RightShoulder = shoulders.Length > 0 ? shoulders[0] : null,
                LeftElbow = shoulders.Length > 1 ? shoulders[1].Find("甲袖肘轴") : null,
                RightElbow = shoulders.Length > 0 ? shoulders[0].Find("甲袖肘轴") : null,
                NextRelease = .27f + index * .53f
            };
        }

        private void AnimateBowman(Bowman bowman, float dt)
        {
            Vector3 heading = bowman.Withdrawing ? bowman.WithdrawalPoint - bowman.Body.position : groundTarget - bowman.Body.position;
            Vector3 flat = Vector3.ProjectOnPlane(heading, Vector3.up);
            if (flat.sqrMagnitude > .025f)
            {
                Quaternion rotation = Quaternion.LookRotation(-flat);
                bowman.Body.rotation = Quaternion.RotateTowards(bowman.Body.rotation, rotation, 148f * dt);
            }
            float pull = ceased || bowman.Withdrawing ? 0f : Mathf.InverseLerp(.91f, .06f, bowman.NextRelease);
            float raised = Mathf.Max(pull, bowman.Kick * .78f);
            if (bowman.LeftShoulder != null)
                bowman.LeftShoulder.localRotation = Quaternion.Euler(8f + 86f * raised, -24f * raised, -9f - 21f * raised);
            if (bowman.RightShoulder != null)
                bowman.RightShoulder.localRotation = Quaternion.Euler(14f + 86f * raised, 29f * raised, 17f + 30f * pull);
            if (bowman.LeftElbow != null)
                bowman.LeftElbow.localRotation = Quaternion.Euler(-12f * raised, 0f, -10f * raised);
            if (bowman.RightElbow != null)
                bowman.RightElbow.localRotation = Quaternion.Euler(-51f * pull, 26f * pull, 21f * pull);

            Vector3 grip = bowman.LeftHand != null ? bowman.LeftHand.bounds.center :
                bowman.Body.TransformPoint(new Vector3(.28f, Mathf.Lerp(.77f, 1.45f, raised), -.27f));
            bowman.Bow.SetPositionAndRotation(grip, bowman.Body.rotation * Quaternion.Euler(-14f * raised, -90f, -24f * (1f - raised)));
        }

        private Bowman BestBowman(Vector3 point)
        {
            Bowman best = bowmen[0];
            float distance = float.PositiveInfinity;
            for (int index = 0; index < bowmen.Length; index++)
            {
                Bowman candidate = bowmen[(index + aimIndex) % bowmen.Length];
                if (candidate.Withdrawing)
                    continue;
                float score = Mathf.Abs(Vector3.Dot(candidate.Body.position - point, lateral)) + index * .5f;
                if (score < distance)
                {
                    distance = score;
                    best = candidate;
                }
            }
            return best;
        }

        private void Fire(Bowman bowman, Vector3 point, Impact contact, bool accent, Action onImpact)
        {
            int index = FindArrow();
            Arrow arrow = flight[index];
            aimIndex++;
            nockedArrow = (index + 1) % flight.Length;
            bowman.Kick = 1f;
            bowman.NextRelease = Mathf.Max(bowman.NextRelease, 2f);
            AnimateBowman(bowman, .085f);
            if (bowRelease != null)
                bowman.Audio.PlayOneShot(bowRelease, accent ? .62f : .29f);
            var grip = bowman.Bow.position;
            grip.y = Mathf.Max(grip.y, bowman.Body.position.y + 1.30f);
            arrow.Start = grip - inward * .21f;
            arrow.Goal = point;
            arrow.Previous = arrow.Start;
            arrow.Age = 0f;
            arrow.MarkAge = 0f;
            arrow.Contact = contact;
            arrow.OnImpact = onImpact;
            arrow.Flight = Mathf.Clamp(Vector3.Distance(arrow.Start, point) * .040f, .43f, accent ? .69f : .95f);
            arrow.Arc = accent ? .92f : 1.37f;
            arrow.BlockedByScenery = contact != Impact.Soldier;
            arrow.Flecks.enabled = false;
            arrow.Shaft.gameObject.SetActive(true);
            arrow.Trail.enabled = true;
            arrow.Trail.startColor = new Color(.95f, .86f, .69f, accent ? .77f : .49f);
            arrow.Trail.endColor = new Color(.95f, .86f, .69f, 0f);
            arrow.Body.SetPositionAndRotation(arrow.Start, Quaternion.LookRotation((point - arrow.Start).normalized));
            for (int sample = 0; sample < arrow.Trail.positionCount; sample++)
                arrow.Trail.SetPosition(sample, arrow.Start);
            arrow.Body.gameObject.SetActive(true);
            launched++;
        }

        private int FindArrow()
        {
            int oldestGrounded = nockedArrow;
            float mostTime = -1f;
            for (int offset = 0; offset < flight.Length; offset++)
            {
                int index = (nockedArrow + offset) % flight.Length;
                Arrow arrow = flight[index];
                if (!arrow.Body.gameObject.activeSelf)
                    return index;
                if (arrow.MarkAge > mostTime && arrow.OnImpact == null)
                {
                    oldestGrounded = index;
                    mostTime = arrow.MarkAge;
                }
            }
            return oldestGrounded;
        }

        private void AdvanceFlight(Arrow arrow, float dt)
        {
            arrow.Age += dt;
            if (arrow.MarkAge > 0f)
            {
                arrow.MarkAge += dt;
                DrawContact(arrow);
                if (arrow.MarkAge >= (arrow.Contact == Impact.Soldier ? .32f : arrow.Contact == Impact.Shield ? .57f : 1.54f))
                    arrow.Body.gameObject.SetActive(false);
                return;
            }

            float progress = Mathf.Clamp01(arrow.Age / arrow.Flight);
            Vector3 point = ArcPoint(arrow, progress);
            Vector3 direction = (arrow.Goal - arrow.Start + Vector3.up * (4f * arrow.Arc * (1f - progress * 2f))).normalized;
            if (arrow.BlockedByScenery && progress > .22f && TryObstacle(arrow.Previous, point, out RaycastHit hit))
            {
                if (arrow.Contact == Impact.Shield && Vector3.Distance(hit.point, arrow.Goal) > .23f)
                    arrow.Contact = Impact.Sand;
                arrow.Body.SetPositionAndRotation(hit.point, Quaternion.LookRotation(direction));
                Land(arrow, hit.point, hit.normal);
                return;
            }

            arrow.Body.SetPositionAndRotation(point, Quaternion.LookRotation(direction));
            for (int sample = 0; sample < arrow.Trail.positionCount; sample++)
                arrow.Trail.SetPosition(sample, ArcPoint(arrow, Mathf.Max(0f, progress - .052f * sample)));
            arrow.Previous = point;
            if (progress >= 1f)
                Land(arrow, point, arrow.Contact == Impact.Shield ? -direction : Vector3.up);
        }

        private static Vector3 ArcPoint(Arrow arrow, float t) =>
            Vector3.Lerp(arrow.Start, arrow.Goal, t) + Vector3.up * (4f * arrow.Arc * t * (1f - t));

        private void Land(Arrow arrow, Vector3 point, Vector3 normal)
        {
            arrow.MarkAge = .001f;
            arrow.ImpactPoint = point;
            arrow.ImpactNormal = normal;
            arrow.Trail.enabled = false;
            if (arrow.Contact == Impact.Soldier)
                arrow.Shaft.gameObject.SetActive(false);
            var material = arrow.Contact == Impact.Shield ? shieldImpact : dirtImpact;
            if (material != null)
                arrow.Audio.PlayOneShot(material, arrow.Contact == Impact.Shield ? .58f : arrow.Contact == Impact.Soldier ? .87f : .31f);

            DrawContact(arrow);
            Action callback = arrow.OnImpact;
            arrow.OnImpact = null;
            impacted++;
            callback?.Invoke();
        }

        private static void DrawContact(Arrow arrow)
        {
            float duration = arrow.Contact == Impact.Shield ? .29f : .36f;
            float remaining = 1f - Mathf.Clamp01(arrow.MarkAge / duration);
            arrow.Flecks.enabled = remaining > 0f;
            if (!arrow.Flecks.enabled)
                return;
            Color flash = arrow.Contact == Impact.Shield ? new Color(.96f, .73f, .44f, remaining) :
                new Color(.55f, .43f, .32f, remaining * .78f);
            Vector3 bias = Vector3.Cross(arrow.ImpactNormal, arrow.Body.right) * (.14f + .18f * arrow.MarkAge);
            Vector3 lift = arrow.ImpactNormal * (.04f + .56f * arrow.MarkAge);
            arrow.Flecks.startColor = flash;
            arrow.Flecks.endColor = new Color(flash.r, flash.g, flash.b, 0f);
            arrow.Flecks.SetPosition(0, arrow.ImpactPoint + lift + bias);
            arrow.Flecks.SetPosition(1, arrow.ImpactPoint + lift * .20f);
            arrow.Flecks.SetPosition(2, arrow.ImpactPoint + lift * .80f - bias);
        }

        private Vector3 FindGround(Vector3 point)
        {
            Vector3 from = new Vector3(point.x, Mathf.Max(lip.y + .35f, point.y + 2f), point.z);
            if (TryObstacle(from, from - Vector3.up * 20f, out RaycastHit hit))
                return hit.point + Vector3.up * .035f;
            return point;
        }

        private bool TryObstacle(Vector3 start, Vector3 end, out RaycastHit closest)
        {
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            int count = Physics.RaycastNonAlloc(start, delta.normalized, rayHits, distance, ~(1 << 2), QueryTriggerInteraction.Ignore);
            closest = default;
            float depth = float.PositiveInfinity;
            for (int index = 0; index < count; index++)
            {
                RaycastHit hit = rayHits[index];
                if (hit.collider is CharacterController || hit.distance >= depth)
                    continue;
                closest = hit;
                depth = hit.distance;
            }
            return depth < float.PositiveInfinity;
        }

        private LineRenderer Line(Transform parent, int points, float startWidth, float endWidth)
        {
            var line = new GameObject("箭迹").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = true;
            line.positionCount = points;
            line.sharedMaterial = trailMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            return line;
        }

        private AudioSource PointSound(Transform parent, float maxDistance)
        {
            var source = parent.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.7f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = effectsGain;
            return source;
        }

        private void OnDestroy()
        {
            if (trailMaterial != null)
                Destroy(trailMaterial);
        }
    }
}
