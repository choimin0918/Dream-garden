using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BUNDLE", menuName = "Game/Bundle")]
public class BUNDLEDATA : ScriptableObject
{
    [Tooltip("저장용 번호. 번들마다 서로 다르게 (바꾸면 넣은 기록이 초기화된 것처럼 보임)")]
    public string bundleId = "BUNDLE1";

    public string bundleName = "스테이지 1 번들";

    [Tooltip("번들 그림 (선택)")]
    public Sprite image;

    [Tooltip("넣어야 하는 아이템 (각 1개)")]
    public List<ITEMDATA> items = new List<ITEMDATA>();

    [Tooltip("넣어야 하는 톱니바퀴 개수. 0이면 톱니바퀴 칸이 없음")]
    [Min(0)] public int gearCost = 5;

    [Tooltip("체크하면 넣을 때 아이템이 소지품에서 사라짐")]
    public bool consumeItems = true;
}