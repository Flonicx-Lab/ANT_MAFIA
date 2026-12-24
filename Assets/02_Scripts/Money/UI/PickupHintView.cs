using UnityEngine;

// 첫 동전 위를 손 그림이 좌우로 쓸고 글을 띄워 줍는 법을 보여 준다.
public class PickupHintView : MonoBehaviour
{
    private const float SwayDistance = 0.6f;
    private const float SwaySpeed = 5f;
    private const float FadeSeconds = 0.2f;
    private const string PickupText = "동전을 주워라!";
    private static readonly Vector2 s_handReach = new(0f, 1.05f); // 글이 손 그림을 덮지 않게 비키는 거리다

    [SerializeField] private SpriteRenderer _hand;
    [SerializeField] private Vector2 _fingertipOffset; // 손끝이 동전에 닿을 때 그림의 가운데 자리다

    [SerializeField] private CallView _call;

    private Vector2 _coin;
    private float _age;

    public float ViewRatio { private get; set; } = 1f;

    private void Update()
    {
        _age += Time.deltaTime;
        ApplyPose();
    }

    public void Show(Vector2 coin)
    {
        _coin = coin;
        _age = 0f;
        gameObject.SetActive(true);
        ApplyPose();
    }

    public void Spread(Vector2 center, float factor)
    {
        _coin = center + ((_coin - center) * factor);
    }

    public void Hide()
    {
        _call.Hide();
        gameObject.SetActive(false);
    }

    private void ApplyPose()
    {
        float sway = Mathf.Sin(_age * SwaySpeed) * SwayDistance;
        transform.position = _coin + ((_fingertipOffset + new Vector2(sway, 0f)) * ViewRatio);
        _hand.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_age / FadeSeconds));
        _call.Show(_coin, s_handReach * ViewRatio, PickupText, false);
    }
}
