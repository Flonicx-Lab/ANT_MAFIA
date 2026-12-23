using UnityEngine;

// 장물 하나가 들 수 있게 됐는지를 붓 테두리와 들썩임으로, 지정됐는지를 깃발로 보여 준다.
public class LootMarkView : MonoBehaviour
{
    private const float HoldSeconds = 0.5f; // 깨무는 개미가 드나들 때마다 깜빡이지 않게 한다
    private const float FadeSpeed = 6f;
    private const float GlowWidth = 0.44f; // 테두리와 그 밖으로 번지는 빛을 합친 폭이다
    private const float GlowPerSize = 0.06f; // 멀리서 보는 큰 장물도 화면에서 비슷한 굵기다
    private const float RestlessSeconds = 1.3f; // 두 번 들썩이고 쉬는 데 걸리는 시간이다
    private const float RestlessShare = 0.45f;
    private const float RestlessHeightRatio = 0.06f; // 장물 폭에 곱한다
    private const float RestlessDegrees = 3.5f;
    private const float PlantSeconds = 0.18f;
    private const float PlantDrop = 0.35f;
    private const float WaveSpeed = 5f;
    private const float WaveDegrees = 3f;
    private const float FlagDepth = 0.1f;
    private static readonly int s_biteMaskId = Shader.PropertyToID("_BiteMask");
    private static readonly int s_strengthId = Shader.PropertyToID("_Strength");
    private static readonly int s_reachId = Shader.PropertyToID("_Reach");

    [SerializeField] private LootBiteView _loot;
    [SerializeField] private LootLiftView _lift;
    [SerializeField] private SpriteRenderer _glow;
    [SerializeField] private SpriteRenderer _flag;

    private MaterialPropertyBlock _properties;
    private float _holdSeconds;
    private float _strength;
    private float _plantAge;

    // 누르기를 기다리며 스스로 들썩인 높이와 기울기다.
    public float RestlessHeight { get; private set; }
    public float RestlessTilt { get; private set; }

    private void Awake()
    {
        _properties = new MaterialPropertyBlock();
        _glow.enabled = false;
        _flag.enabled = false;
    }

    public void Begin(Texture2D biteMask)
    {
        Vector2 size = _glow.sprite.bounds.size;
        float width = (GlowWidth / _glow.transform.lossyScale.x) + (GlowPerSize * size.x);
        _glow.GetPropertyBlock(_properties);
        _properties.SetTexture(s_biteMaskId, biteMask);
        _properties.SetVector(s_reachId, new Vector4(width / size.x, width / size.y, size.x, size.y));
        _glow.SetPropertyBlock(_properties);
    }

    public void Follow(float deltaSeconds, bool isLiftable)
    {
        FollowRestless(isLiftable && !_loot.Loot.IsMarked);
        FollowGlow(deltaSeconds, isLiftable);
        FollowFlag(deltaSeconds);
    }

    // 안에서 빠져나오려는 것처럼 두 번 빠르게 들썩이고 쉰다.
    private void FollowRestless(bool isWaiting)
    {
        float beat = Mathf.Repeat(Time.time, RestlessSeconds) / (RestlessSeconds * RestlessShare);
        float swing = isWaiting && beat < 1f ? Mathf.Sin(beat * Mathf.PI * 2f) : 0f;
        RestlessHeight = Mathf.Abs(swing) * RestlessHeightRatio * _loot.RemainingSize.x;
        RestlessTilt = swing * RestlessDegrees;
    }

    private void FollowGlow(float deltaSeconds, bool isLiftable)
    {
        _holdSeconds = isLiftable ? HoldSeconds : _holdSeconds - deltaSeconds;
        _strength = Mathf.MoveTowards(_strength, _holdSeconds > 0f ? 1f : 0f, FadeSpeed * deltaSeconds);
        _glow.enabled = _strength > 0f;

        if (!_glow.enabled)
        {
            return;
        }

        _glow.GetPropertyBlock(_properties);
        _properties.SetFloat(s_strengthId, _strength);
        _glow.SetPropertyBlock(_properties);
        _glow.sortingOrder = _loot.ArtOrder - 2; // 자동차 바퀴가 그 사이에 선다
    }

    private void FollowFlag(float deltaSeconds)
    {
        bool isShown = _loot.Loot.IsMarked && !_lift.HasGathered;
        _plantAge = isShown ? _plantAge + deltaSeconds : 0f;
        _flag.enabled = isShown;

        if (!isShown)
        {
            return;
        }

        float above = 1f - Mathf.Clamp01(_plantAge / PlantSeconds);
        float wave = Mathf.Sin(_plantAge * WaveSpeed) * WaveDegrees;
        _flag.transform.position = _loot.TopPoint + new Vector2(0f, (PlantDrop * above * above) - FlagDepth);
        _flag.transform.localRotation = Quaternion.Euler(0f, 0f, wave);
        _flag.sortingOrder = _loot.ArtOrder + 1;
    }
}
