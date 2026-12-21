using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 포인터 누르기를 이번 프레임에 지원할 횟수로 바꾼다.
public class AssistInputReader
{
    private readonly HoldCommand _holdCommand;

    // 새로 누른 뒤 손을 떼지 않아 지휘가 되풀이되는 동안 참이다.
    public bool IsHolding { get; private set; }

    public AssistInputReader(float holdIntervalSeconds)
    {
        _holdCommand = new HoldCommand(holdIntervalSeconds);
    }

    // 다시 새로 눌러야 되풀이된다.
    public void StopHolding()
    {
        IsHolding = false;
    }

    // 처음 누른 순간 한 번 지원한다. 길게 누르기가 열린 뒤에는 누르는 동안 간격마다 다시 지원한다.
    public int ReadAssistCount(bool canHold, float deltaTime, out Vector2 screenPosition)
    {
        Pointer pointer = Pointer.current;

        // 창이 포커스를 잃으면 되풀이를 멈춘다.
        if (pointer == null || !Application.isFocused)
        {
            screenPosition = Vector2.zero;
            IsHolding = false;
            return 0;
        }

        screenPosition = pointer.position.ReadValue();

        if (pointer.press.wasPressedThisFrame)
        {
            bool isOverUi = EventSystem.current.IsPointerOverGameObject();

            // UI 위에서 시작한 누르기는 지휘하지 않는다.
            IsHolding = !isOverUi && canHold;
            _holdCommand.Reset();

            return isOverUi ? 0 : 1;
        }

        if (!IsHolding || !pointer.press.isPressed)
        {
            IsHolding = false;
            return 0;
        }

        return _holdCommand.Advance(deltaTime);
    }
}
