using System;
using System.Collections.Generic;

// 저장할 카드의 상태다. 효과의 남은 시간과 주기는 담지 않아 껐다 켜도 두 번 받지 않는다.
public class CardSnapshot
{
    public int BarPieces { get; set; }
    public int PickCount { get; set; }
    public IReadOnlyList<CardKind> Cards { get; set; } = Array.Empty<CardKind>();
    public IReadOnlyList<SynergyKind> Synergies { get; set; } = Array.Empty<SynergyKind>();

    // 떠 있는 카드다. 비어 있으면 화면이 없다.
    public IReadOnlyList<CardKind> Offer { get; set; } = Array.Empty<CardKind>();
    public bool IsRerollUsed { get; set; }
}
