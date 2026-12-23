using System;
using System.Collections.Generic;
using System.Linq;
using CoreEssentials.Assets;
using CoreEssentials.Audio;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem
{
    public class AudioSourceComponentTests
    {
        private sealed class TestEntity : Entity
        {
        }

        private sealed class RecordingSource : AudioSourceComponent
        {
            public readonly List<string> Calls = new();
            public AudioClip? ClipToResolve;
            public string? NextPlayId = "main-1";
            public string? NextOneShotId = "shot-1";

            protected override AudioClip? ResolveClip(string asset)
            {
                Calls.Add($"Resolve:{asset}");
                return ClipToResolve;
            }

            protected override string? PlayClip(AudioClip clip, AudioChannel channel)
            {
                Calls.Add($"Play:{clip.Name}:{channel}:loop={clip.Loop}");
                return NextPlayId;
            }

            protected override string? PlayOneShotClip(string asset, AudioChannel channel)
            {
                Calls.Add($"OneShot:{asset}:{channel}");
                return NextOneShotId;
            }

            protected override void SetInstanceParams(string id, float volume, float pitchRatio, float pan)
                => Calls.Add($"Params:{id}:{volume}:{pitchRatio}:{pan}");

            protected override void StopInstance(string id) => Calls.Add($"Stop:{id}");
            protected override void PauseInstance(string id) => Calls.Add($"Pause:{id}");
            protected override void ResumeInstance(string id) => Calls.Add($"Resume:{id}");
        }

        private static RecordingSource PlayingSource()
        {
            var source = new RecordingSource
            {
                SoundAsset = "hit.xml",
                ClipToResolve = new AudioClip("hit.xml"),
                Volume = 0.5f,
                Pitch = 1.5f,
                Pan = -0.25f,
                Loop = true,
                Channel = AudioChannel.Sfx
            };
            source.OnAttach();
            return source;
        }

        [Fact]
        public void OnAttach_PlaysWhenPlayOnAttachAndAssetSet()
        {
            var source = PlayingSource();

            Assert.Equal("main-1", source.InstanceId);
            Assert.True(source.IsPlaying);
            Assert.Contains("Play:hit.xml:Sfx:loop=True", source.Calls);
            Assert.Contains("Params:main-1:0.5:1.5:-0.25", source.Calls);
        }

        [Fact]
        public void OnAttach_PlayOnAttachFalse_DoesNotPlay()
        {
            var source = new RecordingSource
            {
                SoundAsset = "hit.xml",
                ClipToResolve = new AudioClip("hit.xml"),
                PlayOnAttach = false
            };

            source.OnAttach();

            Assert.Null(source.InstanceId);
            Assert.DoesNotContain(source.Calls, c => c.StartsWith("Play:"));
        }

        [Fact]
        public void OnAttach_EmptyAsset_DoesNotPlay()
        {
            var source = new RecordingSource { SoundAsset = "  " };

            source.OnAttach();

            Assert.Null(source.InstanceId);
            Assert.DoesNotContain(source.Calls, c => c.StartsWith("Play:"));
        }

        [Fact]
        public void Play_WithoutResolvedClip_IsNoOp()
        {
            var source = new RecordingSource { SoundAsset = "hit.xml" };

            source.Play();

            Assert.Null(source.InstanceId);
            Assert.Empty(source.Calls);
        }

        [Fact]
        public void Play_NullPlayId_DoesNotSetParams()
        {
            var source = new RecordingSource
            {
                SoundAsset = "hit.xml",
                ClipToResolve = new AudioClip("hit.xml"),
                NextPlayId = null
            };

            source.Play();

            Assert.Null(source.InstanceId);
            Assert.DoesNotContain(source.Calls, c => c.StartsWith("Params:"));
        }

        [Fact]
        public void PlayOneShot_UsesGivenAsset()
        {
            var source = new RecordingSource { SoundAsset = "hit.xml" };

            source.PlayOneShot("other.xml");

            Assert.Contains("OneShot:other.xml:Master", source.Calls);
        }

        [Fact]
        public void PlayOneShot_FallsBackToSoundAsset()
        {
            var source = new RecordingSource { SoundAsset = "hit.xml" };

            source.PlayOneShot();

            Assert.Contains("OneShot:hit.xml:Master", source.Calls);
        }

        [Fact]
        public void PlayOneShot_EmptyTarget_IsNoOp()
        {
            var source = new RecordingSource();

            source.PlayOneShot(" ");

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void PlayOneShotNow_PlaysSoundAsset()
        {
            var source = new RecordingSource { SoundAsset = "hit.xml" };

            source.PlayOneShotNow();

            Assert.Contains("OneShot:hit.xml:Master", source.Calls);
        }

        [Fact]
        public void Stop_StopsAndClearsInstanceId()
        {
            var source = PlayingSource();

            source.Stop();

            Assert.Contains("Stop:main-1", source.Calls);
            Assert.Null(source.InstanceId);
            Assert.False(source.IsPlaying);
        }

        [Fact]
        public void Stop_WhenNotPlaying_IsNoOp()
        {
            var source = new RecordingSource();

            source.Stop();

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void PauseAndResume_ForwardToInstance()
        {
            var source = PlayingSource();

            source.Pause();
            source.Resume();

            Assert.Contains("Pause:main-1", source.Calls);
            Assert.Contains("Resume:main-1", source.Calls);
        }

        [Fact]
        public void Pause_WhenNotPlaying_IsNoOp()
        {
            var source = new RecordingSource();

            source.Pause();
            source.Resume();

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void OnDetach_StopsMainAndOneShots()
        {
            var source = PlayingSource();
            source.PlayOneShot("other.xml");
            source.Calls.Clear();

            source.OnDetach();

            Assert.Contains("Stop:main-1", source.Calls);
            Assert.Contains("Stop:shot-1", source.Calls);
            Assert.Null(source.InstanceId);
        }

        [Fact]
        public void FirstGesture_ResumesPlayingSource()
        {
            var source = PlayingSource();
            source.Calls.Clear();
            AudioManager.Instance.ResetFirstGestureDetection();

            AudioManager.Instance.NotifyFirstGesture();

            Assert.Contains("Resume:main-1", source.Calls);
            source.OnDetach();
        }

        [Fact]
        public void FirstGesture_OptedOut_DoesNotResume()
        {
            var source = PlayingSource();
            source.ResumeOnFirstGesture = false;
            source.OnDetach();
            source.OnAttach();
            source.Calls.Clear();

            AudioManager.Instance.ResetFirstGestureDetection();
            AudioManager.Instance.NotifyFirstGesture();

            Assert.DoesNotContain("Resume:main-1", source.Calls);
            source.OnDetach();
        }

        [Fact]
        public void OnApplicationPause_PausesThenResumesOnlyWhatItPaused()
        {
            var source = PlayingSource();
            source.Calls.Clear();

            source.OnApplicationPause(true);
            source.OnApplicationPause(false);
            source.OnApplicationPause(false);

            Assert.Contains("Pause:main-1", source.Calls);
            Assert.Equal(1, source.Calls.Count(c => c == "Resume:main-1"));
        }

        [Fact]
        public void OnApplicationPause_WhenNotPlaying_IsNoOp()
        {
            var source = new RecordingSource();

            source.OnApplicationPause(true);
            source.OnApplicationPause(false);

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void Update_SpatialDisabled_IsNoOp()
        {
            var source = PlayingSource();
            source.Calls.Clear();

            source.Update(new GameTime());

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void Update_SpatialEnabledWithoutListener_IsNoOp()
        {
            var source = PlayingSource();
            source.SpatialEnabled = true;
            source.Calls.Clear();

            source.Update(new GameTime());

            Assert.Empty(source.Calls);
        }

        [Fact]
        public void Update_SpatialEnabled_AppliesPanAndAttenuation()
        {
            var listener = new AudioListenerComponent();
            var listenerEntity = new TestEntity { Position = new Vector2(0, 0) };
            listener.Owner = listenerEntity;
            listener.OnAttach();

            var source = PlayingSource();
            source.SpatialEnabled = true;
            source.MinDistance = 50f;
            source.MaxDistance = 500f;
            source.Owner = new TestEntity { Position = new Vector2(250, 0) };
            source.Calls.Clear();

            try
            {
                source.Update(new GameTime());
            }
            finally
            {
                listener.OnDetach();
            }

            Assert.Contains("Params:main-1:0.2777778:1.5:0.5", source.Calls);
        }

        [Fact]
        public void OnAttach_EmptyAsset_DoesNotResolveClip()
        {
            var source = new RecordingSource { SoundAsset = " " };

            source.OnAttach();

            Assert.DoesNotContain(source.Calls, c => c.StartsWith("Play:"));
        }

        [Fact]
        public void OnAttach_UninitializedManager_DoesNotPlay()
        {
            AssetManager.Init(null!);
            try
            {
                var source = new RecordingSource { SoundAsset = "hit.xml" };

                source.OnAttach();

                Assert.Null(source.InstanceId);
                Assert.DoesNotContain(source.Calls, c => c.StartsWith("Play:"));
            }
            finally
            {
                AssetManager.Init(new MockContentManager());
            }
        }
    }
}
