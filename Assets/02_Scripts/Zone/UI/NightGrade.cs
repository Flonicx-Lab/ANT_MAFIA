using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 구역이 넘어갈수록 밤이 깊어지게 놀이판의 색을 바꾼다. 결산에는 걸지 않는다.
public class NightGrade : MonoBehaviour
{
    [SerializeField] private UniversalAdditionalCameraData _camera;
    [SerializeField] private Camera _guideCamera; // 결산보다 뒤에 그려 신문을 덮으므로 함께 끈다
    [SerializeField] private Volume[] _stages; // 구역 순서다. 뒤 구역의 우선순위가 높아 앞 구역 위에 덮인다
    [SerializeField] private GameObject _resultPanel;

    private int _stageIndex;
    private float _fadeSeconds;

    private void LateUpdate()
    {
        bool isPlaying = !_resultPanel.activeSelf;
        _camera.renderPostProcessing = isPlaying;
        _guideCamera.enabled = isPlaying;
        Volume current = _stages[_stageIndex];

        if (current.weight < 1f)
        {
            current.weight = Mathf.MoveTowards(current.weight, 1f, Time.deltaTime / _fadeSeconds);
        }
    }

    // 이어 연 판은 처음부터 그 구역의 색이다.
    public void Begin(int stageIndex)
    {
        _stageIndex = stageIndex;

        for (int i = 0; i < _stages.Length; i++)
        {
            _stages[i].weight = i == stageIndex ? 1f : 0f;
        }
    }

    public void Enter(int stageIndex, float seconds)
    {
        _stageIndex = stageIndex;
        _fadeSeconds = seconds;
    }
}
