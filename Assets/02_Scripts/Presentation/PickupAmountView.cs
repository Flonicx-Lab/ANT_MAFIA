using System;
using TMPro;
using UnityEngine;

// 주운 자리 위에 주운 금액을 띄운다.
public class PickupAmountView : MonoBehaviour
{
    private const decimal CentsPerDollar = 100m;
    private const float LifeSeconds = 0.6f;
    private const float JoinSeconds = 0.25f;
    private const float FadeSeconds = 0.2f;
    private const float RiseHeight = 0.8f;
    private const float StartHeight = 0.35f;
    private const float PopSeconds = 0.1f;
    private const float PopRatio = 0.25f;
    private const float LabelWidth = 2f; // 다섯 자리 금액의 폭이다
    private const float LabelHeight = 0.42f;

    [SerializeField] private TMP_Text[] _labels; // 돌아가며 쓴다
    [SerializeField] private float _leftEdge = -8.75f; // 긴 금액이 화면 밖으로 나가지 않게 한다

    private Vector3 _leftEdgeLocal; // 화면이 멀어지며 함께 커지는 자리로 기억한다
    private float[] _ages;
    private Vector2[] _origins;
    private float[] _sizes;
    private int _latest;
    private decimal _latestAmount;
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
        if (_ages[_latest] >= JoinSeconds)
        {
            StartLabel(position + new Vector2(0f, StartHeight * transform.lossyScale.y));
        }

        // 보유 돈의 표시처럼 센트 아래를 버린다.
        _latestAmount += amount;
        _sizes[_latest] = Mathf.Max(_sizes[_latest], size);
        _labels[_latest].text = $"+${Math.Floor(_latestAmount * CentsPerDollar) / CentsPerDollar:#,##0.##}";
        float halfWidth = _labels[_latest].preferredWidth * 0.5f * _sizes[_latest];
        float leftmost = transform.TransformPoint(_leftEdgeLocal).x + (halfWidth * transform.lossyScale.x);
        _origins[_latest].x = Mathf.Max(_origins[_latest].x, leftmost);
        _popAge = 0f;
        Refresh(_latest);
    }

    // 앞 글자와 겹칠 자리면 그 아래에서 시작한다.
    private void StartLabel(Vector2 origin)
    {
        Vector2 previous = _labels[_latest].transform.position;
        bool isPreviousShown = _ages[_latest] < LifeSeconds;
        float size = transform.lossyScale.x;
        bool isOverlapping = Mathf.Abs(previous.x - origin.x) < LabelWidth * size
            && Mathf.Abs(previous.y - origin.y) < LabelHeight * size;

        if (isPreviousShown && isOverlapping)
        {
            origin.y = previous.y - (LabelHeight * size);
        }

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
