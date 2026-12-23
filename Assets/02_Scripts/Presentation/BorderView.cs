using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 구역 하나의 길목을 막은 물건들의 모습과, 개미가 그것을 들고 화면 밖으로 치우는 움직임을 맡는다.
public class BorderView : MonoBehaviour
{
    private const float ReachSeconds = 0.4f;
    private const float CarrySeconds = 0.8f;
    private const float LiftHeight = 0.45f;
    private const float CarrierGap = 1.3f; // 받치는 개미 사이의 폭이다
    private const int CarryOrder = 1500;
    // 덮개보다 앞, 땅의 앞 가장자리보다 뒤다.
    private const int RestOrder = -1970;
    private const int CarrierOrder = 1900;

    [SerializeField] private Transform[] _pieces; // 원점은 땅에 닿는 밑면이다. 첫 자식이 그림자, 둘째가 그림이다
    [SerializeField] private Vector2[] _edge; // 두 땅이 갈리는 선이다. 위에서 아래 순서다
    [SerializeField] private Transform _tagAnchor;
    [SerializeField] private Vector2 _tagSize; // 이 구역을 볼 때 상납금 쪽지가 덮는 땅의 크기다
    [SerializeField] private SortingGroup _sorting;

    private readonly List<(ExtraAnt Ant, int Piece, float Shift)> _carriers = new();
    private Vector3[] _homes;

    public Vector2 TagPoint => _tagAnchor.position;

    public Rect TagArea => new(TagPoint - (_tagSize * 0.5f), _tagSize);

    // 그 높이에서 두 땅이 갈리는 가로 자리다. 어두운 덮개와 장물 자리가 이 선을 따른다.
    public float FindEdgeX(float y)
    {
        for (int i = 1; i < _edge.Length; i++)
        {
            Vector2 upper = _edge[i - 1];
            Vector2 lower = _edge[i];

            if (y >= lower.y)
            {
                return Mathf.Lerp(lower.x, upper.x, Mathf.InverseLerp(lower.y, upper.y, y));
            }
        }

        return _edge[^1].x;
    }

    public void Show(bool isShown)
    {
        RememberHomes();
        ClearCarriers();

        for (int i = 0; i < _pieces.Length; i++)
        {
            _pieces[i].localPosition = _homes[i];
            RestPiece(_pieces[i]);
        }

        _sorting.sortingOrder = RestOrder;
        gameObject.SetActive(isShown);
    }

    // 구멍에서 나온 연출용 개미들이 밑으로 가서 하나씩 들고 오른쪽 화면 밖으로 나른다.
    public IEnumerator CarryAwayRoutine(GameObject antPrefab, Vector2 hole, float exitX)
    {
        SpawnCarriers(antPrefab, hole);

        for (float elapsed = 0f; elapsed < ReachSeconds; elapsed += Time.deltaTime)
        {
            foreach ((ExtraAnt ant, int piece, float shift) in _carriers)
            {
                ant.WalkTo(Vector2.Lerp(hole, FindFoot(piece, shift), elapsed / ReachSeconds));
            }

            yield return null;
        }

        Vector2[] starts = System.Array.ConvertAll(_pieces, piece => (Vector2)piece.position);
        System.Array.ForEach(_pieces, HideShadow);
        _sorting.sortingOrder = CarryOrder;

        for (float elapsed = 0f; elapsed < CarrySeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / CarrySeconds;

            for (int i = 0; i < _pieces.Length; i++)
            {
                float x = Mathf.Lerp(starts[i].x, exitX, progress * progress);
                _pieces[i].position = new Vector2(x, starts[i].y + LiftHeight);
            }

            foreach ((ExtraAnt ant, int piece, float shift) in _carriers)
            {
                ant.WalkTo(FindFoot(piece, shift) + (Vector2.down * LiftHeight));
            }

            yield return null;
        }

        ClearCarriers();
        gameObject.SetActive(false);
    }

    private Vector2 FindFoot(int piece, float shift) => (Vector2)_pieces[piece].position + (Vector2.right * shift);

    private void RememberHomes()
    {
        _homes ??= System.Array.ConvertAll(_pieces, piece => piece.localPosition);
    }

    // 아래에 있는 것이 위에 있는 것을 가린다.
    private static void RestPiece(Transform piece)
    {
        piece.GetChild(0).gameObject.SetActive(true);
        piece.GetChild(1).GetComponent<SpriteRenderer>().sortingOrder = -Mathf.RoundToInt(piece.position.y * 100f);
    }

    // 큰 것은 여럿이 받친다.
    private void SpawnCarriers(GameObject antPrefab, Vector2 hole)
    {
        ClearCarriers();

        for (int i = 0; i < _pieces.Length; i++)
        {
            float width = _pieces[i].GetChild(1).GetComponent<SpriteRenderer>().bounds.size.x;
            int count = Mathf.Max(1, Mathf.RoundToInt(width / CarrierGap) - 1);

            for (int j = 0; j < count; j++)
            {
                ExtraAnt carrier = new(antPrefab, hole, transform.parent);
                carrier.SetOrder(CarrierOrder);
                _carriers.Add((carrier, i, (j - ((count - 1) * 0.5f)) * CarrierGap));
            }
        }
    }

    private void ClearCarriers()
    {
        _carriers.ForEach(carrier => carrier.Ant.Remove());
        _carriers.Clear();
    }

    // 든 것의 그림자가 바닥에 남으면 떠 보인다.
    private static void HideShadow(Transform piece)
    {
        piece.GetChild(0).gameObject.SetActive(false);
    }
}
