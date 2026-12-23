using UnityEngine;

// 놀이판의 큰 단추 하나를 누를 수 있을 때만 띄우고, 뜰 때 한 번 커졌다 돌아오게 한다.
public class OfferButtonView : MonoBehaviour
{
    private const float PopSeconds = 0.22f;
    private const float PopRatio = 0.14f;

    private float _age;

    private void OnEnable()
    {
        _age = 0f;
        ShowPop();
    }

    // 게임이 느려지거나 멈춰도 제 빠르기로 돌아온다.
    private void Update()
    {
        if (_age >= PopSeconds)
        {
            return;
        }

        _age += Time.unscaledDeltaTime;
        ShowPop();
    }

    // isQuiet인 동안에는 새로 뜨지 않는다. 이미 떠 있던 단추는 누르려던 손을 위해 남긴다.
    public void Follow(bool canPress, bool isQuiet)
    {
        gameObject.SetActive(canPress && (gameObject.activeSelf || !isQuiet));
    }

    public void Hide() => gameObject.SetActive(false);

    private void ShowPop()
    {
        float progress = Mathf.Clamp01(_age / PopSeconds);
        transform.localScale = Vector3.one * (1f + (PopRatio * Mathf.Sin(progress * Mathf.PI)));
    }
}
