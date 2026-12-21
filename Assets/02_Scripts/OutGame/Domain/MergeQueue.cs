using System.Collections.Generic;

// 예약된 합성 쌍이 짐을 정산하고 굴에 도착할 때까지 대기시키고, 둘 다 모이면 합류 완료를 알린다.
public class MergeQueue
{
    private readonly List<MergePair> _pendingPairs = new();
    private readonly HashSet<int> _waitingSquadIds = new();

    public void Enqueue(MergePair pair)
    {
        _pendingPairs.Add(pair);
    }

    public bool IsWaitingAtBurrow(int squadId) => _waitingSquadIds.Contains(squadId);

    // 예약된 조가 굴에 도착하면 대기 상태로 두고, 짝까지 모였을 때만 합류 완료를 돌려준다.
    public bool TryArriveAtBurrow(int squadId, out MergePair readyPair)
    {
        readyPair = default;

        for (int i = 0; i < _pendingPairs.Count; i++)
        {
            MergePair pair = _pendingPairs[i];

            if (pair.FirstSquadId != squadId && pair.SecondSquadId != squadId)
            {
                continue;
            }

            _waitingSquadIds.Add(squadId);
            int partnerId = pair.FirstSquadId == squadId ? pair.SecondSquadId : pair.FirstSquadId;

            if (!_waitingSquadIds.Contains(partnerId))
            {
                return false;
            }

            _pendingPairs.RemoveAt(i);
            readyPair = pair;

            return true;
        }

        return false;
    }

    public void ClearWaiting(MergePair pair)
    {
        _waitingSquadIds.Remove(pair.FirstSquadId);
        _waitingSquadIds.Remove(pair.SecondSquadId);
    }

    public void Clear()
    {
        _pendingPairs.Clear();
        _waitingSquadIds.Clear();
    }
}
