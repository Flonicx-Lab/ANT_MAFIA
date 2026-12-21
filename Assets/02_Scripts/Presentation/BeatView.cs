using UnityEngine;

// 본체 중앙에 줄어드는 박자 원을 임시 도형으로 보여 준다.
public class BeatView : MonoBehaviour
{
    private const float ApproachSeconds = 1f;

    [SerializeField] private BeatDirector _director;
    [SerializeField] private GameObject _root;
    [SerializeField] private Transform _approachRing;
    [SerializeField] private float _approachStartScale = 2.5f; // 고정 원 크기를 1로 본 바깥 원의 처음 크기

    private void OnEnable()
    {
        _director.BeatStarted += Show;
        _director.BeatEnded += Hide;
    }

    private void OnDisable()
    {
        _director.BeatStarted -= Show;
        _director.BeatEnded -= Hide;
    }

    private void Update()
    {
        if (!_director.IsActive)
        {
            return;
        }

        RefreshApproachRing();
    }

    private void Show()
    {
        _root.SetActive(true);
    }

    private void Hide()
    {
        _root.SetActive(false);
    }

    // 판정할 박자가 없으면 원을 고정 원에 겹쳐 둔다.
    private void RefreshApproachRing()
    {
        float remaining = Mathf.Clamp(_director.SecondsToCenter, 0f, ApproachSeconds);
        float ratio = _director.IsJudgingBeat ? remaining / ApproachSeconds : 0f;
        float scale = Mathf.Lerp(1f, _approachStartScale, ratio);
        _approachRing.localScale = new Vector3(scale, scale, 1f);
    }
}
