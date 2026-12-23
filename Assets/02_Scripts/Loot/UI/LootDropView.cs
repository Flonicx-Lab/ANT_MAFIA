using System.Collections;
using UnityEngine;

// 장물 하나가 위에서 떨어져 눌렸다 펴지는 모습과 바닥 그림자를 보여 준다.
public class LootDropView : MonoBehaviour
{
    private const int FallingOrderBoost = 1000;
    private const int OrderPerUnit = 100;

    // 눌릴 때 바닥에 닿은 채로 있도록 원점이 장물의 밑면이어야 한다.
    [SerializeField] private Transform _body;
    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private float _fallHeight = 4f;
    [SerializeField] private float _fallSeconds = 0.28f;
    [SerializeField] private float _squashSeconds = 0.18f;
    [SerializeField] private float _squashRatio = 0.22f;

    private int _raisedOrder;

    public bool IsLanded { get; private set; } = true;

    // 아래에 놓인 장물이 위의 장물을 가린다.
    public int RestingOrder => -Mathf.RoundToInt(transform.position.y * OrderPerUnit) + _raisedOrder;

    public void RaiseOrder(int order) => _raisedOrder = order;

    public void Rest()
    {
        _art.sortingOrder = RestingOrder;
    }

    public void Drop(System.Action onLanded)
    {
        IsLanded = false;
        StartCoroutine(DropRoutine(onLanded));
    }

    private IEnumerator DropRoutine(System.Action onLanded)
    {
        Color shadowColor = _shadow.color;
        Vector3 shadowScale = _shadow.transform.localScale;
        _art.sortingOrder = RestingOrder + FallingOrderBoost;

        for (float elapsed = 0f; elapsed < _fallSeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / _fallSeconds;
            _body.localPosition = Vector3.up * (_fallHeight * (1f - progress * progress));
            _shadow.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * progress);
            _shadow.transform.localScale = shadowScale * Mathf.Lerp(0.5f, 1f, progress);
            yield return null;
        }

        _body.localPosition = Vector3.zero;
        _shadow.color = shadowColor;
        _shadow.transform.localScale = shadowScale;
        Rest();
        IsLanded = true;
        onLanded();

        for (float elapsed = 0f; elapsed < _squashSeconds; elapsed += Time.deltaTime)
        {
            float squash = Mathf.Sin(elapsed / _squashSeconds * Mathf.PI) * _squashRatio;
            _body.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            yield return null;
        }

        _body.localScale = Vector3.one;
    }
}
