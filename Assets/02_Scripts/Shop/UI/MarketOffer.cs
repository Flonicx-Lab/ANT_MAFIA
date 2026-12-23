using System;
using UnityEngine;

// 암시장 물건 하나를 줄에 보일 이름, 설명, 그림이다.
[Serializable]
public class MarketOffer
{
    [SerializeField] private ShopItem _item;
    [SerializeField] private string _name;
    [SerializeField] private string _description;
    [SerializeField] private Sprite _icon;

    public ShopItem Item => _item;
    public string Name => _name;
    public string Description => _description;
    public Sprite Icon => _icon;
}
