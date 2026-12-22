using System;
using System.Runtime.CompilerServices;
using CoreEssentials.Audio;
using Microsoft.Xna.Framework.Audio;
using Xunit;

namespace CoreEssentials.Tests.Audio
{
    public class SoundEffectInstanceAdapterTests
    {
        [Fact]
        public void Constructor_NullInstance_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SoundEffectInstanceAdapter(null!));
        }

        [Fact]
        public void Adapter_ForwardsStateAndProperties()
        {
            var inner = (SoundEffectInstance)RuntimeHelpers.GetUninitializedObject(typeof(SoundEffectInstance));
            var adapter = new SoundEffectInstanceAdapter(inner);

            adapter.Volume = 0.4f;
            adapter.IsLooped = true;
            adapter.Pitch = 0.5f;
            adapter.Pan = -0.5f;

            Assert.Equal(0.4f, adapter.Volume);
            Assert.True(adapter.IsLooped);
            Assert.Equal(0.5f, adapter.Pitch);
            Assert.Equal(-0.5f, adapter.Pan);
            Assert.Equal(inner.State, adapter.State);
        }

        [Fact]
        public void Adapter_ForwardsPlayStopPauseDispose()
        {
            var inner = (SoundEffectInstance)RuntimeHelpers.GetUninitializedObject(typeof(SoundEffectInstance));
            var adapter = new SoundEffectInstanceAdapter(inner);

            adapter.Play();
            adapter.Pause();
            adapter.Stop();
            adapter.Dispose();
        }
    }
}
