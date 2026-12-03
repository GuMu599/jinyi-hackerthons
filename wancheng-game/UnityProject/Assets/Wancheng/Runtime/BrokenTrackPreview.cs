using UnityEngine;

namespace Wancheng
{
    internal enum BrokenTrackPreset { QueueEntering, QueueLeaving }
    internal enum BrokenTrackRoute { None, Upper, Lower }

    public sealed class BrokenTrackPreview : MonoBehaviour
    {
        private const float StandingHeight = 1.78f;
        private const float CrouchedHeight = 1.04f;
        private const float StandingEye = 1.66f;
        private const float CrouchedEye = 0.92f;
        private const float TailProgress = 0.87f;
        private const int PlayerLayer = 2;

        private readonly float[,] crossingResults = new float[2, 2];
        private BrokenTrackGreybox stage;
        private BrokenTrackHud hud;
        private CharacterController body;
        private Camera eye;
        private AudioSource recoveryDrum;
        private BrokenTrackPreset preset;
        private BrokenTrackRoute takenRoute;
        private float yaw, pitch, verticalSpeed, eyeHeight;
        private float elapsed, crossingSeconds, nextRecoveryPulse;
        private bool started, paused, finished, crouched, recoveryActive, qaDriven;
        private string latestHead = string.Empty;
        private string latestTail = string.Empty;

        internal BrokenTrackGreybox Stage => stage;
        internal BrokenTrackHud Hud => hud;
        internal Camera ViewCamera => eye;
        internal Vector3 PlayerFeet => body.transform.position;
        internal bool Finished => finished;
        internal float CrossingSeconds => crossingSeconds;
        internal BrokenTrackRoute TakenRoute => takenRoute;
        internal bool IsCrouched => crouched;
        internal bool IsQueueBlocking => stage.IsQueueBlocking;
        internal bool IsRecoveryGuideActive => recoveryActive;

        private void Awake()
        {
            stage = BrokenTrackGreybox.Build(transform);
            body = MakeChild("第一人称 · 碰撞体").AddComponent<CharacterController>();
            body.gameObject.layer = PlayerLayer;
            body.radius = 0.29f;
            body.skinWidth = 0.034f;
            body.stepOffset = 0.28f;
            body.slopeLimit = 48f;
            body.minMoveDistance = 0f;

            eye = MakeChild("第一人称 · 镜头").AddComponent<Camera>();
            eye.gameObject.tag = "MainCamera";
            eye.gameObject.AddComponent<AudioListener>();
            eye.fieldOfView = 63f;
            eye.nearClipPlane = 0.055f;
            eye.farClipPlane = 160f;

            recoveryDrum = stage.Drum.gameObject.AddComponent<AudioSource>();
            recoveryDrum.clip = Resources.Load<AudioClip>("WorldAudio/drum");
            recoveryDrum.playOnAwake = false;
            recoveryDrum.spatialBlend = 1f;
            recoveryDrum.rolloffMode = AudioRolloffMode.Linear;
            recoveryDrum.minDistance = 3f;
            recoveryDrum.maxDistance = 31f;
            recoveryDrum.dopplerLevel = 0f;
            recoveryDrum.volume = 0.8f;

            for (int i = 0; i < crossingResults.GetLength(0); i++)
            for (int j = 0; j < crossingResults.GetLength(1); j++)
                crossingResults[i, j] = float.PositiveInfinity;

            hud = gameObject.AddComponent<BrokenTrackHud>();
            hud.Initialize(eye, number => ResetTrial(number == 2 ? BrokenTrackPreset.QueueLeaving : BrokenTrackPreset.QueueEntering),
                () => ResetTrial(preset));
            SetPointer(false);
            ResetTrial(BrokenTrackPreset.QueueEntering);
        }

        private GameObject MakeChild(string title)
        {
            var child = new GameObject(title);
            child.transform.SetParent(transform, false);
            return child;
        }

        private void Update()
        {
            if (qaDriven)
                return;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                ResetTrial(BrokenTrackPreset.QueueEntering);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                ResetTrial(BrokenTrackPreset.QueueLeaving);
            if (Input.GetKeyDown(KeyCode.R))
                ResetTrial(preset);

            if (Input.GetKeyDown(KeyCode.Escape))
                SetPointer(false);
            else if (paused && !finished &&
                (Input.GetKeyDown(KeyCode.Return) ||
                    (Input.GetMouseButtonDown(0) && !hud.PointerOverControls(Input.mousePosition))))
                SetPointer(true);

            if (paused || finished)
            {
                UpdateHud();
                return;
            }

            yaw = Mathf.Repeat(yaw + Input.GetAxisRaw("Mouse X") * 2.1f, 360f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.1f, -73f, 75f);
            var move = new Vector2(Direction(KeyCode.D, KeyCode.A), Direction(KeyCode.W, KeyCode.S));
            Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f), move,
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl),
                Input.GetKeyDown(KeyCode.E));
        }

        private static float Direction(KeyCode forward, KeyCode backward)
        {
            return (Input.GetKey(forward) ? 1f : 0f) - (Input.GetKey(backward) ? 1f : 0f);
        }

        internal void ResetTrial(BrokenTrackPreset next)
        {
            preset = next;
            started = finished = recoveryActive = false;
            elapsed = verticalSpeed = 0f;
            crossingSeconds = nextRecoveryPulse = float.PositiveInfinity;
            takenRoute = BrokenTrackRoute.None;
            body.enabled = false;
            body.transform.position = stage.PlayerSpawn.position;
            SetCrouch(false);
            body.enabled = true;
            eyeHeight = StandingEye;
            AimAt(stage.LookAt.position);
            UpdateQueue();
            recoveryDrum.Stop();
            hud.ClearWave();
            Physics.SyncTransforms();
            UpdateHud();
        }

        private void Tick(float dt, Vector2 move, bool sprint, bool wantsCrouch, bool interact)
        {
            if (finished)
                return;
            if (!started && move.sqrMagnitude > 0.01f)
                started = true;
            if (started)
            {
                elapsed += dt;
                UpdateQueue();
                Physics.SyncTransforms();
            }

            Move(dt, move, sprint, wantsCrouch);
            CheckCrossing();
            UpdateWrongTurn();
            if (interact && CanAnswer())
            {
                finished = true;
                SetPointer(false);
            }
            UpdateHud();
        }

        private void UpdateQueue()
        {
            float initial = preset == BrokenTrackPreset.QueueLeaving ? TailProgress : 0f;
            stage.SetQueueProgress(initial + elapsed / BrokenTrackGreybox.QueueBlockingDuration);
        }

        private void Move(float dt, Vector2 input, bool sprint, bool wantsCrouch)
        {
            if (wantsCrouch != crouched && (wantsCrouch || CanStand()))
                SetCrouch(wantsCrouch);

            float speed = crouched ? 2.10f : sprint ? 4.65f : 3.15f;
            Vector2 direction = Vector2.ClampMagnitude(input, 1f);
            Quaternion heading = Quaternion.Euler(0, yaw, 0);
            var travel = heading * new Vector3(direction.x, 0, direction.y) * (speed * dt);
            verticalSpeed = body.isGrounded ? -2.4f : Mathf.Max(verticalSpeed - 20f * dt, -20f);
            travel.y = verticalSpeed * dt;
            body.Move(travel);

            float wantedEye = crouched ? CrouchedEye : StandingEye;
            eyeHeight = Mathf.MoveTowards(eyeHeight, wantedEye, 5.8f * dt);
            UpdateCamera();
        }

        private void SetCrouch(bool value)
        {
            crouched = value;
            body.height = value ? CrouchedHeight : StandingHeight;
            body.center = Vector3.up * (body.height * 0.5f);
        }

        private bool CanStand()
        {
            float radius = body.radius - 0.025f;
            Vector3 from = PlayerFeet + Vector3.up * (CrouchedHeight - radius + body.skinWidth);
            Vector3 to = PlayerFeet + Vector3.up * (StandingHeight - radius);
            return !Physics.CheckCapsule(from, to, radius, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        }

        private void UpdateCamera()
        {
            eye.transform.SetPositionAndRotation(PlayerFeet + Vector3.up * eyeHeight, Quaternion.Euler(pitch, yaw, 0));
        }

        private void AimAt(Vector3 worldPoint)
        {
            Vector3 direction = worldPoint - (PlayerFeet + Vector3.up * eyeHeight);
            if (direction.sqrMagnitude < 0.001f)
                return;
            var rotation = Quaternion.LookRotation(direction).eulerAngles;
            yaw = rotation.y;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0, rotation.x), -73f, 75f);
            UpdateCamera();
        }

        private void CheckCrossing()
        {
            if (!float.IsPositiveInfinity(crossingSeconds))
                return;

            Vector3 feet = PlayerFeet;
            if (feet.z > 6f && feet.z < 12f)
            {
                if (feet.y < -1.4f && Mathf.Abs(feet.x - stage.CrouchEntry.position.x) < 2f)
                    takenRoute = BrokenTrackRoute.Lower;
                else if (feet.y > -0.5f && Mathf.Abs(feet.x - stage.UpperApproach.position.x) < 1.55f)
                    takenRoute = BrokenTrackRoute.Upper;
            }

            if (feet.z >= BrokenTrackGreybox.MeetingLineZ && takenRoute != BrokenTrackRoute.None)
            {
                crossingSeconds = elapsed;
                crossingResults[(int)preset, (int)takenRoute - 1] = elapsed;
                latestHead = FormatResults(BrokenTrackPreset.QueueEntering);
                latestTail = FormatResults(BrokenTrackPreset.QueueLeaving);
            }
        }

        private string FormatResults(BrokenTrackPreset condition)
        {
            float upper = crossingResults[(int)condition, (int)BrokenTrackRoute.Upper - 1];
            float lower = crossingResults[(int)condition, (int)BrokenTrackRoute.Lower - 1];
            return $"土埂 {FormatSeconds(upper)}  ·  沟底 {FormatSeconds(lower)}";
        }

        private static string FormatSeconds(float value)
        {
            return float.IsPositiveInfinity(value) ? "—" : $"{value:0.0} 秒";
        }

        private void UpdateWrongTurn()
        {
            if (!started)
                return;

            Vector3 feet = PlayerFeet;
            if (!recoveryActive && stage.WrongWayRegion.Contains(feet))
            {
                recoveryActive = true;
                nextRecoveryPulse = elapsed + 0.24f;
            }

            if (recoveryActive && (HorizontalDistance(feet, stage.Recovery.position) < 2.25f ||
                feet.x > stage.UpperApproach.position.x + 0.5f))
            {
                recoveryActive = false;
                nextRecoveryPulse = float.PositiveInfinity;
                hud.ClearWave();
            }

            if (recoveryActive && elapsed >= nextRecoveryPulse)
            {
                if (recoveryDrum.clip != null)
                    recoveryDrum.Play();
                hud.PulseDrum(stage.Drum.position);
                nextRecoveryPulse = elapsed + 3.5f;
            }
        }

        private bool CanAnswer()
        {
            if (float.IsPositiveInfinity(crossingSeconds))
                return false;
            Vector3 face = stage.Goal.position + Vector3.up * 1.35f;
            Vector3 gap = face - eye.transform.position;
            return gap.sqrMagnitude <= 2.9f * 2.9f && Vector3.Dot(eye.transform.forward, gap.normalized) > 0.70f;
        }

        private void UpdateHud()
        {
            string message = ContextHint();
            float time = float.IsPositiveInfinity(crossingSeconds) ? elapsed : crossingSeconds;
            hud.SetStatus(preset == BrokenTrackPreset.QueueLeaving ? 2 : 1, message, finished, time, latestHead, latestTail);
        }

        private string ContextHint()
        {
            if (finished)
                return takenRoute == BrokenTrackRoute.Upper ? "已归队 · 从土埂过沟" : "已归队 · 从沟底绕行";
            if (paused && !qaDriven)
                return "点击场景或按 Enter 捕捉鼠标。按 1 / 2 切换队列状态。";
            if (recoveryActive)
                return "这里通往城下。看鼓浪的来向，沿浅坡回到断车道。";
            if (CanAnswer())
                return "E  向吴成应答";
            if (!float.IsPositiveInfinity(crossingSeconds))
                return "沿宽横纹旗找到吴成。";
            if (HorizontalDistance(PlayerFeet, stage.CrouchEntry.position) < 3.8f && PlayerFeet.y < -0.6f)
                return "按住 C 俯身，沿车辙钻过车架。";
            if (HorizontalDistance(PlayerFeet, stage.UpperApproach.position) < 3.4f)
                return stage.IsQueueBlocking ? "窄口有人横穿。看队尾，决定等还是回岔口下沟。" : "队尾已过，土埂窄口可以走。";
            return "看对岸的宽横纹旗。左边土埂有窄口，右边车辙通往沟底。";
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }

        private void SetPointer(bool captured)
        {
            paused = !captured;
            if (qaDriven)
                return;
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !qaDriven && hud != null)
                SetPointer(false);
        }

        internal void EnableQaDriver()
        {
            qaDriven = true;
            paused = false;
        }

        internal void QaTick(float dt, Vector2 move, bool sprint = false, bool crouch = false, bool interact = false)
        {
            if (!qaDriven)
                throw new System.InvalidOperationException("Enable the greybox QA driver before supplying test input.");
            Tick(dt, move, sprint, crouch, interact);
        }

        internal void QaLookAt(Vector3 point)
        {
            if (!qaDriven)
                throw new System.InvalidOperationException("Enable the greybox QA driver before setting the view.");
            AimAt(point);
        }
    }
}
