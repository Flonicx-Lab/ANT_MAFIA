using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 웹에서도 한글을 칠 수 있게, 브라우저의 입력칸이 받은 글을 게임의 입력칸에 옮긴다.
public class WebTextInput : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerClickHandler
{
    [SerializeField] private TMP_InputField _input;

    private bool _isTyping;

    private void Update()
    {
        if (_isTyping)
        {
            CopyText();
        }
    }

    private void OnDisable() => Close();

    public void OnSelect(BaseEventData eventData) => Open();

    // 이미 고른 칸을 다시 누르면 브라우저의 입력칸만 초점을 잃어 되돌린다.
    public void OnPointerClick(PointerEventData eventData) => Open();

    public void OnDeselect(BaseEventData eventData) => Close();

    private void Open()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 휴대전화는 Unity가 여는 자판이 한글을 받는다. TouchScreenKeyboard.isSupported는 PC 웹에서도 참이라 쓰지 않는다.
        if (Application.isMobilePlatform)
        {
            return;
        }

        // 켜 두면 게임이 자판을 모두 가로채 브라우저의 입력칸에 글자가 닿지 않는다.
        WebGLInput.captureAllKeyboardInput = false;
        OpenWebTextInput(_input.text, _input.characterLimit);
        _isTyping = true;
#endif
    }

    private void Close()
    {
        if (!_isTyping)
        {
            return;
        }

        CopyText(); // 조합하던 마지막 글자까지 옮긴다
        _isTyping = false;
#if UNITY_WEBGL && !UNITY_EDITOR
        CloseWebTextInput();
        WebGLInput.captureAllKeyboardInput = true;
#endif
    }

    private void CopyText()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        _input.text = ReadWebTextInput();
        _input.caretPosition = FindWebTextCaret();
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void OpenWebTextInput(string text, int characterLimit);

    [DllImport("__Internal")]
    private static extern string ReadWebTextInput();

    [DllImport("__Internal")]
    private static extern int FindWebTextCaret();

    [DllImport("__Internal")]
    private static extern void CloseWebTextInput();
#endif
}
