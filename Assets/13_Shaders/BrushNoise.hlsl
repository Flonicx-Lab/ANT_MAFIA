// 붓 자국의 거친 결을 만드는 부드러운 무작위 값이다. 0에서 1이다.
#ifndef ANT_MAFIA_BRUSH_NOISE
#define ANT_MAFIA_BRUSH_NOISE

float BrushHash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float BrushNoise(float2 position)
{
    float2 cell = floor(position);
    float2 part = frac(position);
    part = part * part * (3.0 - (2.0 * part));
    float bottom = lerp(BrushHash(cell), BrushHash(cell + float2(1.0, 0.0)), part.x);
    float top = lerp(BrushHash(cell + float2(0.0, 1.0)), BrushHash(cell + 1.0), part.x);
    return lerp(bottom, top, part.y);
}

#endif
