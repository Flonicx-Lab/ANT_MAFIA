using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 카드 효과를 화면의 물건으로 보이고, 구멍에 닿은 조각의 동전과 바닥 쓸기를 동전 화면에 넘긴다.
public class SkillEffectView : MonoBehaviour
{
    private const float OrderPerUnit = 100f;
    private const int FlyingOrder = 700;
    private const int GroundOrder = -990; // 땅의 그림자보다 앞, 서 있는 것보다 뒤다
    private const float DropHeight = 3f;
    private const float ArcHeight = 2f;
    private const float WhirlWidth = 0.9f;
    private const float WhirlHeight = 0.9f;
    private const float SweepHalfWidth = 2.5f;
    private const float SynergySeconds = 2f;
    private const float HoleWidth = 1.3f;
    private const float RaidFallSeconds = 0.42f; // 습격 소리의 쿵과 같은 때에 땅에 닿는다

    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private IncomeLineView _income;
    [SerializeField] private Sprite _parachuteAnt;
    [SerializeField] private Sprite _piece;
    [SerializeField] private Sprite _shockRing;
    [SerializeField] private Sprite _burst;
    [SerializeField] private Sprite _dust;
    [SerializeField] private Sprite _crack;
    [SerializeField] private Sprite _wind;
    [SerializeField] private Sprite _broom;
    [SerializeField] private Sprite _smallHole;
    [SerializeField] private Sprite _smallHoleInside;
    [SerializeField] private Sprite _shadow;
    [SerializeField] private TMP_Text _synergyLabel;

    private readonly List<Motion> _motions = new();
    private readonly Stack<SpriteRenderer> _idle = new();
    private readonly List<SpriteRenderer> _holes = new();
    private readonly List<SpriteRenderer> _winds = new();
    private SpriteRenderer _crackMark;
    private HeistManager _heist;
    private Func<Loot, LootBiteView> _findLoot;
    private Transform _hole;
    private float _synergyLeftSeconds;
    private bool _isRestoring;

    private struct Motion
    {
        public SpriteRenderer Renderer;
        public Vector2 From;
        public Vector2 To;
        public float Arc;
        public float Seconds;
        public float Age;
        public bool IsFading;
        public bool IsStroke; // 비질의 움직임을 따른다
    }

    private void OnDestroy()
    {
        if (_heist == null)
        {
            return;
        }

        _heist.Card.Skills.Fired -= OnSkillsFired;
        _heist.Card.Skills.Arrived -= OnSkillsArrived;
        _heist.Card.Swept -= OnCardsSwept;
        _coins.Whirled -= OnCoinsWhirled;
        _heist.Card.Skills.SynergyActivated -= OnSkillsSynergyActivated;
    }

    public void Begin(HeistManager heist, Func<Loot, LootBiteView> findLoot, Transform hole)
    {
        _heist = heist;
        _findLoot = findLoot;
        _hole = hole;
        _isRestoring = true;
        heist.Card.Skills.Fired += OnSkillsFired;
        heist.Card.Skills.Arrived += OnSkillsArrived;
        heist.Card.Swept += OnCardsSwept;
        _coins.Whirled += OnCoinsWhirled;
        heist.Card.Skills.SynergyActivated += OnSkillsSynergyActivated;
    }

    public void Follow(float deltaSeconds, IReadOnlyList<HeistAntView> ants)
    {
        AdvanceMotions(deltaSeconds);
        FollowHoles();
        FollowCrack();
        FollowWinds(ants);
        _synergyLeftSeconds -= deltaSeconds;
        // 글 뒤의 종이까지 함께 보이고 숨긴다.
        _synergyLabel.transform.parent.gameObject.SetActive(_synergyLeftSeconds > 0f);
    }

    // 시너지와 액티브의 이름을 크게 띄운다.
    public void Announce(string title)
    {
        _synergyLabel.text = title;
        _synergyLeftSeconds = SynergySeconds;
    }

    private void OnSkillsArrived(decimal amount, int pieces)
    {
        _coins.Launch(amount * _heist.Card.Loadout.PriceRatio, _hole.position, false);
    }

    private void OnCardsSwept(decimal received)
    {
        CardKind kind = _heist.Card.Loadout.Has(CardKind.MoneyWhirl) ? CardKind.MoneyWhirl : CardKind.Broom;
        _coins.RequestSweep(kind == CardKind.Broom);
        _income.Add(CardGuide.FindName(kind), received);
    }

    // 바람 한 줄이 돈과 함께 말려 올라간다.
    private void OnCoinsWhirled(Vector2 landing)
    {
        float ratio = _coins.ViewRatio;
        Vector2 top = landing + (Vector2.up * (WhirlHeight * ratio));
        Play(_wind, landing, top, CoinView.WhirlSeconds, WhirlWidth * ratio, true);
    }

    private void OnSkillsSynergyActivated(SynergyKind kind)
    {
        Announce(CardGuide.FindName(kind));
        SoundPlayer.Instance.Play(SoundCue.Card);
    }

    private void OnSkillsFired(CardKind kind, Loot loot)
    {
        if (kind == CardKind.Broom)
        {
            ShowBroom();
            return;
        }

        // 돌격은 바람 줄이 따라다니며 보인다.
        LootBiteView view = loot == null ? null : _findLoot(loot);

        if (view == null)
        {
            return;
        }

        Vector2 foot = view.transform.position;
        float flight = (float)_heist.Card.Loadout.Tuning.FlightSeconds;

        switch (kind)
        {
            case CardKind.Raid:
                Play(_parachuteAnt, foot + new Vector2(0f, DropHeight), foot, RaidFallSeconds, 1.2f);
                Play(_dust, foot, foot, 0.7f, 2f, true);
                Delay(RaidFallSeconds);
                SoundPlayer.Instance.Play(SoundCue.CardRaid);
                break;
            case CardKind.Domino:
                Play(_shockRing, foot, foot, 0.5f, 3f, true);
                Play(_burst, view.Center, view.Center, 0.4f, 1.6f, true);
                SoundPlayer.Instance.Play(SoundCue.CardDomino);
                break;
            case CardKind.TunnelNet:
                Play(_piece, view.Center, FindHolePoint(view), 0.3f, 0.35f);
                return;
            case CardKind.Tunnel:
                Play(_dust, FindHolePoint(view), FindHolePoint(view), 0.6f, 1.4f, true);
                SoundPlayer.Instance.Play(SoundCue.CardTunnel);
                return;
            case CardKind.Slingshot:
                SoundPlayer.Instance.Play(SoundCue.CardShot);
                break;
        }

        Play(_piece, view.Center, _hole.position, flight, 0.45f, false, ArcHeight);
    }

    // 빗자루는 그림자를 함께 밀어 바닥에 닿아 보이게 한다.
    private void ShowBroom()
    {
        Vector2 center = (Vector2)_hole.position + new Vector2(SweepHalfWidth, -1f);
        Vector2 half = new(SweepHalfWidth, 0f);
        Play(_shadow, center + half, center - half, CoinView.StrokeSeconds, 1.6f);
        FollowStroke();
        Play(_broom, center + half + Vector2.up, center - half + Vector2.up, CoinView.StrokeSeconds, 1.8f);
        FollowStroke();
    }

    // 방금 넣은 움직임을 늦게 시작한다. 그동안은 보이지 않는다.
    private void Delay(float seconds)
    {
        Motion motion = _motions[^1];
        motion.Age = -seconds;
        motion.Renderer.enabled = false;
        _motions[^1] = motion;
    }

    private void FollowStroke()
    {
        Motion motion = _motions[^1];
        motion.IsStroke = true;
        _motions[^1] = motion;
    }

    private static Vector2 FindHolePoint(LootBiteView view)
    {
        return view.GroundPoint + new Vector2(-view.WholeHalfWidth - 0.6f, -0.1f);
    }

    private void Play(Sprite sprite, Vector2 from, Vector2 to, float seconds, float width,
        bool isFading = false, float arc = 0f)
    {
        SpriteRenderer renderer = Rent(sprite, width);
        renderer.sortingOrder = isFading && from == to ? CalculateOrder(to) : FlyingOrder;
        renderer.transform.position = from;
        _motions.Add(new Motion
        {
            Renderer = renderer,
            From = from,
            To = to,
            Arc = arc,
            Seconds = seconds,
            IsFading = isFading
        });
    }

    private void AdvanceMotions(float deltaSeconds)
    {
        for (int i = _motions.Count - 1; i >= 0; i--)
        {
            Motion motion = _motions[i];
            motion.Age += deltaSeconds;
            motion.Renderer.enabled = motion.Age >= 0f;
            float progress = Mathf.Clamp01(motion.Age / motion.Seconds);
            float moved = motion.IsStroke ? CoinView.CalculateStroke(progress) : progress;
            Vector2 lift = new(0f, motion.Arc * 4f * progress * (1f - progress));
            motion.Renderer.transform.position = Vector2.Lerp(motion.From, motion.To, moved) + lift;
            motion.Renderer.color = new Color(1f, 1f, 1f, motion.IsFading ? 1f - (progress * progress) : 1f);
            _motions[i] = motion;

            if (progress >= 1f)
            {
                Return(motion.Renderer);
                _motions.RemoveAt(i);
            }
        }
    }

    // 구멍 하나는 어두운 속과 흙 테두리 두 장이고, 목록에 그 순서로 담는다.
    private void FollowHoles()
    {
        IReadOnlyList<Loot> loots = _heist.Card.Skills.Tunnels.OpenLoots;

        while (_holes.Count > loots.Count * 2)
        {
            Return(_holes[_holes.Count - 1]);
            _holes.RemoveAt(_holes.Count - 1);
        }

        // 땅굴망은 장물이 놓일 때마다 말없이 열린다. 이어 연 판에 이미 열린 것에는 소리가 없다.
        if (_holes.Count < loots.Count * 2 && !_isRestoring && _heist.Card.Loadout.Has(CardKind.TunnelNet))
        {
            SoundPlayer.Instance.Play(SoundCue.CardTunnel);
        }

        _isRestoring = false;

        while (_holes.Count < loots.Count * 2)
        {
            _holes.Add(Rent(_smallHoleInside, HoleWidth));
            _holes.Add(Rent(_smallHole, HoleWidth));
        }

        for (int i = 0; i < _holes.Count; i++)
        {
            LootBiteView view = _findLoot(loots[i / 2]);
            _holes[i].enabled = view != null;

            if (view != null)
            {
                _holes[i].transform.position = FindHolePoint(view);
                _holes[i].sortingOrder = GroundOrder + (i % 2);
            }
        }
    }

    // 금은 땅에 간 것이라 장물이 들려 가도 처음 자리에 남는다.
    private void FollowCrack()
    {
        LootBiteView view = _heist.Card.Skills.IsCracked ? _findLoot(_heist.Card.Skills.CrackedLoot) : null;

        if (view == null)
        {
            if (_crackMark != null)
            {
                Return(_crackMark);
                _crackMark = null;
            }

            return;
        }

        if (_crackMark == null)
        {
            _crackMark = Rent(_crack, (view.WholeHalfWidth * 2f) + 1f);
            _crackMark.transform.position = view.GroundPoint;
            _crackMark.sortingOrder = GroundOrder;
        }
    }

    // 걷는 개미마다 뒤에 바람 줄을 단다.
    private void FollowWinds(IReadOnlyList<HeistAntView> ants)
    {
        int used = 0;

        bool isFast = _heist.Card.Skills.IsCharging
            || _heist.Card.Actives.GetRemainingSeconds(CardKind.Whistle) > 0d;

        for (int i = 0; isFast && i < ants.Count; i++)
        {
            if (!ants[i].IsWalking)
            {
                continue;
            }

            if (used == _winds.Count)
            {
                _winds.Add(Rent(_wind, 0.8f));
            }

            SpriteRenderer wind = _winds[used++];
            bool isCarrying = ants[i].Ant.State == AntState.Carrying;
            wind.flipX = isCarrying;
            wind.transform.position = ants[i].Foot + new Vector2(isCarrying ? 0.7f : -0.7f, 0.3f);
            wind.sortingOrder = CalculateOrder(ants[i].Foot) - 1;
            wind.enabled = true;
        }

        for (int i = used; i < _winds.Count; i++)
        {
            _winds[i].enabled = false;
        }
    }

    private static int CalculateOrder(Vector2 foot) => -Mathf.RoundToInt(foot.y * OrderPerUnit);

    private SpriteRenderer Rent(Sprite sprite, float width)
    {
        if (!_idle.TryPop(out SpriteRenderer renderer))
        {
            renderer = new GameObject("Effect").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
        }

        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.flipX = false;
        renderer.enabled = true;
        renderer.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);

        return renderer;
    }

    private void Return(SpriteRenderer renderer)
    {
        renderer.enabled = false;
        _idle.Push(renderer);
    }
}
