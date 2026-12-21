using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 포인터 누르기를 이번 프레임에 지원할 횟수로 바꾼다.
public class AssistInputReader
{
    private readonly HoldCommand _holdCommand;
    private bool _isHolding;

    public AssistInputReader(float holdIntervalSeconds)
    {
        _holdCommand = new HoldCommand(holdIntervalSeconds);
    }

    // 처음 누른 순간 한 번 지원한다. 길게 누르기가 열린 뒤에는 누르는 동안 간격마다 다시 지원한다.
    public int ReadAssistCount(bool canHold, float deltaTime, out Vector2 screenPosition)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null)
        {
            screenPosition = Vector2.zero;
            _isHolding = false;
            return 0;
        }

        screenPosition = pointer.position.ReadValue();

        if (pointer.press.wasPressedThisFrame)
        {
            bool isOverUi = EventSystem.current.IsPointerOverGameObject();

            // UI 위에서 시작한 누르기는 지휘하지 않는다.
            _isHolding = !isOverUi && canHold;
            _holdCommand.Reset();

            return isOverUi ? 0 : 1;
        }

        if (!_isHolding || !pointer.press.isPressed)
        {
            _isHolding = false;
            return 0;
        }

        return _holdCommand.Advance(deltaTime);
    }
}
