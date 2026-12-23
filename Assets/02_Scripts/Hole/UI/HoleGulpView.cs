using UnityEngine;

// 통째로 든 장물이 구멍에 빨려 든 순간 굴 가장자리가 눌렸다 튀고 흙이 솟고 화면이 짧게 흔들린다. 큰 장물일수록 크다.
public class HoleGulpView : MonoBehaviour
{
    private const float Seconds = 0.5f;
    private const float SquashRatio = 0.16f; // 각설탕을 넣었을 때 눌리는 정도다
    private const float DeepestSquash = 0.34f;
    private const float Swings = 2.5f;
    private const float SoilCount = 18f;
    private const float SoilSize = 2.8f;
    private const float ShakePixels = 4f; // 1280x720 기준이다

    [SerializeField] private PassageView _passage;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private Color _soilColor = new(0.45f, 0.27f, 0.17f);

    private float _age = Seconds;
    private float _weightRatio;

    private void OnEnable() => _passage.LootSwallowed += OnPassageLootSwallowed;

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

    private void OnDisable() => _passage.LootSwallowed -= OnPassageLootSwallowed;

    private void OnPassageLootSwallowed(float weightRatio)
    {
        _age = 0f;
        _weightRatio = weightRatio;
        int soilCount = Mathf.RoundToInt(SoilCount * weightRatio * weightRatio);
        _crumbs.Spray(_hole.Area, soilCount, _soilColor, SoilSize * weightRatio * _zone.ViewRatio);
        _zone.Shake(ShakePixels * weightRatio * weightRatio);
    }
}
