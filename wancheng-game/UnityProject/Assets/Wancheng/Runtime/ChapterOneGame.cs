using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal enum ChapterPhase
    {
        Title, Wake, Memory, Rise, Searching, Gathering, Reunion, Completion, Finished
    }

    public sealed class ChapterOneGame : MonoBehaviour
    {
        private enum Overlay { None, Pause, Orders, Settings }

        private readonly struct Line
        {
            public readonly string Speaker;
            public readonly string Text;
            public readonly string Clip;
            public readonly float MinimumTime;

            public Line(string speaker, string text, string clip, float minimumTime)
            {
                Speaker = speaker;
                Text = text;
                Clip = clip;
                MinimumTime = minimumTime;
            }
        }

        private static readonly Line[] WakeLines =
        {
            new Line("吴成", "陈安！", "01_wu", 1.55f),
            new Line("赵平", "陈安，听见没有？", "02_zhao", 2.4f),
            new Line("吴成", "能动就应一声！", "03_wu", 2.2f),
            new Line("赵平", "陈安！", "04_zhao", 1.35f),
        };

        private static readonly Line[] MemoryLines =
        {
            new Line("父亲", "陈安，扶住这边，不要松手。", "05_father", 3.2f),
            new Line("陈安", "这样？", "06_chen", 1.65f),
            new Line("父亲", "对。等我扎牢。", "07_father", 2.4f),
            new Line("母亲", "陈安，吃饭了。叫你爹把手上的活放下。", "08_mother", 4.3f),
            new Line("妹妹", "哥哥，坐我旁边。", "09_sister", 2.45f),
            new Line("陈安", "妈妈，等我洗手。", "10_chen", 2.55f),
        };

        private static readonly Line[] ReunionLines =
        {
            new Line("吴成", "陈安，过来搭手。咱们这队运器材。", "14_wu", 3.7f),
            new Line("伍长", "墙下的前队等这车上的器材。车过不了窄路，他们就接不到。", "15_corporal", 5.7f),
            new Line("陈安", "哪儿卡住了？", "16_chen", 1.95f),
            new Line("赵平", "右轮压住牵绳，前头又有木料。我抬车，你抽绳，再把木料移开。", "17_zhao", 6.1f),
            new Line("吴成", "外侧我挡着。你们动手。", "18_wu", 2.9f),
            new Line("推车兵", "车尾我扶住。", "19_cart", 2.1f),
        };

        private static readonly Line Recall = new Line("伍长", "散了就认这面旗，回运送队。", "11_corporal", 3.3f);
        private static readonly Line FlagCall = new Line("吴成", "陈安！往旗这边！", "12_wu", 2.35f);
        private static readonly Line PassingCall = new Line("别队士兵", "让开！后面还要过！", "13_soldier", 2.4f);
        private const string SearchRecoveryHint = "沿车辙或跟着运料兵，找宽横纹旗。";
        private const string DrumRecoveryHint = "回鼓响的缺口，再沿车辙找宽横纹旗。";
        private const string WrongFlagHint = "运送队的旗有一道宽横纹。";
        private const float VoiceVolume = 0.88f;

        private const float EyeHeight = 1.66f;
        private const float InteractRange = 3.05f;
        private const float CohesionRange = 9f;
        private const float CompletionNoticeSeconds = 1.75f;
        private const float OrderNoticeSeconds = 4.2f;
        private const float WakeBeforeFirstCall = 2.20f;
        private const float WakeGapBetweenCalls = .42f;
        private const float WakeBeforeMemory = .64f;
        private const float WakeFocusSettled = 3.02f;
        private const float RiseStart = 1.35f;
        private const float RecallAt = 2.15f;
        private const float RiseEnd = 4.75f;
        private static readonly Vector2 WalkBoundsX = new Vector2(-34f, 36f);
        private static readonly Vector2 WalkBoundsZ = new Vector2(-18f, 75f);
        private static readonly AnimationCurve WakeEyes = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(.15f, .016f), new Keyframe(.32f, .13f),
            new Keyframe(.60f, .56f), new Keyframe(.85f, .67f), new Keyframe(1.22f, .08f),
            new Keyframe(1.48f, .51f), new Keyframe(1.78f, .81f), new Keyframe(1.98f, .63f),
            new Keyframe(2.20f, .88f), new Keyframe(2.47f, 1f));
        private readonly RaycastHit[] sightHits = new RaycastHit[16];
        private readonly ChapterSearchClues searchClues = new ChapterSearchClues();
        private readonly HashSet<Transform> addressedFlags = new HashSet<Transform>();

        private ChapterStage stage;
        private ChapterRouteCrossing upperCrossing;
        private ChapterHud hud;
        private Camera viewCamera;
        private BattlefieldImage lens;
        private CharacterController player;
        private AudioSource voice;
        private AudioSource ambience;
        private AudioLowPassFilter muffling;
        private AudioSource effects;
        private AudioSource drumSource;
        private AudioClip battle;
        private AudioClip home;
        private AudioClip steps;
        private AudioClip order;
        private AudioClip taskComplete;
        private Overlay overlay;
        private Overlay beforeOrders;
        private Overlay beforeSettings;
        private ChapterPreferences preferences;
        private float ambienceBaseVolume;
        private ChapterPhase phase;
        private float elapsed;
        private float nextWakeLineAt;
        private float storyCutAge = -1f;
        private ChapterPhase storyCutTarget;
        private bool storyCutSwapped, completionSignalSent;
        private float lineRemaining;
        private string activeLineClip;
        private int lineIndex;
        private float yaw;
        private float pitch;
        private float verticalSpeed;
        private float footstep;
        private float nextRecoveryDrum;
        private float drumCueAt;
        private float wrongFlagHintUntil;
        private float bestRouteDistance;
        private float walkedWithoutProgress;
        private bool passerHeard;
        private bool complete;
        private bool qaDriven;
        private bool qaAllowsCampaignEntry;
        private bool campaignEntryStarted;
        private bool hasFollowingTask;
        private bool ready;
        private bool reducedFocus;
        private Vector3 reunionPosition;
        private Quaternion reunionRotation;
        private Transform[] companyActors;
        private Transform[] otherFlags;
        private Vector3[] companyStarts;
        private Vector3[] companyEnds;
        private Vector3 captionSource;
        private Vector3 previousSearchFeet;
        private Transform guidingDrum;
        private bool directionalCaption;

        internal ChapterHud Hud => hud;
        internal ChapterStage Stage => stage;
        internal Camera ViewCamera => viewCamera;
        internal ChapterPhase Phase => phase;
        internal float PhaseElapsed => elapsed;
        internal Vector3 PlayerFeet => player.transform.position;
        internal ChapterPreferences Preferences => preferences;
        internal bool CampaignEntryStarted => campaignEntryStarted;
        internal int BattleSample => ambience != null && ambience.clip == battle ? ambience.timeSamples : 0;
        internal bool StoryCutActive => storyCutAge >= 0f;
        internal bool CompletionSignalSent => completionSignalSent;

        private bool CanWalk => phase == ChapterPhase.Searching || (phase == ChapterPhase.Completion && hasFollowingTask);

        private void Awake()
        {
            hasFollowingTask = CampaignNavigation.CanLoad(2);
            stage = ChapterArt.Build();
            upperCrossing = new ChapterRouteCrossing(stage);
            otherFlags = new[] { stage.WrongFlagA, stage.WrongFlagB, stage.WrongFlagC, stage.WrongFlagD };
            companyActors = new[] { stage.Corporal, stage.ZhaoPing, stage.CartSoldier };
            companyStarts = new[] { stage.Corporal.position, stage.ZhaoPing.position, stage.CartSoldier.position };
            companyEnds = new[] { stage.CorporalGatherSpot.position, stage.ZhaoGatherSpot.position, stage.CartGatherSpot.position };
            GameObject eye = new GameObject("陈安 · 镜头");
            eye.transform.SetParent(transform, false);
            eye.tag = "MainCamera";
            viewCamera = eye.AddComponent<Camera>();
            viewCamera.fieldOfView = 62f;
            viewCamera.nearClipPlane = 0.055f;
            viewCamera.farClipPlane = 220f;
            viewCamera.allowHDR = true;
            lens = eye.AddComponent<BattlefieldImage>();
            eye.AddComponent<AudioListener>();

            GameObject body = new GameObject("陈安 · 行动");
            body.transform.SetParent(transform, false);
            player = body.AddComponent<CharacterController>();
            player.radius = 0.3f;
            player.height = 1.78f;
            player.center = Vector3.up * 0.9f;
            player.stepOffset = 0.31f;
            player.skinWidth = 0.035f;
            player.slopeLimit = 48f;
            player.minMoveDistance = 0f;

            voice = NewSource("对白");
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 4f;
            voice.maxDistance = 58f;
            voice.dopplerLevel = 0f;
            ambience = NewSource("环境声");
            ambience.loop = true;
            muffling = ambience.gameObject.AddComponent<AudioLowPassFilter>();
            muffling.enabled = false;
            effects = NewSource("动作声");
            drumSource = NewSource("路口传讯鼓");
            drumSource.transform.position = stage.CompanyDrum.position;
            drumSource.clip = Resources.Load<AudioClip>("WorldAudio/drum");
            drumSource.spatialBlend = 1f;
            drumSource.rolloffMode = AudioRolloffMode.Linear;
            drumSource.minDistance = 12f;
            drumSource.maxDistance = 106f;
            drumSource.dopplerLevel = 0f;
            battle = Resources.Load<AudioClip>("WorldAudio/battle");
            home = Resources.Load<AudioClip>("WorldAudio/home");
            steps = Resources.Load<AudioClip>("WorldAudio/steps");
            order = Resources.Load<AudioClip>("WorldAudio/order");
            taskComplete = Resources.Load<AudioClip>("WorldAudio/task-complete");

            hud = gameObject.AddComponent<ChapterHud>();
            hud.Initialize(viewCamera);
            hud.StartRequested += BeginChapter;
            hud.RestartRequested += BeginChapter;
            hud.ResumeRequested += CloseOverlay;
            hud.OpenOrdersRequested += OpenOrders;
            hud.CloseOrdersRequested += CloseOverlay;
            hud.SettingsRequested += OpenSettings;
            hud.ApplySettingsRequested += ApplySettings;
            hud.CloseSettingsRequested += CloseSettings;

            bool qaLaunch = Array.IndexOf(Environment.GetCommandLineArgs(), "-wancheng-qa") >= 0;
            if (!qaLaunch && ChapterPreferences.HasSavedDisplay)
            {
                ChapterPreferences restored = ChapterPreferences.Load().WithSupportedDisplay(ChapterPreferences.AvailableDisplaySizes());
                UsePreferences(restored, true);
            }
            else
            {
                ChapterPreferences initial = ChapterPreferences.Defaults.WithDisplay(Screen.width, Screen.height, Screen.fullScreen);
                UsePreferences(initial, false);
            }
            ready = true;
            Enter(ChapterPhase.Title);
        }

        private AudioSource NewSource(string sourceName)
        {
            GameObject channel = new GameObject(sourceName);
            channel.transform.SetParent(transform, false);
            AudioSource source = channel.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private void Update()
        {
            if (qaDriven || !ready)
                return;

            bool playing = CanWalk && overlay == Overlay.None;
            Vector2 move = playing ? new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S)) : Vector2.zero;
            Vector2 look = playing && Cursor.lockState == CursorLockMode.Locked && !reducedFocus
                ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"))
                : Vector2.zero;

            Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f), move, look,
                Input.GetKeyDown(KeyCode.E), Input.GetKeyDown(KeyCode.Tab), Input.GetKeyDown(KeyCode.Escape),
                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter),
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        }

        private static float Axis(KeyCode positive, KeyCode negative)
        {
            return (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
        }

        private void Tick(float dt, Vector2 move, Vector2 look, bool interact, bool tab, bool escape, bool start, bool sprint)
        {
            if (campaignEntryStarted)
                return;

            if (overlay == Overlay.Settings)
            {
                if (escape && !hud.DismissResolutionChoices())
                    CloseSettings();
                return;
            }

            if (phase == ChapterPhase.Title)
            {
                if (start)
                    BeginChapter();
                return;
            }

            if (escape)
            {
                if (overlay != Overlay.None)
                    CloseOverlay();
                else if (phase != ChapterPhase.Finished)
                    SetOverlay(Overlay.Pause);
                return;
            }

            if (tab)
            {
                if (overlay == Overlay.Orders)
                    CloseOverlay();
                else
                    OpenOrders();
                return;
            }

            if (overlay != Overlay.None || phase == ChapterPhase.Finished)
                return;

            if (StoryCutActive)
            {
                TickStoryCut(dt);
                return;
            }

            elapsed += Mathf.Max(0f, dt);
            switch (phase)
            {
                case ChapterPhase.Wake:
                    TickWake(dt);
                    break;
                case ChapterPhase.Memory:
                    FrameMemory();
                    if (TickLines(dt, MemoryLines))
                        BeginStoryCut(ChapterPhase.Rise);
                    break;
                case ChapterPhase.Rise:
                    FrameRise();
                    if (elapsed >= RecallAt && lineIndex < 0)
                    {
                        lineIndex = 0;
                        Speak(Recall, Vector3.zero, 0f);
                    }
                    else if (lineIndex == 0 && TickBriefLine(dt) && elapsed >= RiseEnd)
                    {
                        Enter(ChapterPhase.Searching);
                    }
                    break;
                case ChapterPhase.Searching:
                    hud.OrderToastOpacity = Mathf.Clamp01((OrderNoticeSeconds - elapsed) / .55f);
                    Walk(dt, move, look, sprint);
                    Search(dt, interact);
                    break;
                case ChapterPhase.Gathering:
                    GatherCompany();
                    break;
                case ChapterPhase.Reunion:
                    FrameReunion(dt);
                    if (TickLines(dt, ReunionLines))
                        Enter(ChapterPhase.Completion);
                    break;
                case ChapterPhase.Completion:
                    TickCompletion(dt, move, look, sprint);
                    break;
            }
        }

        private void TickCompletion(float dt, Vector2 move, Vector2 look, bool sprint)
        {
            if (!completionSignalSent)
            {
                PlayEffect(taskComplete ?? order, .68f);
                completionSignalSent = true;
            }
            if (!hasFollowingTask)
            {
                if (elapsed >= 3.15f)
                    Enter(ChapterPhase.Finished);
                return;
            }

            Walk(dt, move, look, sprint);
            if (elapsed >= CompletionNoticeSeconds && (!qaDriven || qaAllowsCampaignEntry))
            {
                campaignEntryStarted = true;
                CampaignContinuity.Begin(this);
            }
        }

        private void BeginChapter()
        {
            SetOverlay(Overlay.None);
            storyCutAge = -1f;
            completionSignalSent = false;
            complete = false;
            qaAllowsCampaignEntry = false;
            footstep = 0f;
            for (int i = 0; i < companyActors.Length; i++)
                companyActors[i].position = companyStarts[i];
            stage.SetReunited(false);
            ResetToStanding();
            Enter(ChapterPhase.Wake);
        }

        private void Enter(ChapterPhase next, bool deferDialogue = false)
        {
            phase = next;
            elapsed = 0f;
            lineIndex = -1;
            ClearLine();
            voice.Stop();
            drumSource.Stop();
            hud.ClearDrumWave();
            hud.OrderVisible = phase == ChapterPhase.Searching;
            hud.OrderToastOpacity = hud.OrderVisible ? 1f : 0f;
            hud.OrderComplete = complete;
            hud.Status = string.Empty;
            hud.SearchHint = string.Empty;
            hud.CinematicFade = 0f;
            hud.AnswerAnchor = null;
            lens.Focus(1f, 0f);
            muffling.enabled = false;

            switch (next)
            {
                case ChapterPhase.Title:
                    SetTitleCamera();
                    SetAmbience(battle, 0.31f);
                    break;
                case ChapterPhase.Wake:
                    SetAmbience(battle, 0.45f);
                    nextWakeLineAt = WakeBeforeFirstCall;
                    FrameWake();
                    break;
                case ChapterPhase.Memory:
                    FrameMemory();
                    SetAmbience(home, 0.37f);
                    if (!deferDialogue)
                        StartLines(MemoryLines);
                    break;
                case ChapterPhase.Rise:
                    FrameRise();
                    SetAmbience(battle, 0.45f);
                    break;
                case ChapterPhase.Searching:
                    ResetToStanding();
                    upperCrossing.Reset();
                    searchClues.Reset(GroundDistance(player.transform.position, stage.WuCheng.position));
                    addressedFlags.Clear();
                    wrongFlagHintUntil = 0f;
                    passerHeard = false;
                    nextRecoveryDrum = 0f;
                    drumCueAt = float.PositiveInfinity;
                    previousSearchFeet = player.transform.position;
                    bestRouteDistance = GroundDistance(previousSearchFeet, stage.WuCheng.position);
                    walkedWithoutProgress = 0f;
                    guidingDrum = null;
                    SetAmbience(battle, 0.37f);
                    PlayEffect(order, 0.5f);
                    break;
                case ChapterPhase.Reunion:
                    SetAmbience(battle, 0.26f);
                    reunionPosition = viewCamera.transform.position;
                    reunionRotation = viewCamera.transform.rotation;
                    StartLines(ReunionLines);
                    break;
                case ChapterPhase.Completion:
                    hud.Status = hasFollowingTask ? "任务一完成 · 已归队" : "已归队";
                    if (hasFollowingTask)
                    {
                        Vector3 heading = viewCamera.transform.eulerAngles;
                        yaw = heading.y;
                        pitch = Mathf.DeltaAngle(0f, heading.x);
                    }
                    break;
                case ChapterPhase.Finished:
                    SetAmbience(battle, 0.24f);
                    break;
            }

            ApplyHudMode();
        }

        private void BeginStoryCut(ChapterPhase target)
        {
            storyCutAge = 0f;
            storyCutTarget = target;
            storyCutSwapped = false;
        }

        private void TickStoryCut(float dt)
        {
            storyCutAge += dt;
            if (!storyCutSwapped && storyCutAge >= StoryDissolve.SwapAt)
            {
                Enter(storyCutTarget, deferDialogue: true);
                storyCutSwapped = true;
            }

            hud.CinematicFade = StoryDissolve.Opacity(storyCutAge);
            ambience.volume = ambienceBaseVolume * preferences.Ambience * StoryDissolve.RoomTone(hud.CinematicFade);
            lens.Focus(1f, hud.CinematicFade * .35f);
            if (storyCutAge < StoryDissolve.Duration)
                return;

            storyCutAge = -1f;
            if (phase == ChapterPhase.Memory)
                StartLines(MemoryLines);
        }

        private void SetTitleCamera()
        {
            Vector3 origin = stage.Standing.position + new Vector3(-1.8f, 2.75f, -2.2f);
            ViewFrom(origin, stage.WuCheng.position + Vector3.up * 2.6f);
        }

        private void TickWake(float dt)
        {
            FrameWake();
            if (lineRemaining > 0f)
            {
                lineRemaining -= dt;
                if (lineRemaining <= 0f)
                {
                    ClearLine();
                    nextWakeLineAt = elapsed + (lineIndex == WakeLines.Length - 1 ? WakeBeforeMemory : WakeGapBetweenCalls);
                }
                return;
            }

            if (elapsed < nextWakeLineAt)
                return;

            lineIndex++;
            if (lineIndex == WakeLines.Length)
                BeginStoryCut(ChapterPhase.Memory);
            else
                SpeakLine(WakeLines[lineIndex]);
        }

        private void FrameWake()
        {
            Vector3 origin = stage.WakeCamera.position;
            float sway = Mathf.Sin(elapsed * 1.85f);
            origin.x += sway * 0.022f;
            origin.y += Mathf.Sin(elapsed * 2.34f) * 0.018f;
            ViewFrom(origin, stage.WakeLook.position);
            viewCamera.transform.Rotate(0f, 0f, 3.6f + sway * 1.1f);
            float opening = Mathf.Clamp01(WakeEyes.Evaluate(elapsed));
            float blur = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, WakeFocusSettled, elapsed));
            lens.Focus(opening, blur);
            muffling.enabled = elapsed < WakeFocusSettled;
            if (muffling.enabled)
                muffling.cutoffFrequency = Mathf.Lerp(640f, 9800f, 1f - blur);
            ambience.volume = ambienceBaseVolume * preferences.Ambience * Mathf.Lerp(.34f, 1f, 1f - blur);
        }

        private void FrameMemory()
        {
            Vector3 point = stage.HomeCamera.position;
            Vector3 target = stage.HomeLook.position;
            float drift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 16f));
            Vector3 right = Vector3.Cross(Vector3.up, (target - point).normalized);
            ViewFrom(point + right * (0.08f * drift) + Vector3.forward * (0.1f * drift), target + Vector3.up * (0.04f * drift));
        }

        private void FrameRise()
        {
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseStart, RiseEnd, elapsed));
            Vector3 standingEye = stage.Standing.position + Vector3.up * EyeHeight;
            Vector3 point = Vector3.Lerp(stage.WakeCamera.position, standingEye, rise);
            Vector3 target = Vector3.Lerp(stage.WakeLook.position, standingEye + stage.Standing.forward * 10f, rise);
            ViewFrom(point, target);
            viewCamera.transform.Rotate(0f, 0f, 4.4f * (1f - rise));
        }

        private void FrameReunion(float dt)
        {
            Transform speaker = ReunionSpeaker();
            ChapterFigureMotion.Imported(speaker, "Idle_Talking_Loop", elapsed / 2.93f, .55f);
            Vector3 target = speaker != null
                ? speaker.position + Vector3.up * 1.34f
                : stage.Cart.transform.position + Vector3.up * 0.76f;
            Vector3 towardCart = stage.Cart.transform.position + Vector3.up * 0.85f;
            Vector3 position = reunionPosition;
            Quaternion targetRotation = Quaternion.LookRotation(Vector3.Lerp(target, towardCart, 0.37f) - position, Vector3.up);
            float blend = 1f - Mathf.Exp(-3.25f * dt);
            reunionRotation = Quaternion.Slerp(reunionRotation, targetRotation, blend);
            viewCamera.transform.SetPositionAndRotation(position, reunionRotation);
        }

        private void ViewFrom(Vector3 origin, Vector3 target)
        {
            viewCamera.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(target - origin, Vector3.up));
        }

        private void PlaceBody(Vector3 feet, Vector3 forward)
        {
            player.enabled = false;
            player.transform.position = feet;
            player.enabled = true;
            verticalSpeed = 0f;
            Vector3 euler = Quaternion.LookRotation(forward, Vector3.up).eulerAngles;
            yaw = euler.y;
            pitch = Mathf.DeltaAngle(0f, euler.x);
            ApplyPlayerCamera();
        }

        private void ResetToStanding()
        {
            PlaceBody(stage.Standing.position, stage.Standing.forward);
        }

        private void Walk(float dt, Vector2 input, Vector2 look, bool sprint)
        {
            yaw = Mathf.Repeat(yaw + look.x * 2.1f * preferences.Sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - look.y * 2.07f * preferences.Sensitivity, -72f, 76f);
            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            Vector2 direction = Vector2.ClampMagnitude(input, 1f);
            float speed = sprint ? 4.65f : 3.15f;
            Vector3 move = flat * new Vector3(direction.x, 0f, direction.y) * (speed * dt);
            Vector3 position = player.transform.position;
            move.x = Mathf.Clamp(position.x + move.x, WalkBoundsX.x, WalkBoundsX.y) - position.x;
            move.z = Mathf.Clamp(position.z + move.z, WalkBoundsZ.x, WalkBoundsZ.y) - position.z;
            if (phase == ChapterPhase.Searching)
            {
                upperCrossing.Observe(position, elapsed);
                move = upperCrossing.LimitMovement(position, move, elapsed);
            }
            verticalSpeed = player.isGrounded ? -2.2f : Mathf.Max(verticalSpeed - 18f * dt, -26f);
            move.y = verticalSpeed * dt;
            player.transform.rotation = flat;
            player.Move(move);
            if (player.transform.position.y < -3.5f)
                ResetToStanding();

            StepAudio(position, speed, dt);
            ApplyPlayerCamera();
        }

        private void ApplyPlayerCamera()
        {
            Vector3 eyePosition = player.transform.position + Vector3.up * EyeHeight;
            viewCamera.transform.SetPositionAndRotation(eyePosition, Quaternion.Euler(pitch, yaw, 0f));
        }

        private void StepAudio(Vector3 previous, float speed, float dt)
        {
            Vector3 travel = player.transform.position - previous;
            travel.y = 0f;
            footstep -= dt;
            if (!player.isGrounded || travel.sqrMagnitude < 0.00012f || footstep > 0f)
                return;
            footstep = speed > 4f ? 0.35f : 0.53f;
            PlayEffect(steps, speed > 4f ? 0.43f : 0.32f);
        }

        private void Search(float dt, bool interact)
        {
            bool canAnswer = CanAnswer();
            hud.AnswerAnchor = canAnswer ? stage.AnswerAnchor : null;
            if (interact && canAnswer)
            {
                Enter(ChapterPhase.Gathering);
                return;
            }

            Vector3 feet = player.transform.position;
            float distance = GroundDistance(feet, stage.WuCheng.position);
            searchClues.ObserveDistance(elapsed, distance);
            Transform recoveryDrum = ObserveSearchRoute(feet, distance);
            Transform wrong = canAnswer ? null : NearbyUnaddressedFlag(feet);
            if (wrong != null)
            {
                addressedFlags.Add(wrong);
                searchClues.NoteWrongFlagCorrection(elapsed);
                wrongFlagHintUntil = elapsed + 4.5f;
            }

            if (canAnswer)
            {
                wrongFlagHintUntil = 0f;
                hud.SearchHint = string.Empty;
                guidingDrum = null;
                hud.ClearDrumWave();
            }
            else
            {
                bool recovery = searchClues.ShowRecoveryHint(elapsed);
                hud.SearchHint = upperCrossing.Hint(feet, elapsed) ?? (elapsed < wrongFlagHintUntil ? WrongFlagHint :
                    guidingDrum != null ? DrumRecoveryHint : recovery ? SearchRecoveryHint : string.Empty);
            }

            bool lineFree = TickBriefLine(dt);
            if (!lineFree && directionalCaption)
                hud.SoundDirection = DescribeDirection(captionSource);
            bool interruptedCall = activeLineClip == FlagCall.Clip && !float.IsPositiveInfinity(drumCueAt);
            if (interruptedCall)
                voice.volume = VoiceVolume * Mathf.Clamp01((drumCueAt - elapsed) / 0.22f);
            if (elapsed >= drumCueAt)
            {
                if (interruptedCall)
                    voice.Stop();
                drumCueAt = float.PositiveInfinity;
                PlaySpatialDrum(stage.CompanyDrum, 0.86f, false);
            }
            else if (!canAnswer && recoveryDrum != null && elapsed >= nextRecoveryDrum && lineFree)
            {
                guidingDrum = recoveryDrum;
                nextRecoveryDrum = elapsed + 10f;
                PlaySpatialDrum(recoveryDrum, 0.76f, true);
            }

            if (!lineFree || canAnswer)
                return;

            Transform passer = stage.PassingSoldier;
            if (!passerHeard && elapsed >= 3f && passer != null && GroundDistance(feet, passer.position) <= 4.5f)
            {
                passerHeard = true;
                Speak(PassingCall, passer.position + Vector3.up * 1.45f, 0.68f, true);
                return;
            }

            ChapterSearchCall call = searchClues.TakeCompanyCall(elapsed, distance);
            if (call == ChapterSearchCall.Interrupted)
            {
                CallFromCompany(FlagCall);
                drumCueAt = elapsed + 1.68f;
            }
            else if (call == ChapterSearchCall.Full)
            {
                CallFromCompany(FlagCall);
            }
        }

        private Transform ObserveSearchRoute(Vector3 feet, float distance)
        {
            float step = GroundDistance(previousSearchFeet, feet);
            previousSearchFeet = feet;
            if (distance <= bestRouteDistance - 2.1f)
            {
                bestRouteDistance = distance;
                walkedWithoutProgress = 0f;
            }
            else if (step < 1f)
                walkedWithoutProgress += step;

            if (guidingDrum != null && GroundDistance(feet, guidingDrum.position) < 3.1f)
            {
                guidingDrum = null;
                walkedWithoutProgress = 0f;
                hud.ClearDrumWave();
            }

            if (feet.z > 50.5f && feet.x < 1.2f && distance > 10f)
                return stage.CompanyDrum;
            if (feet.x < -15.65f && feet.z > 19f && feet.z < 35f)
                return stage.ForkDrum;
            if (feet.x > 23.6f && feet.z > 21f && feet.z < 43f)
                return stage.LowerTrackDrum;

            if (walkedWithoutProgress < 21f || elapsed < ChapterSearchClues.MinimumLookTime)
                return null;
            if (feet.z < 17f)
                return stage.ForkDrum;
            if (feet.x > 8f && feet.z < 40f)
                return stage.LowerTrackDrum;
            return stage.CompanyDrum;
        }

        private bool CanAnswer()
        {
            Vector3 origin = viewCamera.transform.position;
            Vector3 delta = stage.AnswerAnchor.position - origin;
            float distance = delta.magnitude;
            if (distance > InteractRange || distance < 0.02f)
                return false;
            if (Vector3.Dot(viewCamera.transform.forward, delta / distance) < 0.74f)
                return false;
            Vector3 point = viewCamera.WorldToViewportPoint(stage.AnswerAnchor.position);
            if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1)
                return false;

            int count = Physics.RaycastNonAlloc(origin, delta / distance, sightHits, distance - 0.015f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = sightHits[i].transform;
                if (hit == null || hit.IsChildOf(player.transform) || hit.IsChildOf(stage.WuCheng))
                    continue;
                return false;
            }

            return true;
        }

        private Transform NearbyUnaddressedFlag(Vector3 feet)
        {
            if (elapsed < ChapterSearchClues.MinimumLookTime)
                return null;

            Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float nearest = ChapterSearchClues.WrongFlagRange;
            Transform result = null;
            foreach (Transform flag in otherFlags)
            {
                if (flag == null || addressedFlags.Contains(flag))
                    continue;

                Vector3 delta = flag.position - feet;
                delta.y = 0f;
                float range = delta.magnitude;
                if (range >= nearest || (range > 0.6f && Vector3.Dot(facing, delta / range) < 0.55f))
                    continue;

                nearest = range;
                result = flag;
            }

            return result;
        }

        private void GatherCompany()
        {
            Vector3 lead = stage.WuCheng.position;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.96f));
            bool assembled = GroundDistance(player.transform.position, lead) <= InteractRange + 0.7f;
            for (int i = 0; i < companyActors.Length; i++)
            {
                companyActors[i].position = Vector3.Lerp(companyStarts[i], companyEnds[i], progress);
                assembled &= GroundDistance(companyActors[i].position, lead) <= CohesionRange;
            }

            if (!assembled || progress < 1f)
                return;

            complete = true;
            stage.SetReunited(true);
            Enter(ChapterPhase.Reunion);
        }

        private static float GroundDistance(Vector3 first, Vector3 second)
        {
            return new Vector2(first.x - second.x, first.z - second.z).magnitude;
        }

        private void CallFromCompany(Line line)
        {
            Vector3 mouth = stage.WuCheng.position + Vector3.up * 1.62f;
            Speak(line, mouth, 0.66f, true);
        }

        private void StartLines(Line[] lines)
        {
            lineIndex = 0;
            SpeakLine(lines[lineIndex]);
        }

        private bool TickLines(float elapsedSeconds, Line[] lines)
        {
            lineRemaining -= elapsedSeconds;
            if (lineRemaining > 0f)
                return false;

            lineIndex++;
            if (lineIndex >= lines.Length)
            {
                ClearLine();
                return true;
            }

            SpeakLine(lines[lineIndex]);
            return false;
        }

        private bool TickBriefLine(float dt)
        {
            if (lineRemaining <= 0f)
                return true;

            lineRemaining -= dt;
            if (lineRemaining > 0f)
                return false;

            ClearLine();
            return true;
        }

        private void SpeakLine(Line line)
        {
            if (phase == ChapterPhase.Wake)
            {
                Vector3 source = line.Speaker == "吴成"
                    ? stage.WuCheng.position + Vector3.up * 1.42f
                    : stage.Standing.position + new Vector3(3.7f, 1.38f, 6.5f);
                Speak(line, source, 0.72f, true);
                return;
            }

            if (phase == ChapterPhase.Reunion)
            {
                Transform actor = ReunionSpeaker();
                Speak(line, actor != null ? actor.position + Vector3.up * 1.56f : Vector3.zero, actor != null ? 0.13f : 0f);
                return;
            }

            Speak(line, Vector3.zero, 0f);
        }

        private Transform ReunionSpeaker()
        {
            switch (lineIndex)
            {
                case 0:
                case 4: return stage.WuCheng;
                case 1: return stage.Corporal;
                case 3: return stage.ZhaoPing;
                case 5: return stage.CartSoldier;
                default: return null;
            }
        }

        private void Speak(Line line, Vector3 sourcePosition, float spatial, bool direction = false)
        {
            activeLineClip = line.Clip;
            hud.Speaker = line.Speaker;
            hud.Subtitle = line.Text;
            directionalCaption = direction;
            captionSource = sourcePosition;
            hud.SoundDirection = direction ? DescribeDirection(sourcePosition) : string.Empty;
            AudioClip clip = Resources.Load<AudioClip>("Voice/" + line.Clip);
            lineRemaining = Mathf.Max(line.MinimumTime, clip != null ? clip.length + 0.24f : 0f);

            voice.Stop();
            if (clip == null)
                return;

            voice.clip = clip;
            voice.transform.position = sourcePosition;
            voice.spatialBlend = spatial;
            voice.volume = phase == ChapterPhase.Wake && line.Speaker == "吴成" ? 0.59f : VoiceVolume;
            voice.Play();
        }

        private string DescribeDirection(Vector3 sourcePosition)
        {
            Vector3 displacement = sourcePosition - viewCamera.transform.position;
            Vector3 relative = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * displacement;
            float direction = Mathf.Atan2(relative.x, relative.z) * Mathf.Rad2Deg;
            float angle = Mathf.Abs(direction);
            if (angle < 23f)
                return "前方";
            if (angle > 157f)
                return "后方";
            string side = direction < 0f ? "左" : "右";
            if (angle < 69f)
                return side + "前方";
            if (angle > 111f)
                return side + "后方";
            return side + "侧";
        }

        private void ClearLine()
        {
            lineRemaining = 0f;
            activeLineClip = null;
            hud.Speaker = string.Empty;
            hud.Subtitle = string.Empty;
            hud.SoundDirection = string.Empty;
            directionalCaption = false;
        }

        private void SetAmbience(AudioClip clip, float volume)
        {
            ambienceBaseVolume = volume;
            ambience.volume = ambienceBaseVolume * preferences.Ambience;
            if (ambience.clip == clip && ambience.isPlaying)
                return;
            ambience.Stop();
            ambience.clip = clip;
            if (clip != null)
                ambience.Play();
        }

        private void PlayEffect(AudioClip clip, float volume)
        {
            if (clip != null)
                effects.PlayOneShot(clip, volume);
        }

        private void PlaySpatialDrum(Transform source, float volume, bool guide)
        {
            if (guide)
                hud.PulseDrum(source.position);
            drumSource.transform.position = source.position;
            if (drumSource.clip != null)
                drumSource.PlayOneShot(drumSource.clip, volume);
        }

        private void OpenOrders()
        {
            if (phase == ChapterPhase.Searching || phase == ChapterPhase.Reunion || phase == ChapterPhase.Completion || phase == ChapterPhase.Finished)
            {
                beforeOrders = overlay;
                SetOverlay(Overlay.Orders);
            }
        }

        private void CloseOverlay()
        {
            bool closingOrders = overlay == Overlay.Orders;
            SetOverlay(closingOrders ? beforeOrders : Overlay.None);
            if (closingOrders && phase == ChapterPhase.Completion && hasFollowingTask)
                elapsed = 0f;
        }

        private void OpenSettings()
        {
            if (overlay != Overlay.Pause && (phase != ChapterPhase.Title || overlay != Overlay.None))
                return;

            beforeSettings = overlay;
            ChapterDisplaySize[] sizes = ChapterPreferences.AvailableDisplaySizes();
            ChapterPreferences current = qaDriven || Application.isEditor
                ? preferences : preferences.WithDisplay(Screen.width, Screen.height, Screen.fullScreen);
            hud.LoadSettings(current.WithSupportedDisplay(sizes), sizes);
            SetOverlay(Overlay.Settings);
        }

        private void CloseSettings()
        {
            if (overlay == Overlay.Settings)
                SetOverlay(beforeSettings);
        }

        private void ApplySettings(ChapterPreferences requested)
        {
            if (overlay != Overlay.Settings)
                return;

            ChapterPreferences applied = requested.WithSupportedDisplay(ChapterPreferences.AvailableDisplaySizes());
            UsePreferences(applied, !qaDriven);
            if (!qaDriven)
                applied.Save();
            hud.MarkSettingsApplied(applied);
        }

        private void UsePreferences(ChapterPreferences next, bool allowDisplayChange)
        {
            preferences = next;
            AudioListener.volume = next.Master;
            ambience.volume = ambienceBaseVolume * next.Ambience;
            effects.volume = next.Effects;
            drumSource.volume = next.Effects;
            if (allowDisplayChange && !Application.isEditor
                && (Screen.width != next.Width || Screen.height != next.Height || Screen.fullScreen != next.Fullscreen))
            {
                FullScreenMode mode = next.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Screen.SetResolution(next.Width, next.Height, mode);
            }
        }

        private void SetOverlay(Overlay next)
        {
            if (overlay == next)
                return;

            bool wasFrozen = overlay != Overlay.None;
            bool frozen = next != Overlay.None;
            overlay = next;
            Time.timeScale = frozen ? 0f : 1f;
            if (!wasFrozen && frozen)
            {
                voice.Pause();
                ambience.Pause();
                effects.Pause();
                drumSource.Pause();
            }
            else if (wasFrozen && !frozen)
            {
                voice.UnPause();
                ambience.UnPause();
                effects.UnPause();
                drumSource.UnPause();
            }

            ApplyHudMode();
        }

        private void ApplyHudMode()
        {
            if (overlay == Overlay.Pause)
                hud.Mode = ChapterView.Paused;
            else if (overlay == Overlay.Orders)
                hud.Mode = ChapterView.Orders;
            else if (overlay == Overlay.Settings)
                hud.Mode = ChapterView.Settings;
            else
            {
                switch (phase)
                {
                    case ChapterPhase.Title: hud.Mode = ChapterView.Title; break;
                    case ChapterPhase.Searching:
                    case ChapterPhase.Completion: hud.Mode = ChapterView.Gameplay; break;
                    case ChapterPhase.Finished: hud.Mode = ChapterView.Finished; break;
                    default: hud.Mode = ChapterView.Cinematic; break;
                }
            }

            bool lockPointer = !qaDriven && overlay == Overlay.None && CanWalk;
            Cursor.lockState = lockPointer ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockPointer;
        }

        private void OnApplicationFocus(bool focused)
        {
            reducedFocus = !focused;
            if (ready && !focused && !qaDriven && overlay == Overlay.None && phase != ChapterPhase.Title && phase != ChapterPhase.Finished)
                SetOverlay(Overlay.Pause);
        }

        private void OnDestroy()
        {
            if (overlay != Overlay.None)
                Time.timeScale = 1f;
            if (ready && !qaDriven)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        internal void EnableQaDriver()
        {
            qaDriven = true;
            ApplyHudMode();
        }

        internal void QaTick(float dt, Vector2 move = default, Vector2 look = default, bool interact = false, bool tab = false, bool escape = false, bool start = false, bool sprint = false)
        {
            if (!qaDriven)
                throw new InvalidOperationException("Enable the chapter QA driver before submitting input.");
            Tick(dt, move, look, interact, tab, escape, start, sprint);
        }

        internal void QaRestart()
        {
            if (!qaDriven)
                throw new InvalidOperationException("Enable the chapter QA driver before restarting.");
            BeginChapter();
        }

        internal void QaAllowCampaignEntry()
        {
            if (!qaDriven || !hasFollowingTask || phase != ChapterPhase.Completion)
                throw new InvalidOperationException("Campaign QA can release the handoff once the first task is complete.");
            qaAllowsCampaignEntry = true;
        }

        internal void QaPlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            if (!qaDriven || phase != ChapterPhase.Searching)
                throw new InvalidOperationException("QA framing is only available while the player is searching.");
            PlaceBody(feet, lookAt - feet - Vector3.up * EyeHeight);
        }
    }
}
