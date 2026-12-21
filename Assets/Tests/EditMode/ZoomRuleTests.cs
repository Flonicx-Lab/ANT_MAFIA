using System;
using NUnit.Framework;

// 단계 번호가 20%씩 커지는 카메라 배율로 바뀌는지 확인한다.
public class ZoomRuleTests
{
    [Test]
    public void 첫_단계는_원래_크기다()
    {
        Assert.AreEqual(1f, ZoomRule.CalculateScale(0), 0.0001f);
    }

    [Test]
    public void 단계가_하나_넘어가면_20퍼센트_커진다()
    {
        Assert.AreEqual(1.2f, ZoomRule.CalculateScale(1), 0.0001f);
    }

    [Test]
    public void 단계마다_앞_단계의_20퍼센트씩_커진다()
    {
        Assert.AreEqual(1.2f * 1.2f * 1.2f * 1.2f, ZoomRule.CalculateScale(4), 0.0001f);
    }

    [Test]
    public void 음수_단계는_거절한다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ZoomRule.CalculateScale(-1));
    }
}
