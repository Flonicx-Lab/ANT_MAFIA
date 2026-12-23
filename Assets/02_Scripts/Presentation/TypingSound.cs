using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 입력칸에 사람이 친 글자가 바뀔 때마다 타자 소리를 낸다.
public class TypingSound : MonoBehaviour
{
    [SerializeField] private TMP_InputField _input;

    private string _composition = string.Empty; // 아직 글자로 굳지 않은 한글이다
    private bool _hasTyped;

    private void OnEnable()
    {
        _input.onValueChanged.AddListener(OnInputValueChanged);
        _composition = string.Empty;
        _hasTyped = false;
    }

    // 조합이 굳으며 글자까지 함께 바뀌어도 한 번만 낸다.
    private void LateUpdate()
    {
        string composition = _input.isFocused ? FindComposition() : string.Empty;
        _hasTyped |= _input.isFocused && composition != _composition;
        _composition = composition;

        if (_hasTyped)
        {
            _hasTyped = false;
            SoundPlayer.Instance.PlayTyping();
        }
    }

    private void OnDisable()
    {
        _input.onValueChanged.RemoveListener(OnInputValueChanged);
    }

    // 고르지 않은 칸은 코드가 채우거나 비운 것이다.
    private void OnInputValueChanged(string text) => _hasTyped |= _input.isFocused;

    private static string FindComposition()
    {
        BaseInputModule module = EventSystem.current.currentInputModule;

        return module == null ? string.Empty : module.input.compositionString ?? string.Empty;
    }
}
