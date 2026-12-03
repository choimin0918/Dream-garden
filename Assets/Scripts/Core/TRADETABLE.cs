using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TRADETABLE", menuName = "Game/Trade Table")]
public class TRADETABLE : ScriptableObject
{
    public List<TRADEENTRY> trades = new List<TRADEENTRY>();
}

[System.Serializable]
public class TRADEENTRY
{
    [Tooltip("지불할 톱니바퀴 개수")]
    [Min(1)] public int costGears = 5;

    [Tooltip("받을 아이템 (씨앗, 소모품처럼 개수가 쌓이는 아이템 권장)")]
    public ITEMDATA result;

    [Min(1)] public int resultAmount = 1;
}