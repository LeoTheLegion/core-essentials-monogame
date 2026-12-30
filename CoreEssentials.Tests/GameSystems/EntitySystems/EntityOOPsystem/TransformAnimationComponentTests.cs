using System;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem
{
    /// <summary>
    /// Tests for <see cref="TransformAnimationComponent"/>: clip playback drives the
    /// owning entity's local transform, and unanimated channels are left untouched.
    /// </summary>
    public class TransformAnimationComponentTests
    {
        private static TransformClip PopIn() => new(new[]
        {
            new Keyframe(0f, position: new Vector2(0, 0), scale: new Vector2(0.5f, 0.5f)),
            new Keyframe(0.2f, position: new Vector2(100, 50), scale: Vector2.One),
        });

        private static TransformClip Spin() => new(new[]
        {
            new Keyframe(0f, rotation: 0f),
            new Keyframe(0.2f, rotation: 1f),
        });

        private class TestEntity : Entity
        {
        }

        [Fact]
        public void Update_AppliesSampledPositionAndScale()
        {
            var entity = new TestEntity();
            var comp = new TransformAnimationComponent();
            entity.AddComponent(comp);
            comp.SetClip(PopIn());

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(new Vector2(50, 25), entity.Position);
            Assert.Equal(new Vector2(0.75f, 0.75f), entity.Scale);
        }

        [Fact]
        public void Update_Parented_AppliesSampleToLocalPosition()
        {
            var parent = new TestEntity { Position = new Vector2(100, 100) };
            var child = new TestEntity { LocalPosition = new Vector2(10, 10) };
            parent.AddChild(child);
            var comp = new TransformAnimationComponent();
            child.AddComponent(comp);
            comp.SetClip(PopIn());

            child.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(new Vector2(50, 25), child.LocalPosition);
            Assert.Equal(parent.Position + child.LocalPosition, child.Position);
            Assert.Equal(new Vector2(150, 125), child.Position);
        }

        [Fact]
        public void Update_Parented_AppliesSampleToLocalRotation()
        {
            var parent = new TestEntity { Rotation = 0.25f };
            var child = new TestEntity { LocalRotation = 0.1f };
            parent.AddChild(child);
            var comp = new TransformAnimationComponent();
            child.AddComponent(comp);
            comp.SetClip(Spin());

            child.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(0.5f, child.LocalRotation, precision: 5);
            Assert.Equal(0.75f, child.Rotation, precision: 5);
        }

        [Fact]
        public void Update_LeavesUnanimatedChannelsUntouched()
        {
            var entity = new TestEntity { Rotation = 1.25f };
            var comp = new TransformAnimationComponent();
            entity.AddComponent(comp);
            comp.SetClip(PopIn());

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(1.25f, entity.Rotation, precision: 5);
        }

        [Fact]
        public void Update_WithoutClip_DoesNothing()
        {
            var entity = new TestEntity { Position = new Vector2(7, 9) };
            entity.AddComponent(new TransformAnimationComponent());

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(new Vector2(7, 9), entity.Position);
        }

        [Fact]
        public void SetClip_Null_Throws()
        {
            var comp = new TransformAnimationComponent();

            Assert.Throws<ArgumentNullException>(() => comp.SetClip(null!));
        }

        [Fact]
        public void SetLooping_WithoutClip_Throws()
        {
            var comp = new TransformAnimationComponent();

            Assert.Throws<InvalidOperationException>(() => comp.SetLooping(false));
        }

        [Fact]
        public void SetSpeed_WithoutClip_Throws()
        {
            var comp = new TransformAnimationComponent();

            Assert.Throws<InvalidOperationException>(() => comp.SetSpeed(2f));
        }

        [Fact]
        public void Play_RestartsClip()
        {
            var entity = new TestEntity();
            var comp = new TransformAnimationComponent();
            entity.AddComponent(comp);
            comp.SetClip(PopIn());
            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            comp.Play();

            Assert.Equal(0f, comp.Player!.Time, precision: 5);
            Assert.True(comp.Player.IsPlaying);
        }

        [Fact]
        public void Pause_StopsAdvancing()
        {
            var entity = new TestEntity();
            var comp = new TransformAnimationComponent();
            entity.AddComponent(comp);
            comp.SetClip(PopIn());
            comp.Pause();

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(new Vector2(0, 0), entity.Position);
        }

        [Fact]
        public void NonLoopingClip_RaisesClipCompleted()
        {
            var entity = new TestEntity();
            var comp = new TransformAnimationComponent();
            entity.AddComponent(comp);
            comp.SetClip(PopIn());
            comp.SetLooping(false);
            var completed = new System.Collections.Generic.List<TransformClip>();
            comp.ClipCompleted += (_, clip) => completed.Add(clip);

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(300)));

            Assert.Single(completed);
            Assert.Equal(new Vector2(100, 50), entity.Position);
        }
    }
}
