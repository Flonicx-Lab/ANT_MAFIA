using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 잃은 개미들이 주인 벌레에게 달려들어 먼지 속에서 싸우고, 주인을 쫓아낸 뒤 돌아오지 않는다.
public class TurfFightView : MonoBehaviour
{
    private const float ChargeSeconds = 0.8f;
    private const float FightSeconds = 1.3f;
    private const float FadeSeconds = 0.35f;
    private const float RingWidth = 0.95f;
    private const float RingHeight = 0.3f;
    private const float PuffSeconds = 0.32f;
    private const float PuffRatio = 0.28f;
    private const int FighterOrder = 1750;
    private const int DustOrder = 1800;

    [SerializeField] private SpriteRenderer[] _dusts; // 주인을 덮는 먼지구름이다

    private readonly List<ExtraAnt> _fighters = new();
    private readonly List<Vector2> _starts = new(); // 싸울 개미가 달려들기 시작한 자리다
    private Vector3[] _dustScales;

    private void Awake()
    {
        _dustScales = System.Array.ConvertAll(_dusts, dust => dust.transform.localScale);
        ShowDust(0f);
    }

    // 판을 새로 열 때 싸우다 만 모습을 치운다.
    public void Clear()
    {
        RemoveFighters();
        ShowDust(0f);
    }

    // 물고 있던 짐은 엔진이 이미 바닥 돈으로 바꿨다.
    public void Join(HeistAntView ant)
    {
        ant.LeaveSpot();
        ant.Hole.LeaveDropPlace(ant);
        ant.Gear.EmptyBag();
        ExtraAnt fighter = new(ant.gameObject);
        fighter.SetOrder(FighterOrder);
        _fighters.Add(fighter);
        _starts.Add(fighter.Position);
    }

    // 잃은 개미는 몇 프레임 늦게 들어올 수 있어, 들어온 만큼만 달려들게 한다.
    public IEnumerator FightRoutine(OwnerView owner, float exitX)
    {
        transform.position = owner.Position;

        for (float elapsed = 0f; elapsed < ChargeSeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / ChargeSeconds;

            for (int i = 0; i < _fighters.Count; i++)
            {
                _fighters[i].WalkTo(Vector2.Lerp(_starts[i], FindRingPoint(owner.Position, i), progress * progress));
            }

            yield return null;
        }

        for (float elapsed = 0f; elapsed < FightSeconds; elapsed += Time.deltaTime)
        {
            ShowDust(Mathf.Clamp01(elapsed / PuffSeconds));
            owner.Shake();
            yield return null;
        }

        // 먼지가 가장 짙을 때 치워, 싸운 개미가 그 자리에서 꺼지는 모습이 보이지 않게 한다.
        RemoveFighters();
        StartCoroutine(FadeRoutine());

        yield return owner.FleeRoutine(exitX);
    }

    private IEnumerator FadeRoutine()
    {
        for (float elapsed = 0f; elapsed < FadeSeconds; elapsed += Time.deltaTime)
        {
            ShowDust(1f - (elapsed / FadeSeconds));
            yield return null;
        }

        ShowDust(0f);
    }

    private void RemoveFighters()
    {
        _fighters.ForEach(fighter => fighter.Remove());
        _fighters.Clear();
        _starts.Clear();
    }

    private Vector2 FindRingPoint(Vector2 center, int index)
    {
        float angle = Mathf.PI * 2f * index / _fighters.Count;

        return center + new Vector2(Mathf.Cos(angle) * RingWidth, Mathf.Sin(angle) * RingHeight);
    }

    private void ShowDust(float strength)
    {
        for (int i = 0; i < _dusts.Length; i++)
        {
            float puff = 1f + (PuffRatio * Mathf.Sin((Time.time / PuffSeconds * Mathf.PI) + (i * 2f)));
            _dusts[i].enabled = strength > 0f;
            _dusts[i].sortingOrder = DustOrder + i;
            _dusts[i].color = new Color(1f, 1f, 1f, strength);
            _dusts[i].transform.localScale = _dustScales[i] * (puff * Mathf.Lerp(0.5f, 1f, strength));
        }
    }
}
