using UnityEngine;

// 개미 한 마리의 조 번호, 종류, 등급과 나르는 짐의 번호를 들고 있다.
[RequireComponent(typeof(AntMotor))]
public class CargoCarrier : MonoBehaviour
{
    private const int NoCargoId = 0;

    private AntMotor _motor;

    public int SquadId { get; private set; }
    public AntKind Kind { get; private set; }
    public AntGrade Grade { get; private set; }
    public int CargoId { get; private set; }
    public bool IsCarrying => CargoId != NoCargoId;
    public AntMotor Motor => _motor;

    private void Awake()
    {
        _motor = GetComponent<AntMotor>();
    }

    public void Initialize(Squad squad)
    {
        SquadId = squad.Id;
        Kind = squad.Kind;
        Grade = squad.Grade;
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
