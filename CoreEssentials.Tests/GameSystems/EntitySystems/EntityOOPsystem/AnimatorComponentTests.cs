using System;
using System.Collections.Generic;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem
{
    /// <summary>
    /// Tests for <see cref="AnimatorComponent"/> driven by code-built
    /// <see cref="AnimatorControllerAsset"/>s and <see cref="AnimatorComponent.RegisterStateClip"/>
    /// clip overrides, so no graphics device or asset files are needed.
    /// </summary>
    public class AnimatorComponentTests
    {
        private class TestEntity : Entity
        {
        }

        private static AnimationClip TrackClip(string name, params (string Path, string Property, float Start, float End)[] tracks)
        {
            var list = new System.Collections.Generic.List<AnimationTrack>();
            foreach (var (path, property, start, end) in tracks)
                list.Add(new AnimationTrack(path, property, AnimationCurve.Linear(0f, start, 1f, end)));
            return new AnimationClip(name, 30f, 1f, WrapMode.Once, list);
        }

        private static AnimationClip ConstantClip(string name, string path, string property, float value)
        {
            return new AnimationClip(name, 30f, 1f, WrapMode.Once,
                new[] { new AnimationTrack(path, property, AnimationCurve.Constant(0f, 1f, value)) });
        }

        private static AnimatorControllerAsset ControllerWith(
            AnimatorParameter[] parameters,
            AnimatorState[] states,
            AnimatorTransition[] transitions)
            => new("test.xml", parameters, states, transitions);

        private static AnimatorComponent Attached(TestEntity owner)
        {
            var comp = new AnimatorComponent();
            owner.AddComponent(comp);
            return comp;
        }

        private static GameTime Frame(int milliseconds)
            => new(TimeSpan.Zero, TimeSpan.FromMilliseconds(milliseconds));

        [Fact]
        public void Parameters_UseDefaults_AndRejectWrongTypes()
        {
            var comp = new AnimatorComponent();
            comp.SetController(ControllerWith(
                new[]
                {
                    new AnimatorParameter("isRunning", AnimatorParameterType.Bool, boolValue: true),
                    new AnimatorParameter("count", AnimatorParameterType.Int, intValue: 3),
                    new AnimatorParameter("speed", AnimatorParameterType.Float, floatValue: 2.5f),
                    new AnimatorParameter("attack", AnimatorParameterType.Trigger),
                },
                Array.Empty<AnimatorState>(), Array.Empty<AnimatorTransition>()));

            Assert.True(comp.GetBool("isRunning"));
            Assert.Equal(3, comp.GetInteger("count"));
            Assert.Equal(2.5f, comp.GetFloat("speed"), precision: 5);
            Assert.False(comp.GetTriggerState("attack"));
            Assert.True(comp.HasParameter("count"));
            Assert.False(comp.HasParameter("missing"));

            comp.SetBool("isRunning", false);
            comp.SetInteger("count", 7);
            comp.SetFloat("speed", 1.25f);
            Assert.False(comp.GetBool("isRunning"));
            Assert.Equal(7, comp.GetInteger("count"));
            Assert.Equal(1.25f, comp.GetFloat("speed"), precision: 5);

            Assert.Throws<ArgumentException>(() => comp.SetBool("count", true));
            Assert.Throws<ArgumentException>(() => comp.GetInteger("isRunning"));
            Assert.Throws<ArgumentException>(() => comp.SetTrigger("speed"));
            Assert.Throws<ArgumentException>(() => comp.SetBool("missing", true));
            Assert.Throws<ArgumentException>(() => comp.GetBool("missing"));
        }

        [Fact]
        public void TriggerTransition_EntersState_AndConsumesTrigger()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                new[] { new AnimatorParameter("attack", AnimatorParameterType.Trigger) },
                new[]
                {
                    new AnimatorState("Idle", "", isDefault: true),
                    new AnimatorState("Attack", ""),
                },
                new[]
                {
                    new AnimatorTransition("Idle", "Attack",
                        new[] { new AnimatorCondition("attack", AnimatorConditionOperator.Any) }),
                }));
            comp.RegisterStateClip("Idle", TrackClip("idle"));
            comp.RegisterStateClip("Attack", TrackClip("attack", ("", "localPosition.x", 0f, 10f)));

            comp.Play("Idle");
            comp.SetTrigger("attack");
            owner.Update(Frame(16));

            Assert.Equal("Attack", comp.CurrentStateName);
            Assert.False(comp.GetTriggerState("attack"));

            // Consumed: re-entering Idle must not immediately bounce back.
            comp.Play("Idle");
            owner.Update(Frame(16));
            Assert.Equal("Idle", comp.CurrentStateName);
        }

        [Fact]
        public void BoolConditionTransition_FiresWhenParameterSet()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                new[] { new AnimatorParameter("isRunning", AnimatorParameterType.Bool) },
                new[]
                {
                    new AnimatorState("Idle", "", isDefault: true),
                    new AnimatorState("Run", ""),
                },
                new[]
                {
                    new AnimatorTransition("Idle", "Run",
                        new[] { new AnimatorCondition("isRunning", AnimatorConditionOperator.IsTrue) }),
                }));
            comp.RegisterStateClip("Idle", TrackClip("idle"));
            comp.RegisterStateClip("Run", TrackClip("run", ("", "localPosition.x", 0f, 10f)));

            comp.Play("Idle");
            owner.Update(Frame(16));
            Assert.Equal("Idle", comp.CurrentStateName);

            comp.SetBool("isRunning", true);
            owner.Update(Frame(16));
            Assert.Equal("Run", comp.CurrentStateName);
        }

        [Fact]
        public void FloatConditionTransition_FiresAboveThreshold()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                new[] { new AnimatorParameter("speed", AnimatorParameterType.Float) },
                new[]
                {
                    new AnimatorState("Idle", "", isDefault: true),
                    new AnimatorState("Fast", ""),
                },
                new[]
                {
                    new AnimatorTransition("Idle", "Fast",
                        new[] { new AnimatorCondition("speed", AnimatorConditionOperator.Greater, "2") }),
                }));
            comp.RegisterStateClip("Idle", TrackClip("idle"));
            comp.RegisterStateClip("Fast", TrackClip("fast"));

            comp.Play("Idle");
            owner.Update(Frame(16));
            Assert.Equal("Idle", comp.CurrentStateName);

            comp.SetFloat("speed", 3f);
            owner.Update(Frame(16));
            Assert.Equal("Fast", comp.CurrentStateName);
        }

        [Fact]
        public void ExitTime_GatesTransitionUntilClipReachesIt()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                new[] { new AnimatorParameter("go", AnimatorParameterType.Bool, boolValue: true) },
                new[]
                {
                    new AnimatorState("Idle", "", looping: false),
                    new AnimatorState("Next", ""),
                },
                new[]
                {
                    new AnimatorTransition("Idle", "Next",
                        new[] { new AnimatorCondition("go", AnimatorConditionOperator.IsTrue) },
                        hasExitTime: true, exitTime: 0.5f),
                }));
            comp.RegisterStateClip("Idle", TrackClip("idle", ("", "localPosition.x", 0f, 10f)));
            comp.RegisterStateClip("Next", TrackClip("next"));

            comp.Play("Idle");
            owner.Update(Frame(300));
            Assert.Equal("Idle", comp.CurrentStateName);

            owner.Update(Frame(400));
            Assert.Equal("Next", comp.CurrentStateName);
        }

        [Fact]
        public void ResetTrigger_PreventsTransition()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                new[] { new AnimatorParameter("jump", AnimatorParameterType.Trigger) },
                new[]
                {
                    new AnimatorState("Idle", "", isDefault: true),
                    new AnimatorState("Jump", ""),
                },
                new[]
                {
                    new AnimatorTransition("Idle", "Jump",
                        new[] { new AnimatorCondition("jump", AnimatorConditionOperator.Any) }),
                }));
            comp.RegisterStateClip("Idle", TrackClip("idle"));
            comp.RegisterStateClip("Jump", TrackClip("jump"));

            comp.Play("Idle");
            comp.SetTrigger("jump");
            comp.ResetTrigger("jump");
            owner.Update(Frame(16));

            Assert.Equal("Idle", comp.CurrentStateName);
            Assert.False(comp.GetTriggerState("jump"));
        }

        [Fact]
        public void CrossFade_MidBlend_AveragesBothClips()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                Array.Empty<AnimatorParameter>(),
                new[]
                {
                    new AnimatorState("Idle", "", isDefault: true),
                    new AnimatorState("Move", ""),
                },
                Array.Empty<AnimatorTransition>()));
            comp.RegisterStateClip("Idle", ConstantClip("idle", "", "localPosition.x", 0f));
            comp.RegisterStateClip("Move", ConstantClip("move", "", "localPosition.x", 10f));

            comp.Play("Idle");
            comp.CrossFade("Move", 0.2f);

            owner.Update(Frame(100));
            Assert.Equal(5f, owner.Position.X, precision: 5);

            owner.Update(Frame(100));
            Assert.Equal(10f, owner.Position.X, precision: 5);
            Assert.Equal("Move", comp.CurrentStateName);
        }

        [Fact]
        public void GetCurrentAnimatorStateInfo_ReflectsPlayback()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                Array.Empty<AnimatorParameter>(),
                new[] { new AnimatorState("Walk", "", looping: true, speed: 2f) },
                Array.Empty<AnimatorTransition>()));
            comp.RegisterStateClip("Walk", TrackClip("walk", ("", "localPosition.x", 0f, 10f)));

            comp.Play("Walk");
            owner.Update(Frame(250));

            var info = comp.GetCurrentAnimatorStateInfo();
            Assert.Equal("Walk", info.StateName);
            Assert.Equal("Walk", info.ShortStateName);
            Assert.Equal(0.5f, info.NormalizedTime, precision: 5);
            Assert.Equal(1f, info.Length, precision: 5);
            Assert.True(info.Loop);
            Assert.Equal(2f, info.Speed, precision: 5);
            Assert.True(comp.IsPlaying("Walk"));
            Assert.False(comp.IsPlaying("Idle"));
            Assert.True(comp.HasState("Walk"));
        }

        [Fact]
        public void PathResolution_MovesOwnerAndChildById()
        {
            var owner = new TestEntity();
            var child = new TestEntity();
            child.SetId("Arm");
            owner.AddChild(child);
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                Array.Empty<AnimatorParameter>(),
                new[] { new AnimatorState("Wave", "", looping: true) },
                Array.Empty<AnimatorTransition>()));
            comp.RegisterStateClip("Wave", TrackClip("wave",
                ("", "localPosition.x", 0f, 20f),
                ("Arm", "localRotation", 0f, 1f)));

            comp.Play("Wave");
            owner.Update(Frame(500));

            Assert.Equal(10f, owner.Position.X, precision: 5);
            Assert.Equal(0.5f, child.LocalRotation, precision: 5);
        }

        [Fact]
        public void OneArgumentCtor_ConstructsEmptyControllerForAssetManager()
        {
            // AssetManager.LoadAsset uses Activator.CreateInstance(type, assetName),
            // which requires an exact one-argument constructor.
            var controller = Activator.CreateInstance(typeof(AnimatorControllerAsset), "test.xml")
                as AnimatorControllerAsset;

            Assert.NotNull(controller);
            Assert.Equal("test.xml", controller!.Name);
            Assert.Empty(controller.Parameters);
            Assert.Empty(controller.States);
            Assert.Empty(controller.Transitions);
        }

        [Fact]
        public void Play_UnknownState_Throws()
        {
            var comp = new AnimatorComponent();
            comp.SetController(ControllerWith(
                Array.Empty<AnimatorParameter>(),
                new[] { new AnimatorState("Idle", "") },
                Array.Empty<AnimatorTransition>()));

            Assert.Throws<KeyNotFoundException>(() => comp.Play("Missing"));
        }

        [Fact]
        public void NoController_UpdateIsNoOp_AndGettersReturnDefaults()
        {
            var owner = new TestEntity { Position = new Vector2(7, 9) };
            var comp = Attached(owner);

            owner.Update(Frame(100));

            Assert.Equal(new Vector2(7, 9), owner.Position);
            Assert.False(comp.GetBool("anything"));
            Assert.Equal(0, comp.GetInteger("anything"));
            Assert.Equal(0f, comp.GetFloat("anything"), precision: 5);
            Assert.False(comp.HasParameter("anything"));
            Assert.Null(comp.CurrentStateName);
            Assert.Null(comp.GetCurrentAnimatorStateInfo().StateName);
        }

        [Fact]
        public void Pause_StopsAdvancing()
        {
            var owner = new TestEntity();
            var comp = Attached(owner);
            comp.SetController(ControllerWith(
                Array.Empty<AnimatorParameter>(),
                new[] { new AnimatorState("Walk", "", looping: true) },
                Array.Empty<AnimatorTransition>()));
            comp.RegisterStateClip("Walk", TrackClip("walk", ("", "localPosition.x", 0f, 10f)));

            comp.Play("Walk");
            comp.Pause();
            owner.Update(Frame(100));

            Assert.Equal(0f, owner.Position.X, precision: 5);
        }
    }
}
