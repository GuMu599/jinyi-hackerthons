using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;

namespace Wancheng
{
    internal sealed class ChapterOneAcceptance : MonoBehaviour
    {
        private ChapterOneGame game;
        private string evidence;
        private int passed;
        private bool continueToCampaign;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(arguments, "-wancheng-qa");
            if (option < 0 || option + 1 >= arguments.Length)
                return;

            var review = new GameObject("Chapter One acceptance").AddComponent<ChapterOneAcceptance>();
            review.game = FindObjectOfType<ChapterOneGame>();
            review.evidence = Path.GetFullPath(arguments[option + 1]);
            Directory.CreateDirectory(review.evidence);
        }

        private IEnumerator Start()
        {
            yield return null;
            var review = Exercise();
            while (true)
            {
                bool step;
                try
                {
                    step = review.MoveNext();
                }
                catch (Exception error)
                {
                    Write($"FAIL {error}");
                    Application.Quit(1);
                    yield break;
                }

                if (!step)
                    break;
                yield return review.Current;
            }

            Write($"PASS {passed} checks at {Screen.width}×{Screen.height}, {SystemInfo.graphicsDeviceName}");
            if (!continueToCampaign)
                Application.Quit();
        }

        private IEnumerator Exercise()
        {
            Check(game != null, "Scene enters through the normal Chapter One controller");
            game.EnableQaDriver();
            bool hasFollowingTask = CampaignNavigation.CanLoad(2);
            continueToCampaign = hasFollowingTask &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-wancheng-campaign-qa") >= 0;
            Check(game.Hud.Mode == ChapterView.Title, "Title is the startup screen");
            CheckBattlefieldAssets();
            CheckPaperUiAssets();
            Check(Resources.LoadAll<AudioClip>("Voice").Length == 99, "The campaign includes all 19 Chapter One clips and 80 unique later dialogue clips");
            var movementData = Resources.Load<TextAsset>("TeammateLocomotion");
            Check(movementData != null && movementData.text.Contains("d782d96cd4a4ea97e75de6c28fc8e480f198892e"),
                "The shipped movement data comes from the requested GitHub commit");
            var fieldMarchers = FindObjectsOfType<ChapterDistantMarch>();
            Check(fieldMarchers.Length == 12 && fieldMarchers.Count(marcher => marcher.UsesImportedLocomotion) == 10,
                "Ten field soldiers, including the flag carrier, use the imported movement while injured soldiers keep their own gait");
            var battlefieldModels = FindObjectsOfType<ChapterArmyModel>();
            Check(battlefieldModels.Length == 21 && battlefieldModels.All(model => ArmyAppearanceAcceptance.IsEquipped(model.transform, false)),
                "All 21 battlefield soldiers render the supplied detailed mesh and allied armor palette");
            var party = new[] { game.Stage.WuCheng, game.Stage.ZhaoPing, game.Stage.Corporal, game.Stage.CartSoldier };
            Check(party.All(member => ArmyAppearanceAcceptance.IsEquipped(member, false) && member.GetComponent<ChapterNameTag>() != null),
                "All four named reunion characters keep their name anchors and wear allied armor from the supplied model");
            var partyClothes = party.Select(member => member.GetComponent<ChapterArmyModel>().VisibleRenderers
                .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy)
                .SelectMany(renderer => renderer.sharedMaterials)
                .FirstOrDefault(material => material != null && material.name == member.name + " · 染布")).ToArray();
            Check(partyClothes.All(cloth => cloth != null && cloth.mainTexture != null) &&
                  partyClothes.Select(cloth => cloth.color).Distinct().Count() == party.Length &&
                  party.All(member => ArmyAppearanceAcceptance.HasVisibleMesh(member.Find("布衣与甲/剧情服装 · " + member.name))),
                "Each of the four companions renders a different textured cloth dye and a role-specific costume mesh");
            Check(ArmyAppearanceAcceptance.HasNamedVisibleMesh(game.Stage.Corporal, "伍长 · 素材长矛") &&
                  ArmyAppearanceAcceptance.HasNamedVisibleMesh(game.Stage.WuCheng, "吴成 · 束在腰侧的带鞘刀") &&
                  ArmyAppearanceAcceptance.HasNamedVisibleMesh(game.Stage.PassingSoldier, "别队士兵 · 背负反曲弓"),
                "The corporal, Wu Cheng and the passing soldier render their supplied spear, sheathed blade and bow");
            var runner = fieldMarchers.Single(marcher => marcher.name == "倒地时从近处跑过的同袍");
            var walker = fieldMarchers.Single(marcher => marcher.name == "沿外沿掉队的人影");
            yield return new WaitForEndOfFrame();
            Check(game.Hud.QaUsesAuthoredUi, "The player renders the reference kit's authored interface layers");
            Capture("01-title");

            ChapterPreferences original = game.Preferences;
            game.Hud.QaOpenSettings();
            Check(game.Hud.Mode == ChapterView.Settings, "Settings opens from the title screen");
            yield return new WaitForEndOfFrame();
            Capture("01b-settings");
            ChapterPreferences revised = original.WithAudio(0.72f, 0.46f, 0.67f).WithSensitivity(0.75f);
            game.Hud.QaSetSettingsDraft(revised);
            Check(Mathf.Approximately(game.Preferences.Master, original.Master), "A settings edit stays in the draft until applied");
            game.Hud.QaApplySettings();
            Check(Mathf.Approximately(game.Preferences.Master, revised.Master)
                && Mathf.Approximately(AudioListener.volume, revised.Master)
                && Mathf.Approximately(game.Preferences.Ambience, revised.Ambience)
                && Mathf.Approximately(game.Preferences.Effects, revised.Effects), "Applying settings updates the audio controls");
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.Mode == ChapterView.Title, "Escape from title settings returns to the title screen");

            game.QaTick(0.10f, start: true);
            AdvanceUntil(() => game.Phase == ChapterPhase.Wake, 4f);
            Check(game.Hud.Mode == ChapterView.Cinematic && !game.Hud.OrderVisible && game.Hud.AnswerAnchor == null &&
                  string.IsNullOrEmpty(game.Hud.Subtitle), "The opening holds on silent breathing without playable overlays");
            var lens = game.ViewCamera.GetComponent<BattlefieldImage>();
            game.QaTick(.16f);
            Check(lens.EyeOpening < .12f && lens.FocusBlur > .78f && string.IsNullOrEmpty(game.Hud.Subtitle),
                "Opening begins with near-closed eyes and defocus before the first voice");
            yield return new WaitForEndOfFrame();
            Capture("02-eyes-closed");
            AdvanceUntil(() => game.PhaseElapsed >= .55f, .9f);
            Check(lens.EyeOpening > .30f && lens.EyeOpening < .76f && lens.FocusBlur > .5f,
                "Eyelids open partway while the battlefield is still blurred");
            yield return new WaitForEndOfFrame();
            Check(runner.ActiveImportedClip == "Sprint_Loop" && runner.CurrentImportedPhase > 0.05f,
                "The close runner plays the teammate's sprint animation in the wake scene");
            Capture("02-battlefield-wake");
            float openingAperture = lens.EyeOpening;
            foreach (object frame in CaptureGait(runner, "Sprint_Loop", "02a-sprint", sample =>
            {
                if (sample == 3)
                {
                    Check(lens.EyeOpening > openingAperture + .06f && string.IsNullOrEmpty(game.Hud.Subtitle),
                        "The field opens further during the silent first breath");
                    Capture("02c-eyes-partly-open");
                }
                else if (sample == 7)
                {
                    Check(lens.EyeOpening < openingAperture - .18f && lens.FocusBlur > .4f && string.IsNullOrEmpty(game.Hud.Subtitle),
                        "A visible blink closes the field again before any call");
                    Capture("02d-wake-blink");
                }
            }))
                yield return frame;
            AdvanceUntil(() => game.PhaseElapsed >= 1.95f, .9f);
            Check(game.Phase == ChapterPhase.Wake && string.IsNullOrEmpty(game.Hud.Subtitle),
                "The wake remains quiet through almost two seconds of first-person orientation");
            AdvanceUntil(() => !string.IsNullOrEmpty(game.Hud.Subtitle), 2f);
            Check(game.Phase == ChapterPhase.Wake && game.PhaseElapsed >= 2.18f && game.PhaseElapsed <= 2.4f &&
                  game.Hud.Speaker == "吴成" && game.Hud.Subtitle == "陈安！", "Wu Cheng's original first call starts after the breathing beat");
            AdvanceUntil(() => game.PhaseElapsed >= 3.06f, 1.3f);
            Check(lens.EyeOpening > .97f && lens.FocusBlur < .06f, "The wake focus clears gradually before the remaining lines");
            yield return new WaitForEndOfFrame();
            Capture("02e-wake-focus-clear");
            CheckRemainingWakeLines();

            var memory = game.GetComponentInChildren<VideoPlayer>();
            Check(memory != null && memory.source == VideoSource.Url && File.Exists(new Uri(memory.url).LocalPath),
                "The family memory plays from the shipped MP4 at its installed filesystem path");
            float prepareDeadline = Time.realtimeSinceStartup + 15f;
            while (!memory.isPrepared && Time.realtimeSinceStartup < prepareDeadline)
                yield return null;
            Check(memory.isPrepared, "The family video decoder is ready before advancing the opening cut");

            AdvanceUntil(() => game.StoryCutActive && game.Hud.CinematicFade >= .999f, 20f);
            Check(game.Phase == ChapterPhase.Wake && string.IsNullOrEmpty(game.Hud.Subtitle),
                "The first flashback darkens the opening before moving the camera or speaking");
            AdvanceUntil(() => game.Phase == ChapterPhase.Memory, 2f);
            Check(game.StoryCutActive && game.Hud.CinematicFade >= .999f && string.IsNullOrEmpty(game.Hud.Subtitle),
                "The first flashback moves the camera beneath a fully black frame");
            yield return new WaitForEndOfFrame();
            Capture("02b-memory-cut-black");
            AdvanceTime(1.2f);
            Check(game.Phase == ChapterPhase.Memory && string.IsNullOrEmpty(game.Hud.Subtitle),
                "The memory uses the embedded video dialogue without old in-game subtitles");
            float startDeadline = Time.realtimeSinceStartup + 12f;
            while (game.Phase == ChapterPhase.Memory && (game.StoryCutActive || memory.time < 2d) &&
                   Time.realtimeSinceStartup < startDeadline)
            {
                game.QaTick(Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            Check(game.Phase == ChapterPhase.Memory && !game.StoryCutActive && memory.isPlaying &&
                  game.Hud.Mode == ChapterView.Cinematic && game.Hud.MemoryFrame == memory.targetTexture &&
                  !game.Hud.OrderVisible && game.Hud.CinematicFade < .01f && memory.audioTrackCount == 1 &&
                  memory.GetTargetAudioSource(0) != null && memory.length > 37d && memory.length < 38d,
                "The memory fades into the video with its own audio track and no gameplay HUD");
            yield return new WaitForEndOfFrame();
            Capture("03-family-memory");

            game.QaTick(0f, escape: true);
            double pausedTime = memory.time;
            yield return new WaitForSecondsRealtime(.30f);
            Check(game.Hud.Mode == ChapterView.Paused && !memory.isPlaying && Math.Abs(memory.time - pausedTime) < .10d,
                "Pausing a memory holds the video and its audio at the current position");
            game.QaTick(0f, escape: true);

            double memoryLength = memory.length;
            float memoryDeadline = Time.realtimeSinceStartup + (float)memoryLength + 8f;
            double lastMemoryTime = pausedTime;
            while (game.Phase == ChapterPhase.Memory && Time.realtimeSinceStartup < memoryDeadline)
            {
                lastMemoryTime = Math.Max(lastMemoryTime, memory.time);
                game.QaTick(Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            Check(lastMemoryTime >= memoryLength - .35d && game.Phase == ChapterPhase.Rise && game.StoryCutActive &&
                  game.Hud.CinematicFade >= .999f && game.Hud.MemoryFrame == null && string.IsNullOrEmpty(game.Hud.Subtitle),
                "The video resumes and plays through its ending before returning to the battlefield under black");
            AdvanceUntil(() => !game.StoryCutActive, 4f);
            Vector3 returnEye = game.ViewCamera.transform.position;
            AdvanceTime(.84f);
            Check(game.Phase == ChapterPhase.Rise && string.IsNullOrEmpty(game.Hud.Subtitle) &&
                  Vector3.Distance(returnEye, game.ViewCamera.transform.position) < .06f,
                "After returning from memory the player can take another breath close to the ground before rising");
            yield return new WaitForEndOfFrame();
            Capture("03a-wake-return-breath");
            AdvanceUntil(() => !string.IsNullOrEmpty(game.Hud.Subtitle), 3f);
            Check(game.Phase == ChapterPhase.Rise && game.PhaseElapsed >= 2.12f && game.PhaseElapsed <= 2.4f &&
                  game.Hud.Speaker == "伍长" && game.Hud.Subtitle == "散了就认这面旗，回运送队。",
                "The original recalled order plays after the post-memory breathing beat");

            AdvanceUntil(() => game.Phase == ChapterPhase.Searching, 95f);
            Check(game.Hud.Mode == ChapterView.Gameplay && game.Hud.OrderVisible && !game.Hud.OrderComplete,
                "After standing the correct order is active");
            Check(game.Hud.ShowsCurrentOrder, "The current order is pinned to the left-hand gameplay HUD");
            Vector3 eyeOffset = game.ViewCamera.transform.position - game.PlayerFeet;
            Check(Vector2.Distance(Vector2.zero, new Vector2(eyeOffset.x, eyeOffset.z)) < 0.02f && eyeOffset.y > 1.55f && eyeOffset.y < 1.75f,
                "The redesigned gameplay HUD keeps the camera at the player's first-person eye position");
            Vector3 initialHeading = game.ViewCamera.transform.forward;
            float originalYaw = game.ViewCamera.transform.eulerAngles.y;
            game.QaTick(0.04f, look: new Vector2(10f, 0f));
            float adjustedYaw = Mathf.DeltaAngle(originalYaw, game.ViewCamera.transform.eulerAngles.y);
            Check(Mathf.Abs(adjustedYaw - 21f * revised.Sensitivity) < 0.05f, "Mouse sensitivity changes the first-person camera response");
            Aim(game.ViewCamera.transform.position + initialHeading * 4f);
            Check(game.Hud.AnswerAnchor == null && !game.Stage.Cart.activeSelf,
                "From a distance the answer prompt and cart reveal are gated");
            game.QaTick(0.04f, interact: true);
            Check(game.Phase == ChapterPhase.Searching, "An E press at a distance cannot complete Q1");
            AdvanceTime(3.0f);
            Check(string.IsNullOrEmpty(game.Hud.SearchHint) && game.Hud.Speaker != "吴成",
                "The first view asks players to compare unit flags before supplying a bearing");
            yield return new WaitForSecondsRealtime(0.4f);
            Physics.SyncTransforms();
            var companyBanner = game.Stage.CompanyFlag.Find("随风织旗").GetComponent<Renderer>();
            Check(CanSeePoint(companyBanner.bounds.center), "The raised horizontal standard clears the intervening terrain from the standing start");
            Check(!CanSeePoint(game.Stage.WuCheng.position + Vector3.up * 1.6f),
                "Intervening terrain hides the squad even when the tall standard is visible");
            var wuName = game.Stage.WuCheng.GetComponent<ChapterNameTag>();
            Check(wuName != null && !wuName.TryProject(game.ViewCamera, out _),
                "The story nameplate stays hidden at a distance");
            Vector3 movingStandardAtStart = game.Stage.WrongFlagD.position;
            yield return new WaitForEndOfFrame();
            var passingSoldier = game.Stage.PassingSoldier.GetComponent<ChapterDistantMarch>();
            Check(passingSoldier.ActiveImportedClip == "Jog_Fwd_Loop", "The passer uses the imported jog while crossing the player's view");
            Check(walker.ActiveImportedClip == "Idle_Loop", "The delayed walker uses the imported idle before moving");
            Capture("04-find-the-flag");
            foreach (object frame in CaptureGait(passingSoldier, "Jog_Fwd_Loop", "04a-jog"))
                yield return frame;

            game.QaTick(0.04f, tab: true);
            Check(game.Hud.Mode == ChapterView.Orders && !game.Hud.OrderComplete, "Tab opens the active order");
            yield return new WaitForEndOfFrame();
            Capture("05-active-order");
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.Mode == ChapterView.Gameplay, "Escape closes the order page and returns to play");
            game.QaTick(0.04f, escape: true);
            Vector3 beforePause = game.PlayerFeet;
            game.QaTick(1f, move: Vector2.up, interact: true);
            Check(game.Hud.Mode == ChapterView.Paused && game.PlayerFeet == beforePause,
                "Pause prevents motion and interaction");
            yield return new WaitForEndOfFrame();
            Capture("06-pause");
            game.Hud.QaOpenSettings();
            game.QaTick(0.32f, move: Vector2.up);
            Check(game.Hud.Mode == ChapterView.Settings && game.PlayerFeet == beforePause && Time.timeScale == 0f,
                "Settings opened from pause keeps gameplay frozen");
            game.Hud.QaSetSettingsDraft(revised.WithAudio(0.25f, 0.2f, 0.1f));
            game.Hud.QaCloseSettings();
            Check(game.Hud.Mode == ChapterView.Paused && Mathf.Approximately(game.Preferences.Master, revised.Master),
                "Returning from pause settings discards unapplied changes");
            game.Hud.QaOpenSettings();
            game.Hud.QaSetSettingsDraft(original.WithAudio(0f, original.Ambience, original.Effects));
            game.Hud.QaApplySettings();
            game.Hud.QaCloseSettings();
            game.QaTick(0.04f, tab: true);
            Check(game.Hud.Mode == ChapterView.Orders && Time.timeScale == 0f, "The military order can be read while the game is paused");
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.Mode == ChapterView.Paused && game.PlayerFeet == beforePause,
                "Closing the order opened from pause returns to the pause menu");
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.Mode == ChapterView.Gameplay, "Escape resumes gameplay");
            Check(Mathf.Approximately(AudioListener.volume, 0f), "The route and drum can be checked with the game muted");

            float waitUntil = game.PhaseElapsed + 7.75f;
            AdvanceUntil(() => game.PhaseElapsed >= 4.28f, 3f);
            Check(game.Hud.ShowsCurrentOrder, "The current order remains visible after the old notice interval");
            yield return new WaitForEndOfFrame();
            Capture("06a-order-still-visible");
            game.QaTick(.04f, tab: true);
            Check(game.Hud.Mode == ChapterView.Orders && !game.Hud.OrderComplete,
                "Tab still opens the active military order while the field HUD is pinned");
            game.QaTick(.04f, tab: true);
            AdvanceUntil(() => game.PhaseElapsed >= waitUntil, 8f);
            Check(!game.Hud.DrumWaveIsVisible, "Waiting or observing in the original position never creates an automatic direction marker");
            AdvanceUntil(() => game.Hud.Subtitle == "陈安！往旗这边！", 20f);
            Check(game.Hud.Speaker == "吴成" && !string.IsNullOrEmpty(game.Hud.SoundDirection),
                "Wu Cheng's interrupted call keeps the document's exact full subtitle and a local direction");
            AdvanceTime(1.95f);
            Check(!game.Hud.DrumWaveIsVisible, "The story drum interrupts the shout without putting an arrow on the right route");
            AdvanceUntil(() => !string.IsNullOrEmpty(game.Hud.SearchHint), 38f);
            Check(game.Hud.AnswerAnchor == null && game.Phase == ChapterPhase.Searching,
                "Searching in place eventually surfaces an actionable clue without exposing the interaction target");
            Check(game.Hud.SearchHint.Contains("车辙"), "The recovery clue refers to the route's wheel marks");
            yield return new WaitForEndOfFrame();
            Check(Vector3.Distance(movingStandardAtStart, game.Stage.WrongFlagD.position) > 2f,
                "Another company carries its standard away from the opening position while the player is searching");
            Check(walker.ActiveImportedClip == "Idle_Loop", "The cross-file waits off the trail until the player approaches");
            Capture("06b-search-recovery");

            WalkToward(game.Stage.RouteFork.position);
            WalkToward(-11f, 14f);
            WalkToward(-12.4f, 16.6f);
            Aim(new Vector3(-16.9f, game.PlayerFeet.y + 1.08f, 14.65f));
            yield return new WaitForEndOfFrame();
            Capture("06c-field-engagement");
            yield return new WaitForSeconds(.42f);
            yield return new WaitForEndOfFrame();
            Capture("06d-field-engagement-followup");
            Aim(game.Stage.WrongFlagA.position + Vector3.up * 2f);
            AdvanceUntil(IsWrongFlagHint, 8f);
            Check(game.Phase == ChapterPhase.Searching && game.Hud.AnswerAnchor == null,
                "The left detachment shows the order's textual flag clue without ending Q1");
            yield return new WaitForEndOfFrame();
            Capture("07-wrong-flag");

            ReachUpperCrossing();
            Vector3 holdPoint = game.PlayerFeet;
            PushTowardUpperLookout(.24f);
            Check(Vector2.Distance(new Vector2(holdPoint.x, holdPoint.z), new Vector2(game.PlayerFeet.x, game.PlayerFeet.z)) < .04f,
                "Holding forward at the occupied trail does not walk through the crossing file");
            Check(game.Hud.SearchHint == ChapterRouteCrossing.WaitHint, "The local cue offers waiting and sidestepping at the blocked trail");
            yield return new WaitForEndOfFrame();
            Check(walker.ActiveImportedClip == "Walk_Loop", "The rear soldier visibly moves while the crossing is occupied");
            Capture("07a-crossing-wait");
            float blockedAt = game.PhaseElapsed;
            AdvanceUntil(() => game.Hud.SearchHint != ChapterRouteCrossing.WaitHint, 6f);
            Check(game.PhaseElapsed - blockedAt > 2f && game.Phase == ChapterPhase.Searching,
                "The tail passes and releases the shortcut in the same attempt");
            WalkToward(game.Stage.UpperRouteLookout.position);
            Aim(game.Stage.WrongFlagC.position + Vector3.up * 2f);
            yield return new WaitForEndOfFrame();
            Capture("07a-upper-lookout");

            WalkToward(-5f, 41f);
            WalkToward(game.Stage.ForwardDetachmentApproach.position);
            Aim(game.Stage.WrongFlagC.position + Vector3.up * 1.6f);
            game.QaTick(0.04f, interact: true);
            Check(game.Phase == ChapterPhase.Searching && game.Hud.AnswerAnchor == null && !game.Stage.Cart.activeSelf,
                "Walking directly toward the forward standard stops at a real wrong detachment and cannot finish the order");
            Check(!CanSeePoint(game.Stage.WuCheng.position + Vector3.up * 1.6f),
                "The built earthwork still conceals the transport squad from the forward detachment");
            AdvanceUntil(() => game.Hud.DrumWaveIsVisible, 14f);
            Vector3 wrongRoadEye = game.ViewCamera.transform.position;
            Vector3 towardDrum = game.Stage.CompanyDrum.position - wrongRoadEye;
            Aim(wrongRoadEye + Quaternion.AngleAxis(-22f, Vector3.up) * towardDrum);
            Check(game.Hud.DrumWaveScreenPosition.x > 0.59f,
                "The wrong-road ripple gives the right-hand bearing to the reachable return corner while audio is muted");
            yield return new WaitForSecondsRealtime(0.23f);
            yield return new WaitForEndOfFrame();
            Capture("06a-drum-wave-right");
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.Mode == ChapterView.Paused && !game.Hud.DrumWaveIsVisible,
                "Opening pause hides an active directional ripple");
            yield return new WaitForSecondsRealtime(1.45f);
            game.QaTick(0.04f, escape: true);
            Check(game.Hud.DrumWaveIsVisible && game.Hud.DrumWaveScreenPosition.x > 0.59f,
                "Resuming restores the directional ripple on the same bearing even after a long pause");
            Aim(wrongRoadEye + Quaternion.AngleAxis(22f, Vector3.up) * towardDrum);
            Check(game.Hud.DrumWaveScreenPosition.x < 0.41f, "Turning right makes the same reachable drum appear to the left");
            yield return new WaitForEndOfFrame();
            Capture("06a2-drum-wave-left");
            yield return new WaitForSeconds(1.5f);
            Check(!game.Hud.DrumWaveIsVisible, "The recovery ripple fades and leaves the player's view clear");

            WalkToward(-4.7f, 44f);
            WalkToward(game.Stage.RallyTurn.position);
            WalkToward(game.Stage.RallyView.position);
            Aim(companyBanner.bounds.center);
            Check(CanSeePoint(companyBanner.bounds.center), "The horizontal stripe is clearly visible from the east side of the earthwork");
            yield return new WaitForEndOfFrame();
            Capture("07b-recovered-flag");
            WalkToward(12.5f, 52f);
            Vector3 wu = game.Stage.WuCheng.position;
            Vector3 answerPosition = new Vector3(wu.x - 0.35f, 0, wu.z - 2f);
            WalkToward(answerPosition);
            Aim(game.PlayerFeet - Vector3.forward * 3f + Vector3.up * 1.6f);
            game.QaTick(0.05f, interact: true);
            Check(game.Hud.AnswerAnchor == null && game.Phase == ChapterPhase.Searching,
                "Facing away suppresses the prompt and prevents answering");
            Check(!wuName.TryProject(game.ViewCamera, out _), "The nearby nameplate stays hidden behind the camera");

            Vector3 cameraPosition = game.ViewCamera.transform.position;
            Vector3 targetDirection = (game.Stage.AnswerAnchor.position - cameraPosition).normalized;
            Vector3 cameraRight = Vector3.Cross(Vector3.up, targetDirection).normalized;
            Aim(cameraPosition + Quaternion.AngleAxis(-36f, cameraRight) * targetDirection * 4f);
            game.QaTick(0.04f, interact: true);
            Check(game.Hud.AnswerAnchor == null && game.Phase == ChapterPhase.Searching,
                "An offscreen answer target cannot be activated by pressing E");

            Aim(game.Stage.AnswerAnchor.position);
            game.QaTick(0.04f);
            Check(game.Hud.AnswerAnchor == game.Stage.AnswerAnchor, "The correct nearby target anchors the E prompt");
            Check(wuName.TryProject(game.ViewCamera, out Vector3 namePoint) &&
                  namePoint.y > game.ViewCamera.WorldToViewportPoint(game.Stage.AnswerAnchor.position).y,
                "The nearby story nameplate appears above the separate E prompt");
            Check(string.IsNullOrEmpty(game.Hud.SearchHint), "Finding the company clears any lingering search hint");
            Check(Mathf.Approximately(AudioListener.volume, 0f), "The upper route reaches the rally even after a wrong turn with audio muted");
            yield return new WaitForEndOfFrame();
            Capture("08-answer");

            game.QaTick(0.04f, interact: true);
            Check(game.Phase == ChapterPhase.Gathering && !game.Hud.OrderComplete && !game.Stage.Cart.activeSelf,
                "E starts squad formation without completing the order or exposing the cart early");
            AdvanceUntil(() => game.Phase == ChapterPhase.Reunion && !string.IsNullOrEmpty(game.Hud.Subtitle), 10f);
            Check(game.Hud.AnswerAnchor == null && game.Stage.Cart.activeSelf,
                "Answering starts the reunion, clears the action prompt and reveals the stalled cart");
            AdvanceTime(0.56f);
            yield return null;
            game.QaTick(0.04f);
            yield return new WaitForEndOfFrame();
            Check(game.Stage.WuCheng.GetComponent<ChapterFigureMotion>().ActiveImportedClip == "Idle_Talking_Loop",
                "The first reunion speaker uses the planted imported talking gesture.");
            Capture("09-reunion");

            AdvanceUntil(() => game.Phase == ChapterPhase.Completion, 95f);
            Check(game.Hud.OrderComplete && game.Hud.Status.Contains("已归队"),
                "The brief completion feedback follows the reunion dialogue");
            if (hasFollowingTask)
            {
                Check(game.Hud.Mode == ChapterView.Gameplay && game.Hud.Status.Contains("任务一完成"),
                    "The first task completes in the live first-person field.");
                Vector3 feetBefore = game.PlayerFeet;
                float yawBefore = game.ViewCamera.transform.eulerAngles.y;
                game.QaTick(0.06f, move: Vector2.down, look: new Vector2(8f, 0f));
                Vector3 travel = game.PlayerFeet - feetBefore;
                Check(new Vector2(travel.x, travel.z).sqrMagnitude > 0.004f &&
                      Mathf.Abs(Mathf.DeltaAngle(yawBefore, game.ViewCamera.transform.eulerAngles.y)) > 2f,
                    "Movement and look remain usable during the task completion notice.");
            }
            yield return new WaitForEndOfFrame();
            Capture("10-complete");

            if (!hasFollowingTask)
            {
                AdvanceUntil(() => game.Phase == ChapterPhase.Finished, 15f);
                Check(game.Hud.Mode == ChapterView.Finished, "The standalone chapter reaches its completion screen.");
                yield return new WaitForEndOfFrame();
                Capture("11-finished");
            }
            game.QaTick(0.04f, tab: true);
            Check(game.Hud.Mode == ChapterView.Orders && game.Hud.OrderComplete,
                "The completed order remains accessible after the reunion.");
            game.Hud.QaExpandOrder();
            yield return new WaitForEndOfFrame();
            Capture("12-completed-order");
            game.QaTick(0.04f, tab: true);
            Check(game.Hud.Mode == (hasFollowingTask ? ChapterView.Gameplay : ChapterView.Finished),
                "Closing completed orders with Tab returns to the previous view.");

            game.QaRestart();
            AdvanceUntil(() => game.Phase == ChapterPhase.Searching, 65f);
            WalkToward(game.Stage.RouteFork.position);
            WalkToward(-11f, 14f);
            ReachUpperCrossing();
            float detourAt = game.PhaseElapsed;
            WalkToward(-7f, game.PlayerFeet.z, sprint: true);
            WalkToward(-7f, 26.15f, sprint: true);
            Check(game.PlayerFeet.z > 25.9f && game.PhaseElapsed - detourAt < 2.25f && game.Phase == ChapterPhase.Searching,
                "Sidestepping the occupied upper trail passes the file before the direct shortcut would reopen");
            WalkToward(game.Stage.UpperRouteLookout.position);
            Check(game.PlayerFeet.z > 28.7f, "The sidestep rejoins the main raised route without restarting.");

            game.QaRestart();
            AdvanceUntil(() => game.Phase == ChapterPhase.Searching, 65f);
            WalkToward(13f, -10f);
            WalkToward(25f, -10f);
            AdvanceUntil(() => game.Hud.DrumWaveIsVisible, 8f);
            Check(!game.Hud.OrderComplete && game.Hud.AnswerAnchor == null,
                "Sustained travel away from both approaches surfaces a recovery drum without moving or completing the goal");
            yield return new WaitForSecondsRealtime(.24f);
            yield return new WaitForEndOfFrame();
            Capture("14-wide-detour");

            game.QaRestart();
            AdvanceUntil(() => game.Phase == ChapterPhase.Searching, 65f);
            Check(game.Hud.OrderVisible && !game.Hud.OrderComplete && !game.Stage.Cart.activeSelf,
                "Restart resets the search, company and cart before checking the other route");
            WalkToward(8f, 7f);
            WalkToward(17f, 15f);
            WalkToward(19f, 22.4f);
            Aim(game.Stage.WrongFlagB.position + Vector3.up * 2f);
            AdvanceUntil(IsWrongFlagHint, 8f);
            Check(game.Hud.AnswerAnchor == null && game.Phase == ChapterPhase.Searching,
                "The lower route's other detachment can be recognized and left on foot");
            yield return new WaitForEndOfFrame();
            Capture("13-lower-wrong-flag");
            WalkToward(19f, 27f);
            WalkToward(game.Stage.LowerRouteBend.position);
            Aim(new Vector3(18.3f, game.ViewCamera.transform.position.y, 41f));
            yield return new WaitForEndOfFrame();
            Capture("13a-lower-cart-track");
            WalkToward(19f, 39f);
            WalkToward(16.2f, 47.5f);
            WalkToward(12.5f, 52f);
            WalkToward(answerPosition);
            Aim(game.Stage.AnswerAnchor.position);
            game.QaTick(0.04f, interact: true);
            AdvanceUntil(() => game.Phase == ChapterPhase.Reunion, 8f);
            Check(game.Stage.Cart.activeSelf && Mathf.Approximately(AudioListener.volume, 0f),
                "The lower cart route reconnects at the same reunion with master audio muted");
            AdvanceUntil(() => game.Phase == (hasFollowingTask ? ChapterPhase.Completion : ChapterPhase.Finished), 95f);
            Check(game.Hud.OrderComplete, "Either route can finish the first task.");

            if (continueToCampaign)
            {
                game.QaTick(0.04f, tab: true);
                game.QaAllowCampaignEntry();
                AdvanceTime(2.2f);
                Check(game.Hud.Mode == ChapterView.Orders && !game.CampaignEntryStarted && !game.CompletionSignalSent,
                    "Leaving completed orders open holds the next task.");
                game.QaTick(0.04f, tab: true);
                AdvanceTime(0.70f);
                Check(game.Hud.Mode == ChapterView.Gameplay && game.Hud.Status.Contains("任务一完成") &&
                      !game.CampaignEntryStarted && game.CompletionSignalSent,
                    "Closing the order displays the nonblocking completion notice before the next task.");
                yield return new WaitForEndOfFrame();
                Capture("15-task-complete-after-orders");
                Transform cart = game.Stage.Cart.transform;
                Vector3 cartPosition = cart.position;
                Quaternion rebase = Quaternion.Euler(0, -cart.eulerAngles.y, 0);
                Vector3 expectedFeet = rebase * (game.PlayerFeet - cartPosition);
                Vector3 expectedForward = rebase * game.ViewCamera.transform.forward;
                AdvanceUntil(() => game.CampaignEntryStarted, 3f);
                CampaignChapterTwo next = FindObjectOfType<CampaignChapterTwo>();
                Check(next != null,
                    "The first task issues the second task automatically from the playable field.");
                Check(Vector3.Distance(next.CurrentFeet, expectedFeet) < .16f &&
                    Vector3.Angle(next.ViewCamera.transform.forward, expectedForward) < .1f && cart.gameObject.activeInHierarchy,
                    "Task two keeps the same player position, view direction and original cart.");
            }
        }

        private bool IsWrongFlagHint()
        {
            return game.Hud.SearchHint == "运送队的旗有一道宽横纹。";
        }

        private bool CanSeePoint(Vector3 point)
        {
            Physics.SyncTransforms();
            return !Physics.Linecast(game.ViewCamera.transform.position, point, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        private void CheckRemainingWakeLines()
        {
            var expected = new[]
            {
                ("赵平", "陈安，听见没有？"), ("吴成", "能动就应一声！"), ("赵平", "陈安！")
            };
            foreach (var (speaker, subtitle) in expected)
            {
                AdvanceUntil(() => string.IsNullOrEmpty(game.Hud.Subtitle), 10f);
                AdvanceTime(.20f);
                Check(game.Phase == ChapterPhase.Wake && string.IsNullOrEmpty(game.Hud.Subtitle),
                    "Each battlefield call leaves a short interval for the player to hear the surroundings");
                AdvanceUntil(() => !string.IsNullOrEmpty(game.Hud.Subtitle), 2f);
                Check(game.Phase == ChapterPhase.Wake && game.Hud.Speaker == speaker && game.Hud.Subtitle == subtitle,
                    $"Opening call keeps the original text and order for {speaker}: {subtitle}");
            }
        }

        private void CheckPaperUiAssets()
        {
            string[] paper = { "parchment", "settings-paper", "ink-brush", "paper-brush", "seal-ink", "flag-sketch" };
            Check(paper.All(name => Resources.Load<Texture2D>("PaperUi/" + name) != null),
                "Parchment, ink, seal and flag textures are included in the player");
            var typeface = Resources.Load<Font>("WanchengSerif");
            Check(typeface != null && typeface.HasCharacter('皖') && typeface.HasCharacter('军'),
                "The supplied Chinese serif font includes the essential interface glyphs");
        }

        private void CheckBattlefieldAssets()
        {
            const string wallAsset = "HSK_Wall_Straight_8m";
            bool kitInstalled = Resources.Load<GameObject>("WanchengKit/" + wallAsset) != null;
            var groups = FindObjectsOfType<LODGroup>();
            if (kitInstalled)
            {
                foreach (string id in new[] { wallAsset, "HSK_Tent_Soldier", "HSK_Palisade_8m" })
                {
                    var prefab = Resources.Load<GameObject>("WanchengKit/" + id);
                    Check(prefab != null && groups.Any(group => group.name.StartsWith(id, StringComparison.Ordinal) && group.lodCount == 3),
                        $"{id} is loaded from the supplied kit and is used with all three LODs");
                }
                int remainingTents = groups.Count(group => group.name.StartsWith("HSK_Tent_Soldier", StringComparison.Ordinal));
                Check(remainingTents == 1, "A single abandoned kit tent remains on the field");
                var wallSections = groups.Where(group => group.name.StartsWith(wallAsset, StringComparison.Ordinal)).ToArray();
                Check(wallSections.Length >= 14 && wallSections.All(group => group.name == $"{wallAsset} · 完整城垣"),
                    "All city wall sections use the intact parapet arrangement");
            }
            else
            {
                var wall = GameObject.Find("夯土基墙");
                Check(wall != null && wall.GetComponent<BoxCollider>() is BoxCollider collider && collider.enabled,
                    "The source handoff generates a solid earth wall when the kit is absent.");
            }

            var stage = game.Stage;
            var signs = new[] { stage.CompanyFlag, stage.WrongFlagA, stage.WrongFlagB, stage.WrongFlagC, stage.WrongFlagD };
            Check(signs.Distinct().Count() == signs.Length && signs.All(sign => sign != null && sign.GetComponentInChildren<Renderer>() != null),
                "Five individual standards are present in the playable world");
            Check(signs.All(sign => sign.Find("随风织旗").localPosition.y > 6f),
                "The five standards fly over six metres above their footing");
            Check(stage.UpperRouteLookout.position.y - stage.LowerRouteBend.position.y > 1f,
                "The upper lookout and lower cart track follow distinct terrain heights");
            CheckUnfallenCity();
        }

        private void CheckUnfallenCity()
        {
            var gate = GameObject.Find("皖城 · 合拢的双扇城门");
            var gateCollider = gate == null ? null : gate.GetComponent<BoxCollider>();
            Physics.SyncTransforms();
            Check(gateCollider != null && gateCollider.enabled && !gateCollider.isTrigger,
                "The unopened two-leaf city gate has solid geometry");
            Bounds gateBounds = gateCollider.bounds;
            var centerApproach = new Ray(gateBounds.center - Vector3.forward * 10f, Vector3.forward);
            Check(gateCollider.Raycast(centerApproach, out _, 12f),
                "The direct approach is physically closed at the center of the gate");
            Check(gateBounds.center.z - game.Stage.Standing.position.z >= 100f,
                "The standing start looks toward a city gate at least 100 metres into the distance");
            Check(gateBounds.center.z - game.Stage.CompanyFlag.position.z >= 40f,
                "The rally flag keeps a distinct distance from the city wall");
        }

        private void Aim(Vector3 focus)
        {
            game.QaPlacePlayer(game.PlayerFeet, focus);
        }

        private void ReachUpperCrossing()
        {
            WalkToward(-11f, 21f);
            PushTowardUpperLookout(1.22f);
            Check(game.PlayerFeet.z > 23.4f && game.PlayerFeet.z < 23.62f && game.Hud.SearchHint == ChapterRouteCrossing.WaitHint,
                "The marching file closes the raised trail at a real crossing point.");
        }

        private void PushTowardUpperLookout(float duration)
        {
            Vector3 mark = game.Stage.UpperRouteLookout.position;
            Aim(new Vector3(mark.x, game.ViewCamera.transform.position.y, mark.z));
            for (float elapsed = 0f; elapsed < duration; elapsed += 0.04f)
                game.QaTick(0.04f, move: Vector2.up);
        }

        private void WalkToward(Vector3 destination, bool sprint = false)
        {
            Aim(new Vector3(destination.x, game.ViewCamera.transform.position.y, destination.z));
            for (int step = 0; step < 240; step++)
            {
                Vector3 left = destination - game.PlayerFeet;
                left.y = 0;
                if (left.sqrMagnitude < 0.24f * 0.24f)
                    return;
                game.QaTick(0.04f, move: Vector2.up, sprint: sprint);
            }

            throw new InvalidOperationException($"Walk blocked on route to {destination}, player {game.PlayerFeet}.");
        }

        private void WalkToward(float x, float z, bool sprint = false)
        {
            WalkToward(new Vector3(x, 0, z), sprint);
        }

        private void AdvanceUntil(Func<bool> reached, float maximum)
        {
            for (float elapsed = 0f; !reached() && elapsed < maximum; elapsed += 0.08f)
                game.QaTick(0.08f);
            if (!reached())
                throw new InvalidOperationException($"Expected checkpoint not reached within {maximum}s. Phase: {game.Phase}. Subtitle: {game.Hud.Subtitle}");
        }

        private void AdvanceTime(float seconds)
        {
            const float tick = 0.04f;
            for (float elapsed = 0; elapsed < seconds; elapsed += tick)
                game.QaTick(tick);
        }

        private IEnumerable CaptureGait(ChapterDistantMarch marcher, string clip, string sequence, Action<int> reviewFrame = null)
        {
            const float frameStep = .10f;
            const int frameCount = 8;
            var model = marcher.GetComponent<ChapterArmyModel>();
            // Each visible calf mesh includes its boot in the supplied OBJ.
            Renderer left = model.VisibleRenderers.Single(renderer => renderer.name == "LeftLeg");
            Renderer right = model.VisibleRenderers.Single(renderer => renderer.name == "RightLeg");
            MeshCollider ground = game.Stage.WorldRoot.GetComponentsInChildren<MeshCollider>()
                .Single(collider => collider.name == "起伏场地网格");
            Transform person = marcher.transform;
            Vector3 leftStart = person.InverseTransformPoint(left.bounds.center);
            Vector3 rightStart = person.InverseTransformPoint(right.bounds.center);
            Vector3 previousPosition = person.position;
            float previousPhase = marcher.CurrentImportedPhase;
            float leftReach = 0f, rightReach = 0f, totalDistance = 0f;
            float nearestGround = float.PositiveInfinity;
            int inView = 0;
            bool continuous = true;

            for (int frame = 1; frame <= frameCount; frame++)
            {
                game.QaTick(frameStep);
                yield return new WaitForEndOfFrame();
                float distance = Vector3.ProjectOnPlane(person.position - previousPosition, Vector3.up).magnitude;
                float phaseDelta = Mathf.Repeat(marcher.CurrentImportedPhase - previousPhase, 1f);
                continuous &= marcher.ActiveImportedClip == clip && distance > .045f && distance < .60f &&
                              phaseDelta > .014f && phaseDelta < .50f;
                previousPosition = person.position;
                previousPhase = marcher.CurrentImportedPhase;
                totalDistance += distance;
                leftReach = Mathf.Max(leftReach, Vector3.Distance(person.InverseTransformPoint(left.bounds.center), leftStart));
                rightReach = Mathf.Max(rightReach, Vector3.Distance(person.InverseTransformPoint(right.bounds.center), rightStart));
                nearestGround = Mathf.Min(nearestGround, Mathf.Abs(GroundClearance(left, ground)),
                    Mathf.Abs(GroundClearance(right, ground)));
                Vector3 viewport = game.ViewCamera.WorldToViewportPoint(person.position + Vector3.up * .95f);
                if (viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f)
                    inView++;
                Capture($"{sequence}-{frame:D2}");
                reviewFrame?.Invoke(frame);
            }

            Check(continuous && leftReach > .12f && rightReach > .12f && inView >= frameCount / 2 && left.enabled && right.enabled,
                $"{marcher.name} advances through the imported {clip} cycle with both rendered feet moving in the gameplay camera");
            Write($"MOTION {sequence} · speed {totalDistance / (frameCount * frameStep):F2} m/s · estimated closest boot clearance {nearestGround:F3} m");
        }

        private static float GroundClearance(Renderer boot, MeshCollider ground)
        {
            Bounds bounds = boot.bounds;
            var ray = new Ray(bounds.center + Vector3.up * .4f, Vector3.down);
            return ground.Raycast(ray, out RaycastHit hit, 2f) ? bounds.min.y - hit.point.y : float.PositiveInfinity;
        }

        private void Capture(string name)
        {
            var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            frame.Apply(false);
            File.WriteAllBytes(Path.Combine(evidence, name + ".png"), frame.EncodeToPNG());
            Destroy(frame);
            Write($"SHOT {name}");
        }

        private void Check(bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException(description);
            passed++;
            Write($"OK {description}");
        }

        private void Write(string line)
        {
            Debug.Log($"WANCHENG_QA {line}");
            File.AppendAllText(Path.Combine(evidence, "acceptance.txt"), line + Environment.NewLine);
        }
    }

    internal static class ArmyAppearanceAcceptance
    {
        internal static bool HasNamedVisibleMesh(Transform actor, string name)
        {
            Transform prop = actor.GetComponentsInChildren<Transform>().FirstOrDefault(part => part.name == name);
            return HasVisibleMesh(prop);
        }

        internal static bool HasVisibleMesh(Transform root)
        {
            return root != null && root.gameObject.activeInHierarchy && root.GetComponentsInChildren<MeshRenderer>()
                .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                                 renderer.GetComponent<MeshFilter>()?.sharedMesh != null);
        }

        internal static bool IsEquipped(Transform actor, bool defender)
        {
            var model = actor.GetComponent<ChapterArmyModel>();
            if (model == null || model.IsDefender != defender || string.IsNullOrEmpty(model.AssetKey) || model.ArmorMaterial == null)
                return false;

            Color armor = model.ArmorMaterial.color;
            bool factionColor = defender ? armor.r > armor.b + .04f : armor.b > armor.r + .04f;
            if (!factionColor)
                return false;

            int vertices = 0;
            bool hasArmor = false, hasTexture = false;
            foreach (Renderer renderer in model.VisibleRenderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null)
                    continue;
                vertices += mesh.vertexCount;
                foreach (Material material in renderer.sharedMaterials)
                {
                    hasArmor |= material == model.ArmorMaterial;
                    hasTexture |= material != null && material.mainTexture != null && material.mainTexture.width >= 128;
                }
            }
            return vertices >= 1800 && hasArmor && hasTexture;
        }
    }
}
