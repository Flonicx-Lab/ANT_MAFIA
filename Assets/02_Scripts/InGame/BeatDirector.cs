using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 집결이 시작되면 박자 시계를 돌려 본체 클릭을 판정하고, 실패하면 개미를 합류부터 다시 모은다.
public class BeatDirector : MonoBehaviour
{
    [SerializeField] private RunDirector _runDirector;
    [SerializeField] private Transform _body;
    [SerializeField] private Camera _camera;
    [SerializeField] private float _bodyRadius = 1f; // 본체 클릭을 받는 반지름. 본체 스케일을 곱해 쓴다

    private BeatJudge _judge;

    public event Action BeatStarted;
    public event Action BeatSucceeded;
    public event Action Arrived;
    public event Action BeatEnded;

    public bool IsActive => _judge != null;
    public int Cells => _judge.Cells;
    public bool IsJudgingBeat => _judge.IsJudgingBeat;
    public float SecondsToCenter => (float)_judge.SecondsToCenter;

    private void OnEnable()
    {
        _runDirector.RallyStarted += BeginBeat;
        _runDirector.StageChanged += EndBeat;
        _runDirector.CardOfferChanged += EndBeat;
    }

    private void OnDisable()
    {
        _runDirector.RallyStarted -= BeginBeat;
        _runDirector.StageChanged -= EndBeat;
        _runDirector.CardOfferChanged -= EndBeat;
    }

    private void Update()
    {
        if (!IsActive || _judge.IsArrived)
        {
            return;
        }

        Apply(_judge.Advance((decimal)Time.deltaTime));

        if (IsBodyPressed())
        {
            Apply(_judge.Press());
        }
    }

    private void BeginBeat()
    {
        _judge = new BeatJudge();
        BeatStarted?.Invoke();
    }

    // 단계가 넘어가면 박자와 도착 판정을 끝낸다. 새 단계에서 다시 집결해야 시작된다.
    private void EndBeat()
    {
        _judge = null;
        BeatEnded?.Invoke();
    }

    private void Apply(BeatResult result)
    {
        switch (result)
        {
            case BeatResult.Failed:
                _runDirector.RestartGather();
                break;
            case BeatResult.Arrived:
                // 판매를 먼저 해야 도착 알림을 받는 쪽이 이미 정적 구간임을 본다.
                _runDirector.SellBody();
                Arrived?.Invoke();
                break;
            case BeatResult.Success:
                BeatSucceeded?.Invoke();
                break;
        }
    }

    // 눌러서 지속하는 입력은 첫 프레임만 센다.
    private bool IsBodyPressed()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !pointer.press.wasPressedThisFrame || EventSystem.current.IsPointerOverGameObject())
        {
            return false;
        }

        Vector2 point = _camera.ScreenToWorldPoint(pointer.position.ReadValue());

        return Vector2.Distance(point, _body.position) <= _bodyRadius * _body.localScale.x;
    }
}
