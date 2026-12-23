using System;
using System.Collections.Generic;
using UnityEngine;

// 진화 하나가 몸에 걸치는 장물 조각들이다.
[Serializable]
public class WornLoot
{
    [SerializeField] private SpriteRenderer[] _pieces; // 걸치는 순서다

    public IReadOnlyList<SpriteRenderer> Pieces => _pieces;
}
