using UnityEngine;

// 개미 한 마리가 걸친 배낭, 강철 이빨, 바퀴 신발과 배낭에 얹은 조각을 보여 준다.
public class AntGearView : MonoBehaviour
{
    [SerializeField] private GameObject _bag;
    [SerializeField] private SpriteRenderer _bagPiece;
    [SerializeField] private GameObject _teeth;
    [SerializeField] private GameObject[] _shoes; // 다리마다 하나다

    private const float BarePieceDrop = 0.15f; // 배낭이 없으면 등에 바로 얹는다

    private ShopItem? _worn;
    private Vector3 _bagPieceHome;

    public bool HasTeeth => _worn == ShopItem.SteelTeeth;
    public bool HasShoes => _worn == ShopItem.WheelShoes;

    private void Awake()
    {
        _bagPiece.enabled = false;
        _bagPieceHome = _bagPiece.transform.localPosition;
        Show();
    }

    // 맨몸이면 null이다.
    public void Wear(ShopItem? item)
    {
        if (_worn != item)
        {
            _worn = item;
            Show();
        }
    }

    // 배낭에 얹은 조각 수를 돌려준다. 입에는 나머지만 문다.
    public int LoadBag(int pieces, Sprite art)
    {
        bool isLoaded = _worn == ShopItem.LeatherBag && pieces > 1;
        _bagPiece.enabled = isLoaded;
        _bagPiece.sprite = art;

        return isLoaded ? 1 : 0;
    }

    public void EmptyBag() => _bagPiece.enabled = false;

    // 나르는 도중에 배낭을 옮겨도 얹은 조각이 사라지지 않게 조각은 배낭과 따로 켜고 끈다.
    private void Show()
    {
        bool hasBag = _worn == ShopItem.LeatherBag;
        _bag.SetActive(hasBag);
        _bagPiece.transform.localPosition = _bagPieceHome + (hasBag ? Vector3.zero : Vector3.down * BarePieceDrop);
        _teeth.SetActive(HasTeeth);

        foreach (GameObject shoe in _shoes)
        {
            shoe.SetActive(HasShoes);
        }
    }
}
