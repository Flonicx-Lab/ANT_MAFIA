using UnityEngine;

// 개미 한 마리의 진화를 몸 색, 테두리 빛, 재주 몸짓으로 보인다.
public class AntEvolutionView : MonoBehaviour
{
    private const float SpreadSeconds = 0.5f;
    private const float FlashFadeSeconds = 0.3f;
    private const float FullRadius = 1.6f; // 가장 큰 개미의 끝까지 덮는다
    private const float SettledRadius = 100f;
    private const float GrowSpeed = 1.5f;
    private const float WindFadeSpeed = 6f;
    private const float GlintSpeed = 5f;
    private const float BitingGlintSpeed = 14f;
    private const int HaloOrder = -2; // 모든 다리보다 뒤, 그림자보다 앞이다

    private static readonly int s_shadowColor = Shader.PropertyToID("_ShadowColor");
    private static readonly int s_midColor = Shader.PropertyToID("_MidColor");
    private static readonly int s_lightColor = Shader.PropertyToID("_LightColor");
    private static readonly int s_glowColor = Shader.PropertyToID("_GlowColor");
    private static readonly int s_center = Shader.PropertyToID("_Center");
    private static readonly int s_radius = Shader.PropertyToID("_Radius");
    private static readonly int s_flash = Shader.PropertyToID("_Flash");
    private static readonly int s_pixelsPerUnit = Shader.PropertyToID("_PixelsPerUnit");

    [SerializeField] private SpriteRenderer[] _parts; // 색을 바꿀 몸 부품이다. 문 조각과 그림자는 넣지 않는다
    [SerializeField] private Material _bodyMaterial;
    [SerializeField] private Material _haloMaterial;
    [SerializeField] private Transform _center;
    [SerializeField] private EvolutionLook[] _looks; // AntEvolution의 None 다음 순서다
    [SerializeField] private SpriteRenderer _wind;
    [SerializeField] private SpriteRenderer _jawGlint;
    [SerializeField] private float _merchantSize = 1.3f;

    private SpriteRenderer[] _halos;
    private MaterialPropertyBlock _block;
    private AntEvolution _shown;
    private float _spreadSeconds;
    private bool _isSpreading;
    private float _windRatio;

    // 장사 개미는 함께 들 때 몸이 커진다.
    public float SizeRatio { get; private set; } = 1f;

    // 화면에 물든 진화다. 엔진보다 조각을 놓는 만큼 늦다.
    public AntEvolution Shown => _shown;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _wind.enabled = false;
        _jawGlint.enabled = false;
    }

    // 이어 연 판의 개미는 번쩍이지 않고 처음부터 그 색이다.
    public void Restore(AntEvolution evolution) => Show(evolution, false);

    public void Apply(AntEvolution evolution) => Show(evolution, true);

    public void Follow(float deltaSeconds, AntState state, bool isMoving)
    {
        if (_shown == AntEvolution.None)
        {
            return;
        }

        for (int i = 0; i < _parts.Length; i++)
        {
            _halos[i].sprite = _parts[i].sprite;
        }

        if (_isSpreading)
        {
            Spread(deltaSeconds);
        }

        FollowSkill(deltaSeconds, state, isMoving);
    }

    private void Show(AntEvolution evolution, bool isSudden)
    {
        if (evolution == _shown || evolution == AntEvolution.None)
        {
            return;
        }

        _shown = evolution;
        CreateHalos();
        _jawGlint.enabled = evolution == AntEvolution.IronJaw;
        _spreadSeconds = 0f;
        _isSpreading = isSudden;
        Paint(isSudden ? 0f : SettledRadius, 0f);
    }

    private void CreateHalos()
    {
        _halos = new SpriteRenderer[_parts.Length];

        for (int i = 0; i < _parts.Length; i++)
        {
            SpriteRenderer part = _parts[i];
            SpriteRenderer halo = new GameObject("Halo").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(part.transform, false);
            halo.sprite = part.sprite;
            halo.sharedMaterial = _haloMaterial;
            halo.sortingLayerID = part.sortingLayerID;
            halo.sortingOrder = HaloOrder;
            _halos[i] = halo;
            part.sharedMaterial = _bodyMaterial;
        }
    }

    private void Spread(float deltaSeconds)
    {
        _spreadSeconds += deltaSeconds;
        float spreadRatio = Mathf.Clamp01(_spreadSeconds / SpreadSeconds);
        float fadeRatio = Mathf.Clamp01((_spreadSeconds - SpreadSeconds) / FlashFadeSeconds);
        _isSpreading = fadeRatio < 1f;

        // 처음 반짝하고, 색이 다 번진 뒤 빛이 잦아든다.
        float flash = spreadRatio < 1f ? Mathf.Sin(spreadRatio * Mathf.PI) : 0f;
        float afterglow = spreadRatio < 1f ? 0f : (1f - fadeRatio) * 0.35f;
        float radius = _isSpreading ? FullRadius * spreadRatio : SettledRadius;
        Paint(radius, Mathf.Max(flash * 0.6f, afterglow));
    }

    private void Paint(float radius, float flash)
    {
        EvolutionLook look = _looks[(int)_shown - 1];

        for (int i = 0; i < _parts.Length; i++)
        {
            _block.Clear();
            _block.SetColor(s_shadowColor, look.ShadowColor);
            _block.SetColor(s_midColor, look.MidColor);
            _block.SetColor(s_lightColor, look.LightColor);
            _block.SetColor(s_glowColor, look.GlowColor);
            _block.SetVector(s_center, _center.position);
            _block.SetFloat(s_radius, radius);
            _block.SetFloat(s_flash, flash);
            _block.SetFloat(s_pixelsPerUnit, _parts[i].sprite.pixelsPerUnit);
            _parts[i].SetPropertyBlock(_block);
            _halos[i].SetPropertyBlock(_block);
        }
    }

    private void FollowSkill(float deltaSeconds, AntState state, bool isMoving)
    {
        bool isLifting = _shown == AntEvolution.Merchant && state == AntState.Lifting;
        SizeRatio = Mathf.MoveTowards(SizeRatio, isLifting ? _merchantSize : 1f, GrowSpeed * deltaSeconds);

        float windGoal = _shown == AntEvolution.Sugar && isMoving ? 1f : 0f;
        _windRatio = Mathf.MoveTowards(_windRatio, windGoal, WindFadeSpeed * deltaSeconds);
        _wind.enabled = _windRatio > 0f;
        _wind.color = new Color(1f, 1f, 1f, _windRatio * Mathf.Lerp(0.55f, 0.9f, Mathf.PingPong(Time.time * 4f, 1f)));

        if (_jawGlint.enabled)
        {
            float speed = state == AntState.Biting ? BitingGlintSpeed : GlintSpeed;
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.time * speed));
            _jawGlint.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, pulse));
        }
    }
}
