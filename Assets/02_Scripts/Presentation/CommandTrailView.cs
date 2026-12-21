using UnityEngine;

// 지휘를 받은 개미가 떠난 자리에 민트색 잔상을 남긴다.
[RequireComponent(typeof(ParticleSystem))]
public class CommandTrailView : MonoBehaviour
{
    [SerializeField] private RunDirector _director;

    private ParticleSystem _particles;

    private void Awake()
    {
        _particles = GetComponent<ParticleSystem>();
    }

    private void OnEnable()
    {
        _director.SquadCommanded += OnSquadCommanded;
    }

    private void OnDisable()
    {
        _director.SquadCommanded -= OnSquadCommanded;
    }

    // 전진하기 전에 알림이 오므로 개미의 지금 자리가 떠날 자리다. 모양과 색은 파티클 설정을 쓴다.
    private void OnSquadCommanded(CargoCarrier carrier)
    {
        var emitParams = new ParticleSystem.EmitParams { position = carrier.transform.position };
        _particles.Emit(emitParams, 1);
    }
}
