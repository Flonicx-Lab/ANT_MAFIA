using UnityEngine;
using UnityEngine.Rendering;

// 엔진에 없는 연출용 개미 한 마리를 걷게 한다. 상자를 치우거나, 간부에게 모이거나, 봉투를 나른다.
public class ExtraAnt
{
    private readonly AntBodyView _body;
    private readonly SortingGroup _sorting;

    public Transform Transform => _body.transform;
    public Vector2 Position => _body.transform.position;

    public ExtraAnt(GameObject antPrefab, Vector2 position, Transform parent)
        : this(Object.Instantiate(antPrefab, position, Quaternion.identity, parent))
    {
    }

    // 놀이판에서 빠진 개미의 몸을 그대로 이어 쓴다.
    public ExtraAnt(GameObject ant)
    {
        ant.GetComponent<HeistAntView>().enabled = false;
        _body = ant.GetComponent<AntBodyView>();
        _sorting = ant.GetComponentInChildren<SortingGroup>();
        _body.ShowPieces(0);
        _body.SetMouthOpen(false);
        ant.transform.rotation = Quaternion.identity;
    }

    public void SetOrder(int order) => _sorting.sortingOrder = order;

    public void WalkTo(Vector2 position)
    {
        Vector2 moved = position - Position;
        Vector3 size = Transform.localScale;
        float side = moved.x < 0f ? -1f : 1f;

        if (side * size.x < 0f)
        {
            _body.Turn();
        }

        Transform.localScale = new Vector3(side * Mathf.Abs(size.x), size.y, size.z);
        Transform.position = position;
        _body.Stand();
        _body.Walk();
        _body.Advance(Time.deltaTime, Transform.InverseTransformVector(moved));
    }

    public void Remove() => Object.Destroy(_body.gameObject);
}
