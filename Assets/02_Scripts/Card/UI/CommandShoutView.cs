using System.Collections.Generic;
using UnityEngine;

// 호령하는 간부의 입 앞과 듣는 조원의 머리 위에 외침 획을 되풀이해 띄운다.
public class CommandShoutView : MonoBehaviour
{
    private const int FrontOrder = 1600; // 땅이 아니라 몸에 붙은 표시라 걷는 개미와 장물보다 앞이다
    private const float PulseSeconds = 0.8f; // 호령이 이어지는 동안 되풀이한다
    private const float PopSeconds = 0.14f;
    private const float FadeStartSeconds = 0.42f;
    private const float FadeSeconds = 0.26f;
    private const float SmallestPop = 0.4f;
    private const float CapoWidth = 0.46f;
    private const float MemberWidth = 0.19f;
    private const float MemberDegrees = 70f; // 획의 뿌리가 머리를 향해 위로 뻗는다
    private static readonly Vector2 s_capoOffset = new(0.14f, 0.04f); // 입에서 잰다
    private static readonly Vector2 s_memberOffset = new(0.02f, 0.4f);

    [SerializeField] private Sprite _shout; // 원점이 획의 뿌리이고 오른쪽으로 뻗는다

    private readonly List<SpriteRenderer> _strokes = new();
    private CardSkills _skills;
    private float _age;
    private bool _hasNewCommand; // 새 호령의 소리를 아직 내지 않았다

    private void OnDestroy()
    {
        if (_skills != null)
        {
            _skills.Commanded -= OnSkillsCommanded;
        }
    }

    public void Begin(CardSkills skills)
    {
        _skills = skills;
        skills.Commanded += OnSkillsCommanded;
    }

    // 개미가 이번 프레임의 자리로 옮긴 뒤 부른다. 다리 위에서 기운 몸도 그대로 따라간다.
    public void Follow(float deltaSeconds, IReadOnlyList<HeistAntView> ants, float viewRatio)
    {
        _age = (_age + deltaSeconds) % PulseSeconds;
        int used = 0;

        foreach (HeistAntView ant in ants)
        {
            if (ant.Ant.Squad is not { IsCommanded: true })
            {
                continue;
            }

            if (used == _strokes.Count)
            {
                _strokes.Add(CreateStroke());
            }

            Place(_strokes[used++], ant, viewRatio);
        }

        for (int i = used; i < _strokes.Count; i++)
        {
            _strokes[i].enabled = false;
        }

        PlayNewCommand();
    }

    // 조마다 부르므로 소리는 겹치지 않게 모아서 한 번만 낸다.
    private void OnSkillsCommanded(CapoSquad squad)
    {
        _age = 0f;
        _hasNewCommand = true;
    }

    private void PlayNewCommand()
    {
        if (_hasNewCommand)
        {
            _hasNewCommand = false;
            SoundPlayer.Instance.Play(SoundCue.CardCommand);
        }
    }

    private void Place(SpriteRenderer stroke, HeistAntView ant, float viewRatio)
    {
        bool isCapo = ant.Ant.IsCapo;
        float side = Mathf.Sign(ant.transform.localScale.x);
        Vector2 offset = isCapo ? s_capoOffset : s_memberOffset;
        float width = (isCapo ? CapoWidth : MemberWidth) * viewRatio * CalculatePop();
        float scale = width / _shout.bounds.size.x;
        Vector2 away = ant.transform.rotation * new Vector2(offset.x * side, offset.y);

        stroke.enabled = true;
        stroke.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((_age - FadeStartSeconds) / FadeSeconds));
        stroke.transform.position = ant.MouthPosition + away;
        stroke.transform.rotation = ant.transform.rotation
            * Quaternion.Euler(0f, 0f, isCapo ? 0f : MemberDegrees * side);
        stroke.transform.localScale = new Vector3(scale * side, scale, 1f);
    }

    private float CalculatePop()
    {
        float progress = Mathf.Clamp01(_age / PopSeconds);

        return Mathf.Lerp(SmallestPop, 1f, Mathf.Sin(progress * Mathf.PI * 0.5f));
    }

    private SpriteRenderer CreateStroke()
    {
        SpriteRenderer stroke = new GameObject("CommandShout").AddComponent<SpriteRenderer>();
        stroke.transform.SetParent(transform, false);
        stroke.sprite = _shout;
        stroke.sortingOrder = FrontOrder;

        return stroke;
    }
}
