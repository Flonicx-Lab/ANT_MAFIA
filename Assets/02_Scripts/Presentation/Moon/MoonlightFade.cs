using UnityEngine;
using UnityEngine.Rendering;

// 달이 하늘에서 빠지면 달빛이 꺼지듯 화면을 잠깐 어둡게 했다가 등불 빛만 남긴다.
public class MoonlightFade : MonoBehaviour
{
    private const float DimSeconds = 0.25f;
    private const float HoldSeconds = 0.35f;
    private const float RecoverSeconds = 1.2f;
    private const float ReturnSeconds = 0.8f; // 박자를 놓친 달이 돌아가면 달빛도 돌아온다
    private static readonly int s_moonlightId = Shader.PropertyToID("_Moonlight");

    [SerializeField] private MoonBridgeView _bridge;
    [SerializeField] private Volume _blackout; // 잠깐의 어둠이다
    [SerializeField] private Volume _moonless; // 달 없는 밤이다

    private float _pulledSeconds;

    private void OnEnable() => Show(0f, 0f);

    private void LateUpdate()
    {
        if (_bridge.IsMoonPulled)
        {
            _pulledSeconds += Time.deltaTime;
            float recovered = (_pulledSeconds - DimSeconds - HoldSeconds) / RecoverSeconds;
            float dimmed = Mathf.SmoothStep(0f, 1f, _pulledSeconds / DimSeconds);
            Show(dimmed - Mathf.SmoothStep(0f, 1f, recovered), dimmed);
            return;
        }

        _pulledSeconds = 0f;
        float step = Time.deltaTime / ReturnSeconds;
        Show(Mathf.MoveTowards(_blackout.weight, 0f, step), Mathf.MoveTowards(_moonless.weight, 0f, step));
    }

    private void Show(float darkness, float moonlessRatio)
    {
        _blackout.weight = darkness;
        _moonless.weight = moonlessRatio;
        Shader.SetGlobalFloat(s_moonlightId, 1f - moonlessRatio);
    }
}
