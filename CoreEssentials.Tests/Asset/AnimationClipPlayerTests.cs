using System;
using System.Collections.Generic;
using System.Linq;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Asset;

/// <summary>Tests for <see cref="AnimationClipPlayer"/> playback, wrapping and events.</summary>
public class AnimationClipPlayerTests
{
    private static AnimationClip Clip(WrapMode wrapMode = WrapMode.Once, params (float Time, string Name)[] events)
    {
        var clip = new AnimationClip(wrapMode: wrapMode);
        clip.AddTrack(new AnimationTrack("", "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 100f)));
        foreach (var (time, name) in events)
            clip.AddEvent(new AnimationEvent { Time = time, FunctionName = name });
        return clip;
    }

    private static GameTime Dt(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

    private static List<string> RecordedEvents(AnimationClipPlayer player)
    {
        var fired = new List<string>();
        player.AnimationEventFired += (_, animationEvent) => fired.Add(animationEvent.FunctionName);
        return fired;
    }

    [Fact]
    public void Update_AdvancesAndSamplesAtNewTime()
    {
        var player = new AnimationClipPlayer(Clip());

        var samples = player.Update(Dt(0.25f));

        Assert.Equal(0.25f, player.Time, precision: 5);
        Assert.Equal(25f, samples[0].Value, precision: 5);
    }

    [Fact]
    public void NormalizedTime_IsTimeOverLength_AndZeroForEmptyClip()
    {
        var player = new AnimationClipPlayer(Clip());

        player.Update(Dt(0.5f));

        Assert.Equal(0.5f, player.NormalizedTime, precision: 5);
        Assert.Equal(0f, new AnimationClipPlayer(new AnimationClip()).NormalizedTime, precision: 5);
    }

    [Fact]
    public void IsLooping_InitialDerivedFromWrapMode()
    {
        Assert.True(new AnimationClipPlayer(Clip(WrapMode.Loop)).IsLooping);
        Assert.True(new AnimationClipPlayer(Clip(WrapMode.PingPong)).IsLooping);
        Assert.False(new AnimationClipPlayer(Clip(WrapMode.Once)).IsLooping);
        Assert.False(new AnimationClipPlayer(Clip(WrapMode.ClampForever)).IsLooping);
    }

    [Fact]
    public void Update_LoopWrapsTime()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.Loop));

        var samples = player.Update(Dt(1.25f));

        Assert.Equal(0.25f, player.Time, precision: 5);
        Assert.Equal(25f, samples[0].Value, precision: 5);
    }

    [Fact]
    public void Update_PingPongFlipsDirectionAtEnd()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.PingPong));

        var forward = player.Update(Dt(1.25f));
        var backward = player.Update(Dt(0.5f));

        Assert.Equal(0.25f, player.Time, precision: 5);
        Assert.Equal(75f, forward[0].Value, precision: 5);
        Assert.Equal(25f, backward[0].Value, precision: 5);
    }

    [Fact]
    public void Update_OnceRaisesClipCompletedExactlyOnceAndStops()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.Once));
        int completions = 0;
        player.ClipCompleted += (_, clip) => completions++;
        var samples = player.Update(Dt(1.5f));
        player.Update(Dt(0.5f));

        Assert.Equal(1, completions);
        Assert.Equal(1f, player.Time, precision: 5);
        Assert.False(player.IsPlaying);
        Assert.Equal(100f, samples[0].Value, precision: 5);
    }

    [Fact]
    public void Update_LoopWithIsLoopingFalseStopsAtEndWithClipCompleted()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.Loop)) { IsLooping = false };
        int completions = 0;
        player.ClipCompleted += (_, _) => completions++;

        player.Update(Dt(1.5f));

        Assert.Equal(1, completions);
        Assert.Equal(1f, player.Time, precision: 5);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void SetTime_ClampsAndFiresNoEvents()
    {
        var player = new AnimationClipPlayer(Clip(events: [(0.5f, "mid")]));
        var fired = RecordedEvents(player);

        player.SetTime(2f);
        Assert.Equal(1f, player.Time, precision: 5);
        player.SetTime(-1f);

        Assert.Equal(0f, player.Time, precision: 5);
        player.SetTime(0.5f);
        Assert.Equal(0.5f, player.Time, precision: 5);
        Assert.Empty(fired);
    }

    [Fact]
    public void Update_FiresEventOnceWhenCrossingItsTime()
    {
        var player = new AnimationClipPlayer(Clip(events: [(0.5f, "mid")]));
        var fired = RecordedEvents(player);

        player.Update(Dt(0.25f));
        player.Update(Dt(0.25f));
        player.Update(Dt(0.25f));

        Assert.Equal(new[] { "mid" }, fired);
    }

    [Fact]
    public void Update_LoopRefiresEventOnWrap()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.Loop, (0.5f, "mid")));
        var fired = RecordedEvents(player);

        player.Update(Dt(0.75f));
        player.Update(Dt(0.75f));

        Assert.Equal(new[] { "mid", "mid" }, fired);
    }

    [Fact]
    public void Update_PingPongFiresEventWhileReversing()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.PingPong, (0.5f, "mid")));
        var fired = RecordedEvents(player);

        player.Update(Dt(0.75f));
        player.Update(Dt(0.75f));

        Assert.Equal(new[] { "mid", "mid" }, fired);
    }

    [Fact]
    public void SampleAnimation_IsPure()
    {
        var player = new AnimationClipPlayer(Clip()) { IsPlaying = false };
        player.SetTime(0.25f);

        var samples = player.SampleAnimation(0.75f);

        Assert.Equal(75f, samples[0].Value, precision: 5);
        Assert.Equal(0.25f, player.Time, precision: 5);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void Update_SpeedScalesAdvance_AndClampsToMinimum()
    {
        var player = new AnimationClipPlayer(Clip()) { Speed = 2f };

        player.Update(Dt(0.25f));
        player.Speed = 0f;

        Assert.Equal(0.5f, player.Time, precision: 5);
        Assert.Equal(0.01f, player.Speed, precision: 5);
    }

    [Fact]
    public void Update_PausedDoesNotAdvance()
    {
        var player = new AnimationClipPlayer(Clip());
        player.Pause();

        var samples = player.Update(Dt(0.5f));

        Assert.Equal(0f, player.Time, precision: 5);
        Assert.Equal(0f, samples[0].Value, precision: 5);
    }

    [Fact]
    public void Stop_PausesAndResetsTime_ResetPlaysFromStart()
    {
        var player = new AnimationClipPlayer(Clip());
        player.Update(Dt(0.5f));

        player.Stop();
        Assert.False(player.IsPlaying);
        Assert.Equal(0f, player.Time, precision: 5);

        player.Reset();
        Assert.True(player.IsPlaying);
        Assert.Equal(0f, player.Time, precision: 5);
    }

    [Fact]
    public void Update_EmptyClip_ReturnsSampleAtZeroWithoutCrashing()
    {
        var player = new AnimationClipPlayer(new AnimationClip());

        var samples = player.Update(Dt(0.5f));

        Assert.Empty(samples);
        Assert.Equal(0f, player.Time, precision: 5);
    }

    [Fact]
    public void Update_AfterCompletion_PlayRestartsAndAdvances()
    {
        var player = new AnimationClipPlayer(Clip(WrapMode.Once));
        player.Update(Dt(1.5f));

        player.Play();
        player.Update(Dt(0.25f));

        Assert.True(player.IsPlaying);
        Assert.Equal(0.25f, player.Time, precision: 5);
    }
}
