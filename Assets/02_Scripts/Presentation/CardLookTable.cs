using UnityEngine;

// 카드의 그림과 종류별 모습을 담는다. 카드 화면과 가진 카드 칸이 함께 쓴다.
[CreateAssetMenu(menuName = "ANT MAFIA/Card Look Table")]
public class CardLookTable : ScriptableObject
{
    [SerializeField] private CardGroupLook[] _groups; // CardGroup 순서다
    [SerializeField] private Sprite[] _arts; // CardKind 순서다

    public CardGroupLook FindGroup(CardKind kind) => _groups[(int)CardGuide.FindGroup(kind)];

    public Sprite FindArt(CardKind kind) => _arts[(int)kind];
}
