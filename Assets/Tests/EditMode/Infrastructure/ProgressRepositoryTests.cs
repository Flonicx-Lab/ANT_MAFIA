using System.IO;
using NUnit.Framework;

// 서버에 남은 진행 상태를 온전할 때만 받아들이는지 확인한다.
public class ProgressRepositoryTests
{
    private const string ValidJson = @"[{""progress"":{""balance"":9.5,""revenue"":20,""hireCount"":3,
        ""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""},{""id"":3,""kind"":""Carrier"",""grade"":""Rare""}]}}]";

    [Test]
    public void Parse_ValidJson_KeepsSavedValues()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(9.5m, snapshot.Balance.Amount);
        Assert.AreEqual(20m, snapshot.Revenue.Amount);
        Assert.AreEqual(3, snapshot.HireCount);
        Assert.AreEqual(2, snapshot.Squads.Count);
        Assert.AreEqual(AntGrade.Rare, snapshot.Squads[1].Grade);
    }

    [Test]
    public void Parse_NoRow_ReturnsNull()
    {
        Assert.IsNull(ProgressRepository.Parse("[]"));
    }

    [TestCase(@"[{""progress"":{""balance"":-1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Ghost"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""99""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""},{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":0,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase("not json")]
    public void Parse_UnusableValue_Throws(string json)
    {
        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }
}
