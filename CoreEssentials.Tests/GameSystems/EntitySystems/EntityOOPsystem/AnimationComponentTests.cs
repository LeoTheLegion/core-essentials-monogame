using System;
using System.Collections.Generic;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem
{
    /// <summary>
    /// Tests for the <see cref="AnimationComponent"/> (Sprint 15.5).
    /// Covers multi-animation add/play/stop, frame advance, the base Entity.GetSize()
    /// resolution via the SpriteComponent (strict controller), and serialization round-trip.
    /// </summary>
    public class AnimationComponentTests
    {
        private static Sprite CreateWalkSprite()
        {
            var sprite = new Sprite("walk.xml");
            sprite.TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" };
            sprite.TestSpriteSheet = new FakeSpriteSheet();
            sprite.TestFrames = new[] { 0, 1, 2, 3 };
            sprite.TestFrameRate = 1f / 10f; // 10 fps
            return sprite;
        }

        // ===== Add / Play / Stop =====

        [Fact]
        public void AddAnimation_RegistersName()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());

            Assert.Contains("walk", comp.Animations);
        }

        [Fact]
        public void AddAnimation_DuplicateName_Throws()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());

            Assert.Throws<InvalidOperationException>(() => comp.AddAnimation("walk", CreateWalkSprite()));
        }

        [Fact]
        public void AddAnimation_NullSprite_Throws()
        {
            var comp = new AnimationComponent();

            Assert.Throws<ArgumentNullException>(() => comp.AddAnimation("walk", null!));
        }

        [Fact]
        public void Play_SetsCurrentAnimation()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("idle", CreateWalkSprite());
            comp.AddAnimation("walk", CreateWalkSprite());

            comp.Play("walk");

            Assert.Equal("walk", comp.CurrentAnimation);
        }

        [Fact]
        public void Play_MissingName_Throws()
        {
            var comp = new AnimationComponent();

            Assert.Throws<KeyNotFoundException>(() => comp.Play("nope"));
        }

        [Fact]
        public void Stop_AllStopsEveryAnimation()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");

            comp.Stop();

            Assert.False(comp.GetAnimation("walk")!.IsPlaying);
        }

        [Fact]
        public void SetSpeed_UpdatesAnimationState()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());

            comp.SetSpeed("walk", 2f);

            Assert.Equal(2f, comp.GetAnimation("walk")!.Speed);
        }

        [Fact]
        public void Play_RestartsFromFirstFrame()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");
            comp.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(200)));
            Assert.Equal(1, comp.GetAnimation("walk")!.CurrentFrame);

            comp.Play("walk");

            Assert.Equal(0, comp.GetAnimation("walk")!.CurrentFrame);
            Assert.True(comp.GetAnimation("walk")!.IsPlaying);
        }

        [Fact]
        public void Pause_StopsNamedAnimation()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");

            comp.Pause("walk");

            Assert.False(comp.IsPlaying("walk"));
        }

        [Fact]
        public void Pause_NullPausesAll()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("idle", CreateWalkSprite());
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");
            comp.GetAnimation("idle")!.IsPlaying = true;

            comp.Pause();

            Assert.False(comp.IsPlaying("idle"));
            Assert.False(comp.IsPlaying("walk"));
        }

        [Fact]
        public void Pause_MissingName_Throws()
        {
            var comp = new AnimationComponent();

            Assert.Throws<KeyNotFoundException>(() => comp.Pause("nope"));
        }

        [Fact]
        public void SetLooping_UpdatesAnimationState()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());

            comp.SetLooping("walk", false);

            Assert.False(comp.GetAnimation("walk")!.IsLooping);
        }

        [Fact]
        public void SetLooping_MissingName_Throws()
        {
            var comp = new AnimationComponent();

            Assert.Throws<KeyNotFoundException>(() => comp.SetLooping("nope", true));
        }

        [Fact]
        public void IsPlaying_MissingName_Throws()
        {
            var comp = new AnimationComponent();

            Assert.Throws<KeyNotFoundException>(() => comp.IsPlaying("nope"));
        }

        [Fact]
        public void Update_RaisesFrameChangedWithNameAndFrame()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");
            var seen = new List<(string Name, int Frame)>();
            comp.FrameChanged += (_, args) => seen.Add(args);

            comp.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(200)));

            Assert.Equal(new[] { ("walk", 1) }, seen);
        }

        [Fact]
        public void Update_RaisesAnimationCompletedForNonLooping()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("hit", CreateWalkSprite());
            comp.SetLooping("hit", false);
            comp.Play("hit");
            var completed = new List<string>();
            comp.AnimationCompleted += (_, name) => completed.Add(name);

            // 4 frames at 10fps: 0.4s walks to the last frame and completes.
            for (int i = 0; i < 4; i++)
                comp.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(100)));

            Assert.Equal(new[] { "hit" }, completed);
            Assert.False(comp.IsPlaying("hit"));
        }

        [Fact]
        public void Update_SyncsSpriteIntoSpriteComponent()
        {
            var entity = new TestEntity();
            var otherSprite = CreateWalkSprite();
            entity.AddComponent(new SpriteComponent(otherSprite));
            var comp = new AnimationComponent();
            entity.AddComponent(comp);
            var walkSprite = CreateWalkSprite();
            comp.AddAnimation("walk", walkSprite);
            comp.Play("walk");

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(16)));

            Assert.Same(walkSprite, entity.GetComponent<SpriteComponent>()!.Sprite);
        }

        // ===== Frame advance =====

        [Fact]
        public void Update_AdvancesPlayingFrame()
        {
            var comp = new AnimationComponent();
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");

            // 0.2s at 10fps advances one frame. (GameTime arg order: total, elapsed.)
            comp.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(200)));

            Assert.Equal(1, comp.GetAnimation("walk")!.CurrentFrame);
        }

        [Fact]
        public void Update_PushesFrameIntoSpriteComponent()
        {
            var entity = new TestEntity();
            entity.AddComponent(new SpriteComponent(CreateWalkSprite()));
            var comp = new AnimationComponent();
            entity.AddComponent(comp);
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");

            entity.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(200)));

            Assert.Equal(1, entity.GetComponent<SpriteComponent>()!.AnimationFrame);
        }

        // ===== Entity.GetSize() via SpriteComponent (strict controller) =====
        // The AnimationComponent is a pure controller; rendering + geometry live on the
        // SpriteComponent. So the entity's size resolves from its SpriteComponent.

        [Fact]
        public void EntityGetSize_UsesSpriteComponentDrivenByAnimation()
        {
            var entity = new TestEntity();
            entity.Scale = new Vector2(2, 2);

            var sprite = CreateWalkSprite(); // 32x32 frame
            entity.AddComponent(new SpriteComponent(sprite));
            var comp = new AnimationComponent();
            entity.AddComponent(comp);
            comp.AddAnimation("walk", sprite);
            comp.Play("walk");

            Assert.Equal(new Vector2(64, 64), entity.GetSize());
        }

        [Fact]
        public void EntityGetSize_NoSpriteComponent_ReturnsZero()
        {
            // An AnimationComponent without a SpriteComponent provides no geometry.
            var entity = new TestEntity();
            var comp = new AnimationComponent();
            entity.AddComponent(comp);
            comp.AddAnimation("walk", CreateWalkSprite());
            comp.Play("walk");

            Assert.Equal(Vector2.Zero, entity.GetSize());
        }

        // ===== Fakes =====

        private class TestEntity : Entity
        {
        }

        private class FakeSpriteSheet : SpriteSheet
        {
            public FakeSpriteSheet() : base("fake_sheet.xml") { }

            public override Vector2 GetFrameSize() => new Vector2(32, 32);

            public override Rectangle GetFrame(int index) => new Rectangle(index * 32, 0, 32, 32);

            public override Vector2 FrameOrigin => new Vector2(16, 16);
        }
    }
}
