using System.Collections.Generic;
using UnityEngine;

// 통째로 들고 가는 장물의 발밑에서 이는 흙먼지와, 흔들려 떨어지는 부스러기를 보여 준다.
public class LiftTrailView : MonoBehaviour
{
    private const float StepSeconds = 0.32f;
    private const float DustRatio = 0.9f; // 장물 폭에 곱한다. 받치는 개미에 묻히지 않게 양 끝에서 인다
    private const int CrumbCount = 2;

    [SerializeField] private GroundDustView _dust;
    [SerializeField] private CrumbView _crumbs;

    private float _stepAge;

    // 장물이 이번 프레임의 자리에 놓인 뒤에 부른다.
    public void Follow(IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        _stepAge += deltaSeconds;

        if (_stepAge < StepSeconds)
        {
            return;
        }

        _stepAge = 0f;

        foreach (LootBiteView loot in loots)
        {
            if (loot.Lift.IsMarching)
            {
                Vector2 foot = loot.transform.position;
                _dust.Show(foot, loot.RemainingSize.x * DustRatio);
                _crumbs.Burst(loot.RemainingCenter, foot.y, CrumbCount, loot.CrumbColor);
            }
        }
    }
}
