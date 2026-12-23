using System.Threading;
using UnityEngine;
using UnityEngine.UI;

// 들어갈 때 눈구멍을 닫고 빗장을 푼 뒤 화면을 어둡게 하고, 못 들어가면 처음으로 되돌린다.
public class DoorEntry : MonoBehaviour
{
    private const float ShutSeconds = 0.14f;
    private const float UnboltSeconds = 0.3f;
    private const float ReadySeconds = 0.5f; // SFX_Unbolt의 철컥이 0.17초에 난 바로 뒤다
    private const float DarkenSeconds = 0.4f;
    private const float ReopenSeconds = 0.25f;
    private const float LongestStepSeconds = 0.05f; // 서버 응답을 읽다 화면이 밀려도 소리가 한꺼번에 나지 않는다

    [SerializeField] private DoorPaint _paint;
    [SerializeField] private DoorKnocker _knocker;
    [SerializeField] private Image _dark;

    private bool _isEntering;
    private float _elapsed;
    private float _closedRatio;

    private void Update()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime, LongestStepSeconds);

        if (_isEntering)
        {
            AdvanceEntering(step);
        }
        else
        {
            _closedRatio = Mathf.MoveTowards(_closedRatio, 0f, step / ReopenSeconds);
        }

        _paint.SetSlot(_closedRatio * _closedRatio); // 갈수록 빨라져 탁 닫힌다
    }

    public void Begin()
    {
        _isEntering = true;
        _elapsed = 0f;
        _knocker.enabled = false;
    }

    public async Awaitable WaitUnboltedAsync(CancellationToken cancellationToken)
    {
        while (_elapsed < ReadySeconds)
        {
            await Awaitable.NextFrameAsync(cancellationToken);
        }
    }

    public async Awaitable DarkenAsync(CancellationToken cancellationToken)
    {
        _dark.enabled = true;

        for (float elapsed = 0f; elapsed < DarkenSeconds; elapsed += Mathf.Min(Time.unscaledDeltaTime, LongestStepSeconds))
        {
            float light = 1f - (elapsed / DarkenSeconds);
            SetDarkness(1f - (light * light)); // 고르게 덮으면 끝에서 갑자기 꺼져 보인다
            await Awaitable.NextFrameAsync(cancellationToken);
        }

        SetDarkness(1f);
        await Awaitable.NextFrameAsync(cancellationToken); // 다 어두워진 화면이 한 번은 보여야 다음 화면이 튀지 않는다
    }

    // 들어가던 중이 아니어도 부를 수 있다.
    public void Cancel()
    {
        _isEntering = false;
        _knocker.enabled = true;
        _dark.enabled = false;
        SetDarkness(0f);
    }

    private void AdvanceEntering(float step)
    {
        float before = _elapsed;
        _elapsed += step;
        _closedRatio = Mathf.Min(1f, _closedRatio + (step / ShutSeconds));

        if (HasPassed(before, ShutSeconds))
        {
            SoundPlayer.Instance.Play(SoundCue.SlotShut);
        }

        if (HasPassed(before, UnboltSeconds))
        {
            SoundPlayer.Instance.Play(SoundCue.Unbolt);
        }
    }

    private bool HasPassed(float before, float moment) => before < moment && _elapsed >= moment;

    private void SetDarkness(float ratio)
    {
        Color color = _dark.color;
        color.a = ratio;
        _dark.color = color;
    }
}
