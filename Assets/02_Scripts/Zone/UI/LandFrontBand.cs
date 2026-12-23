using UnityEngine;

// 땅의 앞면 띠 하나를 위쪽 땅이 시작하는 경계에 맞춰 가로로 옮긴다.
public class LandFrontBand : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _ground;
    // 땅 그림에서 잰 경계다. 왼쪽 위가 (0, 0), 오른쪽 아래가 (1, 1)이고 위에서 아래 순서다.
    // 땅 그림이 바뀌면 다시 잰다.
    [SerializeField] private Vector2[] _boundaryRatios;

    // 화면 배율은 코루틴에서 바뀐다. 그 뒤에 도는 LateUpdate라야 띠가 땅보다 한 프레임 늦지 않는다.
    private void LateUpdate()
    {
        Bounds ground = _ground.bounds;
        Vector3 position = transform.position;
        float heightRatio = (ground.max.y - position.y) / ground.size.y;
        position.x = ground.min.x + (FindBoundaryRatio(heightRatio) * ground.size.x);
        transform.position = position;
    }

    private float FindBoundaryRatio(float heightRatio)
    {
        for (int i = 1; i < _boundaryRatios.Length; i++)
        {
            Vector2 upper = _boundaryRatios[i - 1];
            Vector2 lower = _boundaryRatios[i];

            if (heightRatio <= lower.y)
            {
                return Mathf.Lerp(upper.x, lower.x, Mathf.InverseLerp(upper.y, lower.y, heightRatio));
            }
        }

        return _boundaryRatios[^1].x;
    }
}
