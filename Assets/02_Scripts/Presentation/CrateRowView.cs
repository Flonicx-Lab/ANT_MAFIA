using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 구역 하나를 막는 상자 줄의 모습과, 개미가 상자를 들고 화면 밖으로 치우는 움직임을 맡는다.
public class CrateRowView : MonoBehaviour
{
    private const float ReachSeconds = 0.4f;
    private const float CarrySeconds = 0.8f;
    private const float LiftHeight = 0.55f;
    private const float CarrierDrop = 0.75f; // 든 상자 아래로 개미의 몸이 보이는 깊이다
    private const int CarryOrder = 1500;
    // 덮개보다 앞, 땅의 앞 가장자리보다 뒤다. 단면선을 넘는 상자 밑동은 가장자리에 가려진다.
    private const int RestOrder = -1970;
    private const int CarrierOrder = 1900;

    [SerializeField] private Transform[] _crates; // 위에서 아래 순서다
    [SerializeField] private Transform _tagAnchor;
    [SerializeField] private SortingGroup _sorting;

    private readonly List<AntBodyView> _carriers = new();
    private Vector3[] _homes;

    public Vector2 TagPoint => _tagAnchor.position;

    // 어두운 덮개의 가장자리가 상자를 따라가도록, 그 높이에서 상자가 선 가로 자리를 잇는다.
    public float FindEdgeX(float y)
    {
        for (int i = 1; i < _crates.Length; i++)
        {
            Vector2 upper = _crates[i - 1].position;
            Vector2 lower = _crates[i].position;

            if (y >= lower.y)
            {
                return Mathf.Lerp(lower.x, upper.x, Mathf.InverseLerp(lower.y, upper.y, y));
            }
        }

        return _crates[^1].position.x;
    }

    public void Show(bool isShown)
    {
        RememberHomes();
        ClearCarriers();

        for (int i = 0; i < _crates.Length; i++)
        {
            _crates[i].localPosition = _homes[i];
            RestCrate(_crates[i]);
        }

        _sorting.sortingOrder = RestOrder;
        gameObject.SetActive(isShown);
    }

    // 치울 수 있는 상자가 제자리에서 들썩인다. 그림자는 바닥에 둔다.
    public void Shake(float degrees)
    {
        for (int i = 0; i < _crates.Length; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            _crates[i].GetChild(1).localRotation = Quaternion.Euler(0f, 0f, degrees * side);
        }
    }

    // 구멍에서 나온 연출용 개미가 상자 밑으로 가서 하나씩 들고 오른쪽 화면 밖으로 나른다.
    public IEnumerator CarryAwayRoutine(GameObject antPrefab, Vector2 hole, float exitX)
    {
        SpawnCarriers(antPrefab, hole);

        for (float elapsed = 0f; elapsed < ReachSeconds; elapsed += Time.deltaTime)
        {
            for (int i = 0; i < _crates.Length; i++)
            {
                Vector2 foot = (Vector2)_crates[i].position + (Vector2.down * CarrierDrop);
                Step(_carriers[i], Vector2.Lerp(hole, foot, elapsed / ReachSeconds));
            }

            yield return null;
        }

        Vector2[] starts = System.Array.ConvertAll(_crates, crate => (Vector2)crate.position);
        System.Array.ForEach(_crates, HideShadow);
        Shake(0f);
        _sorting.sortingOrder = CarryOrder;

        for (float elapsed = 0f; elapsed < CarrySeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / CarrySeconds;

            for (int i = 0; i < _crates.Length; i++)
            {
                var position = new Vector2(Mathf.Lerp(starts[i].x, exitX, progress * progress), starts[i].y);
                _crates[i].position = position + (Vector2.up * LiftHeight);
                Step(_carriers[i], position + (Vector2.down * CarrierDrop));
            }

            yield return null;
        }

        ClearCarriers();
        gameObject.SetActive(false);
    }

    private void RememberHomes()
    {
        _homes ??= System.Array.ConvertAll(_crates, crate => crate.localPosition);
    }

    // 아래 상자가 위 상자를 가린다.
    private static void RestCrate(Transform crate)
    {
        crate.GetChild(0).gameObject.SetActive(true);
        crate.GetChild(1).localRotation = Quaternion.identity;
        crate.GetChild(1).GetComponent<SpriteRenderer>().sortingOrder = -Mathf.RoundToInt(crate.position.y * 100f);
    }

    private void SpawnCarriers(GameObject antPrefab, Vector2 hole)
    {
        ClearCarriers();

        for (int i = 0; i < _crates.Length; i++)
        {
            GameObject carrier = Instantiate(antPrefab, hole, Quaternion.identity, transform.parent);

            // 연출용 개미는 엔진의 개미가 아니므로 몸만 쓴다.
            carrier.GetComponent<HeistAntView>().enabled = false;
            AntBodyView body = carrier.GetComponent<AntBodyView>();
            body.ShowPieces(0);
            carrier.GetComponentInChildren<SortingGroup>().sortingOrder = CarrierOrder;
            _carriers.Add(body);
        }
    }

    private void ClearCarriers()
    {
        _carriers.ForEach(carrier => Destroy(carrier.gameObject));
        _carriers.Clear();
    }

    // 든 상자의 그림자가 바닥에 남으면 상자가 떠 보인다. 첫 자식이 그림자다.
    private static void HideShadow(Transform crate)
    {
        crate.GetChild(0).gameObject.SetActive(false);
    }

    private static void Step(AntBodyView carrier, Vector2 position)
    {
        Transform ant = carrier.transform;
        Vector2 moved = position - (Vector2)ant.position;
        float side = moved.x < 0f ? -1f : 1f;

        if (side * ant.localScale.x < 0f)
        {
            carrier.Turn();
        }

        ant.localScale = new Vector3(side, 1f, 1f);
        ant.position = position;
        carrier.Stand();
        carrier.Walk();
        carrier.Advance(Time.deltaTime, ant.InverseTransformVector(moved));
    }
}
