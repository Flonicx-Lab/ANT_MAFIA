using UnityEngine;

// 개미 한 마리가 걸친 배낭, 강철 이빨, 바퀴 신발과 배낭에 얹은 조각을 보여 준다.
public class AntGearView : MonoBehaviour
{
    [SerializeField] private GameObject _bag;
    [SerializeField] private SpriteRenderer _bagPiece;
    [SerializeField] private GameObject _teeth;
    [SerializeField] private GameObject[] _shoes; // 다리마다 하나다

    private const float BarePieceDrop = 0.15f; // 배낭이 없으면 등에 바로 얹는다

    private bool _hasBag;
    private Vector3 _bagPieceHome;

    public bool HasTeeth { get; private set; }
    public bool HasShoes { get; private set; }

    private void Awake()
    {
        _bagPiece.enabled = false;
        _bagPieceHome = _bagPiece.transform.localPosition;
        Show();
    }

    // 장비는 사면 모든 개미가 찬다.
    public void Wear(BlackMarket market)
    {
        bool hasBag = market.GetCount(ShopItem.LeatherBag) > 0;
        bool hasTeeth = market.GetCount(ShopItem.SteelTeeth) > 0;
        bool hasShoes = market.GetCount(ShopItem.WheelShoes) > 0;

        if (hasBag != _hasBag || hasTeeth != HasTeeth || hasShoes != HasShoes)
        {
            _hasBag = hasBag;
            HasTeeth = hasTeeth;
            HasShoes = hasShoes;
            Show();
        }
    }

    // 배낭에 얹은 조각 수를 돌려준다. 입에는 나머지만 문다.
    public int LoadBag(int pieces, Sprite art)
    {
        bool isLoaded = _hasBag && pieces > 1;
        _bagPiece.enabled = isLoaded;
        _bagPiece.sprite = art;

        return isLoaded ? 1 : 0;
    }

    public void EmptyBag() => _bagPiece.enabled = false;

    // 나르는 도중에 배낭을 사도 등에 얹은 조각이 사라지지 않게 조각은 배낭과 따로 켜고 끈다.
    private void Show()
    {
        _bag.SetActive(_hasBag);
        _bagPiece.transform.localPosition = _bagPieceHome + (_hasBag ? Vector3.zero : Vector3.down * BarePieceDrop);
        _teeth.SetActive(HasTeeth);

        foreach (GameObject shoe in _shoes)
        {
            shoe.SetActive(HasShoes);
        }
    }
}
