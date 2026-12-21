using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 서버 함수가 돌려준 기록, 닉네임, 랭킹을 온전할 때만 받아들이는지 확인한다.
public class RunRecordRepositoryTests
{
    [Test]
    public void ParseRecord_FasterRun_IsNewBest()
    {
        RunRecord record = RunRecordRepository.ParseRecord(@"[{""clear_seconds"":812.25,""best_seconds"":812.25}]");

        Assert.AreEqual(812.25m, record.ClearSeconds);
        Assert.IsTrue(record.IsRecorded);
        Assert.IsTrue(record.IsNewBest);
    }

    [Test]
    public void ParseRecord_SlowerRun_KeepsBestAndIsNotNewBest()
    {
        RunRecord record = RunRecordRepository.ParseRecord(@"[{""clear_seconds"":900,""best_seconds"":812.25}]");

        Assert.AreEqual(812.25m, record.BestSeconds);
        Assert.IsFalse(record.IsNewBest);
    }

    [Test]
    public void ParseRecord_NoStartTime_IsNotRecorded()
    {
        RunRecord record = RunRecordRepository.ParseRecord(@"[{""clear_seconds"":null,""best_seconds"":null}]");

        Assert.IsFalse(record.IsRecorded);
        Assert.IsFalse(record.IsNewBest);
    }

    [TestCase("[]")]
    [TestCase("[null]")]
    [TestCase("not json")]
    [TestCase(@"[{""clear_seconds"":""abc"",""best_seconds"":1}]")]
    public void ParseRecord_UnusableValue_Throws(string json)
    {
        Assert.Throws<InvalidDataException>(() => RunRecordRepository.ParseRecord(json));
    }

    [Test]
    public void ParseNickname_ReadsTextOrNull()
    {
        Assert.AreEqual("개미왕", RunRecordRepository.ParseNickname(@"""개미왕"""));
        Assert.IsNull(RunRecordRepository.ParseNickname("null"));
    }

    [Test]
    public void ParseRanking_KeepsOrderAndMine()
    {
        List<RankingEntry> entries = RunRecordRepository.ParseRanking(
            @"[{""rank"":1,""nickname"":""가"",""clear_seconds"":600.5,""is_mine"":false},
               {""rank"":14,""nickname"":""나"",""clear_seconds"":901,""is_mine"":true}]");

        Assert.AreEqual(2, entries.Count);
        Assert.AreEqual("가", entries[0].Nickname);
        Assert.AreEqual(600.5m, entries[0].ClearSeconds);
        Assert.AreEqual(14, entries[1].Rank);
        Assert.IsTrue(entries[1].IsMine);
    }

    [TestCase(@"[{""rank"":1,""nickname"":""가"",""is_mine"":false}]")]
    [TestCase("{}")]
    public void ParseRanking_UnusableValue_Throws(string json)
    {
        Assert.Throws<InvalidDataException>(() => RunRecordRepository.ParseRanking(json));
    }
}
