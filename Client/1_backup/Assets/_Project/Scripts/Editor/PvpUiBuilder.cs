// PvP 로비·결과 UI를 만들고 연결까지 해 주는 도구. 2026-12-18 Claude 작성.
// 쓰는 법: 해당 씬을 연 뒤 Tools > PvP 메뉴를 한 번 실행 → 위치·색 조정 → 씬 저장. Ctrl+Z로 되돌릴 수 있음.
// 아직 없는 스크립트 때문에 컴파일이 깨지지 않게, 타입·필드·함수를 이름으로 찾는다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class PvpUiBuilder
{
    const string FontGuid = "ba5a56a972ad12447ab592feb22bed10";   // NotoSansKR-Bold SDF
    const string LobbyName = "Lobby";
    static readonly Color Panel = new Color(0.17f, 0.19f, 0.25f);
    static readonly Color MyPanel = new Color(0.15f, 0.27f, 0.48f);
    static readonly Color Slot = new Color(0f, 0f, 0f, 0.35f);
    static readonly Color Red = new Color(0.82f, 0.25f, 0.25f);
    static readonly Color Blue = new Color(0.2f, 0.45f, 0.85f);
    static readonly Color Gray = new Color(0.38f, 0.38f, 0.42f);
    static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    [MenuItem("Tools/PvP/1. 로비 UI 만들기 (MainMenu 씬)")]
    static void BuildLobby()
    {
        var missing = new List<string>();
        Type deckType = Need("PvpDeckView", missing, "Icons", "LVTexts");
        Type rowType = Need("PvpOpponentRow", missing, "NameText", "ScoreText", "Deck", "ChallengeButton");
        Type menuType = Need("PvpMenuUI", missing, "PVPUI", "ScoreText", "MyDeck", "Rows");
        if (menuType != null)
            foreach (string m in new[] { "SaveDefenseButton", "RefreshLobby" })
                if (Method(menuType, m) == null) missing.Add("PvpMenuUI." + m + "()  (public, 매개변수 없음)");
        if (Stop(missing)) return;

        var menu = FindInScene(menuType);
        if (menu == null) { Fail("열린 씬에 PvpMenuUI가 없습니다. MainMenu 씬을 열어 주세요."); return; }
        var panel = new SerializedObject(menu).FindProperty("PVPUI").objectReferenceValue as GameObject;
        if (panel == null) { Fail("PvpMenuUI의 PVPUI가 비어 있습니다."); return; }

        Transform old = panel.transform.Find(LobbyName);
        if (old != null && !EditorUtility.DisplayDialog("PvP UI", "이미 만든 Lobby가 있습니다. 지우고 새로 만들까요?\n(직접 바꾼 위치·색은 사라집니다)", "새로 만들기", "취소")) return;

        Undo.SetCurrentGroupName("PvP 로비 UI 만들기");
        int group = Undo.GetCurrentGroup();
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        foreach (string name in new[] { "Matching", "Defense", "Text (TMP)" })   // 예전 버튼·제목은 지우지 않고 꺼 둠
        {
            Transform t = panel.transform.Find(name);
            if (t == null) continue;
            Undo.RecordObject(t.gameObject, "hide");
            t.gameObject.SetActive(false);
        }

        // 화면 기준 1920x1080, (0,0)이 가운데. 부모 StageUIs가 오른쪽으로 15 밀려 있어서 맞춰 줌
        RectTransform root = Rect(LobbyName, panel.transform, -15, 0, 1920, 1080);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Lobby");
        Text("Title", root, 0, 455, 500, 130, "PVP", 110, Color.black, TextAlignmentOptions.Center);
        Text("ScoreLabel", root, 500, 455, 200, 80, "내 점수", 44, Color.black, TextAlignmentOptions.Right);
        TextMeshProUGUI score = Text("ScoreText", root, 700, 455, 180, 80, "1000", 60, Blue, TextAlignmentOptions.Left);

        RectTransform mine = Box("MyDefense", root, 0, 285, 1560, 170, MyPanel);
        Text("Label", mine, -570, 0, 360, 80, "내 방어 덱", 48, Color.white, TextAlignmentOptions.Left);
        Component myDeck = DeckView(deckType, mine);
        Button edit = MakeButton("EditButton", mine, 640, 0, 220, 100, "변경", Gray);

        var rows = new List<UnityEngine.Object>();
        for (int i = 0; i < 3; i++)
        {
            RectTransform row = Box("Opponent" + (i + 1), root, 0, 80 - 185 * i, 1560, 170, Panel);
            TextMeshProUGUI nameText = Text("NameText", row, -570, 30, 360, 60, "상대 이름", 40, Color.white, TextAlignmentOptions.Left);
            TextMeshProUGUI scoreText = Text("ScoreText", row, -570, -35, 360, 60, "1000", 40, Gold, TextAlignmentOptions.Left);
            nameText.enableAutoSizing = true; nameText.fontSizeMin = 20; nameText.fontSizeMax = 40;   // 긴 이름
            Component deck = DeckView(deckType, row);
            Button challenge = MakeButton("ChallengeButton", row, 640, 0, 220, 100, "도전", Red);
            Component comp = row.gameObject.AddComponent(rowType);
            Set(comp, "NameText", nameText); Set(comp, "ScoreText", scoreText);
            Set(comp, "Deck", deck); Set(comp, "ChallengeButton", challenge);
            rows.Add(comp);
        }
        Button refresh = MakeButton("RefreshButton", root, 640, -445, 280, 90, "새로고침", Gray);

        Set(menu, "ScoreText", score); Set(menu, "MyDeck", myDeck); SetArray(menu, "Rows", rows);
        Wire(edit, menu, "SaveDefenseButton");
        Wire(refresh, menu, "RefreshLobby");

        Done(group, root.gameObject, "로비 UI를 만들고 연결했습니다.\n예전 제목과 버튼 두 개는 꺼 두었습니다.\n\n보려면 PVP 패널을 잠깐 켜고, 저장 전에 다시 꺼 주세요.");
    }

    [MenuItem("Tools/PvP/2. 결과 점수 UI 만들기 (StageTest 씬)")]
    static void BuildResult()
    {
        var missing = new List<string>();
        Type type = Need("PvpResultUI", missing, "WinText", "StateText", "ScoreText");
        if (Stop(missing)) return;
        var ui = FindInScene(type);
        if (ui == null) { Fail("열린 씬에 PvpResultUI가 없습니다. StageTest 씬을 열어 주세요."); return; }
        var so = new SerializedObject(ui);
        var state = so.FindProperty("StateText").objectReferenceValue as TextMeshProUGUI;
        var win = so.FindProperty("WinText").objectReferenceValue as TextMeshProUGUI;
        if (state == null || win == null) { Fail("PvpResultUI의 WinText 또는 StateText가 비어 있습니다."); return; }

        Undo.SetCurrentGroupName("PvP 결과 UI 만들기");
        int group = Undo.GetCurrentGroup();

        var scaler = win.GetComponentInParent<CanvasScaler>(true);   // 화면 크기가 달라도 같은 비율로 보이게
        if (scaler != null)
        {
            Undo.RecordObject(scaler, "scaler");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        var score = so.FindProperty("ScoreText").objectReferenceValue as TextMeshProUGUI;
        if (score == null)
        {
            score = Text("ScoreText", win.transform.parent, 0, 30, 1200, 100, "1000 → 1020 (+20)", 70, Gold, TextAlignmentOptions.Center);
            Undo.RegisterCreatedObjectUndo(score.gameObject, "ScoreText");
            Set(ui, "ScoreText", score);
        }

        // 구석에 있던 상태 글자를 점수 아래 가운데로
        Undo.RecordObject(state.rectTransform, "state"); Undo.RecordObject(state, "state");
        Place(state.rectTransform, 0, -70, 1400, 80);
        state.fontSize = 48; state.alignment = TextAlignmentOptions.Center; state.textWrappingMode = TextWrappingModes.NoWrap;

        Done(group, score.gameObject, "결과 화면에 점수를 넣고, 상태 글자를 가운데로 옮겼습니다.");
    }

    [MenuItem("Tools/PvP/3. 편성 화면에 상대 덱 만들기 (MainMenu 씬)")]
    static void BuildOpponentStrip()
    {
        var missing = new List<string>();
        Type deckType = Need("PvpDeckView", missing, "Icons", "LVTexts");
        Type rowType = Need("PvpOpponentRow", missing, "NameText", "ScoreText", "Deck");
        Type selectType = Need("CharactersSelectUI", missing, "Opponent");
        if (Stop(missing)) return;
        var select = FindInScene(selectType);
        if (select == null) { Fail("열린 씬에 CharactersSelectUI가 없습니다. MainMenu 씬을 열어 주세요."); return; }
        if (new SerializedObject(select).FindProperty("Opponent").objectReferenceValue != null) { Fail("이미 상대 덱이 연결되어 있습니다."); return; }

        Undo.SetCurrentGroupName("편성 화면 상대 덱 만들기");
        int group = Undo.GetCurrentGroup();
        RectTransform row = Box("Opponent", select.transform, 0, -75, 1560, 170, Panel);   // 내 캐릭터 목록과 편성 칸 사이
        Undo.RegisterCreatedObjectUndo(row.gameObject, "Opponent");
        TextMeshProUGUI nameText = Text("NameText", row, -570, 30, 360, 60, "상대 이름", 40, Color.white, TextAlignmentOptions.Left);
        TextMeshProUGUI scoreText = Text("ScoreText", row, -570, -35, 360, 60, "1000", 40, Gold, TextAlignmentOptions.Left);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 20; nameText.fontSizeMax = 40;
        Text("Label", row, 600, 0, 300, 80, "상대 방어 덱", 44, Color.white, TextAlignmentOptions.Center);
        Component deck = DeckView(deckType, row);
        Component comp = row.gameObject.AddComponent(rowType);
        Set(comp, "NameText", nameText); Set(comp, "ScoreText", scoreText); Set(comp, "Deck", deck);
        Set(select, "Opponent", comp);
        row.gameObject.SetActive(false);   // 도전할 때만 코드가 켬

        Done(group, row.gameObject, "편성 화면에 상대 방어 덱 칸을 만들고 연결했습니다.\n도전할 때만 켜지도록 꺼 두었습니다.");
    }

    [MenuItem("Tools/PvP/4. 결과 화면 양쪽 정보 만들기 (StageTest 씬)")]
    static void BuildResultSides()
    {
        var missing = new List<string>();
        Type deckType = Need("PvpDeckView", missing, "Icons", "LVTexts");
        Type rowType = Need("PvpOpponentRow", missing, "NameText", "ScoreText", "Deck");
        Type type = Need("PvpResultUI", missing, "WinText", "Mine", "Opponent");
        if (Stop(missing)) return;
        var ui = FindInScene(type);
        if (ui == null) { Fail("열린 씬에 PvpResultUI가 없습니다. StageTest 씬을 열어 주세요."); return; }
        var so = new SerializedObject(ui);
        if (so.FindProperty("Mine").objectReferenceValue != null || so.FindProperty("Opponent").objectReferenceValue != null) { Fail("이미 양쪽 정보가 연결되어 있습니다."); return; }
        Transform parent = ((Component)so.FindProperty("WinText").objectReferenceValue).transform.parent;

        Undo.SetCurrentGroupName("결과 화면 양쪽 정보 만들기");
        int group = Undo.GetCurrentGroup();
        Component mine = ResultSide("Mine", "나", -650, MyPanel, parent, rowType, deckType);
        Component opponent = ResultSide("Opponent", "상대", 650, Panel, parent, rowType, deckType);
        Set(ui, "Mine", mine); Set(ui, "Opponent", opponent);
        Done(group, mine.gameObject, "결과 화면 왼쪽에 내 정보, 오른쪽에 상대 정보를 만들고 연결했습니다.");
    }
    static Component ResultSide(string name, string label, float x, Color color, Transform parent, Type rowType, Type deckType)
    {
        RectTransform box = Box(name, parent, x, 40, 560, 420, color);
        Undo.RegisterCreatedObjectUndo(box.gameObject, name);
        Text("Label", box, 0, 165, 500, 50, label, 36, Color.white, TextAlignmentOptions.Center);
        TextMeshProUGUI nameText = Text("NameText", box, 0, 100, 500, 70, "이름", 50, Color.white, TextAlignmentOptions.Center);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 20; nameText.fontSizeMax = 50;
        TextMeshProUGUI scoreText = Text("ScoreText", box, 0, 25, 500, 70, "1000", 54, Gold, TextAlignmentOptions.Center);
        Component deck = DeckView(deckType, box);
        var r = (RectTransform)deck.transform;
        Place(r, 0, -100, 660, 130);
        r.localScale = Vector3.one * 0.8f;
        Component comp = box.gameObject.AddComponent(rowType);
        Set(comp, "NameText", nameText); Set(comp, "ScoreText", scoreText); Set(comp, "Deck", deck);
        return comp;
    }

    // ---------------- 부품 ----------------
    static Component DeckView(Type type, Transform parent)
    {
        RectTransform root = Rect("Deck", parent, 50, 0, 660, 130);
        var icons = new List<UnityEngine.Object>(); var levels = new List<UnityEngine.Object>();
        for (int i = 0; i < 5; i++)
        {
            RectTransform slot = Box("Slot" + (i + 1), root, (i - 2) * 132, 0, 120, 120, Slot);
            RectTransform icon = Box("Icon", slot, 0, 0, 112, 112, Color.white);
            icon.GetComponent<Image>().preserveAspect = true;
            icons.Add(icon.GetComponent<Image>());
            TextMeshProUGUI lv = Text("LVText", slot, 0, 42, 108, 32, "LV1", 26, Color.yellow, TextAlignmentOptions.Left);
            levels.Add(lv);
        }
        Component view = root.gameObject.AddComponent(type);
        SetArray(view, "Icons", icons); SetArray(view, "LVTexts", levels);
        return view;
    }
    static Button MakeButton(string name, Transform parent, float x, float y, float w, float h, string label, Color color)
    {
        RectTransform r = Box(name, parent, x, y, w, h, color);
        r.GetComponent<Image>().raycastTarget = true;
        Text("Text", r, 0, 0, w, h, label, 46, Color.white, TextAlignmentOptions.Center);
        return r.gameObject.AddComponent<Button>();
    }
    static RectTransform Box(string name, Transform parent, float x, float y, float w, float h, Color color)
    {
        RectTransform r = Rect(name, parent, x, y, w, h);
        var image = r.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return r;
    }
    static TextMeshProUGUI Text(string name, Transform parent, float x, float y, float w, float h, string text, float size, Color color, TextAlignmentOptions align)
    {
        var t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
    static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        Place(r, x, y, w, h);
        return r;
    }
    static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }

    // ---------------- 이름으로 찾고 연결하기 ----------------
    static Type Need(string typeName, List<string> missing, params string[] fields)
    {
        Type type = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(
            t => string.Equals(t.Name, typeName, StringComparison.OrdinalIgnoreCase));   // Pvp, PvP 표기 차이는 무시
        if (type == null) { missing.Add(typeName + " 스크립트"); return null; }
        foreach (string f in fields)
            if (type.GetField(f, BindingFlags.Instance | BindingFlags.Public) == null)
                missing.Add(typeName + "." + f + "  (public 필드)");
        return type;
    }
    static MethodInfo Method(Type type, string name) =>
        type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
    static Component FindInScene(Type type) =>
        (Component)UnityEngine.Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
    static void SetArray(UnityEngine.Object target, string field, List<UnityEngine.Object> values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }
    static void Wire(Button button, Component target, string method) =>
        UnityEventTools.AddPersistentListener(button.onClick,
            (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), target, Method(target.GetType(), method)));

    static bool Stop(List<string> missing)
    {
        if (EditorApplication.isPlaying) { Fail("Play를 끄고 실행해 주세요."); return true; }
        if (missing.Count == 0) return false;
        Fail("코드에 아직 없는 것이 있어서 아무것도 만들지 않았습니다.\n\n- " + string.Join("\n- ", missing));
        return true;
    }
    static void Fail(string message) => EditorUtility.DisplayDialog("PvP UI", message, "확인");
    static void Done(int group, GameObject select, string message)
    {
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(select.scene);
        Selection.activeGameObject = select;
        EditorUtility.DisplayDialog("PvP UI", message, "확인");
    }
}
