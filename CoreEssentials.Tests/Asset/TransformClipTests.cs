using System;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Asset;

/// <summary>
/// Tests for <see cref="TransformClip"/> sampling and <see cref="TransformClipPlayer"/>
/// playback. Pure math — no graphics device or AssetManager required.
/// </summary>
public class TransformClipTests
{
    private static TransformClip PopIn() => new(new[]
    {
        new Keyframe(0f, position: new Vector2(0, 0), scale: new Vector2(0.5f, 0.5f)),
        new Keyframe(0.2f, position: new Vector2(100, 50), scale: Vector2.One),
    });

    private static GameTime Dt(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

    // ===== Sampling =====

    [Fact]
    public void Sample_BeforeFirstKeyframe_HoldsFirstValues()
    {
        var sample = PopIn().Sample(-1f);

        Assert.Equal(new Vector2(0, 0), sample.Position);
        Assert.Equal(new Vector2(0.5f, 0.5f), sample.Scale);
    }

    [Fact]
    public void Sample_AfterLastKeyframe_HoldsLastValues()
    {
        var sample = PopIn().Sample(10f);

        Assert.Equal(new Vector2(100, 50), sample.Position);
        Assert.Equal(Vector2.One, sample.Scale);
    }

    [Fact]
    public void Sample_Midpoint_InterpolatesLinearly()
    {
        var sample = PopIn().Sample(0.1f);

        Assert.Equal(new Vector2(50, 25), sample.Position);
        Assert.Equal(new Vector2(0.75f, 0.75f), sample.Scale);
    }

    [Fact]
    public void Sample_UnanimatedChannel_IsNull()
    {
        var sample = PopIn().Sample(0.1f);

        Assert.Null(sample.Rotation);
    }

    [Fact]
    public void Sample_RotationOnlyClip_InterpolatesRotation()
    {
        var clip = new TransformClip(new[]
        {
            new Keyframe(0f, rotation: 0f),
            new Keyframe(1f, rotation: MathHelper.Pi),
        });

        var sample = clip.Sample(0.5f);

        Assert.Equal(MathHelper.Pi / 2, sample.Rotation!.Value, precision: 5);
        Assert.Null(sample.Position);
        Assert.Null(sample.Scale);
    }

    [Fact]
    public void Sample_OneSidedChannel_HoldsNearestValue()
    {
        var clip = new TransformClip(new[]
        {
            new Keyframe(0f, position: new Vector2(10, 10)),
            new Keyframe(1f, rotation: 1f),
        });

        var sample = clip.Sample(0.5f);

        Assert.Equal(new Vector2(10, 10), sample.Position);
        Assert.Equal(1f, sample.Rotation!.Value, precision: 5);
    }

    [Fact]
    public void Sample_OneSidedChannel_HoldsPresentValueAcrossSpan()
    {
        var clip = new TransformClip(new[]
        {
            new Keyframe(0f, position: new Vector2(10, 10)),
            new Keyframe(1f, position: new Vector2(20, 20), rotation: 1f),
            new Keyframe(2f, rotation: 2f),
        });

        var middle = clip.Sample(0.5f);
        Assert.Equal(new Vector2(15, 15), middle.Position);
        Assert.Equal(1f, middle.Rotation!.Value, precision: 5);

        var oneSided = clip.Sample(1.5f);
        Assert.Equal(new Vector2(20, 20), oneSided.Position);
        Assert.Equal(1.5f, oneSided.Rotation!.Value, precision: 5);
    }

    [Fact]
    public void Constructor_SortsKeyframesByTime()
    {
        var clip = new TransformClip(new[]
        {
            new Keyframe(1f, position: new Vector2(100, 0)),
            new Keyframe(0f, position: new Vector2(0, 0)),
        });

        Assert.Equal(0f, clip.Keyframes[0].Time);
        Assert.Equal(1f, clip.Duration);
    }

    [Fact]
    public void Sample_EmptyClip_ReturnsEmptySample()
    {
        var sample = new TransformClip(Array.Empty<Keyframe>()).Sample(1f);

        Assert.Null(sample.Position);
        Assert.Null(sample.Rotation);
        Assert.Null(sample.Scale);
    }

    // ===== Player =====

    [Fact]
    public void Player_UpdateAdvancesAndSamples()
    {
        var player = new TransformClipPlayer(PopIn());

        var sample = player.Update(Dt(0.1f));

        Assert.Equal(new Vector2(50, 25), sample.Position);
        Assert.Equal(0.1f, player.Time, precision: 5);
    }

    [Fact]
    public void Player_LoopingWrapsTime()
    {
        var player = new TransformClipPlayer(PopIn());

        player.Update(Dt(0.3f));

        Assert.Equal(0.1f, player.Time, precision: 5);
        Assert.True(player.IsPlaying);
    }

    [Fact]
    public void Player_NonLoopingStopsAtEndAndRaisesCompleted()
    {
        var player = new TransformClipPlayer(PopIn()) { IsLooping = false };
        var completed = new System.Collections.Generic.List<TransformClip>();
        player.ClipCompleted += (_, clip) => completed.Add(clip);

        player.Update(Dt(0.3f));

        Assert.Equal(0.2f, player.Time, precision: 5);
        Assert.False(player.IsPlaying);
        Assert.Single(completed);
    }

    [Fact]
    public void Player_SpeedScalesAdvance()
    {
        var player = new TransformClipPlayer(PopIn()) { Speed = 2f };

        player.Update(Dt(0.05f));

        Assert.Equal(0.1f, player.Time, precision: 5);
    }

    [Fact]
    public void Player_PausedDoesNotAdvance()
    {
        var player = new TransformClipPlayer(PopIn());
        player.Pause();

        player.Update(Dt(0.1f));

        Assert.Equal(0f, player.Time, precision: 5);
    }

    [Fact]
    public void Player_ResetRestartsFromFirstKeyframe()
    {
        var player = new TransformClipPlayer(PopIn());
        player.Update(Dt(0.1f));

        player.Reset();

        Assert.Equal(0f, player.Time, precision: 5);
        Assert.True(player.IsPlaying);
    }

    [Fact]
    public void Player_StopResetsAndPauses()
    {
        var player = new TransformClipPlayer(PopIn());
        player.Update(Dt(0.1f));

        player.Stop();

        Assert.Equal(0f, player.Time, precision: 5);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void Player_SetTimeClampsToDuration()
    {
        var player = new TransformClipPlayer(PopIn());

        player.SetTime(99f);

        Assert.Equal(0.2f, player.Time, precision: 5);
    }
}
