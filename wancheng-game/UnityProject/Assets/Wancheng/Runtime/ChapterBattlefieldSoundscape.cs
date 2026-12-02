using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterBattlefieldSoundscape : MonoBehaviour
    {
        private readonly AudioSource[] emitters = new AudioSource[3];
        private static readonly float[] Gains = { 0.45f, 0.37f, 0.42f };
        private const float DialogueGain = 0.31f;
        private ChapterOneGame game;
        private bool playing;
        private bool paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Connect()
        {
            var chapter = FindObjectOfType<ChapterOneGame>();
            if (chapter == null)
                return;

            chapter.gameObject.AddComponent<ChapterBattlefieldSoundscape>().game = chapter;
        }

        private void Start()
        {
            var stage = game.Stage;
            if (stage == null)
            {
                enabled = false;
                return;
            }

            emitters[0] = BuildEmitter("detachment_left", stage.WrongFlagA.position + new Vector3(2.3f, 0.4f, -6.5f), 4, 32);
            emitters[1] = BuildEmitter("camp_right", stage.WrongFlagB.position + new Vector3(-0.7f, 0.5f, -3.7f), 6, 34);
            // The muted drum calls come from the defenders on top of the intact wall.
            emitters[2] = BuildEmitter("walls_far",
                new Vector3(ChapterArtBuilder.GateCenterX, 9, ChapterArtBuilder.WallFrontZ - 3.4f), 22, 144);
        }

        private AudioSource BuildEmitter(string clipName, Vector3 soundOrigin, float near, float far)
        {
            var clip = Resources.Load<AudioClip>("WorldAudio/" + clipName);
            if (!clip)
                return null;

            var anchor = new GameObject(clipName);
            anchor.transform.SetParent(transform, false);
            anchor.transform.position = soundOrigin;
            var channel = anchor.AddComponent<AudioSource>();
            channel.clip = clip;
            channel.loop = true;
            channel.volume = 0;
            channel.playOnAwake = false;
            channel.spatialBlend = 1f;
            channel.rolloffMode = AudioRolloffMode.Linear;
            channel.dopplerLevel = 0;
            channel.minDistance = near;
            channel.maxDistance = far;
            return channel;
        }

        private void Update()
        {
            var phase = game.Phase;
            bool inField = phase is ChapterPhase.Wake or ChapterPhase.Rise or ChapterPhase.Searching
                or ChapterPhase.Gathering or ChapterPhase.Reunion or ChapterPhase.Completion;
            bool freeze = Time.timeScale == 0;
            bool dialogue = !string.IsNullOrEmpty(game.Hud.Subtitle);
            for (int i = 0; i < emitters.Length; i++)
            {
                var channel = emitters[i];
                if (!channel)
                    continue;

                if (!inField && playing)
                    channel.Stop();
                else if (inField && !playing)
                    channel.Play();

                if (inField && freeze != paused)
                {
                    if (freeze) channel.Pause();
                    else channel.UnPause();
                }

                float gain = inField ? Gains[i] * game.Preferences.Ambience : 0f;
                if (dialogue)
                    gain *= DialogueGain;
                float fadeRate = dialogue ? 3.2f : 1.1f;
                channel.volume = Mathf.MoveTowards(channel.volume, gain, Time.unscaledDeltaTime * fadeRate);
            }

            playing = inField;
            paused = inField && freeze;
        }
    }
}
