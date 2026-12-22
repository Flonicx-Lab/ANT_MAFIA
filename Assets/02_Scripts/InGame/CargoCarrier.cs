using UnityEngine;

// 개미 한 마리가 나르는 짐의 번호를 들고 있다.
[RequireComponent(typeof(AntMotor))]
public class CargoCarrier : MonoBehaviour
{
    private const int NoCargoId = 0;

    private AntMotor _motor;

    public int SquadId { get; private set; }
    public AntKind Kind { get; private set; }
    public int CargoId { get; private set; }
    public bool IsCarrying => CargoId != NoCargoId;
    public AntMotor Motor => _motor;

    private void Awake()
    {
        _motor = GetComponent<AntMotor>();
    }

    public void Initialize(int squadId, AntKind kind)
    {
        SquadId = squadId;
        Kind = kind;
    }

    public void Load(int cargoId)
    {
        CargoId = cargoId;
    }

    public void Unload()
    {
        CargoId = NoCargoId;
    }
}
