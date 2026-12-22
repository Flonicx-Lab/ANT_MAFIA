using UnityEngine;

// 새 놀이 화면에서 판을 시작하고 엔진에 놓인 장물을 그대로 보여 준다.
public class HeistScreen : MonoBehaviour
{
    [SerializeField] private ShopPanel _shopPanel;
    [SerializeField] private LootDropView _sugarPrefab;
    [SerializeField] private Transform[] _spots; // 배열 순서대로 채운다

    private HeistGame _game;
    private int _shownCount;

    private void Update()
    {
        _game.AdvancePlaceWait(Time.deltaTime);
    }

    // 상점이 이번 프레임에 놓은 장물을 바로 떨어뜨린다.
    private void LateUpdate()
    {
        while (_shownCount < _game.Loots.Count)
        {
            SpawnNextView().Drop();
        }
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    public void Begin(HeistPriceTable prices)
    {
        _game = new HeistGame(prices, new System.Random());
        _shopPanel.Begin(_game, prices);
        gameObject.SetActive(true);

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        while (_shownCount < _game.Loots.Count)
        {
            SpawnNextView().Rest();
        }
    }

    private LootDropView SpawnNextView()
    {
        LootDropView view = Instantiate(_sugarPrefab, _spots[_shownCount].position, Quaternion.identity, transform);
        _shownCount++;

        return view;
    }
}
