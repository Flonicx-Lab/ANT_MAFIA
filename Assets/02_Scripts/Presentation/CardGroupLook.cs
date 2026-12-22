using System;
using UnityEngine;

// 카드 한 종류의 앞면, 바탕 모양, 기호다.
[Serializable]
public class CardGroupLook
{
    [SerializeField] private Sprite _frame;
    [SerializeField] private Sprite _shape;
    [SerializeField] private Sprite _symbol;

    public Sprite Frame => _frame;
    public Sprite Shape => _shape;
    public Sprite Symbol => _symbol;
}
