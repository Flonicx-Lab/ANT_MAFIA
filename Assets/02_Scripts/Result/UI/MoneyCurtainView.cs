using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 달이 들어가면 구멍에서 돈이 터져 화면을 다 덮고, 그 돈이 쓸려 나가며 책상 위의 결산을 드러낸다.
public class MoneyCurtainView : MonoBehaviour
{
    private const int Columns = 9;
    private const int Rows = 6;
    private const int LayerCount = 2;
    private const int SparkCount = 70; // 화면 밖으로 튀어 나가는 돈이다
    private const float FillSeconds = 1.05f; // 마지막 돈이 구멍을 떠날 때까지다
    private const float FlySeconds = 0.6f;
    private const float SparkSeconds = 0.75f;
    private const float HoldSeconds = 0.2f;
    private const float SweepSeconds = 1.3f; // 결산의 신문이 날아오기 전에 끝난다
    private const float ArcHeight = 260f;
    private const float SparkGravity = 1500f;
    private const float StartSize = 0.12f;
    private const float SparkSize = 0.42f;
    private const float SpinDegrees = 540f;
    private const float SweepStagger = 0.55f; // 오른쪽 끝의 돈이 먼저 밀려난다
    private const float SweepSpin = 70f;
    private const float Jitter = 0.35f; // 칸의 크기에 곱한, 놓이는 자리의 흩어짐이다

    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _hole;
    [SerializeField] private RectTransform _area;
    [SerializeField] private Image _shade; // 돈 사이로 뒤가 비치지 않게 받치는 어두운 바탕이다
    [SerializeField] private Sprite[] _coverArts; // 지폐, 돈다발, 금괴다
    [SerializeField] private Sprite[] _sparkArts; // 동전, 지폐, 돈다발, 금괴다

    private readonly List<Piece> _pieces = new();
    private readonly List<Piece> _sparks = new();

    private struct Piece
    {
        public Image Body;
        public Vector2 Goal; // 튀는 돈은 처음 속도다
        public float Delay;
        public float Degrees;
        public float Size;
    }

    // 다 덮은 순간 onCovered를 부른다. 그 뒤의 화면이 결산이다.
    public void Burst(Action onCovered)
    {
        gameObject.SetActive(true);
        StartCoroutine(BurstRoutine(onCovered));
    }

    private IEnumerator BurstRoutine(Action onCovered)
    {
        Canvas.ForceUpdateCanvases();
        Rect area = _area.rect;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _area, _camera.WorldToScreenPoint(_hole.position), null, out Vector2 start);
        CreateCover(area);
        CreateSparks();
        SoundPlayer.Instance.PlayWithin(SoundCue.MoneyPour, FillSeconds + FlySeconds);

        for (float age = 0f; age < FillSeconds + FlySeconds + HoldSeconds; age += Time.deltaTime)
        {
            Fly(start, age);
            yield return null;
        }

        Fly(start, FillSeconds + FlySeconds);
        onCovered();
        yield return null;
        SoundPlayer.Instance.PlayWithin(SoundCue.Transition, SweepSeconds);

        for (float age = 0f; age < SweepSeconds; age += Time.deltaTime)
        {
            Sweep(area, age);
            yield return null;
        }

        gameObject.SetActive(false);
    }

    // 칸마다 한 장씩 두 겹으로 놓아 빈틈이 없다. 가운데 칸부터 찬다.
    private void CreateCover(Rect area)
    {
        Vector2 cell = new(area.width / Columns, area.height / Rows);

        for (int i = 0; i < Columns * Rows * LayerCount; i++)
        {
            Vector2 place = new((i % Columns) + 0.5f, (i / Columns % Rows) + 0.5f);
            place += new Vector2(UnityEngine.Random.Range(-Jitter, Jitter), UnityEngine.Random.Range(-Jitter, Jitter));
            float layer = i / (Columns * Rows);
            _pieces.Add(new Piece
            {
                Body = CreateBody(_coverArts[UnityEngine.Random.Range(0, _coverArts.Length)]),
                Goal = area.min + Vector2.Scale(place, cell),
                Delay = FillSeconds * (layer + UnityEngine.Random.value) / LayerCount,
                Degrees = UnityEngine.Random.Range(-60f, 60f),
                Size = UnityEngine.Random.Range(0.9f, 1.15f)
            });
        }
    }

    private void CreateSparks()
    {
        for (int i = 0; i < SparkCount; i++)
        {
            float angle = UnityEngine.Random.Range(20f, 160f) * Mathf.Deg2Rad;
            float speed = UnityEngine.Random.Range(700f, 2100f);
            _sparks.Add(new Piece
            {
                Body = CreateBody(_sparkArts[i % _sparkArts.Length]),
                Goal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Delay = FillSeconds * UnityEngine.Random.value * UnityEngine.Random.value,
                Degrees = UnityEngine.Random.Range(-SpinDegrees, SpinDegrees),
                Size = SparkSize * UnityEngine.Random.Range(0.6f, 1.2f)
            });
        }
    }

    private Image CreateBody(Sprite art)
    {
        Image image = new GameObject("Money").AddComponent<Image>();
        image.transform.SetParent(_area, false);
        image.sprite = art;
        image.raycastTarget = false;
        image.SetNativeSize();
        image.enabled = false;

        return image;
    }

    private void Fly(Vector2 start, float age)
    {
        foreach (Piece piece in _pieces)
        {
            float progress = Mathf.Clamp01((age - piece.Delay) / FlySeconds);
            float ease = 1f - ((1f - progress) * (1f - progress));
            Vector2 arc = Vector2.up * (ArcHeight * 4f * ease * (1f - ease));
            Show(piece, Vector2.Lerp(start, piece.Goal, ease) + arc, Mathf.Lerp(StartSize, 1f, ease),
                piece.Degrees + (SpinDegrees * (1f - ease)), age >= piece.Delay);
        }

        foreach (Piece spark in _sparks)
        {
            float flown = age - spark.Delay;
            Vector2 drop = Vector2.down * (SparkGravity * 0.5f * flown * flown);
            float grown = Mathf.Lerp(StartSize, 1f, flown / SparkSeconds * 3f);
            Show(spark, start + (spark.Goal * flown) + drop, grown, spark.Degrees * flown,
                flown >= 0f && flown < SparkSeconds * 2f);
        }

        Color color = _shade.color;
        color.a = Mathf.Clamp01((age - FillSeconds) / FlySeconds * 1.5f);
        _shade.color = color;
    }

    // 손으로 책상을 쓸듯 오른쪽 돈부터 왼쪽으로 밀려난다.
    private void Sweep(Rect area, float age)
    {
        _sparks.ForEach(spark => spark.Body.enabled = false);

        foreach (Piece piece in _pieces)
        {
            float delay = SweepStagger * Mathf.Clamp01((area.xMax - piece.Goal.x) / area.width);
            float progress = Mathf.Clamp01((age - delay) / (SweepSeconds - SweepStagger));
            float pushed = progress * progress * area.width * 1.4f;
            Show(piece, piece.Goal + (Vector2.left * pushed), 1f, piece.Degrees + (SweepSpin * progress), true);
        }

        Color color = _shade.color;
        color.a = 1f - Mathf.Clamp01(age / SweepStagger);
        _shade.color = color;
    }

    private static void Show(Piece piece, Vector2 position, float size, float degrees, bool isShown)
    {
        piece.Body.enabled = isShown;
        piece.Body.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, degrees));
        piece.Body.transform.localScale = Vector3.one * (piece.Size * size);
    }
}
