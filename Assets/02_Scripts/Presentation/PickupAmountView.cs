using System;
using TMPro;
using UnityEngine;

// 주운 자리 위에 주운 금액을 띄운다. 손이 아니라 수금개미나 카드가 주웠으면 이름을 함께 적는다.
public class PickupAmountView : MonoBehaviour
{
    public const int CardSource = 3; // 앞 번호는 수금개미가 산 순서대로 쓴다

    private const int SourceCount = 4;
    private const float SourceLifeSeconds = 1.2f;
    private const float SourceSize = 0.7f; // 손으로 주운 금액이 먼저 보이게 한다
    private const float SourceMargin = 0.15f; // 화면 왼쪽 끝과 글 사이다
    private const float SourceLineY = -1.85f; // 처음 화면의 땅 바로 아래다. 개미, 동전, 값표를 가리지 않는다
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
    private const float PlateGap = 0.08f;
    private const decimal WholeDollarAmount = 100m; // 이 금액부터 센트를 적지 않는다

    [SerializeField] private TMP_Text[] _labels; // 돌아가며 쓴다
    [SerializeField] private Camera _camera;
    [SerializeField] private RectTransform[] _plates; // 글자보다 앞에 그려지는 구멍 값표와 합치기 단추다
    [SerializeField] private float _leftEdge = -8.75f; // 긴 금액이 화면 밖으로 나가지 않게 한다

    private readonly Vector3[] _corners = new Vector3[4];
    private Vector3 _leftEdgeLocal; // 화면이 멀어지며 함께 커지는 자리로 기억한다
    private Vector3 _sourceLineLocal;
    private float[] _ages;
    private Vector2[] _origins;
    private float[] _sizes;
    private int _latest;
    private decimal _latestAmount;
    private float _popAge;
    private readonly Source[] _sources = new Source[SourceCount];

    private struct Source
    {
        public TMP_Text Label;
        public string Name;
        public float X;
        public float HalfWidth;
        public decimal WaitingAmount; // 글이 떠 있는 동안 더 주운 돈이다. 다음 글에 적는다
        public Vector2 Origin;
        public float Age;
    }

    private void Awake()
    {
        _leftEdgeLocal = transform.InverseTransformPoint(new Vector3(_leftEdge, 0f, 0f));
        _sourceLineLocal = transform.InverseTransformPoint(new Vector3(0f, SourceLineY, 0f));
        _ages = new float[_labels.Length];
        _origins = new Vector2[_labels.Length];
        _sizes = new float[_labels.Length];
        Array.Fill(_ages, LifeSeconds);
        Array.ForEach(_labels, label => label.enabled = false);

        for (int i = 0; i < SourceCount; i++)
        {
            _sources[i].Label = Instantiate(_labels[0], _labels[0].transform.parent);
            _sources[i].Age = SourceLifeSeconds;
        }
    }

    private void Update()
    {
        _popAge += Time.deltaTime;

        for (int i = 0; i < _labels.Length; i++)
        {
            _ages[i] += Time.deltaTime;
            Refresh(i);
        }

        for (int i = 0; i < SourceCount; i++)
        {
            FollowSource(ref _sources[i]);
        }
    }

    // 스스로 줍는 쪽마다 글 하나만 띄운다. 잇달아 주워도 깜빡이지 않고, 모아서 빠짐없이 적는다.
    public void ShowSource(int index, string sourceName, float x, decimal amount)
    {
        _sources[index].Name = sourceName;
        _sources[index].X = x;
        _sources[index].WaitingAmount += amount;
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
        _labels[_latest].text = ToText(_latestAmount);
        float halfWidth = _labels[_latest].preferredWidth * 0.5f * _sizes[_latest];
        float leftmost = transform.TransformPoint(_leftEdgeLocal).x + (halfWidth * transform.lossyScale.x);
        _origins[_latest].x = Mathf.Max(_origins[_latest].x, leftmost);
        _origins[_latest].y = Mathf.Max(_origins[_latest].y, FindClearY(_origins[_latest].x, halfWidth));
        LiftOlder();
        _popAge = 0f;
        Refresh(_latest);
    }

    private static string ToText(decimal amount)
    {
        decimal unit = amount >= WholeDollarAmount ? 1m : CentsPerDollar;

        return $"+${Math.Floor(amount * unit) / unit:#,##0.##}";
    }

    private void FollowSource(ref Source source)
    {
        source.Age += Time.deltaTime;

        if (source.Age >= SourceLifeSeconds && source.WaitingAmount >= 1m / CentsPerDollar)
        {
            source.Label.text = $"{source.Name} {ToText(source.WaitingAmount)}";
            source.WaitingAmount = 0m;
            source.Age = 0f;
            source.HalfWidth = source.Label.GetPreferredValues(source.Label.text).x * 0.5f * SourceSize;
            source.Origin = FindSourceOrigin(source);
        }

        float progress = Mathf.Clamp01(source.Age / SourceLifeSeconds);
        source.Label.enabled = progress < 1f;
        source.Label.transform.position = source.Origin;
        source.Label.transform.localScale = Vector3.one * SourceSize;
        source.Label.alpha = Mathf.Clamp01((SourceLifeSeconds - source.Age) / FadeSeconds);
    }

    // 화면 왼쪽 끝에서 잘리지 않게 하고, 먼저 뜬 글과 겹치면 그 아래에 띄운다.
    private Vector2 FindSourceOrigin(Source source)
    {
        float size = transform.lossyScale.x;
        float leftmost = _camera.ViewportToWorldPoint(Vector3.zero).x + ((source.HalfWidth + SourceMargin) * size);
        Vector2 origin = new(Mathf.Max(source.X, leftmost), transform.TransformPoint(_sourceLineLocal).y);
        float height = LabelHeight * SourceSize * size;

        // 한 번에 하나씩 내려가므로 글의 수만큼 되풀이하면 모두 피한다.
        for (int i = 0; i < SourceCount; i++)
        {
            origin.y -= Array.Exists(_sources, other => IsCovering(other, source, origin, height)) ? height : 0f;
        }

        return origin;
    }

    private bool IsCovering(Source other, Source source, Vector2 origin, float height)
    {
        float width = (other.HalfWidth + source.HalfWidth) * transform.lossyScale.x;

        return other.Label != source.Label && other.Age < SourceLifeSeconds
            && Mathf.Abs(other.Origin.x - origin.x) < width && Mathf.Abs(other.Origin.y - origin.y) < height * 0.9f;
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
