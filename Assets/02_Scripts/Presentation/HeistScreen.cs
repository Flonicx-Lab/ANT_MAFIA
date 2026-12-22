using TMPro;
using UnityEngine;

// 새 놀이 화면에서 각설탕 단추의 요청을 엔진에 전하고 엔진에 놓인 장물을 그대로 보여 준다.
public class HeistScreen : MonoBehaviour
{
    [SerializeField] private HoldButton _sugarButton;
    [SerializeField] private TMP_Text _sugarCostLabel;
    [SerializeField] private LootDropView _sugarPrefab;
    [SerializeField] private Transform[] _spots; // 배열 순서대로 채운다

    private HeistGame _game;
    private int _sugarCells;
    private int _shownCount;

    private void OnEnable()
    {
        _sugarButton.Pressed += OnSugarButtonPressed;
    }

    private void Update()
    {
        _game.AdvancePlaceWait(Time.deltaTime);

        if (_sugarButton.IsHeld)
        {
            PlaceSugar();
        }
    }

    private void OnDisable()
    {
        _sugarButton.Pressed -= OnSugarButtonPressed;
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    public void Begin(HeistPriceTable prices)
    {
        _game = new HeistGame(prices, new System.Random());
        _sugarCells = prices.Loots[(int)LootKind.Sugar].Cells;
        _sugarCostLabel.text = $"${prices.Loots[(int)LootKind.Sugar].PlaceCost:0.##}";
        gameObject.SetActive(true);

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        while (_shownCount < _game.Loots.Count)
        {
            SpawnNextView().Rest();
        }

        ApplyAvailability();
    }

    private void OnSugarButtonPressed()
    {
        PlaceSugar();
    }

    private void PlaceSugar()
    {
        if (_game.PlaceLoot(LootKind.Sugar) != HeistFailure.None)
        {
            return;
        }

        SpawnNextView().Drop();
        ApplyAvailability();
    }

    private LootDropView SpawnNextView()
    {
        LootDropView view = Instantiate(_sugarPrefab, _spots[_shownCount].position, Quaternion.identity, transform);
        _shownCount++;

        return view;
    }

    private void ApplyAvailability()
    {
        _sugarButton.SetAvailable(_game.FreeCells >= _sugarCells);
    }
}
