using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 보스 경고 글자 뒤에 빨간 띠를 깔아 줌 (처음 보여 줄 때 코드로 한 번 만듦 → 씬은 안 건드림)
// 경고 글자는 TextAutoDisableByTransparent가 2초 동안 흐려지다 꺼지므로, 띠도 글자 투명도를 따라감
[RequireComponent(typeof(TextMeshProUGUI))]
public class BossWarningBanner : MonoBehaviour
{
    const float BandHeight = 230f;
    const float StripeHeight = 14f;
    static readonly Color BandColor = new Color(0.45f, 0f, 0f, 0.75f);
    static readonly Color StripeColor = new Color(1f, 0.2f, 0.15f, 1f);

    TextMeshProUGUI text;
    GameObject band;
    Image[] images;
    float[] baseAlpha;

    public static void Ensure(TextMeshProUGUI warning)
    {
        if (warning != null && warning.GetComponent<BossWarningBanner>() == null)
            warning.gameObject.AddComponent<BossWarningBanner>();
    }

    void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
        text.color = new Color(1f, 1f, 1f, text.color.a);   // 빨간 띠 위라서 글자는 흰색
        Build();
    }

    void Build()
    {
        var rt = (RectTransform)transform;
        // 띠는 글자 바로 앞 형제로 둬야 글자 뒤에 그려짐 (자식이면 글자를 덮음)
        band = new GameObject("BossWarningBand", typeof(RectTransform), typeof(Image));
        var b = (RectTransform)band.transform;
        b.SetParent(rt.parent, false);
        b.SetSiblingIndex(rt.GetSiblingIndex());
        b.anchorMin = rt.anchorMin; b.anchorMax = rt.anchorMax; b.pivot = new Vector2(0.5f, 0.5f);
        b.anchoredPosition = rt.anchoredPosition;
        b.sizeDelta = new Vector2(4000f, BandHeight);   // 화면 폭보다 넉넉하게
        var bandImage = band.GetComponent<Image>();
        bandImage.color = BandColor;
        bandImage.raycastTarget = false;

        Image top = Stripe(b, BandHeight / 2f);
        Image bottom = Stripe(b, -BandHeight / 2f);
        images = new[] { bandImage, top, bottom };
        baseAlpha = new[] { BandColor.a, StripeColor.a, StripeColor.a };
        band.SetActive(gameObject.activeInHierarchy);
    }

    static Image Stripe(RectTransform parent, float y)
    {
        var go = new GameObject("Stripe", typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(0f, 0.5f); r.anchorMax = new Vector2(1f, 0.5f);
        r.sizeDelta = new Vector2(0f, StripeHeight);
        r.anchoredPosition = new Vector2(0f, y);
        var img = go.GetComponent<Image>();
        img.color = StripeColor;
        img.raycastTarget = false;
        return img;
    }

    void OnEnable() { if (band != null) band.SetActive(true); }
    void OnDisable() { if (band != null) band.SetActive(false); }

    void LateUpdate()
    {
        float a = text.color.a;
        for (int i = 0; i < images.Length; i++)
        {
            Color c = images[i].color;
            c.a = baseAlpha[i] * a;
            images[i].color = c;
        }
    }
}
