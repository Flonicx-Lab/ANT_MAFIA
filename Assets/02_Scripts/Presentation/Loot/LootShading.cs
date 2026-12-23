using UnityEngine;

// 들린 장물의 어두워짐과 번쩍임, 발밑 그림자의 세기를 바꾼다.
public class LootShading
{
    private static readonly int s_shadeId = Shader.PropertyToID("_Shade");
    private static readonly int s_flashId = Shader.PropertyToID("_Flash");

    private readonly SpriteRenderer _art;
    private readonly SpriteRenderer _shadow;
    private readonly Color _shadowColor;
    private readonly MaterialPropertyBlock _properties = new();

    public LootShading(SpriteRenderer art, SpriteRenderer shadow)
    {
        _art = art;
        _shadow = shadow;
        _shadowColor = shadow.color;
    }

    public void Darken(float strength) => Apply(s_shadeId, strength);

    public void Flash(float strength) => Apply(s_flashId, strength);

    public void ShowShadow(float strength) => _shadow.color = _shadowColor * new Color(1f, 1f, 1f, strength);

    private void Apply(int propertyId, float strength)
    {
        _art.GetPropertyBlock(_properties);
        _properties.SetFloat(propertyId, strength);
        _art.SetPropertyBlock(_properties);
    }
}
