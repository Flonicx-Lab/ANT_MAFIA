using System;
using NUnit.Framework;

// 단계 번호가 기획서 화면 배율의 역수인 카메라 배율로 바뀌는지 확인한다.
public class ZoomRuleTests
{
    [TestCase(0, 1.00f)]
    [TestCase(1, 0.80f)]
    [TestCase(2, 0.60f)]
    [TestCase(3, 0.40f)]
    [TestCase(4, 0.25f)]
    public void 카메라_배율은_단계별_화면_배율의_역수다(int stageIndex, float screenScale)
    {
        Assert.AreEqual(1f / screenScale, ZoomRule.CalculateScale(stageIndex), 0.0001f);
    }

    [Test]
    public void 마지막_단계는_카메라가_네_배다()
    {
        Assert.AreEqual(4f, ZoomRule.CalculateScale(4), 0.0001f);
    }

    [Test]
    public void 음수_단계는_거절한다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ZoomRule.CalculateScale(-1));
    }

    [Test]
    public void 배율표_밖_단계는_거절한다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ZoomRule.CalculateScale(ZoomRule.StageCount));
    }
}
