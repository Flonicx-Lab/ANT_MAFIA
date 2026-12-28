using UnityEngine;
using UnityEngine.UI;

// 로그인 화면의 문 그림에 등불, 눈, 눈구멍의 덮개, 문고리의 모습을 넘긴다.
public class DoorPaint : MonoBehaviour
{
    private static readonly int s_secondsId = Shader.PropertyToID("_Seconds");
    private static readonly int s_flickerId = Shader.PropertyToID("_Flicker");
    private static readonly int s_lidId = Shader.PropertyToID("_Lid");
    private static readonly int s_wideId = Shader.PropertyToID("_Wide");
    private static readonly int s_lookId = Shader.PropertyToID("_Look");
    private static readonly int s_slotId = Shader.PropertyToID("_Slot");
    private static readonly int s_ringLiftId = Shader.PropertyToID("_RingLift");
    private static readonly int s_ringGlowId = Shader.PropertyToID("_RingGlow");

    [SerializeField] private Image _door;

    private Material _material;

    // 재질 에셋이 바뀌지 않게 사본에 칠한다.
    private void Awake()
    {
        _material = new Material(_door.material);
        _door.material = _material;
    }

    private void OnDestroy()
    {
        Destroy(_material);
    }

    // flicker는 -1에서 1까지다.
    public void SetLamp(float seconds, float flicker)
    {
        _material.SetFloat(s_secondsId, seconds);
        _material.SetFloat(s_flickerId, flicker);
    }

    // look은 가로세로 -1에서 1까지고 오른쪽과 아래가 양수다.
    public void SetEyes(float lidRatio, float wideRatio, Vector2 look)
    {
        _material.SetFloat(s_lidId, lidRatio);
        _material.SetFloat(s_wideId, wideRatio);
        _material.SetVector(s_lookId, look);
    }

    public void SetSlot(float closedRatio) => _material.SetFloat(s_slotId, closedRatio);

    // liftPixels는 원화의 픽셀이다.
    public void SetRing(float liftPixels, float glowRatio)
    {
        _material.SetFloat(s_ringLiftId, liftPixels);
        _material.SetFloat(s_ringGlowId, glowRatio);
    }
}
