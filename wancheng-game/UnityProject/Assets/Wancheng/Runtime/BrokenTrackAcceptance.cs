using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Wancheng
{
    internal sealed class BrokenTrackAcceptance : MonoBehaviour
    {
        private const float Step = 0.02f;
        private static readonly Vector3 UpperTurn = new Vector3(-5.1f, 0, -0.5f);
        private static readonly Vector3 LowerTurn = new Vector3(8f, 0, -0.3f);
        private static readonly Vector3 WrongTurnEntry = new Vector3(-10f, 0, -2f);

        private BrokenTrackPreview game;
        private string evidence;
        private int passed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-wancheng-broken-track-qa");
            if (option < 0 || option + 1 >= args.Length)
                return;

            var review = new GameObject("Broken track acceptance").AddComponent<BrokenTrackAcceptance>();
            review.evidence = Path.GetFullPath(args[option + 1]);
            Directory.CreateDirectory(review.evidence);
            File.WriteAllText(Path.Combine(review.evidence, "acceptance.txt"), "");
            review.game = FindObjectOfType<BrokenTrackPreview>();
        }

        private IEnumerator Start()
        {
            yield return null;
            var run = Exercise();
            while (true)
            {
                bool next;
                try
                {
                    next = run.MoveNext();
                }
                catch (Exception error)
                {
                    Write($"FAIL {error}");
                    Application.Quit(1);
                    yield break;
                }

                if (!next)
                    break;
                yield return run.Current;
            }

            Write($"PASS {passed} checks at {Screen.width}×{Screen.height}, {SystemInfo.graphicsDeviceName}");
            Application.Quit();
        }

        private IEnumerator Exercise()
        {
            Check(game != null, "The standalone game starts through the broken-track controller");
            game.EnableQaDriver();
            var stage = game.Stage;

            game.ResetTrial(BrokenTrackPreset.QueueEntering);
            Vector3 departure = game.PlayerFeet;
            Quaternion facing = game.ViewCamera.transform.rotation;
            Advance(2f);
            Check((departure - game.PlayerFeet).sqrMagnitude < 0.01f &&
                  Quaternion.Angle(facing, game.ViewCamera.transform.rotation) < 0.5f,
                "The ready preset lets the player look without moving away from the choice");
            Check(game.ViewCamera.transform.position.y - game.PlayerFeet.y > 1.35f,
                "The preview starts at a first-person standing eye height");
            yield return new WaitForEndOfFrame();
            Capture("01-queue-entering");

            game.ResetTrial(BrokenTrackPreset.QueueLeaving);
            Check(PlanarDistance(departure, game.PlayerFeet) < 0.05f &&
                  Quaternion.Angle(facing, game.ViewCamera.transform.rotation) < 0.5f,
                "Both presets use the same departure point and heading");
            yield return new WaitForEndOfFrame();
            Capture("02-queue-leaving");

            game.ResetTrial(BrokenTrackPreset.QueueEntering);
            Aim(new Vector3(0, 0, 8.2f));
            Advance(3.65f, Vector2.up);
            Check(game.PlayerFeet.z < 2.55f && !game.Finished,
                $"Walking straight toward the flag is blocked by the visible broken road at {game.PlayerFeet}");
            yield return new WaitForEndOfFrame();
            Capture("03-broken-road");

            game.ResetTrial(BrokenTrackPreset.QueueEntering);
            GoToUpperApproach();
            Check(game.IsQueueBlocking, "The entering queue reaches the upper crossing before the player");
            Aim(stage.UpperExit.position);
            Advance(0.72f, Vector2.up);
            Check(game.PlayerFeet.z < 2.12f && game.IsQueueBlocking,
                $"The entering queue physically stops a first-person advance at {game.PlayerFeet}");
            yield return new WaitForEndOfFrame();
            Capture("04-queue-blocks-crossing");

            game.ResetTrial(BrokenTrackPreset.QueueEntering);
            GoToLowerApproach();
            Vector3 frameDirection = stage.CrouchExit.position - stage.CrouchEntry.position;
            frameDirection.y = 0;
            frameDirection.Normalize();
            Aim(stage.CrouchExit.position);
            Advance(0.9f, Vector2.up);
            float standingAdvance = Vector3.Dot(game.PlayerFeet - stage.CrouchEntry.position, frameDirection);
            Check(standingAdvance < 0.85f && !game.IsCrouched,
                $"The cart frame stops standing traversal ({standingAdvance:F2} m into opening)");
            WalkToward(Vector3.Lerp(stage.CrouchEntry.position, stage.CrouchExit.position, 0.55f), crouch: true);
            Check(game.IsCrouched && game.ViewCamera.transform.position.y - game.PlayerFeet.y < 1.2f,
                "Crouching lowers the first-person camera and passes underneath the cart frame");
            yield return new WaitForEndOfFrame();
            Capture("05-under-cart-frame");

            float headWait = RunRoute(BrokenTrackPreset.QueueEntering, BrokenTrackRoute.Upper);
            float headDetour = RunRoute(BrokenTrackPreset.QueueEntering, BrokenTrackRoute.Lower);
            float tailWait = RunRoute(BrokenTrackPreset.QueueLeaving, BrokenTrackRoute.Upper);
            float tailDetour = RunRoute(BrokenTrackPreset.QueueLeaving, BrokenTrackRoute.Lower);
            Check(headDetour + 0.35f < headWait, "Detouring wins when the front of the queue has just arrived");
            Check(tailWait + 0.35f < tailDetour, "Waiting for the last soldiers wins when the tail is leaving");
            yield return new WaitForEndOfFrame();
            Capture("06-answered-wu-cheng");

            game.ResetTrial(BrokenTrackPreset.QueueEntering);
            AudioListener.volume = 0f;
            WalkToward(WrongTurnEntry);
            Check(!game.IsRecoveryGuideActive && !game.Hud.WaveVisible,
                "Looking down a side path does not preemptively show a recovery marker");
            WalkToward(stage.WrongTurn.position);
            Aim(game.PlayerFeet + Vector3.forward * 5f);
            WaitUntil(() => game.IsRecoveryGuideActive && game.Hud.WaveVisible, 4f,
                "walking down the wrong branch triggers a real muted recovery wave");
            float drumSide = game.ViewCamera.transform.InverseTransformPoint(stage.Drum.position).x;
            float waveSide = game.Hud.WaveScreenPosition.x - 0.5f;
            Check(Mathf.Abs(drumSide) > 1f && Mathf.Abs(waveSide) > 0.08f &&
                  Mathf.Sign(drumSide) == Mathf.Sign(waveSide),
                "The wave points toward the physical drum at the return slope, even muted");
            yield return new WaitForSeconds(0.22f);
            yield return new WaitForEndOfFrame();
            Capture("07-wrong-branch-recovery-wave");
            WalkToward(stage.Recovery.position);
            Check(!game.IsRecoveryGuideActive, "Reaching the return slope clears the recovery guide");
            GoToUpperApproach();
            WaitForCrossing();
            WalkToward(stage.UpperExit.position);
            Finish(BrokenTrackRoute.Upper);
            AudioListener.volume = 1f;
            yield return new WaitForEndOfFrame();
            Capture("08-recovered-and-answered");
        }

        private float RunRoute(BrokenTrackPreset preset, BrokenTrackRoute route)
        {
            game.ResetTrial(preset);
            if (route == BrokenTrackRoute.Upper)
            {
                GoToUpperApproach();
                WaitForCrossing();
                WalkToward(game.Stage.UpperExit.position);
            }
            else
            {
                GoToLowerApproach();
                WalkToward(game.Stage.CrouchExit.position, crouch: true);
                WalkToward(game.Stage.LowerExit.position);
            }

            Finish(route);
            float seconds = game.CrossingSeconds;
            Write(FormattableString.Invariant($"TIME {preset} {route} {seconds:F2}s"));
            return seconds;
        }

        private void GoToUpperApproach()
        {
            WalkToward(UpperTurn);
            WalkToward(game.Stage.UpperApproach.position);
        }

        private void GoToLowerApproach()
        {
            WalkToward(LowerTurn);
            WalkToward(game.Stage.LowerApproach.position);
            WalkToward(game.Stage.CrouchEntry.position);
        }

        private void WaitForCrossing()
        {
            WaitUntil(() => !game.IsQueueBlocking, 10f, "the queue clears the upper crossing");
        }

        private void Finish(BrokenTrackRoute route)
        {
            Vector3 goal = game.Stage.Goal.position;
            WalkToward(goal - Vector3.forward * 1.65f);
            game.QaLookAt(goal + Vector3.up * 1.25f);
            game.QaTick(Step, Vector2.zero, interact: true);
            Check(game.Finished && game.TakenRoute == route &&
                  !float.IsInfinity(game.CrossingSeconds),
                $"The {route} path supports approaching and answering Wu Cheng (feet {game.PlayerFeet})");
        }

        private void WalkToward(Vector3 target, bool crouch = false)
        {
            for (float elapsed = 0; elapsed < 12f; elapsed += Step)
            {
                if (PlanarDistance(target, game.PlayerFeet) < 0.16f)
                    return;
                Aim(target);
                game.QaTick(Step, Vector2.up, crouch: crouch);
            }

            throw new InvalidOperationException($"Could not walk to {target}; feet {game.PlayerFeet}, crouch {crouch}.");
        }

        private void Aim(Vector3 target)
        {
            target.y = game.ViewCamera.transform.position.y;
            game.QaLookAt(target);
        }

        private void Advance(float seconds, Vector2 move = default)
        {
            for (float elapsed = 0; elapsed < seconds; elapsed += Step)
                game.QaTick(Step, move);
        }

        private void WaitUntil(Func<bool> reached, float seconds, string description)
        {
            for (float elapsed = 0; !reached() && elapsed < seconds; elapsed += Step)
                game.QaTick(Step, Vector2.zero);
            Check(reached(), description + $" (feet {game.PlayerFeet})");
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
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
            Debug.Log($"WANCHENG_BROKEN_TRACK_QA {line}");
            File.AppendAllText(Path.Combine(evidence, "acceptance.txt"), line + Environment.NewLine);
        }
    }
}
