using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 총공격에 나선 개미들이 주인을 에워싸고 먼지 속에서 싸우는 모습을 맡는다.
public class TurfFightView : MonoBehaviour
{
    private const float ChargeSeconds = 1.1f;
    private const float FadeSeconds = 0.35f;
    private const float PuffSeconds = 0.32f;
    private const float PuffRatio = 0.28f;
    private const float ThinnestDust = 0.45f; // 싸우는 개미와 주인이 보이게 먼지가 옅어지는 때다
    private const float DustCycleSeconds = 1.6f;
    private const float DustHeight = 1.5f; // 키가 이만큼인 주인을 다 덮는 크기로 먼지를 놓았다
    private const float LeapSeconds = 0.8f;
    private const float NearRing = 0.4f; // 주인의 폭에 곱한다
    private const float FarRing = 0.8f;
    private const float RingFlatness = 0.3f;
    private const float RightRingRatio = 0.4f; // 오른쪽은 길이 막혀 바짝 붙는다
    private const float RingStep = 0.618f;
    private const float LungeRatio = 0.35f;
    private const float LungeSpeed = 7f;
    private const int DustOrder = 1800;

    [SerializeField] private SpriteRenderer[] _dusts; // 주인을 덮는 먼지구름이다

    private readonly Dictionary<HeistAntView, (int Index, Vector2 Start)> _fighters = new();
    private Vector3[] _dustScales;
    private OwnerView _owner;
    private float _age;

    private void Awake()
    {
        _dustScales = System.Array.ConvertAll(_dusts, dust => dust.transform.localScale);
        ShowDust(0f);
    }

    // 판을 새로 열 때 싸우다 만 모습을 치운다.
    public void Clear()
    {
        StopAllCoroutines();
        SoundPlayer.Instance.EndFight();
        _fighters.Clear();
        ShowDust(0f);
    }

    // 싸우는 개미 한 마리를 움직이고 이번 프레임에 설 자리를 돌려준다.
    public Vector2 Follow(HeistAntView ant, AntGlide glide, AntBodyView body)
    {
        Vector2 point = FindPoint(ant);
        glide.Face((_age < ChargeSeconds ? point.x : _owner.Position.x) - ant.Foot.x);
        body.Walk();

        return point;
    }

    // 엔진의 싸움이 끝날 때까지 이어진다. 이겼는지는 부른 쪽이 본다.
    public IEnumerator FightRoutine(OwnerView owner, TurfWar war)
    {
        _owner = owner;
        _age = 0f;
        bool isStarted = false;
        transform.position = owner.Position;
        transform.localScale = Vector3.one * (owner.Height / DustHeight);
        SoundPlayer.Instance.Play(SoundCue.Charge);

        while (war.IsFighting)
        {
            float fought = _age - ChargeSeconds;

            if (fought > 0f)
            {
                if (!isStarted)
                {
                    isStarted = true;
                    SoundPlayer.Instance.BeginFight();
                }

                float cycle = Mathf.Abs(Mathf.Cos(fought / DustCycleSeconds * Mathf.PI));
                ShowDust(Mathf.Clamp01(fought / PuffSeconds) * Mathf.Lerp(ThinnestDust, 1f, cycle));
                owner.Shake(Mathf.Sin(fought / LeapSeconds * Mathf.PI));
            }

            yield return null;
            _age += Time.deltaTime;
        }

        _fighters.Clear();
        SoundPlayer.Instance.EndFight();
        StartCoroutine(FadeRoutine());
    }

    // 처음 물은 자리에서 달려든다.
    private Vector2 FindPoint(HeistAntView ant)
    {
        if (!_fighters.TryGetValue(ant, out (int Index, Vector2 Start) fighter))
        {
            fighter = (_fighters.Count, ant.Foot);
            _fighters.Add(ant, fighter);
        }

        Vector2 ring = FindRingPoint(fighter.Index);

        if (_age < ChargeSeconds)
        {
            float progress = _age / ChargeSeconds;

            return Vector2.Lerp(fighter.Start, ring, progress * progress);
        }

        float lunge = Mathf.Max(0f, Mathf.Sin(((_age - ChargeSeconds) * LungeSpeed) + fighter.Index));

        return Vector2.Lerp(ring, _owner.Position, lunge * LungeRatio);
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

    // 이웃한 번호가 서로 먼 쪽에 서서 어느 한쪽에 몰리지 않는다.
    private Vector2 FindRingPoint(int index)
    {
        float angle = Mathf.PI * 2f * Mathf.Repeat(index * RingStep, 1f);
        float radius = _owner.Width * Mathf.Lerp(NearRing, FarRing, Mathf.Repeat(index * RingStep * RingStep, 1f));
        float side = Mathf.Cos(angle);
        side *= side > 0f ? RightRingRatio : 1f;

        return _owner.Position + (new Vector2(side, Mathf.Sin(angle) * RingFlatness) * radius);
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
