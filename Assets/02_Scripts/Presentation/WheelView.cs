using UnityEngine;

// 자동차 단계의 바퀴를 들린 수에 맞춰 띄우고 진행 표식을 칠한다.
public class WheelView : MonoBehaviour
{
    private const int CarStageIndex = 3;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _root; // 차체 스프라이트의 자식이라 차체 크기와 줌 보정을 따라간다
    [SerializeField] private Transform[] _wheels; // 두 배열 모두 들리는 순서(가까운 앞, 가까운 뒤, 먼 앞, 먼 뒤)다
    [SerializeField] private SpriteRenderer[] _marks;
    [SerializeField] private Color _liftedColor = new Color32(0xFF, 0xF5, 0xDE, 0xFF);
    [SerializeField] private Color _waitingColor = new Color32(0x17, 0x16, 0x31, 0xFF);

    // 높이와 속도는 차체 원본 좌표(100px이 1) 기준이다.
    [SerializeField] private float _liftHeight = 0.9f;
    [SerializeField] private float _liftSpeed = 4f;
    [SerializeField] private float _swayHeight = 0.25f;
    [SerializeField] private float _swayRadiansPerSecond = 6f;

    private float[] _groundHeights;
    private int _liftedCount;

    private void Awake()
    {
        _groundHeights = new float[_wheels.Length];

        for (int i = 0; i < _wheels.Length; i++)
        {
            _groundHeights[i] = _wheels[i].localPosition.y;
        }

        _root.SetActive(false);
    }

    // 차체 그림이 바뀐 프레임에 바퀴도 함께 켜지고 꺼지도록 LateUpdate에서 맞춘다.
    private void LateUpdate()
    {
        // 카드를 고르는 동안에는 도메인만 다음 단계이므로 화면을 그대로 둔다.
        if (_director.IsChoosingCard)
        {
            return;
        }

        if (!_director.IsRunning || _director.StageIndex != CarStageIndex)
        {
            _root.SetActive(false);
            _liftedCount = 0;
            return;
        }

        // 막 나타난 프레임은 이어하기로 복원한 결과이므로 들리는 움직임 없이 놓는다.
        bool isAppearing = !_root.activeSelf;
        _root.SetActive(true);

        // 합성 대기로 근력이 잠깐 줄어도 들린 바퀴는 내려오지 않는다.
        int counted = _director.Segments.CountLiftedWheels(
            _director.StageIndex, _director.TotalStrength, _director.RequiredStrength);
        _liftedCount = Mathf.Max(_liftedCount, counted);

        for (int i = 0; i < _wheels.Length; i++)
        {
            MoveWheel(i, isAppearing);
            _marks[i].color = i < _liftedCount ? _liftedColor : _waitingColor;
        }
    }

    private void MoveWheel(int index, bool isAppearing)
    {
        float height = _groundHeights[index];

        if (index < _liftedCount)
        {
            height += _liftHeight;
        }
        else if (index == _liftedCount)
        {
            height += _swayHeight * Mathf.Abs(Mathf.Sin(Time.time * _swayRadiansPerSecond));
        }

        Vector3 position = _wheels[index].localPosition;
        position.y = isAppearing ? height : Mathf.MoveTowards(position.y, height, _liftSpeed * Time.deltaTime);
        _wheels[index].localPosition = position;
    }
}
