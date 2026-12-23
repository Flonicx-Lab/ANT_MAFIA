using UnityEngine;
using UnityEngine.Rendering.Universal;

// 차지한 구역의 등불만 켜고, 불꽃처럼 조금씩 흔들리게 한다.
public class LampLights : MonoBehaviour
{
    private const float LightSeconds = 0.9f;
    private const float FlickerRatio = 0.07f;
    private const float FlickerSpeed = 2.3f;

    [SerializeField] private GameObject[] _stages; // 구역 순서의 등불 묶음이다
    [SerializeField] private Light2D _undergroundLamp; // 지하는 화면이 멀어질 때 함께 커진다

    private Light2D[][] _lights;
    private float[][] _intensities;
    private float[] _litRatios;
    private float _undergroundRadius;
    private int _stageIndex;

    private void Awake()
    {
        _lights = System.Array.ConvertAll(_stages, stage => stage.GetComponentsInChildren<Light2D>(true));
        _intensities = System.Array.ConvertAll(
            _lights,
            lights => System.Array.ConvertAll(lights, light => light.intensity));
        _litRatios = new float[_stages.Length];
        _undergroundRadius = _undergroundLamp.pointLightOuterRadius;
    }

    private void LateUpdate()
    {
        _undergroundLamp.pointLightOuterRadius = _undergroundRadius * _undergroundLamp.transform.lossyScale.x;

        for (int i = 0; i < _stages.Length; i++)
        {
            _litRatios[i] = i <= _stageIndex
                ? Mathf.MoveTowards(_litRatios[i], 1f, Time.deltaTime / LightSeconds)
                : 0f;
            Flicker(i);
        }
    }

    // 이어 연 판은 이미 다 켜져 있다.
    public void Begin(int stageIndex)
    {
        Light(stageIndex);
        System.Array.Fill(_litRatios, 1f);
    }

    public void Light(int stageIndex)
    {
        _stageIndex = stageIndex;

        for (int i = 0; i < _stages.Length; i++)
        {
            _stages[i].SetActive(i <= stageIndex);
        }
    }

    private void Flicker(int stage)
    {
        for (int i = 0; i < _lights[stage].Length; i++)
        {
            float noise = Mathf.PerlinNoise(Time.time * FlickerSpeed, (stage * 7f) + i) - 0.5f;
            _lights[stage][i].intensity = _intensities[stage][i] * _litRatios[stage] * (1f + (noise * FlickerRatio * 2f));
        }
    }
}
