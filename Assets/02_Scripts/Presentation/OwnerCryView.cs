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
    private const float TailInset = 40f; // 꼬리가 풍선의 찢긴 귀퉁이까지 가지 않게 남기는 폭이다
    private const float TailOverlap = 19f; // 꼬리의 뿌리가 종이 뒤로 들어가는 길이다
    private const float MouthGapX = 14f; // 풍선이 얼굴을 가리지 않게 입에서 왼쪽 위로 떼는 거리다
    private const float MouthGapY = 60f;
    private const float TailMouthGap = 8f;
    private const float TailMaxLength = 90f; // 화면 밖의 주인에게는 끝까지 닿지 않는다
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
    [SerializeField] private RectTransform _tail;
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

    private void ShowBubble()
    {
        float scale = _canvas.scaleFactor;
        Vector2 half = _bubble.rect.size * (0.5f * scale);
        float margin = MarginPixels * scale;
        Vector2 mouth = _camera.WorldToScreenPoint(_zone.OwnerMouthPoint);
        float shake = Mathf.Sin(_age * ShakeSpeed) * ShakePixels * scale * Mathf.Clamp01(1f - (_age / ShakeSeconds));
        float right = Mathf.Min(mouth.x - (MouthGapX * scale), (Screen.width * PlayAreaRatio) - margin);
        float x = Mathf.Max(right - half.x, half.x + margin);
        float y = Mathf.Min(mouth.y + (MouthGapY * scale) + half.y, Screen.height - half.y - margin);
        PointTail((mouth - new Vector2(x, y)) / scale);
        _bubble.position = new Vector2(x + shake, y);
        _bubble.localScale = Vector3.one * Mathf.SmoothStep(0.4f, 1f, _age / PopSeconds);
        _group.alpha = Mathf.Clamp01((ShowSeconds - _age) / FadeSeconds);
    }

    // 풍선 아래 끝에서 입까지 꼬리를 늘이고 돌린다. mouth는 풍선 가운데에서 잰 자리다.
    private void PointTail(Vector2 mouth)
    {
        Vector2 half = _bubble.rect.size * 0.5f;
        Vector2 root = new(half.x - TailInset, TailOverlap - half.y);
        Vector2 reach = mouth - root;
        _tail.anchoredPosition = new Vector2(root.x, TailOverlap);
        _tail.sizeDelta = new Vector2(_tail.sizeDelta.x, Mathf.Min(reach.magnitude - TailMouthGap, TailMaxLength));
        _tail.localRotation = Quaternion.FromToRotation(Vector3.down, reach);
    }
}
