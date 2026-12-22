using UnityEngine;

// 앞의 두 단계에만 화면 모서리의 잎 그림자를 보여 준다.
public class LeafShadowView : MonoBehaviour
{
    private const int LastLeafStageIndex = 1;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _leafShadow; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다

    private void OnEnable()
    {
        _director.RunBegan += Refresh;
        _director.StageChanged += Refresh;
    }

    private void OnDisable()
    {
        _director.RunBegan -= Refresh;
        _director.StageChanged -= Refresh;
    }

    private void Refresh()
    {
        _leafShadow.SetActive(_director.StageIndex <= LastLeafStageIndex);
    }
}
