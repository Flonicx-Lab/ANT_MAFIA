using TMPro;
using UnityEngine;

// 싸움에 진 뒤 다시 싸울 수 있을 때까지 남은 초를 주인 머리 위에 작게 센다.
public class RecoveryCountView : MonoBehaviour
{
    private const float GapPixels = 14f;

    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private OwnerMeetView _meet;
    [SerializeField] private RectTransform _bubble; // 주인의 말풍선이다. 겹치면 그 위로 올라간다
    [SerializeField] private TMP_Text _label;

    private HeistManager _heist;

    public void Begin(HeistManager heist) => _heist = heist;

    // 말풍선이 제자리에 놓인 뒤 매 프레임 부른다. 창은 남은 초를 스스로 적으므로 열려 있으면 감춘다.
    public void Follow()
    {
        bool isShown = _heist.Zone.War.IsRecovering && _zone.HasOwner && !_meet.IsOpen && !_heist.IsFinished;
        _label.enabled = isShown;

        if (!isShown)
        {
            return;
        }

        _label.SetText("회복 중 {0}초", Mathf.CeilToInt((float)_heist.Zone.War.RecoveryRemainingSeconds));
        Place();
    }

    private void Place()
    {
        float scale = _canvas.scaleFactor;
        Vector2 half = new Vector2(_label.preferredWidth, _label.preferredHeight) * (0.5f * scale);
        float rise = (GapPixels * scale) + half.y;
        Vector2 center = (Vector2)_camera.WorldToScreenPoint(_zone.OwnerHeadPoint) + (Vector2.up * rise);

        if (_bubble.gameObject.activeSelf)
        {
            Rect bubble = TipBubbleView.FindArea(_bubble);

            if (bubble.Overlaps(new Rect(center - half, half * 2f)))
            {
                center.y = bubble.yMax + rise;
            }
        }

        _label.transform.position = center;
    }
}
