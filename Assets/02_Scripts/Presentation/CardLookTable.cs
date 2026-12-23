using UnityEngine;

// 카드의 그림과 그 뒤에 받치는 모양을 담는다. 카드 화면과 가진 카드 칸이 함께 쓴다.
[CreateAssetMenu(menuName = "ANT MAFIA/Card Look Table")]
public class CardLookTable : ScriptableObject
{
    [SerializeField] private Sprite _passiveBack;
    [SerializeField] private Sprite _activeBack; // 색을 구별하기 어려워도 액티브를 알아보게 모양이 다르다
    [SerializeField] private Sprite[] _arts; // CardKind 순서다

    public Sprite FindBack(CardKind kind) => CardGuide.IsActive(kind) ? _activeBack : _passiveBack;

    public Sprite FindArt(CardKind kind) => _arts[(int)kind];
}
