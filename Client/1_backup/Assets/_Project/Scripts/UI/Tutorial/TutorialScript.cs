using System.Collections.Generic;
using System.Linq;
using menu;
using UnityEngine;
using UnityEngine.UI;
using static TutorialStep;

// 튜토리얼 순서. 단계를 추가·변경할 때는 이 목록만 고치면 됨.
// 흐름: 스테이지 0-0 출전 → 전투(자동 전투, 필살기) → 결과 → 상점 → 캐릭터 강화
public static class TutorialScript
{
    static Menu M => Menu.instance;
    static Stage S => Stage._stage;

    public static List<TutorialStep> Build() => new List<TutorialStep>
    {
        // ── 메인 → 스테이지 → 편성 ──
        Say("Unity Fighter에 오신 것을 환영합니다!\n첫 전투까지 함께 진행해 볼게요."),
        Tap("전투 버튼을 눌러 주세요.", () => Header("Battle"),
            () => M.StageUI.gameObject.activeInHierarchy),
        Tap("Main을 눌러 주세요.", () => M.StageUI.MainStageUI.StageButton,
            () => M.StageUI.MainStageSelectedUI.activeInHierarchy),
        Tap("첫 스테이지를 눌러 주세요.", FirstStageButton,
            () => M.StageUI.infoui.gameObject.activeInHierarchy),
        Say("여기서 등장하는 적, 보상, 목표와\n필요한 스태미나를 확인할 수 있어요.", () => M.StageUI.infoui),
        Tap("{버튼} 버튼을 눌러 주세요.", () => M.StageUI.infoui.StartButton,
            () => M.StageUI.CharacterSelectUI.activeInHierarchy),
        Tap("캐릭터를 눌러 편성에 넣어 주세요.", FirstFormationCard,
            () => Formation.SelectedPlayerUI[0].Data != null),
        Say("편성된 캐릭터를 다시 누르면 빠지고,\n카드를 길게 누르면 바로 강화 화면으로 갈 수 있어요."),
        Tap("{버튼} 버튼을 눌러 출전해요.", () => Formation.StartButton, () => M == null),

        // ── 전투 ──
        // 멈추고 설명(Say) → 전투를 보면서 잠깐씩 안내(Tip) → 직접 필살기 사용(Tap)
        Wait(() => S != null && S.PlayerCreated.Count > 0, delay: 1.5f),
        Say("전투는 자동으로 진행돼요.\n캐릭터가 알아서 적에게 다가가 싸워요.", pause: true),
        Say("왼쪽 위는 웨이브와 남은 시간이에요.\n시간 안에 모든 웨이브를 쓰러뜨리면 승리해요.",
            () => Object.FindAnyObjectByType<LeftTimeText>(), pause: true),
        Say("아래는 편성한 캐릭터예요.\n체력과 필살기 게이지가 여기 표시돼요.", FirstBattleIcon, pause: true),
        Tip("캐릭터는 공격하고 맞을수록\n필살기 게이지가 차요.", 4f, FirstBattleIcon),
        Tip("머리 위 막대는 체력, 튀어나오는 숫자는 피해량이에요.\n아군은 청록, 적은 주황이에요.", 4.5f),
        Tap("필살기 게이지가 가득 찼어요!\n캐릭터 버튼을 눌러 필살기를 써 보세요.", UltimateButton,
            () => S.PlayerCreated.Any(p => p.LB_gauge < p.LB_gauge_max), pause: true)
            .OnEnter(() => S.allPlayerSpFull()),
        Tip("필살기는 강하고 넓게 공격해요.\n게이지가 다시 차면 버튼이 밝아져요.", 4f, FirstBattleIcon),
        Wait(() => S.current_round_number >= 2 || Ended()),
        Tip("다음 웨이브가 몰려와요!\n남은 시간을 보면서 끝까지 버텨 보세요.", 3.5f, () => Object.FindAnyObjectByType<LeftTimeText>())
            .When(() => !Ended()),
        Say("오른쪽 위 버튼으로 전투를 잠시 멈추거나\n처음부터 다시 할 수 있어요.", PauseButton, pause: true)
            .When(() => !Ended()),
        Wait(Ended),
        Say("클리어하면 경험치와 아이템, 골드를 얻어요.", () => S.WinCanvas)
            .When(Won),
        Tap("{버튼} 버튼을 눌러 주세요.", ExitButton, () => S == null)
            .When(Won),

        // ── 상점: 받은 골드로 경험치 아이템 구매 ──
        Wait(() => M != null, delay: 0.5f),
        Tap("뒤로 가기를 눌러 메인으로 돌아가 주세요.", () => M.BackButton, AtMain),
        Tap("상점 버튼을 눌러 주세요.", () => Header("shop"),
            () => M.ShopUI.gameObject.activeInHierarchy),
        Say("전투에서 얻은 골드로\n캐릭터 강화 아이템을 살 수 있어요.", () => M.ShopUI.MoneyUI),
        Tap("사고 싶은 상품을 눌러 주세요.", FirstShopItem,
            () => M.ShopUI.ItemPurchaseUI.gameObject.activeInHierarchy)
            .When(CanBuy).After(0.3f),
        Tap("{버튼} 버튼을 눌러 구매해 주세요.", () => M.ShopUI.ItemPurchaseUI.PurchaseButton,
            () => Money() < moneyBefore)
            .OnEnter(() => moneyBefore = Money())
            .When(() => M.ShopUI.ItemPurchaseUI.gameObject.activeInHierarchy),
        Tap("뒤로 가기를 눌러 주세요.", () => M.BackButton, AtMain),

        // ── 캐릭터 강화: 산 아이템 사용 ──
        Tap("캐릭터 버튼을 눌러 주세요.", () => Header("Character"),
            () => M.CharacterUI.gameObject.activeInHierarchy),
        Tap("캐릭터를 눌러 주세요.", FirstCharacterCard,
            () => M.CharacterUI.CharacterUpgrade.activeInHierarchy),
        Say("능력치와 스킬을 확인하고\n레벨, 스킬, 등급을 강화할 수 있어요.", () => M.CharacterUI.CharacterUpgrade.transform),
        Tap("레벨 버튼을 눌러 주세요.", () => Upgrade.LVUpgradeButton,
            () => Upgrade.LVUpgradeUI.gameObject.activeInHierarchy),
        Tap("상점에서 산 아이템 개수를 1개 올려 주세요.", () => OwnedExpItem()?.PlusButton,
            () => OwnedExpItem() == null || OwnedExpItem().count > 0)
            .When(() => OwnedExpItem() != null).After(0.4f),
        Tap("{버튼} 버튼을 눌러 레벨을 올려 주세요.", () => Upgrade.LVUpgradeUI.UpgButton,
            () => ExpItemTotal() < itemsBefore)
            .OnEnter(() => itemsBefore = ExpItemTotal())
            .When(() => OwnedExpItem() != null),
        Tap("{버튼} 버튼을 눌러 창을 닫아 주세요.", () => Upgrade.LVUpgradeUI.BackButton,
            () => !Upgrade.LVUpgradeUI.gameObject.activeInHierarchy),
        Tap("뒤로 가기를 눌러 메인으로 돌아가 주세요.", () => M.BackButton, AtMain),

        Say("튜토리얼은 여기까지예요.\n더 어려운 스테이지에 도전해 보세요!"),
    };

    // PvP 로비 소개. 하나하나 누르게 하지 않고 "무엇이고 어떻게 하는지"만 짚어 줌
    public static List<TutorialStep> BuildPvp() => new List<TutorialStep>
    {
        Wait(() => Lobby != null && Lobby.gameObject.activeInHierarchy, delay: 0.3f),
        Say("PvP는 다른 플레이어의 방어 덱과 겨루는 모드예요.\n전투는 스테이지처럼 자동으로 진행돼요."),
        Say("내 점수예요.\n이기면 점수가 오르고, 지면 조금 내려가요.", () => Lobby.ScoreText),
        Say("내 방어 덱이에요. 다른 플레이어가 나에게 도전하면\n이 덱이 대신 싸워요. 언제든 바꿀 수 있어요.", () => Lobby.MyDeck),
        Say("점수가 비슷한 상대들이에요.\n상대 덱을 보고 그에 맞게 공격 덱을 짜서 도전하면 돼요.", () => Lobby.Rows[0].transform.parent),
        Say("{버튼} 버튼으로 다른 상대를 찾을 수 있어요.", () => PersistentButton(Lobby, nameof(PvpMenuUI.RefreshLobby)))
            .When(() => PersistentButton(Lobby, nameof(PvpMenuUI.RefreshLobby)) != null),
    };

    static PvpMenuUI Lobby => M != null ? M.GetComponentInChildren<PvpMenuUI>(true) ?? Object.FindAnyObjectByType<PvpMenuUI>(FindObjectsInactive.Include) : null;

    // 인스펙터에서 methodName을 부르도록 연결된 버튼
    static Button PersistentButton(Component root, string methodName) =>
        root.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(b => Enumerable.Range(0, b.onClick.GetPersistentEventCount())
                .Any(i => b.onClick.GetPersistentMethodName(i) == methodName));

    // ── 대상 찾기 ──
    static CharactersSelectUI Formation => M.StageUI.CharacterSelectUI.GetComponent<CharactersSelectUI>();
    static CharacterUpgradeUI Upgrade => M.CharacterUI.CharacterUpgrade.GetComponent<CharacterUpgradeUI>();

    static bool AtMain() => M.MainCanvas.activeInHierarchy;
    static bool Ended() => S == null || S.WinCanvas.transform.parent.gameObject.activeInHierarchy || S.LoseCanvas.activeInHierarchy;

    // 구매·강화 전 값을 기억해 두고, 줄어들면 "했다"로 봄
    static int moneyBefore, itemsBefore;
    static int Money() => GameManager.instance.Account.GetMoney().Amount;
    static bool CanBuy() => FirstShopItem() != null;

    // 캐릭터가 들어 있는 칸만 (빈 칸은 아이콘 버튼이 꺼져 있음)
    static Component FirstBattleIcon() => S.icon_ui_list.FirstOrDefault(i => i != null && i.iconUI != null && i.iconUI.btn.gameObject.activeInHierarchy);
    static Component PauseButton() => Object.FindAnyObjectByType<Pause_UI>().PauseButton;

    // 지금 골드로 살 수 있는 첫 상품
    static Component FirstShopItem() =>
        M.ShopUI.GetComponentsInChildren<ShopItemIconUI>()
            .FirstOrDefault(i => i.item != null && i.item.Amount > 0 && ItemId.Canonicalize(i.item.Needitemid) == ItemId.Money && i.item.price <= Money());

    static ExpItemPanel OwnedExpItem() =>
        Upgrade.LVUpgradeUI.ExpItems.FirstOrDefault(p => p != null && p.gameObject.activeInHierarchy && p.MaxCount > 0);
    static int ExpItemTotal() => Upgrade.LVUpgradeUI.ExpItems.Where(p => p != null).Sum(p => p.MaxCount);
    static bool Won() => S != null && S.WinCanvas.transform.parent.gameObject.activeInHierarchy;

    // 메인 화면 오른쪽 버튼 (Battle, shop, Character, Inventory)
    static Component Header(string name) =>
        M.MainCanvas.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(b => b.name == name && b.transform.parent.name == "rightHeader");

    // 목록 칸은 데이터를 받은 뒤에 생기므로 매번 찾음
    static Component FirstStageButton() =>
        M.StageUI.MainStageSelectedUI.GetComponentsInChildren<StageSelectButton>()
            .Select(b => b.Button).FirstOrDefault(b => b != null && b.interactable);

    static Component FirstFormationCard() =>
        Formation.GetComponentsInChildren<CharacterSelectIconUI>()
            .FirstOrDefault(c => c.btn != null && c.btn.interactable);

    static Component FirstCharacterCard() =>
        M.CharacterUI.GetComponentsInChildren<CharacterListIconUI>()
            .FirstOrDefault(c => c.btn != null && c.btn.interactable);

    static Component UltimateButton() =>
        Object.FindObjectsByType<CharacterGameIconUI>(FindObjectsSortMode.None)
            .Where(i => i.btn.interactable).OrderBy(i => i.transform.position.x).FirstOrDefault();

    // 결과 화면에서 BackStage를 부르는 버튼
    static Component ExitButton() => PersistentButton(S.WinCanvas.transform.parent, nameof(Stage.BackStage));
}
