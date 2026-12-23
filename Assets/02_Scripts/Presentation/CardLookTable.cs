using UnityEngine;

// 카드의 그림을 담는다. 카드 화면과 가진 카드 칸이 함께 쓴다.
[CreateAssetMenu(menuName = "ANT MAFIA/Card Look Table")]
public class CardLookTable : ScriptableObject
{
    [SerializeField] private Sprite[] _arts; // CardKind 순서다

    public Sprite FindArt(CardKind kind) => _arts[(int)kind];
}
