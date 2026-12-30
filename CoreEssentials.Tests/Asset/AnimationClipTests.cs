using System;
using System.Linq;
using CoreEssentials.Assets;
using Xunit;

namespace CoreEssentials.Tests.Asset;

/// <summary>Tests for <see cref="AnimationClip"/> sampling, events and track validation.</summary>
public class AnimationClipTests
{
    private static AnimationClip TwoTrackClip() => new("move_arm")
    {
        WrapMode = WrapMode.Once,
    };

    [Fact]
    public void Sample_MultipleTracksAndPaths_ReturnsAll()
    {
        var clip = TwoTrackClip();
        clip.AddTrack(new AnimationTrack("", "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 10f)));
        clip.AddTrack(new AnimationTrack("Arm", "localRotation", AnimationCurve.Linear(0f, 0f, 1f, 2f)));

        var samples = clip.Sample(0.5f);

        Assert.Equal(2, samples.Count);
        Assert.Equal("", samples[0].Path);
        Assert.Equal("localPosition.x", samples[0].Property);
        Assert.Equal(5f, samples[0].Value, precision: 5);
        Assert.Equal("Arm", samples[1].Path);
        Assert.Equal("localRotation", samples[1].Property);
        Assert.Equal(1f, samples[1].Value, precision: 5);
    }

    [Fact]
    public void Sample_IsPure_RepeatedCallsAgree()
    {
        var clip = TwoTrackClip();
        clip.AddTrack(new AnimationTrack("", "localScale.x", AnimationCurve.Linear(0f, 1f, 1f, 3f)));

        var first = clip.Sample(0.25f);
        var second = clip.Sample(0.25f);

        Assert.Equal(first[0].Value, second[0].Value, precision: 5);
        Assert.Equal(1.5f, first[0].Value, precision: 5);
    }

    [Fact]
    public void Sample_AppliesClipWrapMode()
    {
        var clip = new AnimationClip(wrapMode: WrapMode.Loop);
        clip.AddTrack(new AnimationTrack("", "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 10f)));

        Assert.Equal(5f, clip.Sample(1.5f)[0].Value, precision: 5);
    }

    [Fact]
    public void Sample_EmptyClip_ReturnsNoSamples()
    {
        Assert.Empty(new AnimationClip().Sample(1f));
    }

    [Fact]
    public void Events_AreSortedByTime()
    {
        var clip = new AnimationClip();
        clip.AddEvent(new AnimationEvent { Time = 0.5f, FunctionName = "late" });
        clip.AddEvent(new AnimationEvent { Time = 0.1f, FunctionName = "early" });
        clip.AddEvent(new AnimationEvent { Time = 0.3f, FunctionName = "middle" });

        Assert.Equal(0.1f, clip.Events[0].Time);
        Assert.Equal("early", clip.Events[0].FunctionName);
        Assert.Equal("middle", clip.Events[1].FunctionName);
        Assert.Equal("late", clip.Events[2].FunctionName);
    }

    [Fact]
    public void Track_UnknownProperty_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new AnimationTrack("", "position", AnimationCurve.Linear(0f, 0f, 1f, 1f)));
    }

    [Fact]
    public void Track_AllSupportedProperties_AreAccepted()
    {
        foreach (var property in AnimationTrack.SupportedProperties)
        {
            var track = new AnimationTrack("", property, AnimationCurve.Constant(0f, 1f, 1f));
            Assert.Equal(property, track.Property);
        }
    }

    [Fact]
    public void Length_FallsBackToMaxKeyTime()
    {
        var clip = new AnimationClip();
        clip.AddTrack(new AnimationTrack("", "localPosition.x", AnimationCurve.Linear(0f, 0f, 1.2f, 5f)));
        clip.AddTrack(new AnimationTrack("Arm", "localRotation", AnimationCurve.Linear(0f, 0f, 0.5f, 1f)));

        Assert.Equal(1.2f, clip.Length, precision: 5);
    }

    [Fact]
    public void Length_ExplicitValueWins()
    {
        var clip = new AnimationClip(length: 2f);
        clip.AddTrack(new AnimationTrack("", "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f)));

        Assert.Equal(2f, clip.Length, precision: 5);
    }

    [Fact]
    public void Defaults_FrameRate30Once()
    {
        var clip = new AnimationClip();

        Assert.Equal(30f, clip.FrameRate, precision: 5);
        Assert.Equal(WrapMode.Once, clip.WrapMode);
        Assert.Equal(0f, clip.Length, precision: 5);
        Assert.NotNull(clip.Events);
    }

    [Fact]
    public void AnimationEvent_Defaults_UnsetParameters()
    {
        var animationEvent = new AnimationEvent();

        Assert.Equal(0f, animationEvent.Time, precision: 5);
        Assert.Equal(string.Empty, animationEvent.FunctionName);
        Assert.False(animationEvent.HasFloatParameter);
        Assert.False(animationEvent.HasIntParameter);
        Assert.False(animationEvent.HasStringParameter);
    }

    [Fact]
    public void AnimationEvent_ParameterFlags_CanBeSet()
    {
        var animationEvent = new AnimationEvent
        {
            Time = 0.25f,
            FunctionName = "OnHit",
            FloatParameter = 1.5f,
            HasFloatParameter = true,
            IntParameter = 3,
            HasIntParameter = true,
            StringParameter = "boom",
            HasStringParameter = true,
        };

        Assert.Equal(1.5f, animationEvent.FloatParameter, precision: 5);
        Assert.Equal(3, animationEvent.IntParameter);
        Assert.Equal("boom", animationEvent.StringParameter);
        Assert.True(animationEvent.HasStringParameter);
    }
}
