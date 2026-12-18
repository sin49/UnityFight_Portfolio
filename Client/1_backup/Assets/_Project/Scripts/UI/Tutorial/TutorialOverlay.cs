using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 튜토리얼 화면. 씬·프리팹에 미리 만들어 둘 필요 없이 코드로 만듦.
// 대상 UI의 화면 위치를 매 프레임 읽어서, 그 주위를 어두운 판 4장으로 덮음.
// → 구멍(대상)만 누를 수 있고 나머지는 판이 클릭을 막음. 강조 위치를 숫자로 적을 필요가 없음.
public class TutorialOverlay : MonoBehaviour
{
    public event Action Tapped;
    public event Action SkipPressed;

    const float Pad = 14f;
    static readonly Color Dim = new Color(0, 0, 0, 0.62f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);

    RectTransform root;
    readonly RectTransform[] dims = new RectTransform[4];   // 아래, 위, 왼쪽, 오른쪽
    readonly RectTransform[] frame = new RectTransform[4];  // 강조 테두리
    RectTransform box;
    TextMeshProUGUI text, hint;
    GameObject catcher;
    RectTransform target;
    readonly Vector3[] corners = new Vector3[4];

    public static TutorialOverlay Create(Transform parent)
    {
        var go = new GameObject("TutorialOverlay", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // 모든 화면 위
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        var o = go.AddComponent<TutorialOverlay>();
        o.Build();
        o.Hide();
        return o;
    }

    void Build()
    {
        root = (RectTransform)transform;
        for (int i = 0; i < 4; i++)
        {
            dims[i] = Panel("Dim" + i, root, Dim, raycast: true);
            dims[i].anchorMin = dims[i].anchorMax = dims[i].pivot = Vector2.zero;
        }
        for (int i = 0; i < 4; i++)
        {
            frame[i] = Panel("Frame" + i, root, Gold, raycast: false);
            frame[i].anchorMin = frame[i].anchorMax = frame[i].pivot = Vector2.zero;
        }

        // 말풍선을 누를 때만 쓰는 전체 화면 투명 버튼
        var c = Panel("TapCatcher", root, Color.clear, raycast: true);
        Stretch(c);
        c.gameObject.AddComponent<Button>().onClick.AddListener(() => Tapped?.Invoke());
        catcher = c.gameObject;

        box = Panel("MessageBox", root, new Color(0.08f, 0.1f, 0.15f, 0.96f), raycast: false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
        box.sizeDelta = new Vector2(1000, 210);
        var edge = Panel("Edge", box, Gold, raycast: false);
        edge.anchorMin = new Vector2(0, 0); edge.anchorMax = new Vector2(0, 1);
        edge.pivot = new Vector2(0, 0.5f); edge.sizeDelta = new Vector2(8, 0);
        text = Label("Text", box, 36, Color.white, TextAlignmentOptions.MidlineLeft);
        Stretch(text.rectTransform, new Vector2(44, 30), new Vector2(-30, -30));
        text.enableAutoSizing = true; text.fontSizeMin = 24; text.fontSizeMax = 36;
        hint = Label("Hint", box, 22, Gold, TextAlignmentOptions.BottomRight);
        Stretch(hint.rectTransform, new Vector2(30, 12), new Vector2(-24, -12));
        hint.text = "화면을 눌러 계속 ▶";

        var skip = Panel("Skip", root, new Color(0.08f, 0.1f, 0.15f, 0.85f), raycast: true);
        // 왼쪽 아래 (위쪽은 화면 제목, 오른쪽 위는 전투 일시정지 버튼 자리)
        skip.anchorMin = skip.anchorMax = skip.pivot = Vector2.zero;
        skip.anchoredPosition = new Vector2(24, 24);
        skip.sizeDelta = new Vector2(180, 60);
        skip.gameObject.AddComponent<Button>().onClick.AddListener(() => SkipPressed?.Invoke());
        var st = Label("Text", skip, 28, Color.white, TextAlignmentOptions.Center);
        Stretch(st.rectTransform);
        st.text = "건너뛰기";
    }

    bool dimmed = true;

    public void Show(string message, RectTransform highlight, bool tapToContinue, bool dim = true)
    {
        gameObject.SetActive(true);
        target = highlight;
        dimmed = dim;
        box.gameObject.SetActive(!string.IsNullOrEmpty(message));
        text.text = message;
        hint.gameObject.SetActive(tapToContinue);
        catcher.SetActive(tapToContinue);
        Layout();
    }

    public void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }

    // 대상이 움직이거나(스크롤, 애니메이션) 화면 크기가 바뀌어도 따라가도록 매 프레임 계산
    void LateUpdate() => Layout();

    void Layout()
    {
        Vector2 size = root.rect.size;
        bool hasHole = TryGetHole(out Rect hole);
        if (!hasHole) hole = new Rect(size.x / 2, size.y / 2, 0, 0);   // 구멍 없음 = 화면 전체를 덮음

        for (int i = 0; i < 4; i++) dims[i].gameObject.SetActive(dimmed);
        Place(dims[0], 0, 0, size.x, hole.yMin);                                   // 아래
        Place(dims[1], 0, hole.yMax, size.x, size.y - hole.yMax);                  // 위
        Place(dims[2], 0, hole.yMin, hole.xMin, hole.height);                      // 왼쪽
        Place(dims[3], hole.xMax, hole.yMin, size.x - hole.xMax, hole.height);     // 오른쪽

        const float t = 5f;
        float a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));   // 깜빡임 (멈춘 전투에서도 동작)
        for (int i = 0; i < 4; i++)
        {
            frame[i].gameObject.SetActive(hasHole);
            frame[i].GetComponent<Image>().color = new Color(Gold.r, Gold.g, Gold.b, a);
        }
        Place(frame[0], hole.xMin - t, hole.yMin - t, hole.width + 2 * t, t);
        Place(frame[1], hole.xMin - t, hole.yMax, hole.width + 2 * t, t);
        Place(frame[2], hole.xMin - t, hole.yMin, t, hole.height);
        Place(frame[3], hole.xMax, hole.yMin, t, hole.height);

        // 말풍선은 강조한 곳과 겹치지 않게: 대상 위·아래 중 빈 공간이 넓은 쪽 가운데에 둠.
        // 큰 팝업처럼 위아래 모두 좁으면 화면 맨 아래에 붙임
        float boxH = box.sizeDelta.y, margin = 20f, y;
        if (!hasHole) y = size.y / 2 - 170 - boxH / 2;                       // 강조 없음: 화면 위쪽
        else
        {
            float below = hole.yMin - margin, above = size.y - hole.yMax - margin;
            if (Mathf.Max(below, above) >= boxH)
                y = below >= above ? hole.yMin / 2 : (hole.yMax + size.y) / 2;
            else y = boxH / 2 + margin;
            y -= size.y / 2;
        }
        box.anchoredPosition = new Vector2(0, y);
    }

    // 대상 UI의 네 귀퉁이를 화면 좌표로 바꾼 뒤, 튜토리얼 캔버스 좌표(왼쪽 아래 0,0)로 바꿈
    bool TryGetHole(out Rect hole)
    {
        hole = default;
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        var canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null) return false;
        canvas = canvas.rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        target.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
        foreach (var w in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, w);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            local += root.rect.size / 2;   // 가운데 기준 → 왼쪽 아래 기준
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
        Vector2 size = root.rect.size;
        min = Vector2.Max(min - Vector2.one * Pad, Vector2.zero);
        max = Vector2.Min(max + Vector2.one * Pad, size);
        if (max.x <= min.x || max.y <= min.y) return false;   // 화면 밖
        hole = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(Mathf.Max(0, w), Mathf.Max(0, h));
    }

    static RectTransform Panel(string name, Transform parent, Color color, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return (RectTransform)go.transform;
    }

    static TextMeshProUGUI Label(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();   // 글꼴은 TMP 기본(NotoSansKR)
        t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform r, Vector2 offMin = default, Vector2 offMax = default)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = offMin; r.offsetMax = offMax;
    }
}
