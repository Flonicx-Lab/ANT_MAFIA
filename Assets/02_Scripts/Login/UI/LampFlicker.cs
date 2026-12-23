using UnityEngine;

// 로그인 화면의 등불을 되풀이가 보이지 않게 흔들고, 이따금 잠깐 사그라들게 한다.
public class LampFlicker : MonoBehaviour
{
    private const float SwaySpeed = 0.9f;
    private const float FlutterSpeed = 3.7f;
    private const float FlutterRatio = 0.4f;
    private const float DipSpeed = 0.45f;
    private const float DipThreshold = 0.68f; // 잡음이 이보다 클 때만 사그라든다
    private const float DipRatio = 2.4f;
    private const float StartRange = 200f;

    [SerializeField] private DoorPaint _paint;

    private float _seconds;

    // 화면을 열 때마다 다른 데서 시작한다.
    private void Awake()
    {
        _seconds = Random.Range(0f, StartRange);
    }

    private void Update()
    {
        _seconds += Time.unscaledDeltaTime;
        float sway = FindNoise(SwaySpeed, 1f);
        float flutter = FindNoise(FlutterSpeed, 5f) * FlutterRatio;
        float dip = Mathf.Max(0f, Mathf.PerlinNoise(_seconds * DipSpeed, 9f) - DipThreshold) * DipRatio;
        _paint.SetLamp(_seconds, Mathf.Clamp(sway + flutter - dip, -1f, 1f));
    }

    // -1에서 1까지다.
    private float FindNoise(float speed, float row) => (Mathf.PerlinNoise(_seconds * speed, row) * 2f) - 1f;
}
