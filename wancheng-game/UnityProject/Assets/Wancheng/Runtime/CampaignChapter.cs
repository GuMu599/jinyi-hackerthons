using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wancheng
{
    public readonly struct CampaignInput
    {
        public readonly Vector2 Move, Look;
        public readonly bool Sprint, PressedUse, HoldUse, Strike, Guard, Dodge, HoldingStrike;

        public CampaignInput(Vector2 move, Vector2 look = default, bool sprint = false, bool pressedUse = false,
            bool holdUse = false, bool strike = false, bool guard = false, bool dodge = false, bool holdingStrike = false)
        {
            Move = move;
            Look = look;
            Sprint = sprint;
            PressedUse = pressedUse;
            HoldUse = holdUse;
            Strike = strike;
            Guard = guard;
            Dodge = dodge;
            HoldingStrike = holdingStrike;
        }
    }

    public sealed class CampaignBattlefieldHandoff
    {
        public CampaignFieldArt WorldField { get; set; }
        public GameObject Cart { get; set; }
        public Vector3 GatePoint { get; set; }
        public Vector3 WallPoint { get; set; }
        public Vector3 WallInward { get; set; }
        public GameObject Ladder { get; set; }
        public Vector3 LadderFoot { get; set; }
        public Vector3 LadderTop { get; set; }
        public Transform Companion { get; set; }
        public Transform[] FrontClimbers { get; set; }
        public bool KeepPlayerPose { get; set; }
        internal CampaignChapter PreviousChapter { get; set; }
    }

    internal readonly struct CampaignOrderRecord
    {
        internal readonly string Title, Text;

        internal CampaignOrderRecord(string title, string text)
        {
            Title = title;
            Text = text;
        }
    }

    public readonly struct CampaignLine
    {
        public readonly string Speaker, Text, Clip;
        public readonly float Duration;

        public CampaignLine(string speaker, string text, float seconds = 2f, string clip = null)
        {
            Speaker = speaker;
            Text = text;
            Duration = seconds;
            Clip = string.IsNullOrEmpty(clip) ? BuildClipName(speaker, text) : clip;
        }

        private static string BuildClipName(string speaker, string text)
        {
            byte[] input = Encoding.UTF8.GetBytes((speaker ?? string.Empty) + "\n" + (text ?? string.Empty));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(input);
                var name = new StringBuilder("line_");
                for (int i = 0; i < 12; i++)
                    name.Append(digest[i].ToString("x2"));
                return name.ToString();
            }
        }
    }

    public abstract class CampaignChapter : MonoBehaviour
    {
        protected abstract int Number { get; }
        protected abstract string Title { get; }
        protected abstract void BuildStage();
        protected abstract void Step(float dt, CampaignInput input);

        private const float EyeHeight = 1.66f;
        private const int PlayerLayer = 2;
        private const float ObjectiveNoticeSeconds = 4f;
        private const float ObjectiveNoticeFadeSeconds = .45f;
        internal const float FieldHudFadeThreshold = .72f;
        private const float TaskNoticeSeconds = 2.85f;
        private CharacterController player;
        private AudioSource ambience, effects, voice;
        private CampaignHud hud;
        private ChapterPreferences preferences;
        private float ambienceGain = 1f;
        private CampaignLine[] dialogue = Array.Empty<CampaignLine>();
        private int nextLine;
        private float subtitleRemaining;
        private float objectiveNoticeRemaining;
        private float noticeRemaining;
        private float yaw, pitch, fallSpeed, stepTime;
        private bool ready, qaDriven, pause, orders, continuousEntry, enteringNextChapter;
        private Vector3 entryFeet, entryLook, entryCameraPosition;
        private Quaternion entryCameraRotation;
        private int entryBattleSample;
        private Rect walkBounds = Rect.MinMaxRect(-39f, -28f, 39f, 93f);
        private List<CampaignOrderRecord> knownOrders = new List<CampaignOrderRecord>(5);

        protected CampaignFieldArt Field { get; private set; }
        protected Camera Eye { get; private set; }
        protected CampaignBattlefieldHandoff Incoming { get; private set; }
        protected Vector3 Feet => player.transform.position;
        protected ChapterStage PreviousRally { get; private set; }
        protected bool DialoguePlaying => subtitleRemaining > 0;
        internal int ChapterNumber => Number;
        internal string ChapterTitle => Title;
        internal string ChapterHeading => ChapterNumber switch
        {
            2 => "第二章 · " + Title,
            3 => "第三章 · " + Title,
            4 => "第四章 · " + Title,
            5 => "第五章 · " + Title,
            _ => Title
        };
        internal string CurrentObjective { get; private set; } = string.Empty;
        internal float ObjectiveNoticeOpacity => pause || orders || IsFinished || ScreenFade >= FieldHudFadeThreshold
            ? 0f : Mathf.Clamp01(objectiveNoticeRemaining / ObjectiveNoticeFadeSeconds);
        internal string CurrentHint { get; private set; } = string.Empty;
        internal string CurrentControls { get; private set; } = "WASD 移动    鼠标 观察    Shift 快跑    E 互动    Tab 军令    Esc 暂停";
        internal string CurrentSpeaker { get; private set; } = string.Empty;
        internal string CurrentSubtitle { get; private set; } = string.Empty;
        internal string LoreTitle { get; private set; } = string.Empty;
        internal string LoreText { get; private set; } = string.Empty;
        internal IReadOnlyList<CampaignOrderRecord> KnownOrders => knownOrders;
        internal string CompletionNotice { get; private set; } = string.Empty;
        internal float CompletionNoticeOpacity => Mathf.Clamp01(noticeRemaining / .37f);
        internal float ActionProgress { get; private set; } = -1f;
        internal float BalanceDeflection { get; private set; } = float.NaN;
        internal float DragProgress { get; private set; } = -1f;
        internal bool FieldHudSuppressed { get; private set; }
        internal bool AimHudSuppressed { get; private set; }
        internal float ScreenFade { get; private set; }
        internal Vector3? FocusPoint { get; private set; }
        internal string FocusAction { get; private set; } = string.Empty;
        internal bool FocusActionReady { get; private set; }
        internal Camera ViewCamera => Eye;
        internal bool IsContinuousEntry => continuousEntry;
        internal CampaignBattlefieldHandoff HandoffEvidence => Incoming;
        internal Vector3 CurrentFeet => Feet;
        internal bool IsFinished { get; private set; }
        internal bool IsHandoffPending => enteringNextChapter;
        internal bool IsPaused => pause;
        internal bool OrdersOpen => orders;
        internal ChapterPreferences CurrentPreferences => qaDriven || Application.isEditor
            ? preferences : preferences.WithDisplay(Screen.width, Screen.height, Screen.fullScreen);

        private void Awake()
        {
            Time.timeScale = 1f;
            Field = Incoming?.WorldField ?? new CampaignFieldArt(transform, Title, withBackdrop: !IsContinuousEntry);
            Eye = Child("玩家 · 镜头").AddComponent<Camera>();
            Eye.gameObject.tag = "MainCamera";
            Eye.gameObject.AddComponent<AudioListener>();
            Eye.fieldOfView = 62f;
            Eye.nearClipPlane = .055f;
            Eye.farClipPlane = 220f;
            Eye.allowHDR = true;
            Eye.gameObject.AddComponent<BattlefieldImage>();

            player = Child("玩家 · 碰撞").AddComponent<CharacterController>();
            player.gameObject.layer = PlayerLayer;
            player.radius = .30f;
            player.height = 1.78f;
            player.center = Vector3.up * .9f;
            player.stepOffset = .31f;
            player.minMoveDistance = 0f;
            player.slopeLimit = 48f;
            player.skinWidth = .035f;

            if (!IsContinuousEntry)
                preferences = ChapterPreferences.Load();
            AudioListener.volume = preferences.Master;
            ambience = Child("战场 · 底声").AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.volume = .33f * preferences.Ambience;
            ambience.clip = Resources.Load<AudioClip>("WorldAudio/battle");
            if (ambience.clip != null)
            {
                ambience.timeSamples = Mathf.Clamp(entryBattleSample, 0, ambience.clip.samples - 1);
                ambience.Play();
            }
            effects = Child("动作 · 音效").AddComponent<AudioSource>();
            effects.volume = preferences.Effects;
            effects.playOnAwake = false;
            voice = Child("人物 · 对白").AddComponent<AudioSource>();
            voice.playOnAwake = false;
            hud = gameObject.AddComponent<CampaignHud>();
            hud.Initialize(this);
            BuildStage();
            if (Incoming?.KeepPlayerPose == true)
            {
                if (!walkBounds.Contains(new Vector2(entryFeet.x, entryFeet.z)))
                    SetWalkBounds(Rect.MinMaxRect(
                        Mathf.Min(walkBounds.xMin, entryFeet.x - .4f), Mathf.Min(walkBounds.yMin, entryFeet.z - .4f),
                        Mathf.Max(walkBounds.xMax, entryFeet.x + .4f), Mathf.Max(walkBounds.yMax, entryFeet.z + .4f)));
                PlacePlayer(entryFeet, entryLook);
                Eye.transform.SetPositionAndRotation(entryCameraPosition, entryCameraRotation);
                MirrorCameraHeading();
            }
            else if (IsContinuousEntry && Incoming == null)
                PlacePlayer(entryFeet, entryLook);
            else if (Eye.transform.position == Vector3.zero)
                PlacePlayer(Vector3.up * .04f, Vector3.forward * 5f + Vector3.up * EyeHeight);
            Physics.SyncTransforms();
            if (Incoming != null)
                Incoming.PreviousChapter = null;
            ready = true;
            UpdateCursor();
        }

        internal void ConfigureContinuousEntry(ChapterStage rally, Vector3 feet, Vector3 look, ChapterPreferences settings, int battleSample)
        {
            if (ready)
                throw new InvalidOperationException("Configure the handoff before activating the chapter.");
            PreviousRally = rally;
            continuousEntry = true;
            entryFeet = feet;
            entryLook = look;
            preferences = settings;
            entryBattleSample = battleSample;
            UnlockOrder("金鼓旌旗", "“言不相闻，故为金鼓；视不相见，故为旌旗。”\n《孙子·军争》\n\n喊话未必传得到每个人，金鼓与旌旗帮助军队统一行动。你循旗归队，体验的就是这种作用。");
        }

        protected void EnterChapter<T>(CampaignBattlefieldHandoff handoff, T prepared = null) where T : CampaignChapter
        {
            if (enteringNextChapter)
                return;
            enteringNextChapter = true;
            var controller = prepared == null ? new GameObject(typeof(T).Name) : prepared.gameObject;
            controller.SetActive(false);
            controller.transform.SetParent(null, true);
            var next = prepared == null ? controller.AddComponent<T>() : prepared;
            next.continuousEntry = true;
            next.Incoming = handoff;
            next.PreviousRally = PreviousRally;
            next.knownOrders = knownOrders;
            next.preferences = preferences;
            next.entryFeet = Feet;
            next.entryCameraPosition = Eye.transform.position;
            next.entryCameraRotation = Eye.transform.rotation;
            next.entryLook = next.entryCameraPosition + Eye.transform.forward * 8f;
            next.entryBattleSample = ambience.clip != null && ambience.clip.name == "battle" ? ambience.timeSamples : 0;
            next.qaDriven = qaDriven;
            handoff.PreviousChapter = this;
            handoff.WorldField ??= Field;
            handoff.WorldField.Root.SetParent(controller.transform, true);
            gameObject.SetActive(false);
            controller.SetActive(true);
            Destroy(gameObject);
        }

        private GameObject Child(string title)
        {
            var child = new GameObject(title);
            child.transform.SetParent(transform, false);
            return child;
        }

        private void Update()
        {
            if (!ready || qaDriven)
                return;
            if (hud != null && hud.SettingsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                    hud.CloseSettings();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (orders)
                    SetOrders(false);
                else if (!IsFinished)
                    SetPause(!pause);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SetOrders(!orders);
                return;
            }
            if (IsFinished && !orders && Input.GetKeyDown(KeyCode.Return))
            {
                Continue();
                return;
            }
            if (pause || orders || IsFinished)
                return;

            var move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S));
            var look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            var input = new CampaignInput(move, look, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Input.GetKeyDown(KeyCode.E), Input.GetKey(KeyCode.E), Input.GetMouseButtonDown(0), Input.GetMouseButton(1),
                Input.GetKeyDown(KeyCode.Space), Input.GetMouseButton(0));
            Tick(Mathf.Min(Time.unscaledDeltaTime, .10f), input);
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);

        private void Tick(float dt, CampaignInput input)
        {
            if (IsFinished || orders || pause || enteringNextChapter)
                return;
            if (objectiveNoticeRemaining > 0f && ScreenFade < FieldHudFadeThreshold)
                objectiveNoticeRemaining = Mathf.Max(0f, objectiveNoticeRemaining - dt);
            if (noticeRemaining > 0f)
            {
                noticeRemaining = Mathf.Max(0f, noticeRemaining - dt);
                if (noticeRemaining == 0f)
                    CompletionNotice = string.Empty;
            }
            AdvanceDialogue(dt);
            Step(dt, input);
        }

        protected void Walk(float dt, CampaignInput input, Func<Vector3, bool> allowsHorizontal = null)
        {
            yaw = Mathf.Repeat(yaw + input.Look.x * 2.1f * preferences.Sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - input.Look.y * 2.07f * preferences.Sensitivity, -72f, 74f);
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            Vector2 move = Vector2.ClampMagnitude(input.Move, 1f);
            float speed = input.Sprint ? 4.65f : 3.15f;
            Vector3 travel = rotation * new Vector3(move.x, 0, move.y) * (speed * dt);
            Vector3 start = Feet;
            travel.x = Mathf.Clamp(start.x + travel.x, walkBounds.xMin, walkBounds.xMax) - start.x;
            travel.z = Mathf.Clamp(start.z + travel.z, walkBounds.yMin, walkBounds.yMax) - start.z;
            if (allowsHorizontal != null && travel.sqrMagnitude > .000001f && !allowsHorizontal(start + travel))
                travel = Vector3.zero;
            fallSpeed = player.isGrounded ? -2.35f : Mathf.Max(-20f, fallSpeed - 18f * dt);
            travel.y = fallSpeed * dt;
            Physics.SyncTransforms();
            player.Move(travel);
            if (Feet.y < -3f)
                PlacePlayer(new Vector3(start.x, .12f, start.z), start + Eye.transform.forward * 6f + Vector3.up * EyeHeight);
            Eye.transform.SetPositionAndRotation(Feet + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0));
            stepTime -= dt;
            if (player.isGrounded && (Vector3.ProjectOnPlane(Feet - start, Vector3.up)).sqrMagnitude > .0001f && stepTime <= 0f)
            {
                stepTime = input.Sprint ? .36f : .52f;
                Effect("steps", input.Sprint ? .36f : .24f);
            }
        }

        protected void SetWalkBounds(Rect bounds) => walkBounds = bounds;

        protected void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            player.enabled = false;
            player.transform.position = feet;
            player.enabled = true;
            fallSpeed = 0f;
            SetCamera(feet + Vector3.up * EyeHeight, lookAt);
            MirrorCameraHeading();
        }

        protected void SetCamera(Vector3 position, Vector3 lookAt)
        {
            Vector3 heading = lookAt - position;
            if (heading.sqrMagnitude > .001f)
                Eye.transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
            else
                Eye.transform.position = position;
        }

        private void MirrorCameraHeading()
        {
            Vector3 angles = Eye.transform.rotation.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.DeltaAngle(0, angles.x);
        }

        protected bool LooksAt(Vector3 point, float range = 2.9f)
        {
            Vector3 difference = point - Eye.transform.position;
            float distance = difference.magnitude;
            if (distance > range || distance < .02f || Vector3.Dot(Eye.transform.forward, difference / distance) < .72f)
                return false;
            return distance < .42f || !Physics.Raycast(Eye.transform.position, difference / distance,
                distance - .42f, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        }

        protected void Objective(string text)
        {
            text ??= string.Empty;
            if (string.Equals(CurrentObjective, text, StringComparison.Ordinal))
                return;

            CurrentObjective = text;
            objectiveNoticeRemaining = text.Length > 0 ? ObjectiveNoticeSeconds : 0f;
        }
        protected void Hint(string text) => CurrentHint = text;
        protected void Controls(string text) => CurrentControls = text;
        protected void Progress(float amount = -1f) => ActionProgress = amount < 0f ? -1f : Mathf.Clamp01(amount);
        protected void Fade(float amount) => ScreenFade = Mathf.Clamp01(amount);
        protected void SuppressFieldHud(bool value) => FieldHudSuppressed = value;
        protected void SuppressAimHud(bool value) => AimHudSuppressed = value;
        protected void BalanceGauge(float lean = float.NaN) => BalanceDeflection = Mathf.Clamp(lean, -1f, 1f);
        protected void DragArc(float amount = -1f) => DragProgress = amount < 0f ? -1f : Mathf.Clamp01(amount);

        protected void InteractionPoint(Vector3? point, string action = "", bool available = false)
        {
            FocusPoint = point;
            FocusAction = action;
            FocusActionReady = available;
        }

        protected void Say(string speaker, string text, float duration = 2f) => PlayLines(new CampaignLine(speaker, text, duration));

        protected void PlayLines(params CampaignLine[] lines)
        {
            dialogue = lines ?? Array.Empty<CampaignLine>();
            nextLine = 0;
            OpenNextLine();
        }

        private void AdvanceDialogue(float dt)
        {
            if (subtitleRemaining <= 0f)
                return;
            subtitleRemaining -= dt;
            if (subtitleRemaining <= 0f)
                OpenNextLine();
        }

        private void OpenNextLine()
        {
            voice.Stop();
            if (nextLine >= dialogue.Length)
            {
                CurrentSpeaker = CurrentSubtitle = string.Empty;
                subtitleRemaining = 0f;
                return;
            }
            CampaignLine line = dialogue[nextLine++];
            CurrentSpeaker = line.Speaker;
            CurrentSubtitle = line.Text;
            subtitleRemaining = Mathf.Max(.75f, line.Duration);
            if (!string.IsNullOrEmpty(line.Clip))
            {
                voice.clip = Resources.Load<AudioClip>("Voice/" + line.Clip);
                if (voice.clip != null)
                {
                    subtitleRemaining = Mathf.Max(subtitleRemaining, voice.clip.length + .15f);
                    voice.Play();
                }
            }
        }

        protected void Effect(string cue, float volume = .6f)
        {
            AudioClip clip = Resources.Load<AudioClip>("WorldAudio/" + cue);
            if (clip != null)
                effects.PlayOneShot(clip, volume);
        }

        protected void BlendAmbience(string cue, float gain)
        {
            ambienceGain = Mathf.Clamp01(gain);
            ambience.volume = .33f * preferences.Ambience * ambienceGain;
            if (string.IsNullOrEmpty(cue) || (ambience.clip != null && ambience.clip.name == cue))
                return;

            var track = Resources.Load<AudioClip>("WorldAudio/" + cue);
            if (track == null)
                return;
            ambience.clip = track;
            ambience.Play();
        }

        protected void AnnounceTaskCompletion(string label, string loreTitle = "", string loreText = "")
        {
            CompletionNotice = label;
            noticeRemaining = TaskNoticeSeconds;
            if (!string.IsNullOrEmpty(loreTitle))
                UnlockOrder(loreTitle, loreText);
            Effect("task-complete", .82f);
        }

        protected void UnlockOrder(string title, string text)
        {
            LoreTitle = title;
            LoreText = text;
            if (!knownOrders.Exists(order => order.Title == title))
                knownOrders.Add(new CampaignOrderRecord(title, text));
        }

        protected void Complete(string loreTitle, string loreText) => FinishCampaign(loreTitle, loreText);

        protected void FinishCampaign(string loreTitle, string loreText)
        {
            if (IsFinished)
                return;
            UnlockOrder(loreTitle, loreText);
            Objective(string.Empty);
            ActionProgress = -1f;
            InteractionPoint(null);
            IsFinished = true;
            Hint(string.Empty);
            UpdateCursor();
        }

        internal void SetOrders(bool value)
        {
            orders = value;
            SetPlayback();
        }

        internal void SetPause(bool value)
        {
            pause = value;
            SetPlayback();
        }

        internal ChapterPreferences ApplyPreferences(ChapterPreferences requested)
        {
            ChapterPreferences applied = requested.WithSupportedDisplay(ChapterPreferences.AvailableDisplaySizes());
            preferences = applied;
            AudioListener.volume = applied.Master;
            ambience.volume = .33f * applied.Ambience * ambienceGain;
            effects.volume = applied.Effects;

            if (!qaDriven && !Application.isEditor
                && (Screen.width != applied.Width || Screen.height != applied.Height || Screen.fullScreen != applied.Fullscreen))
            {
                FullScreenMode mode = applied.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Screen.SetResolution(applied.Width, applied.Height, mode);
            }

            if (!qaDriven)
                applied.Save();
            return applied;
        }

        private void SetPlayback()
        {
            bool frozen = orders || pause;
            Time.timeScale = frozen ? 0f : 1f;
            if (frozen)
            {
                ambience.Pause();
                effects.Pause();
                voice.Pause();
            }
            else
            {
                ambience.UnPause();
                effects.UnPause();
                voice.UnPause();
            }
            UpdateCursor();
        }

        private void UpdateCursor()
        {
            bool capture = !qaDriven && !pause && !orders && !IsFinished;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && ready && !qaDriven && !IsFinished && !orders)
                SetPause(true);
        }

        private void OnDestroy()
        {
            if (!enteringNextChapter)
                Time.timeScale = 1f;
        }

        internal void Replay() => CampaignNavigation.Load(Number);

        internal void Continue()
        {
            if (IsFinished)
                CampaignNavigation.Load(1);
        }

        internal void EnableQa()
        {
            qaDriven = true;
            pause = orders = false;
            SetPlayback();
        }

        internal void QaAim(Vector3 point)
        {
            if (!qaDriven)
                throw new InvalidOperationException("Enable campaign QA before aiming.");
            SetCamera(Eye.transform.position, point);
            MirrorCameraHeading();
        }

        internal void QaTick(float dt, CampaignInput input = default)
        {
            if (!qaDriven)
                throw new InvalidOperationException("Enable campaign QA before supplying input.");
            Tick(dt, input);
        }
    }

    internal static class CampaignNavigation
    {
        private static readonly string[] Scenes = { "ChapterOne", "ChapterTwo", "ChapterThree", "ChapterFour", "ChapterFive" };

        internal static bool CanLoad(int chapter) => chapter >= 1 && chapter <= Scenes.Length &&
            Application.CanStreamedLevelBeLoaded(Scenes[chapter - 1]);

        internal static void Load(int chapter)
        {
            if (!CanLoad(chapter))
                return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Scenes[chapter - 1]);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LaunchRequestedChapter()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-wancheng-start-chapter");
            if (index >= 0 && index + 1 < arguments.Length && int.TryParse(arguments[index + 1], out int chapter) &&
                CanLoad(chapter) && SceneManager.GetActiveScene().name != Scenes[chapter - 1])
                Load(chapter);
        }
    }
}
