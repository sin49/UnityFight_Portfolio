#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 색 정리. 원래 어두운 패널은 그대로 두고, 밝은 회색 패널만 밝게. 화면마다 제목 줄 포인트 색 하나
// 글자색은 뒤에 깔린 배경 밝기를 보고 정함 (밝은 배경 → 짙은 글자, 어두운 배경 → 흰 글자)
// 전투 중 일시정지만 어두운 패널. 여러 번 실행해도 결과가 같고, 씬은 Ctrl+Z 한 번으로 되돌릴 수 있음
public static class MenuPolishBuilder
{
    // 밝은 테마
    static readonly Color Light = new Color(0.96f, 0.97f, 0.99f);
    static readonly Color SubLight = new Color(0.87f, 0.91f, 0.97f);
    static readonly Color TextDark = new Color(0.13f, 0.16f, 0.22f);
    static readonly Color TextLight = new Color(0.97f, 0.98f, 1f);
    // 포인트 색
    static readonly Color Sky = new Color(0.05f, 0.62f, 0.95f);       // 메인 메뉴 상점 타일과 같은 계열
    static readonly Color Blue = new Color(0.2f, 0.45f, 0.85f);
    static readonly Color Orange = new Color(0.98f, 0.58f, 0.15f);
    static readonly Color Teal = new Color(0.12f, 0.66f, 0.56f);
    static readonly Color Red = new Color(0.85f, 0.25f, 0.28f);
    static readonly Color PriceGold = new Color(0.8f, 0.52f, 0.02f);
    // 어두운 테마 (전투 위 일시정지)
    // 목록 칸(카드를 늘어놓는 영역): 흰 바탕과 구분되는 옅은 청회색 + 테두리
    static readonly Color ListBg = new Color(0.78f, 0.84f, 0.94f);
    static readonly Color ListEdge = new Color(0.45f, 0.53f, 0.68f);
    static readonly Color DarkPanel = new Color(0.12f, 0.15f, 0.22f, 0.96f);

    // 1차 정리 때 넣었던 남색들 (다시 실행하면 밝은 색으로 바꾸려고 알아봄)
    static readonly Color[] OldNavy = { new Color(0.17f, 0.19f, 0.25f), new Color(0.24f, 0.27f, 0.35f), new Color(0.15f, 0.27f, 0.48f) };
    static readonly Color OldTextLight = new Color(0.93f, 0.95f, 1f);   // 1차 때 밝게 바꾼 글자
    const float HeaderHeight = 90f;

    [MenuItem("Tools/UI/1. 메뉴 화면 색 정리 (MainMenu 씬)")]
    static void PolishMainMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "MainMenu") { EditorUtility.DisplayDialog("메뉴 색 정리", "MainMenu 씬을 열고 실행하세요.", "확인"); return; }
        Undo.SetCurrentGroupName("메뉴 화면 색 정리");
        int group = Undo.GetCurrentGroup();
        var missing = new List<string>();
        Transform Find(string path)
        {
            Transform t = FindInScene(scene, path);
            if (t == null) missing.Add(path);
            return t;
        }

        foreach (string path in new[] {
            "Home/Menu/Shop", "Home/Menu/Item", "Home/Menu/CharacterUIs", "Home/Menu/SettingUI",
            "Home/Menu/StageUIs/StageSelect", "Home/Menu/StageUIs/MainStageSelect",
            "Home/Menu/StageUIs/Characterselect", "Home/Menu/StageUIs/Stageinfo" })
        {
            Transform t = Find(path);
            if (t != null) LightTheme(t);
        }

        // 튀어나온 탭 → 패널 안쪽 위 제목 줄. 화면마다 포인트 색
        HeaderBar(Find("Home/Menu/Shop/List"), "Home/Menu/Shop/Panel (3)", scene, "상점", Orange, 200f, true);
        HeaderBar(Find("Home/Menu/Item/List"), "Home/Menu/Item/Panel (4)", scene, "아이템", Teal, 150f, true);
        HeaderBar(Find("Home/Menu/CharacterUIs/Character_List"), "Home/Menu/CharacterUIs/Character_List/Panel (1)", scene, "캐릭터", Sky, 120f);
        // 목록 칸이 바탕과 같은 흰색이라 경계가 안 보임 → 목록 칸만 색과 테두리
        foreach (string path in new[] { "Home/Menu/Shop/List", "Home/Menu/Item/List", "Home/Menu/CharacterUIs/Character_List" })
        {
            Transform t = Find(path);
            if (t != null) ListPanel(t);
        }
        // 편성 화면은 패널이 화면 전체(목록+편성 슬롯+출전)라 패널 대신 목록이 보이는 영역만 색칠. '편성' 글자 위에서 끝남
        var formationView = Find("Home/Menu/StageUIs/Characterselect/Viewport");
        if (formationView != null)
        {
            var img = formationView.GetComponent<Image>();
            var mask = formationView.GetComponent<Mask>();
            var r = (RectTransform)formationView;
            Undo.RecordObject(img, "list"); if (mask != null) Undo.RecordObject(mask, "list"); Undo.RecordObject(r, "list");
            // 원래 이미지가 꺼져 있어 마스크가 자르지 않던 목록 → 이미지만 켜고 마스크는 꺼서 카드 표시는 전과 같게
            img.enabled = true;
            img.color = ListBg;
            if (mask != null) { mask.showMaskGraphic = false; mask.enabled = false; }
            r.offsetMin = new Vector2(0, 80);
            r.offsetMax = new Vector2(-17, 0);
        }

        // 편성: 출전 버튼은 눈에 띄는 주황, 빈 슬롯은 옅은 하늘색
        var select = Find("Home/Menu/StageUIs/Characterselect");
        if (select != null)
        {
            var start = select.Find("StartButton");
            if (start != null) Button(start, Orange, TextLight);
            var opp = select.Find("Opponent");
            if (opp != null && start != null) OpponentStrip(opp, (RectTransform)start);
        }
        // 구매 팝업: 긴 아이템 이름이 마지막 글자만 다음 줄로 떨어지지 않게
        var purchase = Object.FindObjectsByType<menu.ShopItemPurchaseUI>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.gameObject.scene == scene);
        if (purchase != null && purchase.ItemNameText != null) OneLine(purchase.ItemNameText, 18f);
        // 스테이지 고르기: Main 파랑, PvP 빨강
        var stageSelect = Find("Home/Menu/StageUIs/StageSelect");
        if (stageSelect != null)
        {
            var main = stageSelect.Find("Main"); if (main != null) Button(main, Blue, TextLight);
            var pvp = stageSelect.Find("PVP"); if (pvp != null) Button(pvp, Red, TextLight);
        }

        foreach (string p in new[] { "Assets/_Project/Prefabs/UI/Item/ShopItemIconUI.prefab", "Assets/_Project/Prefabs/UI/Item/ItemListIconUI.prefab", "Assets/_Project/Prefabs/UI/Stage/StageSelectButtonUI.prefab" })
            EditPrefab(p, root =>
            {
                LightTheme(root.transform);
                foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
                    if (t.name == "PriceText") t.color = PriceGold;
            });
        EditPrefab("Assets/_Project/Prefabs/UI/Button/CharacterListIconUI.prefab", TidyCharacterCard);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(missing.Count == 0 ? "[메뉴 색 정리] 끝. 씬을 저장하세요." : "[메뉴 색 정리] 못 찾은 것: " + string.Join(", ", missing));
    }

    [MenuItem("Tools/UI/2. 전투 화면 정리 (StageTest 씬)")]
    static void PolishBattle()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "StageTest") { EditorUtility.DisplayDialog("전투 화면 정리", "StageTest 씬을 열고 실행하세요.", "확인"); return; }
        Undo.SetCurrentGroupName("전투 화면 정리");
        int group = Undo.GetCurrentGroup();

        // 일시정지 창: 전투 화면 위라 어두운 패널 + 흰 글자, 흰 아이콘
        Transform panel = FindInScene(scene, "pause_canvas/OnPauseUI/PauseUI");
        if (panel != null)
        {
            SetImage(panel, DarkPanel);
            // 버튼 바탕(원)은 옅게, 그 위 아이콘만 흰색 (둘 다 흰색이면 흰 원만 보임)
            foreach (Image img in panel.GetComponentsInChildren<Image>(true))
            {
                if (img.transform == panel) continue;
                var sel = img.GetComponentInParent<Selectable>(true);
                bool backing = (sel != null && sel.targetGraphic == img) || img.sprite == null || IsBuiltin(img.sprite)
                    || img.sprite.name.Contains("Circle") || img.sprite.name.Contains("Background");
                SetImage(img.transform, backing ? new Color(1, 1, 1, 0.12f) : Color.white);
            }
            foreach (TMP_Text t in panel.GetComponentsInChildren<TMP_Text>(true)) SetText(t, TextLight);
        }
        else Debug.LogWarning("pause_canvas/OnPauseUI/PauseUI 없음");

        // 일시정지 버튼(Pause_Button 프리팹): 반투명 검정 원 + 흰 일시정지 아이콘 + 옅은 흰 테두리
        var pauseUi = Object.FindObjectsByType<Pause_UI>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.gameObject.scene == scene);
        if (pauseUi != null && pauseUi.PauseButton != null)
        {
            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(pauseUi.PauseButton.gameObject) ?? pauseUi.PauseButton.gameObject;
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                string sprite = img.sprite != null ? img.sprite.name : "";
                if (sprite.Contains("Pause")) SetImage(img.transform, Color.white);
                else if (sprite.Contains("Outline")) SetImage(img.transform, new Color(1, 1, 1, 0.6f));
                else SetImage(img.transform, new Color(0.08f, 0.1f, 0.15f, 0.6f));
            }
        }
        else Debug.LogWarning("Pause_UI의 PauseButton 없음");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[전투 화면 정리] 끝. 씬을 저장하세요.");
    }

    [MenuItem("Tools/UI/3. 경고 팝업 정리 (Title 씬)")]
    static void PolishPopup()
    {
        Scene scene = SceneManager.GetActiveScene();
        var gm = Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(g => g.gameObject.scene == scene);
        if (gm == null || gm.Warning == null) { EditorUtility.DisplayDialog("경고 팝업 정리", "GameManager가 있는 Title 씬을 열고 실행하세요.", "확인"); return; }
        Undo.SetCurrentGroupName("경고 팝업 정리");
        int group = Undo.GetCurrentGroup();
        foreach (Transform popup in new[] { gm.Warning.transform, gm.error != null ? gm.error.transform : null })
        {
            if (popup == null) continue;
            SetImage(popup, new Color(1, 1, 1, 0.97f));
            LightTheme(popup);
            foreach (TMP_Text t in popup.GetComponentsInChildren<TMP_Text>(true))
                if (t.text.Contains("경고") || t.text.Contains("오류")) SetText(t, Red);   // 제목만 빨강
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[경고 팝업 정리] 끝. 씬을 저장하세요.");
    }

    // ── 밝은 테마 규칙 ──
    // 회색 패널과 1차 남색 패널 → 밝은 패널 (큰 것은 Light, 작은 것은 SubLight)
    // 회색 버튼 → 하늘색 버튼. 그림(전용 스프라이트를 쓴 흰 이미지)과 화면을 어둡게 까는 반투명 검정은 그대로
    // 글자 중 무채색만 배경 밝기에 맞춰 짙게/희게. 금색 LV, 빨간 경고처럼 색 있는 글자는 그대로
    static void LightTheme(Transform root)
    {
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (Skipped(img.transform, root)) continue;
            Color c = img.color;
            bool navy = OldNavy.Any(n => Near(c, n));
            if (!navy && (!IsGray(c) || c.r < 0.45f)) continue;   // 색 있는 것, 원래 어두운 패널(직접 만든 디자인)은 그대로
            if (!navy && c.r > 0.97f && img.sprite != null && !IsBuiltin(img.sprite)) continue;   // 그림
            if (c.r < 0.45f && c.a < 0.8f && Width(img) >= 1500f) { SetImage(img.transform, new Color(0, 0, 0, Mathf.Max(c.a, 0.6f))); continue; }   // 어둡게 깔기
            var sel = img.GetComponent<Selectable>();
            if (sel != null && sel.targetGraphic == img && !(sel is Slider) && !(sel is Toggle)) { SetImage(img.transform, Sky); continue; }
            Color to = Width(img) >= 600f ? Light : SubLight;
            SetImage(img.transform, new Color(to.r, to.g, to.b, c.a < 0.5f ? Mathf.Max(c.a, 0.85f) : 1f));
        }
        foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (Skipped(t.transform, root)) continue;
            float bg = Luma(BackgroundOf(t.transform));
            if (IsGray(t.color) || Near(t.color, OldTextLight)) SetText(t, bg > 0.55f ? TextDark : TextLight);
            // 색 있는 글자(노란 LV 등)가 밝은 배경 위에서 안 보이면 같은 색을 짙게
            else if (bg > 0.55f && Luma(t.color) > 0.6f) SetText(t, new Color(t.color.r * 0.6f, t.color.g * 0.6f, t.color.b * 0.6f));
        }
    }

    // 글자 뒤에 실제로 보이는 배경: 부모 쪽으로 올라가며 처음 만나는 불투명한 이미지. 없으면 메뉴 바탕(흰색)
    static Color BackgroundOf(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
        {
            var img = p.GetComponent<Image>();
            if (img == null || !img.enabled || img.color.a <= 0.5f) continue;
            var mask = p.GetComponent<Mask>();
            if (mask != null && !mask.showMaskGraphic) continue;
            return img.color;
        }
        return Color.white;
    }

    static void ListPanel(Transform t)
    {
        var img = t.GetComponent<Image>();
        if (img == null) return;
        Undo.RecordObject(img, "list");
        img.enabled = true;
        img.color = ListBg;
        var edge = t.GetComponent<Outline>();
        if (edge == null) edge = Undo.AddComponent<Outline>(t.gameObject);
        Undo.RecordObject(edge, "list");
        edge.effectColor = ListEdge;
        edge.effectDistance = new Vector2(3, -3);
    }

    static void Button(Transform t, Color bg, Color text)
    {
        SetImage(t, bg);
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true)) SetText(x, text);
    }

    static void HeaderBar(Transform panel, string oldTabPath, Scene scene, string title, Color color, float listTop, bool alignTop = false)
    {
        if (panel == null) return;
        Transform bar = panel.Find("ListHeader");
        if (bar == null) bar = FindInScene(scene, oldTabPath);
        if (bar == null) { Debug.LogWarning("제목 줄로 바꿀 탭이 없음: " + oldTabPath); return; }
        Undo.RecordObject(bar.gameObject, "header");
        bar.gameObject.SetActive(true);
        bar.gameObject.name = "ListHeader";
        if (bar.parent != panel) Undo.SetTransformParent(bar, panel, "header");
        var r = (RectTransform)bar;
        Undo.RecordObject(r, "header");
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(0, HeaderHeight);
        r.localScale = Vector3.one;
        bar.SetAsLastSibling();
        SetImage(bar, color);
        var text = bar.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            var tr = (RectTransform)text.transform;
            Undo.RecordObject(tr, "header"); Undo.RecordObject(text, "header");
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 0.5f);
            tr.offsetMin = new Vector2(40, 0); tr.offsetMax = new Vector2(-40, 0);
            text.text = title; text.fontSize = 46; text.color = Color.white;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }
        var scroll = panel.GetComponent<ScrollRect>();
        if (scroll == null) return;
        if (scroll.viewport != null) TopInset(scroll.viewport, HeaderHeight);
        if (scroll.verticalScrollbar != null) TopInset((RectTransform)scroll.verticalScrollbar.transform, HeaderHeight);
        // 카드가 줄 높이보다 커서 위로 삐져나오므로, 첫 줄을 그만큼 내려 줌 (제목 줄 밑에서 잘리지 않게)
        var layout = scroll.content != null ? scroll.content.GetComponent<VerticalLayoutGroup>() : null;
        if (layout != null)
        {
            Undo.RecordObject(layout, "header");
            layout.padding.top = Mathf.RoundToInt(listTop);
            // 가운데 정렬이면 위 여백이 절반만 먹어서 첫 줄이 제목 줄에 닿음 → 위쪽 정렬로
            if (alignTop && layout.childAlignment == TextAnchor.MiddleLeft) layout.childAlignment = TextAnchor.UpperLeft;
            if (alignTop && layout.childAlignment == TextAnchor.MiddleCenter) layout.childAlignment = TextAnchor.UpperCenter;
        }
        // 가운데 기준으로 놓인 목록은 보이는 영역이 줄면 위가 제목 줄 밑으로 들어감 → 위 기준으로
        if (alignTop && scroll.content != null)
        {
            var c = scroll.content;
            Undo.RecordObject(c, "header");
            c.anchorMin = new Vector2(0, 1); c.anchorMax = new Vector2(1, 1); c.pivot = new Vector2(c.pivot.x, 1);
            c.anchoredPosition = Vector2.zero;
        }
    }

    // 편성 화면의 상대 덱 칸: 도전 버튼 바로 위에 버튼 너비로 작게. 이름·점수 왼쪽, 덱 오른쪽
    static void OpponentStrip(Transform strip, RectTransform button)
    {
        var r = (RectTransform)strip;
        Undo.RecordObject(r, "opponent");
        r.anchorMin = r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0);
        r.sizeDelta = new Vector2(button.sizeDelta.x, 150);
        r.anchoredPosition = new Vector2(button.anchoredPosition.x, 5);
        void Place(string name, Vector2 pos, Vector2 size, float scale = 1f)
        {
            var c = strip.Find(name) as RectTransform;
            if (c == null) return;
            Undo.RecordObject(c, "opponent");
            c.anchorMin = c.anchorMax = c.pivot = new Vector2(0.5f, 0.5f);
            c.anchoredPosition = pos; c.sizeDelta = size; c.localScale = Vector3.one * scale;
        }
        float half = button.sizeDelta.x / 2f;
        Place("NameText", new Vector2(-half + 145, 30), new Vector2(260, 50));
        Place("ScoreText", new Vector2(-half + 145, -28), new Vector2(260, 44));
        Place("Deck", new Vector2(half - 160, 0), new Vector2(660, 130), 0.46f);
        var label = strip.Find("Label");
        if (label != null) { Undo.RecordObject(label.gameObject, "opponent"); label.gameObject.SetActive(false); }
        foreach (string n in new[] { "NameText", "ScoreText" })
        {
            var t = strip.Find(n)?.GetComponent<TMP_Text>();
            if (t == null) continue;
            OneLine(t, 20f);
            Undo.RecordObject(t, "opponent");
            t.fontSizeMax = n == "NameText" ? 34 : 30;
            t.alignment = TextAlignmentOptions.MidlineLeft;
        }
    }

    static void OneLine(TMP_Text t, float min)
    {
        Undo.RecordObject(t, "one line");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.fontSizeMax = Mathf.Max(t.fontSize, min);
        t.fontSizeMin = min;
        t.enableAutoSizing = true;
    }

    static void TopInset(RectTransform r, float inset)
    {
        Undo.RecordObject(r, "header");
        float baseTop = r.offsetMax.y <= -inset ? r.offsetMax.y + inset : r.offsetMax.y;   // 여러 번 실행해도 한 번만
        r.offsetMax = new Vector2(r.offsetMax.x, baseTop - inset);
    }

    // 캐릭터 목록 카드: 300x500에 늘어나던 초상화를 원래 비율(약 1.1:1)로, 아래에 이름 줄과 별, 왼쪽 위에 LV
    static void TidyCharacterCard(GameObject root)
    {
        var card = root.GetComponent<menu.CharacterListIconUI>();
        if (card == null || card.portrait == null) { Debug.LogWarning("카드 연결 없음"); return; }
        const float W = 230f, H = 210f, Bar = 84f;
        var face = card.portrait.rectTransform;
        face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0.5f);
        face.sizeDelta = new Vector2(W, H);
        face.anchoredPosition = new Vector2(0, Bar / 2f);
        var mask = face.GetComponent<Mask>();
        if (mask != null) Object.DestroyImmediate(mask, true);   // 초상화 밖에 있는 이름 줄이 잘리지 않게
        foreach (Transform c in face)
            if (c.name.StartsWith("NamePanel")) c.gameObject.SetActive(false);   // 기울어진 장식 띠
        var bar = face.Find("NameBar") as RectTransform;
        if (bar == null)
        {
            bar = new GameObject("NameBar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bar.SetParent(face, false);
            bar.SetSiblingIndex(0);
        }
        bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 1);
        bar.anchoredPosition = Vector2.zero; bar.sizeDelta = new Vector2(0, Bar);
        bar.GetComponent<Image>().color = Sky;
        if (card.NameText != null)
        {
            var r = card.NameText.rectTransform;
            r.localScale = Vector3.one;
            r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 1);
            r.anchoredPosition = new Vector2(0, -4); r.sizeDelta = new Vector2(-16, 44);
            card.NameText.alignment = TextAlignmentOptions.Center;
            card.NameText.enableAutoSizing = true; card.NameText.fontSizeMin = 20; card.NameText.fontSizeMax = 34;
            card.NameText.textWrappingMode = TextWrappingModes.NoWrap; card.NameText.overflowMode = TextOverflowModes.Ellipsis;
            card.NameText.color = Color.white;
        }
        if (card.GradeText != null)
        {
            card.GradeText.gameObject.SetActive(true);
            var r = card.GradeText.rectTransform;
            r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 1);
            r.anchoredPosition = new Vector2(0, -48); r.sizeDelta = new Vector2(-16, 30);
            card.GradeText.alignment = TextAlignmentOptions.Center;
            card.GradeText.enableAutoSizing = false; card.GradeText.fontSize = 26; card.GradeText.color = new Color(1f, 0.86f, 0.3f);
        }
        if (card.LVText != null)
        {
            var r = card.LVText.rectTransform;
            r.localScale = Vector3.one;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(10, -6); r.sizeDelta = new Vector2(150, 44);
            card.LVText.alignment = TextAlignmentOptions.TopLeft;
            card.LVText.enableAutoSizing = false; card.LVText.fontSize = 36; card.LVText.color = Color.white;
            card.LVText.outlineWidth = 0.2f; card.LVText.outlineColor = new Color32(0, 0, 0, 200);
        }
    }

    // ── 도우미 ──
    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) { Debug.LogWarning("프리팹 없음: " + path); return; }
        edit(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void SetImage(Transform t, Color c)
    {
        var img = t.GetComponent<Image>();
        if (img == null) return;
        Undo.RecordObject(img, "color");
        img.color = c;
    }
    static void SetText(TMP_Text t, Color c)
    {
        Undo.RecordObject(t, "color");
        t.color = new Color(c.r, c.g, c.b, t.color.a);
    }

    static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
    static bool IsGray(Color c) => Mathf.Abs(c.r - c.g) < 0.04f && Mathf.Abs(c.g - c.b) < 0.04f;
    static float Luma(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
    static float Width(Image img) => ((RectTransform)img.transform).rect.width;
    static bool IsBuiltin(Sprite s) => AssetDatabase.GetAssetPath(s).Contains("unity_builtin_extra");

    // PvP 로비(StageUIs/PVP)와 편성 화면의 상대 덱 칸은 이미 따로 꾸며 둠. 스테이지 고르기의 PVP 버튼은 제외 대상 아님
    static bool Skipped(Transform t, Transform root)
    {
        for (Transform p = t; p != null && p != root.parent; p = p.parent)
        {
            if (p.name == "PVP" && p.parent != null && p.parent.name != "StageSelect") return true;
            if (p.name == "Opponent" && p.parent != null && p.parent.name == "Characterselect") return true;
        }
        return false;
    }

    static Transform FindInScene(Scene scene, string path)
    {
        string[] parts = path.Split('/');
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;
            Transform t = root.transform;
            for (int i = 1; i < parts.Length && t != null; i++)
                t = t.Cast<Transform>().FirstOrDefault(c => c.name == parts[i]);
            if (t != null) return t;
        }
        return null;
    }
}
#endif
