using System;
using UnityEngine;

// 진화 하나가 입는 색이다.
[Serializable]
public class EvolutionLook
{
    [SerializeField] private Color _shadowColor;
    [SerializeField] private Color _midColor;
    [SerializeField] private Color _lightColor;
    [SerializeField] private Color _glowColor;

    public Color ShadowColor => _shadowColor;
    public Color MidColor => _midColor;
    public Color LightColor => _lightColor;
    public Color GlowColor => _glowColor;
}
