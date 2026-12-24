using UnityEngine;

// 통째로 든 장물이 구멍에 빨려 들거나 개미들이 달을 밟은 순간 굴 가장자리가 눌렸다 튀고 흙이 솟고 화면이 짧게 흔들린다.
public class HoleGulpView : MonoBehaviour
{
    private const float Seconds = 0.5f;
    private const float SquashRatio = 0.16f; // 각설탕을 넣었을 때 눌리는 정도다
    private const float DeepestSquash = 0.34f;
    private const float Swings = 2.5f;
    private const float SoilCount = 18f;
    private const float SoilSize = 2.8f;
    private const float ShakePixels = 4f; // 1280x720 기준이다
    private const float FirstStompRatio = 1.2f; // 밟을수록 세져 다 잠길 때의 달이 가장 크다
    private const float StompStep = 0.25f;
    private const float MoonGulpRatio = 2.6f;

    [SerializeField] private PassageView _passage;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private Color _soilColor = new(0.45f, 0.27f, 0.17f);

    private float _age = Seconds;
    private float _weightRatio;

    private void OnEnable()
    {
        _passage.LootSwallowed += OnPassageLootSwallowed;
        _passage.MoonStomped += OnPassageMoonStomped;
    }

    private void Update()
    {
        if (_age >= Seconds)
        {
            return;
        }

        _age += Time.deltaTime;
        float progress = Mathf.Clamp01(_age / Seconds);
        float swing = Mathf.Cos(progress * Swings * Mathf.PI * 2f) * (1f - progress) * (1f - progress);
        _hole.Squash = Mathf.Min(DeepestSquash, SquashRatio * _weightRatio) * swing;
    }

    private void OnDisable()
    {
        _passage.LootSwallowed -= OnPassageLootSwallowed;
        _passage.MoonStomped -= OnPassageMoonStomped;
    }

    private void OnPassageLootSwallowed(float weightRatio)
    {
        Gulp(_passage.IsDropping(LootKind.Moon) ? MoonGulpRatio : weightRatio);
    }

    private void OnPassageMoonStomped(int count)
    {
        Gulp(FirstStompRatio + (StompStep * (count - 1)));
        SoundPlayer.Instance.PlayMoonStomp(count);
    }

    // 무거울수록 크게 눌리고 흙이 많이 솟는다.
    private void Gulp(float weightRatio)
    {
        _age = 0f;
        _weightRatio = weightRatio;
        int soilCount = Mathf.RoundToInt(SoilCount * weightRatio * weightRatio);
        _crumbs.Spray(_hole.Area, soilCount, _soilColor, SoilSize * weightRatio * _zone.ViewRatio);
        _zone.Shake(ShakePixels * weightRatio * weightRatio);
    }
}
