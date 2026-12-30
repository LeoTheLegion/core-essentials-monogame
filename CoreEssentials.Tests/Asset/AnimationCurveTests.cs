using CoreEssentials.Assets;
using Xunit;

namespace CoreEssentials.Tests.Asset;

/// <summary>Tests for <see cref="AnimationCurve"/> evaluation, key editing and wrap modes.</summary>
public class AnimationCurveTests
{
    private static AnimationCurve SmoothCurve() => new()
    {
        PreWrapMode = WrapMode.ClampForever,
        PostWrapMode = WrapMode.ClampForever,
    };

    [Fact]
    public void Evaluate_HermiteMidpoint_UsesTangents()
    {
        var curve = SmoothCurve();
        curve.AddKey(new CurveKeyframe(0f, 0f, 0f, 2f, TangentMode.Smooth, TangentMode.Smooth));
        curve.AddKey(new CurveKeyframe(1f, 1f, 2f, 0f, TangentMode.Smooth, TangentMode.Smooth));

        Assert.Equal(0f, curve.Evaluate(0f), precision: 5);
        Assert.Equal(0.5f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(1f, curve.Evaluate(1f), precision: 5);
    }

    [Fact]
    public void Evaluate_ConstantSegment_HoldsStartValue()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 3f, outTangentMode: TangentMode.Constant);
        curve.AddKey(1f, 9f);

        Assert.Equal(3f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(3f, curve.Evaluate(0.999f), precision: 5);
        Assert.Equal(9f, curve.Evaluate(1f), precision: 5);
    }

    [Fact]
    public void Evaluate_LinearMode_IsStraightLine()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0f, outTangentMode: TangentMode.Linear);
        curve.AddKey(2f, 10f);

        Assert.Equal(2.5f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(5f, curve.Evaluate(1f), precision: 5);
    }

    [Fact]
    public void Evaluate_BeforeFirstKey_Clamps()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PreWrapMode = WrapMode.ClampForever;

        Assert.Equal(0f, curve.Evaluate(-5f), precision: 5);
    }

    [Fact]
    public void Evaluate_AfterLastKey_Clamps()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PostWrapMode = WrapMode.Once;

        Assert.Equal(10f, curve.Evaluate(5f), precision: 5);
    }

    [Fact]
    public void Evaluate_LoopPreWrap_Wraps()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PreWrapMode = WrapMode.Loop;

        Assert.Equal(5f, curve.Evaluate(-0.5f), precision: 5);
    }

    [Fact]
    public void Evaluate_LoopPostWrap_Wraps()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PostWrapMode = WrapMode.Loop;

        Assert.Equal(5f, curve.Evaluate(1.5f), precision: 5);
        Assert.Equal(2f, curve.Evaluate(3.2f), precision: 5);
    }

    [Fact]
    public void Evaluate_PingPongPreWrap_Reflects()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PreWrapMode = WrapMode.PingPong;

        Assert.Equal(5f, curve.Evaluate(-0.5f), precision: 5);
    }

    [Fact]
    public void Evaluate_PingPongPostWrap_Reflects()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        curve.PostWrapMode = WrapMode.PingPong;

        Assert.Equal(5f, curve.Evaluate(1.5f), precision: 5);
        Assert.Equal(5f, curve.Evaluate(2.5f), precision: 5);
        Assert.Equal(0f, curve.Evaluate(2f), precision: 5);
    }

    [Fact]
    public void Evaluate_EmptyCurve_ReturnsZero()
    {
        Assert.Equal(0f, new AnimationCurve().Evaluate(1f), precision: 5);
    }

    [Fact]
    public void Evaluate_SingleKey_IsConstant()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0.5f, 7f);

        Assert.Equal(7f, curve.Evaluate(-1f), precision: 5);
        Assert.Equal(7f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(7f, curve.Evaluate(99f), precision: 5);
    }

    [Fact]
    public void Factory_Linear_InterpolatesStraight()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 2f, 10f);

        Assert.Equal(2, curve.Keys.Count);
        Assert.Equal(2f, curve.Length);
        Assert.Equal(2.5f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(10f, curve.Evaluate(2f), precision: 5);
    }

    [Fact]
    public void Factory_EaseInOut_StartsAndEndsFlat()
    {
        var curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        Assert.Equal(0f, curve.Evaluate(0f), precision: 5);
        Assert.Equal(0.5f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(1f, curve.Evaluate(1f), precision: 5);
        Assert.Equal(TangentMode.Smooth, curve.Keys[0].OutTangentMode);
        Assert.Equal(0f, curve.Keys[0].OutTangent, precision: 5);
    }

    [Fact]
    public void Factory_Constant_HoldsValue()
    {
        var curve = AnimationCurve.Constant(0f, 2f, 4f);

        Assert.Equal(4f, curve.Evaluate(0.5f), precision: 5);
        Assert.Equal(4f, curve.Evaluate(1.9f), precision: 5);
        Assert.Equal(TangentMode.Constant, curve.Keys[0].OutTangentMode);
    }

    [Fact]
    public void AddKey_InsertsSortedAndReplacesSameTime()
    {
        var curve = new AnimationCurve();
        curve.AddKey(2f, 20f);
        curve.AddKey(0f, 0f);

        Assert.Equal(0f, curve.Keys[0].Time);
        Assert.Equal(2f, curve.Keys[1].Time);

        curve.AddKey(0f, 99f);

        Assert.Equal(2, curve.Keys.Count);
        Assert.Equal(99f, curve.Keys[0].Value, precision: 5);
    }

    [Fact]
    public void MoveKey_UpdatesAndResorts()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0f);
        curve.AddKey(1f, 10f);

        curve.MoveKey(0, 0.5f, 99f);

        Assert.Equal(0.5f, curve.Keys[0].Time);
        Assert.Equal(99f, curve.Keys[0].Value, precision: 5);
        Assert.Equal(1f, curve.Keys[1].Time);
    }

    [Fact]
    public void MoveKey_OutOfRange_Throws()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new AnimationCurve().MoveKey(0, 0f, 0f));
    }

    [Fact]
    public void RemoveKey_RemovesAtIndex()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0f);
        curve.AddKey(1f, 1f);

        curve.RemoveKey(0);

        Assert.Single(curve.Keys);
        Assert.Equal(1f, curve.Keys[0].Time);
    }

    [Fact]
    public void RemoveKey_OutOfRange_Throws()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0f);
        Assert.Throws<System.ArgumentOutOfRangeException>(() => curve.RemoveKey(1));
    }

    [Fact]
    public void ClearKeys_RemovesAll()
    {
        var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        curve.ClearKeys();

        Assert.Empty(curve.Keys);
        Assert.Equal(0f, curve.Length);
        Assert.Equal(0f, curve.Evaluate(0.5f), precision: 5);
    }

    [Fact]
    public void SetKeys_SortsAndCopies()
    {
        var curve = new AnimationCurve();
        curve.SetKeys(new[]
        {
            new CurveKeyframe(1f, 10f),
            new CurveKeyframe(0f, 0f),
        });

        Assert.Equal(0f, curve.Keys[0].Time);
        Assert.Equal(1f, curve.Keys[1].Time);
    }

    [Fact]
    public void CopyFrom_CopiesKeysAndWrapModes()
    {
        var source = AnimationCurve.Linear(0f, 0f, 1f, 10f);
        source.PreWrapMode = WrapMode.Loop;
        var copy = new AnimationCurve();
        copy.CopyFrom(source);

        Assert.Equal(2, copy.Keys.Count);
        Assert.Equal(5f, copy.Evaluate(0.5f), precision: 5);
        Assert.Equal(WrapMode.Loop, copy.PreWrapMode);
    }

    [Fact]
    public void SmoothTangents_AveragesNeighborSlopes()
    {
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0f);
        curve.AddKey(1f, 2f);
        curve.AddKey(2f, 2f);

        curve.SmoothTangents(1);

        Assert.Equal(1f, curve.Keys[1].InTangent, precision: 5);
        Assert.Equal(1f, curve.Keys[1].OutTangent, precision: 5);
        Assert.Equal(TangentMode.Smooth, curve.Keys[1].InTangentMode);
        Assert.Equal(TangentMode.Smooth, curve.Keys[1].OutTangentMode);
    }

    [Fact]
    public void Length_IsLastMinusFirstKeyTime()
    {
        var curve = new AnimationCurve();
        curve.AddKey(1f, 0f);
        curve.AddKey(3f, 1f);

        Assert.Equal(2f, curve.Length);
    }
}
