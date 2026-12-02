using System;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFive
    {
        private void BuildWallStage()
        {
            var handoff = Incoming;
            lip = handoff != null ? handoff.LadderTop : new Vector3(ChapterArtBuilder.GateCenterX + 17.12f, 6.43f, ChapterArtBuilder.WallFrontZ - 1.67f);
            foot = handoff != null ? handoff.LadderFoot : new Vector3(lip.x, .06f, lip.z - 2.04f);
            Vector3 towardWall = handoff != null && handoff.WallInward.sqrMagnitude > .01f ? handoff.WallInward : lip - foot;
            inward = Vector3.ProjectOnPlane(towardWall, Vector3.up).normalized;
            if (inward.sqrMagnitude < .01f)
                inward = Vector3.forward;
            right = Vector3.Cross(Vector3.up, inward);
            stage = Field.Group("先登 · 眼前的墙段", Vector3.zero);
            stage.SetPositionAndRotation(lip, Quaternion.LookRotation(inward));
            ladder = handoff != null && handoff.Ladder != null ? handoff.Ladder.transform : BuildStandaloneLadder();
            rungGap = Mathf.Clamp(1.58f / Vector3.Distance(foot, lip), .205f, .28f);
            wallArrows = CampaignWallArrows.GetOrCreate(Field, lip, inward);

            // The city wall's collision mesh remains intact. This thin, hidden surface closes
            // small irregularities in the sculpted stone at the crenel where everyone lands.
            Transform topDeck = Field.Box("墙面可站立区", new Vector3(0f, -.035f, 1.38f),
                new Vector3(10.45f, .07f, 2.80f), Field.Stone, true, stage);
            topDeck.GetComponent<Renderer>().enabled = false;
            LowerBoundaryCollision();
            ConfigurePaths();
            Physics.SyncTransforms();

            ding = Actor("丁进", foot, inward, "#536478", 3);
            ding.gameObject.SetActive(false);
            xu = handoff?.Companion != null ? handoff.Companion : Actor("徐直", foot + right * .85f, inward, "#506c65", 1);
            firstClimbers = handoff?.FrontClimbers != null && handoff.FrontClimbers.Length == 2 &&
                Array.TrueForAll(handoff.FrontClimbers, soldier => soldier != null)
                ? handoff.FrontClimbers
                : new[]
                {
                    Actor("前队士兵", OnLadder(.56f), inward, "#455e71", 3),
                    Actor("前队士兵", OnLadder(.32f), inward, "#535a58", 4)
                };
            for (int i = 0; i < firstClimbers.Length; i++)
                frontHeight[i] = Mathf.InverseLerp(foot.y, lip.y, firstClimbers[i].position.y);
            fallingSoldier = Actor("滑落的前队士兵", OnWall(-.9f, -.15f), inward, "#46574c", 4);
            fallingSoldier.gameObject.SetActive(false);

            leftShield = Actor("左侧盾兵", GroundPoint(lip - right * 4.42f - inward * 2.3f), inward, "#3e5864", 3, shield: true);
            Actor("跟在盾后的同袍", GroundPoint(lip - right * 4.65f - inward * 3.7f), inward, "#435356", 4);
            rightDefender = Actor("邻段守军", OnWall(4.12f, .55f), -inward, "#765448", 2, defender: true);
            Actor("邻段守军", OnWall(3.6f, 1.18f), -inward, "#755144", 3, defender: true);
            oneStone = Field.Box("滑落的碎石", new Vector3(-3.5f, .48f, -.28f),
                new Vector3(.30f, .19f, .23f), Field.Stone, parent: stage);
            oneStone.gameObject.SetActive(false);

            defenderStart = OnWall(.84f, 2.00f);
            defenderApproach = OnWall(2.55f, 2.31f);
            wallDefender = Actor("梯口守军", defenderApproach, -inward, "#804e3b", 3, defender: true);
            wallDefenderArm = wallDefender.Find("布衣与甲/袖肩") ?? wallDefender;
            if (Field.Weapon("Sword", "守军短兵", wallDefenderArm, new Vector3(-.02f, -.24f, -.061f), Quaternion.Euler(83f, 4f, 15f)) == null)
                Field.Beam("守军短兵", new Vector3(-.02f, -.23f, -.06f), new Vector3(-.02f, -.46f, -.71f),
                    new Vector2(.049f, .021f), Field.Iron, parent: wallDefenderArm);
            wallDefender.gameObject.SetActive(false);
            wallAllied = Actor("带队兵", OnWall(-2.6f, 1.36f), right, "#3c494f", 2, shield: true);
            wallAllied.gameObject.SetActive(false);
            wallGuard = Actor("逼住前队的守军", OnWall(-3.6f, 2.38f), right, "#6f4d44", 3, defender: true);
            wallGuard.gameObject.SetActive(false);
            followingTroops = new[]
            {
                Actor("登墙后继", OnLadder(.72f), inward, "#415968", 3),
                Actor("登墙后继", OnLadder(.58f), inward, "#59645b", 4)
            };
            foreach (Transform troop in followingTroops)
                troop.gameObject.SetActive(false);

            DressInside();
            BuildPullHands();
            BuildReliefStage();

            relay = Field.Group("墙段 · 方向音效", Vector3.zero).gameObject.AddComponent<AudioSource>();
            relay.playOnAwake = false;
            relay.spatialBlend = 1f;
            relay.rolloffMode = AudioRolloffMode.Linear;
            relay.minDistance = 3.5f;
            relay.maxDistance = 31f;
            relay.volume = ChapterPreferences.Load().Effects;
        }

        private void ConfigurePaths()
        {
            exteriorBounds = PlanarBounds(foot - right * 5f - inward * 5.2f, foot + right * 5f - inward * .05f,
                foot + right * 5f - inward * 5.2f, foot - right * 5f - inward * .05f);
            wallBounds = PlanarBounds(OnWall(-4.65f, .40f), OnWall(4.65f, .40f), OnWall(-4.65f, 2.57f), OnWall(4.65f, 2.57f));

            // Trim the approach volume to the same terrace even when the first scene is rebased.
            foreach (Vector3 edge in new[] { new Vector3(-5.18f, .60f, 1.40f), new Vector3(5.18f, .60f, 1.40f) })
            {
                Transform stop = Field.Box("墙段范围侧边", edge, new Vector3(.11f, 1.2f, 3.05f), Field.Stone, true, stage);
                stop.GetComponent<Renderer>().enabled = false;
            }
            Transform innerStop = Field.Box("墙段范围内沿", new Vector3(0, .57f, 2.91f),
                new Vector3(10.5f, 1.14f, .13f), Field.Stone, true, stage);
            innerStop.GetComponent<Renderer>().enabled = false;
        }

        private static Rect PlanarBounds(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            float Min(float aa, float bb, float cc, float dd) => Mathf.Min(Mathf.Min(aa, bb), Mathf.Min(cc, dd));
            float Max(float aa, float bb, float cc, float dd) => Mathf.Max(Mathf.Max(aa, bb), Mathf.Max(cc, dd));
            return Rect.MinMaxRect(Min(a.x, b.x, c.x, d.x), Min(a.z, b.z, c.z, d.z),
                Max(a.x, b.x, c.x, d.x), Max(a.z, b.z, c.z, d.z));
        }

        private void LowerBoundaryCollision()
        {
            // The original invisible ground navigation limiter reaches the top of this deck.
            // It still blocks approach below the wall; real stone remains the climbed surface.
            foreach (BoxCollider boundary in FindObjectsOfType<BoxCollider>())
            {
                if (boundary.name != "皖城城墙边界")
                    continue;
                Vector3 center = boundary.transform.TransformPoint(boundary.center);
                Vector3 size = boundary.size;
                float currentTop = center.y + size.y * boundary.transform.lossyScale.y * .5f;
                float trim = Mathf.Max(0f, currentTop - (lip.y - .17f)) / boundary.transform.lossyScale.y;
                boundary.center -= Vector3.up * trim * .5f;
                size.y -= trim;
                boundary.size = size;
            }
        }

        private Transform BuildStandaloneLadder()
        {
            Transform own = Field.Group("架稳的木梯", Vector3.zero, stage);
            Vector3 bottom = stage.InverseTransformPoint(foot);
            Vector3 top = stage.InverseTransformPoint(lip + Vector3.up * .08f);
            for (int side = -1; side <= 1; side += 2)
                Field.Beam("木梯边梁", bottom + Vector3.right * side * .42f, top + Vector3.right * side * .42f,
                    new Vector2(.088f, .083f), Field.DarkWood, parent: own);
            const int rungs = 18;
            for (int index = 0; index <= rungs; index++)
            {
                Vector3 at = Vector3.Lerp(bottom, top, index / (float)rungs);
                Field.Beam("木梯横档", at - Vector3.right * .45f, at + Vector3.right * .45f,
                    new Vector2(.092f, .061f), Field.Wood, parent: own);
            }
            return own;
        }

        private void DressInside()
        {
            Material plaster = Field.Tint("#6a6457", .09f);
            Material darkRoof = Field.Tint("#4d5050", .10f);
            for (int bay = 0; bay < 6; bay++)
            {
                float x = -16f + 6.1f * bay;
                float depth = 13.5f + (bay % 2) * 3.2f;
                float height = 2.3f + (bay % 3) * .31f;
                Transform house = Field.Group("城内 · 夯土屋与瓦脊", new Vector3(x, -lip.y, depth), stage);
                Field.Box("民居夯土", new Vector3(0f, height * .5f, 0f), new Vector3(4.6f, height, 3.55f), plaster, parent: house);
                Field.Box("木门", new Vector3(.48f, .8f, -1.784f), new Vector3(.69f, 1.6f, .10f), Field.DarkWood, parent: house);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform pitch = Field.Box("斜铺瓦", new Vector3(0f, height + .55f, side * 1.03f),
                        new Vector3(5.2f, .19f, 2.58f), darkRoof, parent: house);
                    pitch.localRotation = Quaternion.Euler(side * 25f, 0f, 0f);
                }
                Field.Beam("屋脊", new Vector3(-2.68f, height + 1.07f, 0), new Vector3(2.68f, height + 1.07f, 0),
                    new Vector2(.15f, .17f), darkRoof, parent: house);
            }

            for (int index = -1; index <= 1; index++)
            {
                Transform crate = Field.Group("墙内侧 · 守军备物", new Vector3(-3.45f + index * .53f, .14f, 2.55f), stage);
                Field.Box("备物木箱", Vector3.zero, new Vector3(.48f, .35f, .34f), Field.Wood, parent: crate);
                Field.Box("木箱扣带", Vector3.up * .16f, new Vector3(.49f, .024f, .063f), Field.Iron, parent: crate);
            }
        }

        private void BuildPullHands()
        {
            handCloseUp = Field.Group("墙沿 · 两人交握的手", Vector3.zero, stage);
            Material skin = Field.Tint("#a57a5c", .20f);
            Material own = Field.Tint("#3f5665", .13f);
            Material companion = Field.Tint("#596a5e", .11f);
            sleeve = Field.Group("丁进 · 提拉的手臂", Vector3.zero, handCloseUp);
            RoundedSegment(sleeve, "丁进 · 甲袖", new Vector3(.47f, -.21f, .37f), new Vector3(.071f, .007f, .048f), .111f, own);
            RoundedSegment(sleeve, "丁进 · 袖口", new Vector3(.106f, .040f, .096f), new Vector3(.072f, .008f, .060f), .121f, Field.DarkWood);
            RoundedSegment(sleeve, "丁进 · 指掌", new Vector3(.072f, .008f, .060f), new Vector3(-.011f, -.029f, -.021f), .070f, skin);
            RoundedSegment(handCloseUp, "徐直 · 甲袖", new Vector3(-.195f, -.31f, -.17f), new Vector3(-.025f, -.065f, -.040f), .106f, companion);
            RoundedSegment(handCloseUp, "徐直 · 上伸的手", new Vector3(-.053f, -.098f, -.051f), new Vector3(.024f, -.009f, -.008f), .068f, skin);
            for (int finger = 0; finger < 4; finger++)
                RoundedSegment(sleeve, "丁进 · 扣住的手指", new Vector3(.035f - finger * .014f, -.004f, .031f),
                    new Vector3(.013f - finger * .014f, -.067f, -.011f), .023f, skin);
            handCloseUp.gameObject.SetActive(false);

            carryHands = Field.Group("丁进 · 托起伤兵双腿", Vector3.zero, stage);
            for (int side = -1; side <= 1; side += 2)
            {
                RoundedSegment(carryHands, "丁进 · 托起伤兵的袖", new Vector3(side * .23f, .25f, -.41f),
                    new Vector3(side * .115f, -.045f, -.05f), .092f, own);
                RoundedSegment(carryHands, "丁进 · 托住脚踝的手", new Vector3(side * .114f, -.05f, -.055f),
                    new Vector3(side * .113f, -.045f, .075f), .062f, skin);
            }
            carryHands.gameObject.SetActive(false);
        }

        private static void RoundedSegment(Transform parent, string name, Vector3 a, Vector3 b, float width, Material surface)
        {
            GameObject model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            model.name = name;
            model.GetComponent<Collider>().enabled = false;
            model.GetComponent<Renderer>().sharedMaterial = surface;
            Transform piece = model.transform;
            piece.SetParent(parent, false);
            piece.localPosition = (a + b) * .5f;
            piece.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            piece.localScale = new Vector3(width, (b - a).magnitude * .5f + width * .18f, width);
        }

        private void BuildReliefStage()
        {
            Vector3 arrival = lip - inward * 8.5f + right * 2.55f;
            reliefArrival = GroundPoint(arrival);
            reliefDrop = GroundPoint(arrival - inward * 6.7f + right * 3.3f);
            aftermathBounds = PlanarBounds(arrival - inward * 11.9f + right * 9f, arrival + inward * 1.6f - right * 5.5f,
                arrival - inward * 11.9f - right * 5.5f, arrival + inward * 1.6f + right * 9f);
            injured = Actor("待抬的伤兵", GroundPoint(arrival - inward * 1.95f + right * .75f) + Vector3.up * .19f,
                -right, "#4c5860", 4);
            injured.rotation = Quaternion.LookRotation(Vector3.down, -inward);
            injured.gameObject.SetActive(false);
            receiver = Actor("接应兵", reliefDrop - inward * .55f + right * .83f, inward, "#4e5e4f", 3);
            receiver.gameObject.SetActive(false);
            nearbyTroop = Actor("同行士兵", GroundPoint(arrival - inward * 2.6f - right * 3.6f), -inward, "#55605c", 2);
            nearbyTroop.gameObject.SetActive(false);

            captiveGroup = Field.Group("战后 · 被集中看管的城中男女", Vector3.zero, stage);
            Vector3 group = arrival - inward * 4.1f - right * 2.9f;
            Transform woman = Civilian("妇人", GroundPoint(group), -inward, "#7f6d59", 5, 1f);
            if (woman.TryGetComponent(out ChapterFigureMotion protection))
                protection.enabled = false;
            Transform shoulder = woman.Find("布衣与甲/袖肩");
            if (shoulder != null)
                shoulder.localRotation = Quaternion.Euler(43f, -27f, 29f);
            Civilian("孩子", GroundPoint(group + right * .42f + inward * .22f), -inward, "#8a7a5c", 6, .63f);
            Civilian("城中男子", GroundPoint(group - right * .74f - inward * .80f), -inward, "#756b56", 4, .97f);
            Civilian("城中妇人", GroundPoint(group + right * .32f - inward * 1.01f), -inward, "#6f5a54", 5, .94f);
            Transform watching = Actor("看管的兵卒", GroundPoint(group - right * .97f + inward * .63f), -inward, "#475c64", 2);
            watching.SetParent(captiveGroup, true);
            captiveGroup.gameObject.SetActive(false);
        }

        private Transform Civilian(string name, Vector3 position, Vector3 forward, string coat, int identity, float height)
        {
            Transform person = Field.Civilian(name, Field.Root.InverseTransformPoint(position), 0, coat, identity, height);
            Face(person, position, forward);
            person.SetParent(captiveGroup, true);
            return person;
        }

        private void WallSkirmish()
        {
            float phase = Mathf.Repeat(elapsed * .57f, 1f);
            Vector3 ally = OnWall(-2.56f - Mathf.Sin(phase * Mathf.PI * 2f) * .12f, 1.35f);
            Vector3 defender = OnWall(-3.64f + Mathf.Sin(phase * Mathf.PI * 2f) * .16f, 2.02f);
            Face(wallAllied, ally, defender - ally);
            Face(wallGuard, defender, ally - defender);
            ChapterFigureMotion.Imported(wallAllied, "Sword_Idle", phase, .66f);
            ChapterFigureMotion.Imported(wallGuard, "Sword_Attack", phase, .65f);
        }

        private void ActivateWallDefence()
        {
            xu.gameObject.SetActive(true);
            PoseClimber(xu, OnLadder(.87f), 41f);
            wallAllied.gameObject.SetActive(true);
            wallGuard.gameObject.SetActive(true);
            wallDefender.gameObject.SetActive(true);
            Face(wallDefender, defenderApproach, Feet - defenderApproach);
        }

        private float firstClimbEvent = -1f, secondClimbEvent = -1f;

        private void UpdateClimbDetails()
        {
            if (lowerCue)
            {
                if (firstClimbEvent < 0f)
                    firstClimbEvent = elapsed;
                float time = elapsed - firstClimbEvent;
                oneStone.gameObject.SetActive(time < .76f);
                oneStone.position = OnWall(-3.5f, -.28f - time * 2.1f, .42f - time * time * 10.1f);
                oneStone.Rotate(210f * Time.deltaTime, 90f * Time.deltaTime, 59f * Time.deltaTime);
                ChapterFigureMotion.Imported(leftShield, "Hit_Chest", .15f + Mathf.Clamp01(time) * .45f, Mathf.Clamp01(1.25f - time));
            }
            if (middleCue)
            {
                if (secondClimbEvent < 0f)
                    secondClimbEvent = elapsed;
                float time = elapsed - secondClimbEvent;
                float displacement = Mathf.SmoothStep(0f, 1f, time / 1.35f);
                Vector3 move = OnWall(Mathf.Lerp(4.12f, 6.6f, displacement), .85f);
                Face(rightDefender, move, right);
                fallingSoldier.gameObject.SetActive(time < 3.2f);
                float airborne = Mathf.Min(time, .98f);
                Vector3 falling = OnWall(.80f + airborne * .91f, -.46f - airborne * 1.28f,
                    .13f - airborne * airborne * 6.32f);
                Vector3 ground = GroundPoint(falling);
                falling.y = Mathf.Max(falling.y, ground.y + .20f);
                if (time >= .98f)
                    falling.y = ground.y + .20f;
                fallingSoldier.SetPositionAndRotation(falling,
                    Quaternion.AngleAxis(-Mathf.Min(90f, time * 101f), right) * Quaternion.LookRotation(inward));
            }
        }

        private void PositionalCue(Vector3 where, string cue, float volume)
        {
            AudioClip clip = Resources.Load<AudioClip>("WorldAudio/" + cue);
            if (clip == null)
                return;
            relay.Stop();
            relay.transform.position = where;
            relay.PlayOneShot(clip, volume);
        }

        private Transform Actor(string name, Vector3 worldPoint, Vector3 forward, string color, int identity, bool shield = false, bool defender = false)
        {
            Transform actor = Field.Figure(name, Field.Root.InverseTransformPoint(worldPoint), 0f, color, identity, shield, defender);
            Face(actor, worldPoint, forward);
            return actor;
        }

        private static void Face(Transform actor, Vector3 position, Vector3 direction)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            actor.position = position;
            if (horizontal.sqrMagnitude > .001f)
                actor.rotation = Quaternion.LookRotation(-horizontal);
        }

        private void StandClimber(Transform actor, Vector3 position)
        {
            Face(actor, position, inward);
            if (actor.TryGetComponent(out ChapterFigureMotion motion) && !motion.enabled)
                motion.enabled = true;
        }

        private Vector3 CrossingPoint(float progress, float destinationSide, float destinationDepth)
        {
            if (progress < .34f)
                return OnWall(0f, Mathf.Lerp(-.22f, -.35f, progress / .34f), Mathf.SmoothStep(0f, .46f, progress / .34f));
            if (progress < .67f)
                return OnWall(0f, Mathf.SmoothStep(-.35f, .75f, Mathf.InverseLerp(.34f, .67f, progress)), .46f);
            float settle = Mathf.InverseLerp(.67f, 1f, progress);
            return OnWall(Mathf.SmoothStep(0f, destinationSide, settle),
                Mathf.SmoothStep(.75f, destinationDepth, settle), Mathf.SmoothStep(.46f, 0f, settle));
        }

        private Vector3 PullGrip(float amount)
        {
            if (amount < .41f)
                return OnWall(pullSide * Mathf.SmoothStep(.24f, .42f, amount / .41f), -.16f,
                    Mathf.SmoothStep(.76f, 1.28f, amount / .41f));
            float inwardAmount = Mathf.InverseLerp(.41f, 1f, amount);
            float pastChest = Mathf.InverseLerp(.77f, 1f, amount);
            return OnWall(Mathf.SmoothStep(.44f * pullSide, -.41f, pastChest),
                Mathf.SmoothStep(-.16f, .75f, inwardAmount), Mathf.SmoothStep(1.28f, 1.15f, inwardAmount));
        }

        private void PlaceCrossingClimber(Transform actor, float progress, float destinationSide, float destinationDepth)
        {
            Vector3 at = CrossingPoint(progress, destinationSide, destinationDepth);
            if (progress >= 1f)
            {
                StandClimber(actor, at);
                return;
            }
            PoseClimber(actor, at, 46f + progress * 3f, climbingRungs: false);
        }

        private void PoseClimber(Transform actor, Vector3 at, float cadence, bool climbingRungs = true)
        {
            Face(actor, climbingRungs ? at - inward * .22f : at, inward);
            if (actor.TryGetComponent(out ChapterFigureMotion motion))
                motion.enabled = false;
            if (actor.Find("布衣与甲") is not Transform torso)
                return;

            float wave = Mathf.Sin(cadence);
            int side = 1;
            foreach (Transform upperArm in torso)
            {
                if (upperArm.name != "袖肩")
                    continue;
                upperArm.localRotation = Quaternion.Euler(127f + wave * side * 32f, side * 7f, side * 11f);
                Transform forearm = upperArm.Find("甲袖肘轴");
                if (forearm != null)
                    forearm.localRotation = Quaternion.Euler(-37f - wave * side * 17f, 0f, 0f);
                side = -side;
            }
            side = 1;
            foreach (Transform thigh in actor)
            {
                if (thigh.name != "大腿")
                    continue;
                thigh.localRotation = Quaternion.Euler(13f + wave * side * 27f, 0f, side * 4f);
                Transform shin = thigh.Find("小腿");
                if (shin != null)
                    shin.localRotation = Quaternion.Euler(-14f + wave * side * 16f, 0f, 0f);
                side = -side;
            }
        }

        private static Vector3 GroundPoint(Vector3 point)
        {
            Vector3 start = new Vector3(point.x, 2.5f, point.z);
            if (Physics.Raycast(start, Vector3.down, out RaycastHit ground, 7f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                return ground.point + Vector3.up * .034f;
            return new Vector3(point.x, .035f, point.z);
        }
    }
}
