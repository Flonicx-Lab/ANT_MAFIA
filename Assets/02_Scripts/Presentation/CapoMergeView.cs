using System.Collections.Generic;
using UnityEngine;

// 합쳐져 사라진 개미들이 간부가 될 개미에게 달려가 먼지 속으로 사라지고, 그 순간 모자를 씌운다.
public class CapoMergeView : MonoBehaviour
{
    private const float GatherSeconds = 0.7f;
    private const float DustSeconds = 0.45f;
    private const float RingWidth = 0.45f;
    private const float RingHeight = 0.16f;
    private const float DustLift = 0.32f; // 발이 아니라 몸을 덮는다
    private const float DustSize = 0.84f; // 간부 한 마리만 덮는다
    private const float DustGrowth = 0.36f;
    private const int JoinerOrder = 1750; // 걷는 개미와 장물보다 앞이다
    private const int DustOrder = 1800;

    [SerializeField] private SpriteRenderer _dustPrefab;

    private readonly List<Merge> _merges = new();

    // 간부 한 마리에게 모여드는 개미들이다.
    private class Merge
    {
        public HeistAntView Leader;
        public readonly List<ExtraAnt> Joiners = new();
        public readonly List<Vector2> Starts = new();
        public SpriteRenderer Dust;
        public float Age;
    }

    // 판을 새로 열 때 모여들다 만 모습을 치운다.
    public void Clear()
    {
        foreach (Merge merge in _merges)
        {
            merge.Joiners.ForEach(joiner => joiner.Remove());

            if (merge.Dust != null)
            {
                Destroy(merge.Dust.gameObject);
            }
        }

        _merges.Clear();
    }

    // 물고 있던 짐은 엔진이 이미 바닥 돈으로 바꿨다.
    public void Join(HeistAntView ant, HeistAntView leader)
    {
        ant.LeaveCrew();
        Merge merge = _merges.Find(candidate => candidate.Leader == leader);

        if (merge == null)
        {
            merge = new Merge { Leader = leader };
            _merges.Add(merge);
        }

        ExtraAnt joiner = new(ant.gameObject);
        joiner.SetOrder(JoinerOrder);
        merge.Joiners.Add(joiner);
        merge.Starts.Add(joiner.Position);
    }

    // 개미를 모두 옮긴 뒤에 부른다. 간부가 될 개미는 일을 멈추지 않으므로 지금 자리를 따라간다.
    public void Follow(float deltaSeconds)
    {
        for (int i = _merges.Count - 1; i >= 0; i--)
        {
            Merge merge = _merges[i];
            merge.Age += deltaSeconds;

            if (merge.Age < GatherSeconds)
            {
                Gather(merge);
            }
            else if (merge.Dust == null)
            {
                Finish(merge);
            }
            else if (merge.Age < GatherSeconds + DustSeconds)
            {
                FadeDust(merge);
            }
            else
            {
                Destroy(merge.Dust.gameObject);
                _merges.RemoveAt(i);
            }
        }
    }

    private static void Gather(Merge merge)
    {
        float progress = merge.Age / GatherSeconds;
        Vector2 center = merge.Leader.transform.position;

        for (int i = 0; i < merge.Joiners.Count; i++)
        {
            float angle = Mathf.PI * 2f * (i + 0.5f) / merge.Joiners.Count;
            Vector2 goal = center + new Vector2(Mathf.Cos(angle) * RingWidth, Mathf.Sin(angle) * RingHeight);
            merge.Joiners[i].WalkTo(Vector2.Lerp(merge.Starts[i], goal, progress * progress));
        }
    }

    // 먼지가 덮는 순간 치워, 모여든 개미가 그 자리에서 꺼지는 모습이 보이지 않게 한다.
    private void Finish(Merge merge)
    {
        merge.Joiners.ForEach(joiner => joiner.Remove());
        merge.Joiners.Clear();
        merge.Leader.PutOnHat();
        SoundPlayer.Instance.Play(SoundCue.Crew);
        merge.Dust = Instantiate(_dustPrefab, transform);
        merge.Dust.gameObject.SetActive(true);
        merge.Dust.sortingOrder = DustOrder;
        FadeDust(merge);
    }

    private void FadeDust(Merge merge)
    {
        float progress = Mathf.Clamp01((merge.Age - GatherSeconds) / DustSeconds);
        merge.Dust.transform.position = merge.Leader.transform.position + (Vector3.up * DustLift);
        merge.Dust.transform.localScale = _dustPrefab.transform.localScale * (DustSize + (DustGrowth * progress));
        merge.Dust.color = new Color(1f, 1f, 1f, 1f - (progress * progress));
    }
}
