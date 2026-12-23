using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 결산에서 산 달 부하만 군단 옆에 세우고, 다 함께 고개를 숙이게 한다.
public class ArmyBowView : MonoBehaviour
{
    private const int StandOrder = 3002; // 결산 바탕과 개미보다 앞이다
    private const float BowDownSeconds = 0.14f;
    private const float BowHoldSeconds = 0.55f;
    private const float BowUpSeconds = 0.3f;
    private const float BowDegrees = 17f;
    private const float BowSquash = -0.1f;
    private const float HeightInCrew = 9f; // 달 구역에서의 이 높이가 자리의 높이에 다 들어온다

    // 자리의 왼쪽 아래에서 잰 발의 자리다. 큰 사슴벌레와 사마귀가 뒤에 선다.
    private static readonly Vector2[] s_places = { new(0.24f, 0.12f), new(0.28f, 0.53f), new(0.7f, 0.12f), new(0.74f, 0.5f) };

    [SerializeField] private HenchmanView[] _views; // Henchman 순서의, 달 구역에서 일하던 몸이다

    private readonly List<HenchmanView> _standing = new();
    private readonly List<HenchmanPose> _poses = new();
    private float _bowRatio;

    private void Update()
    {
        for (int i = 0; i < _standing.Count; i++)
        {
            HenchmanPose pose = _poses[i];
            pose.Degrees = BowDegrees * _bowRatio;
            pose.Stretch = (BowSquash * _bowRatio) + (HenchmanWork.Breathe() * (1f - _bowRatio));
            _standing[i].Show(pose, true);
        }
    }

    public void Show(IReadOnlyList<Henchman> hired, Rect area)
    {
        foreach (Henchman henchman in hired)
        {
            // 캔버스의 자식으로 두면 캔버스 배율만큼 작아진다.
            HenchmanView view = Instantiate(_views[(int)henchman]);
            view.transform.localScale *= area.height / HeightInCrew;
            view.gameObject.SetActive(true);
            _standing.Add(view);
            _poses.Add(new HenchmanPose
            {
                Foot = area.min + Vector2.Scale(area.size, s_places[(int)henchman]),
                Order = StandOrder + (henchman is Henchman.Fly or Henchman.Roach ? 2 : 0)
            });
        }
    }

    public IEnumerator BowRoutine()
    {
        if (_standing.Count == 0)
        {
            yield break;
        }

        SoundPlayer.Instance.Play(SoundCue.CrewBow);

        for (float age = 0f; age < BowDownSeconds + BowHoldSeconds + BowUpSeconds; age += Time.unscaledDeltaTime)
        {
            float down = Mathf.SmoothStep(0f, 1f, age / BowDownSeconds);
            float up = Mathf.SmoothStep(0f, 1f, (age - BowDownSeconds - BowHoldSeconds) / BowUpSeconds);
            _bowRatio = down - up;
            yield return null;
        }

        _bowRatio = 0f;
    }
}
