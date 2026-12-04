using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Wancheng
{
    internal sealed class CampaignAcceptance : MonoBehaviour
    {
        private string evidence;
        private int checks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWhenRequested()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(arguments, "-wancheng-campaign-qa");
            if (flag < 0 || flag + 1 >= arguments.Length)
                return;
            var tester = new GameObject("全章实机验收").AddComponent<CampaignAcceptance>();
            tester.evidence = Path.GetFullPath(arguments[flag + 1]);
            Directory.CreateDirectory(tester.evidence);
            File.WriteAllText(Path.Combine(tester.evidence, "acceptance.txt"), "");
            DontDestroyOnLoad(tester.gameObject);
        }

        private IEnumerator Start()
        {
            var flow = Exercise();
            while (true)
            {
                bool more;
                try
                {
                    more = flow.MoveNext();
                }
                catch (Exception error)
                {
                    Write("FAIL " + error);
                    Application.Quit(1);
                    yield break;
                }
                if (!more)
                    break;
                yield return flow.Current;
            }

            Write($"PASS campaign · shared checks {checks} · {Screen.width}×{Screen.height} · {SystemInfo.graphicsDeviceName}");
            Application.Quit();
        }

        private IEnumerator Exercise()
        {
            for (int chapter = 1; chapter <= 5; chapter++)
                Check(CampaignNavigation.CanLoad(chapter), $"Chapter {chapter} is included in the player.");
            AudioClip complete = Resources.Load<AudioClip>("WorldAudio/task-complete");
            Check(complete != null && complete.length > .20f && complete.length < 1f && complete != Resources.Load<AudioClip>("WorldAudio/order"),
                "Task completion has a dedicated brief audible cue distinct from the new-order sound.");
            var memory = FindObjectOfType<VideoPlayer>();
            float timeout = Time.realtimeSinceStartup + 60f;
            CampaignChapterTwo second;
            while ((second = FindObjectOfType<CampaignChapterTwo>()) == null)
            {
                if (memory != null && memory.isPrepared)
                {
                    timeout += (float)memory.length;
                    memory = null;
                }
                if (Time.realtimeSinceStartup > timeout)
                    throw new InvalidOperationException("Chapter Two did not start from the first chapter.");
                yield return null;
            }
            Check(second.IsContinuousEntry && SceneManager.GetActiveScene().name == "ChapterOne",
                "Task two begins in the same scene after the first order closes.");
            Check(second.CurrentObjective.Contains("任务二") && !second.OrdersOpen && !second.IsPaused && Time.timeScale == 1f,
                "The new order is published with player control available.");
            yield return new WaitForEndOfFrame();
            Capture("02-00-wheel-start");
            IEnumerator two = second.RunAcceptance(Write, Capture);
            while (two.MoveNext())
                yield return two.Current;
            Check(!second.IsFinished && second.QaReadyForEscort && second.LoreTitle == "同袍",
                "The completed 同袍 order is available during free movement between tasks.");
            second.SetOrders(true);
            for (int tick = 0; tick < 37; tick++)
                second.QaTick(.1f);
            Check(Time.timeScale == 0f && second.OrdersOpen && second.QaReadyForEscort && SceneManager.GetActiveScene().name == "ChapterOne",
                "Reading the completed order pauses the handoff instead of changing scenes underneath the player.");
            yield return new WaitForEndOfFrame();
            Capture("02-99-completed-order");
            second.SetOrders(false);
            Vector3 feet = second.CurrentFeet;
            Quaternion facing = second.ViewCamera.transform.rotation;
            second.QaTick(.1f, new CampaignInput(Vector2.down, new Vector2(7f, 0)));
            Check(Vector3.ProjectOnPlane(second.CurrentFeet - feet, Vector3.up).magnitude > .06f &&
                  Quaternion.Angle(facing, second.ViewCamera.transform.rotation) > 1f && second.QaReadyForEscort,
                "Closing the order returns walking and looking control before the automatic handoff.");
            yield return new WaitForEndOfFrame();
            Capture("02-99b-before-escort");
            GameObject repairedCart = second.QaRepairCart.gameObject;
            Vector3 repairedCartPosition = repairedCart.transform.position;
            Vector3 oldEye = Vector3.zero;
            CampaignChapterThree third = null;
            for (int tick = 0; tick < 100 && third == null; tick++)
            {
                feet = second.CurrentFeet;
                oldEye = second.ViewCamera.transform.position;
                facing = second.ViewCamera.transform.rotation;
                second.QaTick(.035f);
                third = FindObjectOfType<CampaignChapterThree>();
            }
            Check(third != null && SceneManager.GetActiveScene().name == "ChapterOne" &&
                third.CurrentObjective.StartsWith("任务三", StringComparison.Ordinal),
                "Task three is issued in the original live battlefield after task two.");
            Check(Vector3.ProjectOnPlane(third.CurrentFeet - feet, Vector3.up).sqrMagnitude < .0001f &&
                Vector3.Distance(oldEye, third.ViewCamera.transform.position) < .07f &&
                Quaternion.Angle(facing, third.ViewCamera.transform.rotation) < .05f &&
                third.ScreenFade < .01f,
                "The second and third chapters share the exact horizontal player position and view direction without a cut.");
            Check(third.HandoffEvidence.Cart == repairedCart && repairedCart.transform.position == repairedCartPosition,
                "The repaired cart stays in place and keeps its identity for the escort.");
            yield return new WaitForEndOfFrame();
            Capture("03-00-cart-start");
            IEnumerator three = third.RunAcceptance(Write, Capture);
            while (three.MoveNext())
                yield return three.Current;
            var fourth = FindObjectOfType<CampaignChapterFour>();
            Check(fourth != null && fourth.IsContinuousEntry && fourth.HandoffEvidence.Cart == repairedCart &&
                fourth.KnownOrders.Count == 3 && fourth.KnownOrders[2].Title == "陷阵",
                "Chapter Four inherits the delivered cart, cleared battlefield and the unlocked 陷阵 order.");
            yield return new WaitForEndOfFrame();
            Capture("04-00-handoff");
            IEnumerator four = fourth.RunAcceptance(Write, Capture);
            while (four.MoveNext())
                yield return four.Current;
            var fifth = FindObjectOfType<CampaignChapterFive>();
            Check(fifth != null && fifth.IsContinuousEntry && fifth.HandoffEvidence.Ladder != null &&
                fifth.KnownOrders.Count >= 4 && fifth.KnownOrders[3].Title == "一鼓作气",
                "Chapter Five uses the ladder set in the previous encounter and keeps its completed order.");
            yield return new WaitForEndOfFrame();
            Capture("05-00-handoff");
            IEnumerator five = fifth.RunAcceptance(Write, Capture);
            while (five.MoveNext())
                yield return five.Current;
            Check(fifth.IsFinished && fifth.KnownOrders.Count >= 5 &&
                fifth.KnownOrders[fifth.KnownOrders.Count - 1].Title == "先登之功",
                "The epilogue reaches the chronicle with all five chapter entries still available.");
            yield return new WaitForEndOfFrame();
            Capture("05-99-chronicle");
            fifth.SetOrders(true);
            yield return new WaitForEndOfFrame();
            Capture("05-99-completed-orders");
            fifth.SetOrders(false);
            fifth.Continue();
            timeout = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "ChapterOne" && Time.realtimeSinceStartup < timeout)
                yield return null;
            Check(SceneManager.GetActiveScene().name == "ChapterOne", "The campaign ending can return to the first chapter.");
        }

        private void Check(bool passed, string message)
        {
            if (!passed)
                throw new InvalidOperationException(message);
            checks++;
            Write("OK " + message);
        }

        private void Write(string message)
        {
            File.AppendAllText(Path.Combine(evidence, "acceptance.txt"), message + Environment.NewLine);
            Debug.Log("WANCHENG_CAMPAIGN " + message);
        }

        private void Capture(string name)
        {
            var screenshot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            screenshot.Apply(false);
            File.WriteAllBytes(Path.Combine(evidence, name + ".png"), screenshot.EncodeToPNG());
            Destroy(screenshot);
            Write("SHOT " + name);
        }
    }
}
