using UnityEngine;
using UnityEngine.Rendering.Universal;

// 차지한 구역의 등불만 켜고, 불꽃처럼 조금씩 흔들리게 한다. 구멍 곁의 등불은 구멍이 커지면 물러선다.
public class LampLights : MonoBehaviour
{
    private const float LightSeconds = 0.9f;
    private const float FlickerRatio = 0.07f;
    private const float FlickerSpeed = 2.3f;
    private const float HoleGap = 0.2f; // 구멍 테두리와 등불의 발 사이다
    private const float StepOffSpeed = 5f; // 달이 들어가며 벌어지는 구멍보다 늦지 않다
    private const int OrderPerUnit = 100;

    [SerializeField] private GameObject[] _stages; // 구역 순서의 등불 묶음이다
    [SerializeField] private Light2D _undergroundLamp; // 지하는 화면이 멀어질 때 함께 커진다
    [SerializeField] private HoleView _hole;
    [SerializeField] private Transform _holeLamp; // 구멍 바로 곁에 놓인 등불이다

    private Light2D[][] _lights;
    private float[][] _intensities;
    private float[] _litRatios;
    private float _undergroundRadius;
    private Vector2 _holeLampHome;
    private SpriteRenderer[] _holeLampArts;
    private int[] _holeLampOrders;
    private int _stageIndex;

    private void Awake()
    {
        _lights = System.Array.ConvertAll(_stages, stage => stage.GetComponentsInChildren<Light2D>(true));
        _intensities = System.Array.ConvertAll(
            _lights,
            lights => System.Array.ConvertAll(lights, light => light.intensity));
        _litRatios = new float[_stages.Length];
        _undergroundRadius = _undergroundLamp.pointLightOuterRadius;
        _holeLampHome = _holeLamp.position;
        _holeLampArts = _holeLamp.GetComponentsInChildren<SpriteRenderer>(true);
        _holeLampOrders = System.Array.ConvertAll(_holeLampArts, art => art.sortingOrder);
    }

    private void LateUpdate()
    {
        _undergroundLamp.pointLightOuterRadius = _undergroundRadius * _undergroundLamp.transform.lossyScale.x;
        KeepOffHole();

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

    // 뒤로 물러선 만큼 앞을 지나는 개미에게 가려지게 그리는 순서도 옮긴다.
    private void KeepOffHole()
    {
        Vector2 goal = _hole.FindOutside(_holeLampHome, HoleGap);
        _holeLamp.position = Vector2.MoveTowards(_holeLamp.position, goal, StepOffSpeed * Time.deltaTime);
        int movedOrder = Mathf.RoundToInt((_holeLamp.position.y - _holeLampHome.y) * OrderPerUnit);

        for (int i = 0; i < _holeLampArts.Length; i++)
        {
            _holeLampArts[i].sortingOrder = _holeLampOrders[i] - movedOrder;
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
