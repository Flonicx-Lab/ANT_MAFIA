using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 진짜 장물이 들려 갈 때 다음 구역의 주인이 지르는 말을 풍선으로 띄운다.
public class OwnerCryView : MonoBehaviour
{
    private const float ShowSeconds = 2.8f;
    private const float PopSeconds = 0.16f;
    private const float FadeSeconds = 0.3f;
    private const float ShakePixels = 5f;
    private const float ShakeSpeed = 55f;
    private const float ShakeSeconds = 0.6f;
    private const float MarginPixels = 14f;
    private const float TipRight = 36.5f; // 종이 그림의 오른쪽과 아래에서 잰 꼬리 끝의 자리다
    private const float TipBottom = 17.4f;
    private const float PlayAreaRatio = 0.68f; // 상점 기둥이 덮지 않는 왼쪽 화면이다

    // LootKind 순서다. 달에는 주인이 없다.
    private static readonly string[] s_cries =
    {
        "아.. 안돼!", "안돼! 한 입도 못 먹었는데!", "안돼! 여름 내내 키운 거야!", "아.. 안돼! 할부도 안 끝났는데!"
    };

    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private Image _paper;
    [SerializeField] private Sprite _tailedPaper; // 꼬리까지 종이 한 장이다
    [SerializeField] private Sprite _plainPaper; // 화면 끝에 밀려 꼬리가 주인을 가리킬 수 없을 때 쓴다
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _label;

    private Loot _stolen;
    private float _age = ShowSeconds;

    private void Awake() => _bubble.gameObject.SetActive(false);

    public void Follow(IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        _age += deltaSeconds;

        foreach (LootBiteView loot in loots)
        {
            // 박자를 놓쳐 다시 들어도 같은 장물에는 한 번만 지른다.
            if (loot.Loot.IsTreasure && loot.Loot != _stolen && loot.Loot.IsBeingLifted && loot.Lift.HasGathered)
            {
                _stolen = loot.Loot;
                Cry(s_cries[(int)loot.Loot.Kind]);
            }
        }

        bool isShown = _age < ShowSeconds;
        _bubble.gameObject.SetActive(isShown);

        if (isShown)
        {
            ShowBubble();
        }
    }

    // 꺼진 풍선은 글에 맞춰 커지지 않으므로 켠 뒤에 적는다.
    private void Cry(string text)
    {
        _age = 0f;
        _bubble.gameObject.SetActive(true);
        _label.text = text;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
    }

    // 꼬리는 그대로 두고 풍선을 주인 곁에 놓는다. 꼬리 끝을 축으로 커져야 몸에 닿지 않는다.
    private void ShowBubble()
    {
        float scale = _canvas.scaleFactor;
        float margin = MarginPixels * scale;
        Vector2 size = _bubble.rect.size * scale;
        Vector2 tip = new Vector2(_bubble.rect.width - TipRight, TipBottom) * scale;
        Vector2 point = _camera.WorldToScreenPoint(_zone.OwnerCryPoint);
        float x = Mathf.Clamp(point.x, tip.x + margin, (Screen.width * PlayAreaRatio) - margin - size.x + tip.x);
        float y = Mathf.Clamp(point.y, tip.y + margin, Screen.height - margin - size.y + tip.y);
        bool isBeside = Mathf.Approximately(x, point.x) && Mathf.Approximately(y, point.y);
        float shake = Mathf.Sin(_age * ShakeSpeed) * ShakePixels * scale * Mathf.Clamp01(1f - (_age / ShakeSeconds));
        _paper.sprite = isBeside ? _tailedPaper : _plainPaper;
        _bubble.pivot = tip / size;
        _bubble.position = new Vector2(x + shake, y);
        _bubble.localScale = Vector3.one * Mathf.SmoothStep(0.4f, 1f, _age / PopSeconds);
        _group.alpha = Mathf.Clamp01((ShowSeconds - _age) / FadeSeconds);
    }
}
