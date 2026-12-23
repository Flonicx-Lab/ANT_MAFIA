using System;
using TMPro;
using UnityEngine;

// 주운 자리 위에 주운 금액을 띄운다.
public class PickupAmountView : MonoBehaviour
{
    private const float LifeSeconds = 0.6f;
    private const float JoinSeconds = 0.25f;
    private const float FadeSeconds = 0.2f;
    private const float RiseHeight = 0.8f;
    private const float StartHeight = 0.35f;
    private const float PopSeconds = 0.1f;
    private const float PopRatio = 0.25f;
    private const float LabelWidth = 2f; // 다섯 자리 금액의 폭이다
    private const float LabelHeight = 0.42f;
    private const float PlateGap = 0.08f;
    private const decimal SmallestAmount = 0.01m;

    [SerializeField] private TMP_Text[] _labels; // 돌아가며 쓴다
    [SerializeField] private Camera _camera;
    [SerializeField] private RectTransform[] _plates; // 글자보다 앞에 그려지는 개미굴 값표와 합치기 단추다
    [SerializeField] private float _leftEdge = -8.75f; // 긴 금액이 화면 밖으로 나가지 않게 한다

    private readonly Vector3[] _corners = new Vector3[4];
    private Vector3 _leftEdgeLocal; // 화면이 멀어지며 함께 커지는 자리로 기억한다
    private float[] _ages;
    private Vector2[] _origins;
    private float[] _sizes;
    private int _latest;
    private decimal _latestAmount;
    private decimal _smallAmount; // 1센트가 안 돼 아직 적지 못한 돈이다
    private float _popAge;

    private void Awake()
    {
        _leftEdgeLocal = transform.InverseTransformPoint(new Vector3(_leftEdge, 0f, 0f));
        _ages = new float[_labels.Length];
        _origins = new Vector2[_labels.Length];
        _sizes = new float[_labels.Length];
        Array.Fill(_ages, LifeSeconds);
        Array.ForEach(_labels, label => label.enabled = false);
    }

    private void Update()
    {
        _popAge += Time.deltaTime;

        for (int i = 0; i < _labels.Length; i++)
        {
            _ages[i] += Time.deltaTime;
            Refresh(i);
        }
    }

    // 크기는 보통 글자를 1로 본다. 이어 더한 돈은 가장 큰 크기로 쓴다.
    public void Show(Vector2 position, decimal amount, float size)
    {
        _smallAmount += amount;

        // 1센트가 안 되는 돈은 $0으로 보이므로 다음에 주운 돈과 함께 적는다.
        if (_smallAmount < SmallestAmount)
        {
            return;
        }

        if (_ages[_latest] >= JoinSeconds)
        {
            StartLabel(position + new Vector2(0f, StartHeight * transform.lossyScale.y));
        }

        // 보유 돈의 표시처럼 센트 아래를 버린다.
        _latestAmount += _smallAmount;
        _smallAmount = 0m;
        _sizes[_latest] = Mathf.Max(_sizes[_latest], size);
        _labels[_latest].text = $"+{new Money(_latestAmount).ToOwnedText()}";
        float halfWidth = _labels[_latest].preferredWidth * 0.5f * _sizes[_latest];
        float leftmost = transform.TransformPoint(_leftEdgeLocal).x + (halfWidth * transform.lossyScale.x);
        _origins[_latest].x = Mathf.Max(_origins[_latest].x, leftmost);
        _origins[_latest].y = Mathf.Max(_origins[_latest].y, FindClearY(_origins[_latest].x, halfWidth));
        LiftOlder();
        _popAge = 0f;
        Refresh(_latest);
    }

    // 판에 가려지지 않는 가장 낮은 높이다. 폭이 겹치는 판이 없으면 제한이 없다.
    private float FindClearY(float x, float halfWidth)
    {
        float size = transform.lossyScale.x;
        float clearY = float.MinValue;

        foreach (RectTransform plate in _plates)
        {
            if (!plate.gameObject.activeInHierarchy)
            {
                continue;
            }

            plate.GetWorldCorners(_corners);
            Vector2 min = _camera.ScreenToWorldPoint(_corners[0]);
            Vector2 max = _camera.ScreenToWorldPoint(_corners[2]);
            bool isUnder = x + (halfWidth * size) > min.x && x - (halfWidth * size) < max.x;
            clearY = isUnder ? Mathf.Max(clearY, max.y + (((LabelHeight * 0.5f) + PlateGap) * size)) : clearY;
        }

        return clearY;
    }

    // 새 글자와 겹치는 앞 글자를 그만큼 밀어 올린다.
    private void LiftOlder()
    {
        float size = transform.lossyScale.x;
        Vector2 latest = _origins[_latest];
        int previous = (_latest + _labels.Length - 1) % _labels.Length;
        Vector2 position = _labels[previous].transform.position;
        float overlap = latest.y + (LabelHeight * size) - position.y;

        if (_ages[previous] < LifeSeconds && overlap > 0f && overlap < LabelHeight * 2f * size
            && Mathf.Abs(position.x - latest.x) < LabelWidth * size)
        {
            _origins[previous].y += overlap;
        }
    }

    private void StartLabel(Vector2 origin)
    {
        _latest = (_latest + 1) % _labels.Length;
        _latestAmount = 0m;
        _sizes[_latest] = 0f;
        _ages[_latest] = 0f;
        _origins[_latest] = origin;
    }

    private void Refresh(int index)
    {
        TMP_Text label = _labels[index];
        float progress = Mathf.Clamp01(_ages[index] / LifeSeconds);
        float pop = index == _latest ? Mathf.Clamp01(1f - (_popAge / PopSeconds)) : 0f;
        label.enabled = progress < 1f;
        label.transform.position = _origins[index] + new Vector2(0f, RiseHeight * progress * transform.lossyScale.y);
        label.transform.localScale = Vector3.one * (_sizes[index] * (1f + (PopRatio * pop)));
        label.alpha = Mathf.Clamp01((LifeSeconds - _ages[index]) / FadeSeconds);
    }
}
