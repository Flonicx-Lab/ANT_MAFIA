using System.Collections;
using UnityEngine;

// 강화의 효과를 받는 개미 밑에서 빛을 한 번 켰다가 지운다. 평소에는 꺼 둔 오브젝트에 붙인다.
public class AntGlowView : MonoBehaviour
{
    private const float GlowSeconds = 0.6f;
    private const float GlowAlpha = 0.6f; // 개미 그림이 묻히지 않는 진하기
    private const float GlowGrowth = 0.5f; // 처음 크기의 절반만큼 더 커지며 사라진다

    [SerializeField] private SpriteRenderer _glow;

    private Vector3 _baseScale;

    // 꺼진 채로 만들어지므로 처음 켜질 때 한 번 불린다.
    private void Awake()
    {
        _baseScale = transform.localScale;
    }

    public void Play()
    {
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(GlowRoutine());
    }

    private IEnumerator GlowRoutine()
    {
        Color color = _glow.color;

        for (float elapsed = 0f; elapsed < GlowSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float ratio = elapsed / GlowSeconds;
            color.a = GlowAlpha * (1f - ratio);
            _glow.color = color;
            transform.localScale = _baseScale * (1f + (GlowGrowth * ratio));
            yield return null;
        }

        gameObject.SetActive(false);
    }
}
