using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed class ChapterBattlefieldEngagements : MonoBehaviour
    {
        internal readonly struct Station
        {
            internal readonly Vector3 Center;
            internal readonly float Angle;

            internal Station(Vector3 center, float angle)
            {
                Center = center;
                Angle = angle;
            }
        }

        private enum Joint { Body, RightArm, RightHand, LeftArm, LeftHand, RightLeg, LeftLeg }

        private readonly struct Part
        {
            internal readonly Mesh Mesh;
            internal readonly Matrix4x4 Local;
            internal readonly Joint Motion;

            internal Part(Mesh mesh, Matrix4x4 local, Joint motion)
            {
                Mesh = mesh;
                Local = local;
                Motion = motion;
            }
        }

        private readonly struct Pose
        {
            private readonly Matrix4x4 body, rightArm, rightHand, leftArm, leftHand, rightLeg, leftLeg;

            internal Pose(Matrix4x4 body, Matrix4x4 rightArm, Matrix4x4 rightHand, Matrix4x4 leftArm,
                Matrix4x4 leftHand, Matrix4x4 rightLeg, Matrix4x4 leftLeg)
            {
                this.body = body;
                this.rightArm = rightArm;
                this.rightHand = rightHand;
                this.leftArm = leftArm;
                this.leftHand = leftHand;
                this.rightLeg = rightLeg;
                this.leftLeg = leftLeg;
            }

            internal Matrix4x4 Sample(Joint motion)
            {
                return motion switch
                {
                    Joint.RightArm => rightArm,
                    Joint.RightHand => rightHand,
                    Joint.LeftArm => leftArm,
                    Joint.LeftHand => leftHand,
                    Joint.RightLeg => rightLeg,
                    Joint.LeftLeg => leftLeg,
                    _ => body,
                };
            }
        }

        private sealed class FighterView
        {
            private readonly GameObject root;
            private readonly (Part source, Transform target)[] pieces;

            internal FighterView(Transform parent, string title, List<Part> bodyParts, Material body,
                List<Part> gearParts, Material gear)
            {
                root = new GameObject(title);
                root.transform.SetParent(parent, false);
                pieces = new (Part, Transform)[bodyParts.Count + gearParts.Count];
                int next = 0;
                foreach (Part part in bodyParts)
                    pieces[next++] = (part, MakePart(part.Mesh, body));
                foreach (Part part in gearParts)
                    pieces[next++] = (part, MakePart(part.Mesh, gear));
                Show(false);
            }

            private Transform MakePart(Mesh mesh, Material material)
            {
                var item = new GameObject(mesh.name);
                item.transform.SetParent(root.transform, false);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                var materials = new Material[mesh.subMeshCount];
                for (int index = 0; index < materials.Length; index++)
                    materials[index] = material;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return item.transform;
            }

            internal void Show(bool shown)
            {
                if (root.activeSelf != shown)
                    root.SetActive(shown);
            }

            internal void Apply(Pose pose)
            {
                Show(true);
                foreach (var piece in pieces)
                {
                    Matrix4x4 frame = pose.Sample(piece.source.Motion) * piece.source.Local;
                    piece.target.SetPositionAndRotation(frame.GetColumn(3), frame.rotation);
                    piece.target.localScale = frame.lossyScale;
                }
            }
        }

        private const int PairsPerStation = 2;
        private const float PhraseLength = 5.6f;
        private readonly List<Part> infantry = new List<Part>(14);
        private readonly List<Part> equipment = new List<Part>(12);
        private Station[] stations;
        private FighterView[] allies, defenders;
        private Material alliedArmor, defenderArmor, gearMaterial;
        private AudioClip clash;
        private AudioSource[] clashSites;
        private float lastSoundTime;
        private Vector3 rightGrip = new Vector3(-.23f, 1.0f, .12f);
        private Vector3 leftGrip = new Vector3(.39f, 1.09f, .22f);

        internal void Configure(Station[] positions)
        {
            stations = positions;
        }

        private void Start()
        {
            var shader = Shader.Find("Standard");
            var model = Resources.Load<GameObject>("ArmySoldiers/LineInfantry");
            var blue = Resources.Load<Texture2D>("ArmySoldiers/FriendlyAtlas");
            var red = Resources.Load<Texture2D>("ArmySoldiers/HostileAtlas");
            if (stations == null || stations.Length == 0 || shader == null || model == null ||
                blue == null || red == null)
            {
                enabled = false;
                return;
            }

            alliedArmor = InstancedMaterial(shader, blue, "战场远影 · 我军", new Color(.87f, .90f, .88f));
            defenderArmor = InstancedMaterial(shader, red, "战场远影 · 守军", new Color(.98f, .92f, .84f));
            var atlas = Resources.Load<Texture2D>("ArmySoldiers/Weapons/WeaponAtlas");
            gearMaterial = InstancedMaterial(shader, atlas, "战场远影 · 短兵和盾", new Color(.78f, .74f, .67f));

            Matrix4x4 modelSpace = model.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.name == "Crest")
                    continue;
                Matrix4x4 local = modelSpace * filter.transform.localToWorldMatrix;
                if (filter.name == "RightHand")
                    rightGrip = local.MultiplyPoint3x4(filter.sharedMesh.bounds.center);
                if (filter.name == "LeftHand")
                    leftGrip = local.MultiplyPoint3x4(filter.sharedMesh.bounds.center);
                infantry.Add(new Part(filter.sharedMesh, local, Limb(filter.name)));
            }

            AddGear("DrawnSaber", Joint.RightHand, rightGrip, Quaternion.Euler(14f, 0f, -11f), .91f);
            AddGear("TeammateRoundShield", Joint.LeftHand, leftGrip + new Vector3(-.05f * Mathf.Sign(leftGrip.x), .05f, .055f),
                Quaternion.Euler(0f, 8f * Mathf.Sign(leftGrip.x), -9f), .84f);

            int count = stations.Length * PairsPerStation;
            allies = new FighterView[count];
            defenders = new FighterView[count];
            for (int modelIndex = 0; modelIndex < count; modelIndex++)
            {
                allies[modelIndex] = new FighterView(transform, "交锋远影 · 我军", infantry, alliedArmor, equipment, gearMaterial);
                defenders[modelIndex] = new FighterView(transform, "交锋远影 · 守军", infantry, defenderArmor, equipment, gearMaterial);
            }
            clash = Resources.Load<AudioClip>("WorldAudio/shield-contact");
            if (clash != null)
            {
                clashSites = new AudioSource[stations.Length];
                for (int i = 0; i < stations.Length; i++)
                {
                    var anchor = new GameObject("交锋 · 盾面声");
                    anchor.transform.SetParent(transform, false);
                    anchor.transform.localPosition = stations[i].Center + Vector3.up * .95f;
                    var source = anchor.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.spatialBlend = 1f;
                    source.rolloffMode = AudioRolloffMode.Linear;
                    source.minDistance = 3f;
                    source.maxDistance = 27f;
                    source.dopplerLevel = 0;
                    clashSites[i] = source;
                }
                lastSoundTime = Time.time;
            }
        }

        private void AddGear(string key, Joint anchor, Vector3 grip, Quaternion tilt, float scale)
        {
            var gear = Resources.Load<GameObject>("ArmySoldiers/Weapons/" + key);
            if (gear == null)
                return;

            Matrix4x4 mount = Matrix4x4.TRS(grip, tilt, Vector3.one * scale) * gear.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in gear.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.name is "Blade" or "Guard" or "Hilt" or "Disc" or "Rim" or "IronBoss")
                    equipment.Add(new Part(filter.sharedMesh, mount * filter.transform.localToWorldMatrix, anchor));
        }

        private static Joint Limb(string name)
        {
            return name switch
            {
                "RightArm" => Joint.RightArm,
                "LeftArm" => Joint.LeftArm,
                "RightForeArm" or "RightHand" => Joint.RightHand,
                "LeftForeArm" or "LeftHand" => Joint.LeftHand,
                "RightUpLeg" or "RightLeg" => Joint.RightLeg,
                "LeftUpLeg" or "LeftLeg" => Joint.LeftLeg,
                _ => Joint.Body,
            };
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (allies == null || camera == null)
                return;
            Transform observer = camera.transform;
            Matrix4x4 localToWorld = transform.localToWorldMatrix;
            float time = Time.time;
            PlayContacts(time, observer.position);
            for (int position = 0; position < stations.Length; position++)
            {
                Station station = stations[position];
                Vector3 direction = localToWorld.MultiplyPoint3x4(station.Center) - observer.position;
                bool inView = direction.sqrMagnitude < 132f * 132f && Vector3.Dot(observer.forward, direction.normalized) >= .43f;
                var facing = Quaternion.Euler(0f, station.Angle, 0f);
                for (int pair = 0; pair < PairsPerStation; pair++)
                {
                    int index = position * PairsPerStation + pair;
                    if (!inView)
                    {
                        allies[index].Show(false);
                        defenders[index].Show(false);
                        continue;
                    }
                    var center = station.Center + facing * new Vector3(pair == 0 ? -1.32f : 1.27f, 0f, pair == 0 ? -.36f : .69f);
                    float phase = Mathf.Repeat(time + position * 1.37f + pair * 1.1f, PhraseLength);
                    allies[index].Apply(FightPose(localToWorld, center, station.Angle, facing, phase, pair, false));
                    defenders[index].Apply(FightPose(localToWorld, center, station.Angle, facing, phase, pair, true));
                }
            }
        }

        private Pose FightPose(Matrix4x4 world, Vector3 center, float angle, Quaternion facing, float phase, int pair, bool hostile)
        {
            float opposingTime = Mathf.Repeat(phase - 2.12f, PhraseLength);
            float roleTime = hostile ? opposingTime : phase;
            float incomingTime = hostile ? phase : opposingTime;
            float settle = Ease(phase, .1f, 1.15f) * (1f - Ease(phase, 4.31f, 5.5f));
            float windup = Beat(roleTime, 1.08f, 1.56f, 1.84f);
            float swing = Beat(roleTime, 1.57f, 1.88f, 2.37f);
            float shield = Beat(incomingTime, 1.32f, 1.86f, 2.56f);
            float recoil = Beat(incomingTime, 1.81f, 2.00f, 2.34f);
            float stride = Mathf.Sin(phase * Mathf.PI * 3.6f) * Mathf.Abs(Mathf.Sin(phase * .52f + .15f)) *
                (1f - settle * .71f);
            float sign = hostile ? 1f : -1f;
            float range = Mathf.Lerp(1.53f + pair * .22f, .68f + pair * .055f, settle) - swing * .17f + recoil * .26f;
            var step = new Vector3(Mathf.Sin(phase * 1.8f) * .11f + recoil * .07f * sign, .025f * Mathf.Abs(stride), range * sign);
            var feet = center + facing * step;
            float turn = angle + (hostile ? 180f : 0f) + (windup * 14f - swing * 12f) * sign;
            Matrix4x4 body = world * Matrix4x4.TRS(feet, Quaternion.Euler(1f + swing * 7f - recoil * 10f, turn, recoil * 4f * sign),
                Vector3.one * (hostile ? .98f : 1.02f));

            float swordSide = Mathf.Sign(rightGrip.x);
            var rightShoulder = new Vector3(swordSide * .20f, 1.31f, -.015f);
            var rightElbow = Vector3.Lerp(rightShoulder, rightGrip, .53f);
            Matrix4x4 raised = body * Bend(rightShoulder, new Vector3(-9f - windup * 75f - swing * 61f,
                (-windup * 28f + swing * 38f) * swordSide, (-11f - windup * 33f + swing * 32f) * swordSide));
            Matrix4x4 blade = raised * Bend(rightElbow, new Vector3(-13f - windup * 34f + swing * 7f, 0f, windup * 16f * swordSide));

            float guardSide = Mathf.Sign(leftGrip.x);
            var leftShoulder = new Vector3(guardSide * .20f, 1.31f, .025f);
            var leftElbow = Vector3.Lerp(leftShoulder, leftGrip, .55f);
            Matrix4x4 brace = body * Bend(leftShoulder, new Vector3(-19f - 55f * shield + 12f * recoil,
                (14f + 27f * shield) * guardSide, 8f * guardSide));
            Matrix4x4 guarded = brace * Bend(leftElbow, new Vector3(-9f - 14f * shield, 6f * guardSide, -4f * guardSide));
            Matrix4x4 rightStep = body * Bend(new Vector3(swordSide * .10f, .66f, 0f), new Vector3(stride * 14f - swing * 7f, 0f, 0f));
            Matrix4x4 leftStep = body * Bend(new Vector3(guardSide * .10f, .66f, 0f), new Vector3(-stride * 14f + shield * 4f, 0f, 0f));
            return new Pose(body, raised, blade, brace, guarded, rightStep, leftStep);
        }

        private static float Ease(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private static float Beat(float time, float start, float top, float end) =>
            Ease(time, start, top) * (1f - Ease(time, top, end));

        private static Matrix4x4 Bend(Vector3 pivot, Vector3 angles) =>
            Matrix4x4.TRS(pivot, Quaternion.Euler(angles), Vector3.one) * Matrix4x4.Translate(-pivot);

        private static Material InstancedMaterial(Shader shader, Texture2D texture, string title, Color tint)
        {
            var material = new Material(shader) { name = title, mainTexture = texture, color = tint, enableInstancing = SystemInfo.supportsInstancing };
            material.SetFloat("_Glossiness", .18f);
            return material;
        }

        private void PlayContacts(float time, Vector3 listener)
        {
            float previous = lastSoundTime;
            lastSoundTime = time;
            if (clashSites == null || time <= previous || time - previous > .18f)
                return;

            for (int site = 0; site < clashSites.Length; site++)
            {
                AudioSource audio = clashSites[site];
                if ((audio.transform.position - listener).sqrMagnitude >= audio.maxDistance * audio.maxDistance)
                    continue;
                for (int pair = 0; pair < PairsPerStation; pair++)
                {
                    float offset = site * 1.37f + pair * 1.1f;
                    float from = previous + offset;
                    float to = time + offset;
                    if (!CrossesBeat(from, to, 1.86f) && !CrossesBeat(from, to, 3.98f))
                        continue;
                    audio.pitch = pair == 0 ? .96f : .85f;
                    float volume = .35f * ChapterPreferences.Load().Effects;
                    if (volume > 0f)
                        audio.PlayOneShot(clash, volume);
                }
            }
        }

        private static bool CrossesBeat(float from, float to, float beat) =>
            Mathf.FloorToInt((to - beat) / PhraseLength) > Mathf.FloorToInt((from - beat) / PhraseLength);

        private void OnDestroy()
        {
            Destroy(alliedArmor);
            Destroy(defenderArmor);
            Destroy(gearMaterial);
        }
    }
}
