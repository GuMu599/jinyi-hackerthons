using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Wancheng
{
    internal sealed class StoryVideo : MonoBehaviour
    {
        private const float FirstFrameTimeout = 8f;
        private VideoPlayer player;
        private AudioSource audioTrack;
        private string filePath;
        private bool playbackRequested, ended;
        private float frameWait;

        internal RenderTexture Frame { get; private set; }
        internal bool Failed { get; private set; }
        internal bool ReachedEnding => ended || (player.length > 0d && player.length - player.time <= StoryDissolve.FadeOut);

        internal static StoryVideo Create(Transform parent, string fileName)
        {
            var channel = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            channel.transform.SetParent(parent, false);
            var scene = channel.AddComponent<StoryVideo>();
            scene.Configure(fileName);
            return scene;
        }

        private void Configure(string fileName)
        {
            audioTrack = gameObject.AddComponent<AudioSource>();
            audioTrack.playOnAwake = false;
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.waitForFirstFrame = true;
            filePath = Path.Combine(Application.streamingAssetsPath, fileName);
            player.source = VideoSource.Url;
            player.url = new Uri(filePath).AbsoluteUri;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, audioTrack);
            player.prepareCompleted += AssignTargetTexture;
            player.loopPointReached += _ => ended = true;
            player.errorReceived += (_, message) => Fail(message);
        }

        internal void Prepare()
        {
            Stop();
            ended = false;
            Failed = false;
            frameWait = 0f;
            SetGain(0f);
            if (File.Exists(filePath))
                player.Prepare();
            else
                Fail("The packaged video file is missing.");
        }

        internal bool ReadyToReveal(float dt)
        {
            if (Failed)
                return false;
            if (player.isPrepared && !playbackRequested)
            {
                playbackRequested = true;
                player.Play();
            }
            if (Frame != null && player.frame >= 0)
                return true;

            frameWait += dt;
            if (frameWait >= FirstFrameTimeout)
                Fail("The player did not provide a first frame.");
            return false;
        }

        internal void SetGain(float volume) => audioTrack.volume = volume;

        internal void SetPaused(bool paused)
        {
            if (!playbackRequested || ended || Failed)
                return;
            if (paused)
                player.Pause();
            else if (!player.isPlaying)
                player.Play();
        }

        internal void Stop()
        {
            player.Stop();
            playbackRequested = false;
        }

        private void AssignTargetTexture(VideoPlayer source)
        {
            if (Frame == null)
                Frame = new RenderTexture((int)source.width, (int)source.height, 0);
            source.targetTexture = Frame;
        }

        private void Fail(string message)
        {
            Failed = true;
            Debug.LogWarning($"Story video {Path.GetFileName(filePath)}: {message}");
        }

        private void OnDestroy()
        {
            if (Frame != null)
                Destroy(Frame);
        }
    }
}
