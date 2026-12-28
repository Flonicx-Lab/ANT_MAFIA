using System.Collections.Generic;
using UnityEngine;

// 통째로 들고 가거나 내려놓은 장물의 발밑에서 이는 흙먼지와, 흔들려 떨어지는 부스러기를 보여 준다.
public class LiftTrailView : MonoBehaviour
{
    private const float StepSeconds = 0.16f;
    private const float DustRatio = 0.3f; // 장물 폭에 곱한다
    private const float SmallestDust = 0.5f;
    private const int CrumbCount = 2;

    [SerializeField] private GroundDustView _dust;
    [SerializeField] private CrumbView _crumbs;

    private float _stepAge;

    // 장물이 이번 프레임의 자리에 놓인 뒤에 부른다.
    public void Follow(IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        foreach (LootBiteView loot in loots)
        {
            if (loot.Lift.HasSettled && !loot.IsInSky)
            {
                _dust.Show(loot.transform.position, loot.RemainingSize.x);
            }
        }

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
                // 앞줄의 발마다 돌아가며 인다. 한 자리에서만 나면 연기가 장물을 따라다니는 것처럼 보인다.
                float width = loot.RemainingSize.x;
                Vector2 foot = loot.Lift.FootPoint + (Vector2.right * (width * Random.Range(-0.4f, 0.5f)));
                _dust.ShowStep(foot, Mathf.Max(SmallestDust, width * DustRatio));
                _crumbs.Burst(loot.RemainingCenter, foot.y, CrumbCount, loot.CrumbColor);
            }
        }
    }
}
