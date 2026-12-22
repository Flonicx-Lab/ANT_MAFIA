using UnityEngine;

// 지금 단계에 맞는 본체 그림을 보여 준다.
public class TargetView : MonoBehaviour
{
    private const int SugarStageIndex = 0;

    [SerializeField] private RunDirector _runDirector;
    [SerializeField] private GameObject _sugarBody;
    [SerializeField] private GameObject _placeholderBody; // 각설탕 뒤 단계는 그림이 생길 때까지 임시 도형

    private void OnEnable()
    {
        _runDirector.RunBegan += Refresh;
        _runDirector.StageChanged += Refresh;
    }

    private void OnDisable()
    {
        _runDirector.RunBegan -= Refresh;
        _runDirector.StageChanged -= Refresh;
    }

    private void Refresh()
    {
        bool isSugar = _runDirector.StageIndex == SugarStageIndex;
        _sugarBody.SetActive(isSugar);
        _placeholderBody.SetActive(!isSugar);
    }
}
