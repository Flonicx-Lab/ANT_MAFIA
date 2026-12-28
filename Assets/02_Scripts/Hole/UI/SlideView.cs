using UnityEngine;

// 통째로 든 장물이 타고 내려가는 미끄럼틀을 구멍 곁에 세운다.
public class SlideView : MonoBehaviour
{
    private const int OrderPerUnit = 100;

    [SerializeField] private SpriteRenderer _art;

    // 땅에서 차지하는 자리다. 위쪽은 난간이라 뒤에 선 것을 가릴 뿐이다.
    public Rect Area
    {
        get
        {
            Bounds bounds = _art.bounds;

            return new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y * 0.7f);
        }
    }

    // 이 자리의 장물은 미끄럼틀 위에 얹혀 보인다.
    public bool Carries(Vector2 point) => point.x > _art.bounds.min.x && point.x < _art.bounds.max.x;

    public int FrontOrder => _art.sortingOrder + 1;

    public void Place(Vector2 position, float size)
    {
        transform.position = position;
        transform.localScale = new Vector3(size, size, 1f);
        _art.sortingOrder = -Mathf.RoundToInt(_art.bounds.min.y * OrderPerUnit);
    }
}
