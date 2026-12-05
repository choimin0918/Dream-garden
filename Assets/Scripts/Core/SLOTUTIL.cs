using UnityEngine;
using UnityEngine.UI;

// 칸(ICON, LABEL, BADGE 자식을 가진 오브젝트)을 채우는 공용 도구
public static class SLOTUTIL
{
    // 이미지가 있으면 이미지, 없으면 이름 글자. count가 0이면 개수 배지 숨김. alpha로 흐리게 표시 가능
    public static void Fill(Transform slot, Sprite icon, string label, int count, float alpha = 1f)
    {
        if (slot == null) return;

        Transform iconTf = slot.Find("ICON");
        Transform labelTf = slot.Find("LABEL");
        Transform badgeTf = slot.Find("BADGE");

        if (iconTf != null)
        {
            Image img = iconTf.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = icon;
                img.enabled = icon != null;
                Color c = img.color;
                c.a = alpha;
                img.color = c;
            }
        }

        if (labelTf != null)
        {
            labelTf.gameObject.SetActive(icon == null && !string.IsNullOrEmpty(label));
            Text t = labelTf.GetComponent<Text>();
            if (t != null)
            {
                t.text = label;
                Color c = t.color;
                c.a = alpha;
                t.color = c;
            }
        }

        if (badgeTf != null)
        {
            badgeTf.gameObject.SetActive(count > 0);
            Text t = badgeTf.GetComponentInChildren<Text>();
            if (t != null && count > 0) t.text = "x" + count;
        }
    }
}