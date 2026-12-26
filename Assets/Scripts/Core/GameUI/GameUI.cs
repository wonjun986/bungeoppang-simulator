using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 게임 화면 UI. Play를 누르면 Canvas를 코드로 만들고 다른 시스템의 getter·이벤트만 읽어서 표시함.
    /// - 영업 중 HUD (HudView): 날짜, 남은 시간, 오늘 매출/목표, 손에 든 도구, 조작법, 가운데 알림, 매출 +금액
    /// - 화면 (ScreenView): 타이틀 → 하루 결과 + 업그레이드 카드 → 엔딩(클리어 = 신문 → 성적 / 폐업), 일시정지(Esc)
    /// - 3D 위치 표시 (WorldMarkersView): 손님 주문 말풍선·인내심, 가판대 위 돈 금액
    /// - 틀 위 굽기 타이머 (BakeTimerView): 뒤집기·꺼내기까지 남은 초
    /// - 조준 안내 (AimHintView): 조준점 아래 "지금 누르면 무엇이 되는지"
    /// - 조수 말풍선 (HelperBubbleView)
    /// - 집 (HomeView): 집에 가는 길·집 안 안내, 문·이불 위치 표시, 화면 어두워짐
    /// - 집 꾸미기 (HomeShopView): 저금, 물건 이름·값
    /// - 포장마차 강화 창 (WorkshopView): 부분별 단계·효과·값
    /// - 손님 후기 창 (ReviewView): 방의 휴대폰을 누르면 열림
    /// - 오늘의 도전 칸 (ChallengeView), 피버 타임 (FeverView)
    /// - 틀 디버그 표시 (MoldDebugView): F3으로 켜고 끔. 틀 상태·반죽량·굽기 수치
    /// 원준 요청으로 Claude가 Core에 만듦 (원래 Codex UI 담당). 씬에 하나 (GameSceneBuilder가 GameUI에 배치).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] private GameUISettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private MoneyBox moneyBox;
        [SerializeField] private InteractionController input;
        [SerializeField] private FirstPersonCamera look;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyDropper moneyDropper;
        [Tooltip("붕어빵 굽기 판정 (꺼낸 붕어빵 조준 안내에 덜 익음·딱 좋음 표시)")]
        [SerializeField] private MoldSettings moldSettings;
        [Tooltip("버튼 소리 (없어도 됨)")]
        [SerializeField] private SoundPlayer sound;
        [Tooltip("일시정지 (없으면 일시정지 화면 없음)")]
        [SerializeField] private GamePause pause;
        [Tooltip("러시 타임 (알림·시계 아래 표시, 없어도 됨)")]
        [SerializeField] private RushHour rush;
        [Tooltip("뒤집기 콤보 (틀 위 글자·왼쪽 아래 콤보 수, 없어도 됨)")]
        [SerializeField] private FlipCombo combo;
        [Tooltip("날씨 (눈 오는 날 알림·왼쪽 위 표시·결과 화면 예보, 없어도 됨)")]
        [SerializeField] private Weather weather;
        [Tooltip("새 메뉴 (출시 알림·결과 화면 예고, 없어도 됨)")]
        [SerializeField] private NewMenu newMenu;
        [Tooltip("발표자 단축키 (쓰면 가운데 알림, 없어도 됨)")]
        [SerializeField] private PresenterKeys presenter;
        [Tooltip("평판 (왼쪽 위 별·결과 화면·엔딩 별점, 없어도 됨)")]
        [SerializeField] private Reputation reputation;
        [Tooltip("집에 갔다 오기 (안내·문 위치 표시·화면 어두워짐, 없어도 됨)")]
        [SerializeField] private HomeTrip home;
        [Tooltip("길고양이 (말풍선·먹었을 때 글자, 없어도 됨)")]
        [SerializeField] private StreetCat cat;
        [Tooltip("집에 데려온 고양이 (말풍선·친해지기, 없어도 됨)")]
        [SerializeField] private CatFriend friend;
        [Tooltip("집 꾸미기 (저금·값 표시, 없어도 됨)")]
        [SerializeField] private HomeShop shop;
        [Tooltip("방에서 포장마차 강화 (강화 창, 없어도 됨)")]
        [SerializeField] private StallWorkshop workshop;
        [Tooltip("손님 후기를 읽는 휴대폰 (후기 창, 없어도 됨)")]
        [SerializeField] private ReviewPhone phone;
        [SerializeField] private BreadBoard breadBoard;
        [Tooltip("단골손님 (하는 말, ♥)")]
        [SerializeField] private Regulars regulars;
        [Tooltip("신문 엔딩 (없으면 클리어했을 때 바로 성적)")]
        [SerializeField] private NewsReporter news;
        [Tooltip("자동 기계 (틀 위 \"속 넣기\"·\"자동\" 표시, 없어도 됨)")]
        [SerializeField] private AutoMachine machine;
        [Tooltip("조수 (말풍선, 없어도 됨)")]
        [SerializeField] private StallHelper helper;
        [SerializeField] private HelperAdvice helperAdvice;
        [Tooltip("오늘의 도전 (왼쪽 아래 칸·알림·결과 화면, 없어도 됨)")]
        [SerializeField] private DailyChallenge challenge;
        [Tooltip("피버 타임 (화면 가장자리 금빛·남은 시간, 없어도 됨)")]
        [SerializeField] private FeverTime fever;
        [Tooltip("계속 장사 모드의 자릿세와 빚 (오른쪽 위 칸·결과 화면, 없어도 됨)")]
        [SerializeField] private StallRent rent;
        [Tooltip("계속 장사 모드 저장 (타이틀 이어서 하기·일시정지 안내, 없어도 됨)")]
        [SerializeField] private GameSave save;

        private HudView hud;
        private ScreenView screens;
        private BakeTimerView bakeTimers;
        private CatMarkerView catMarker;
        private HelperBubbleView helperBubble;
        private bool catIntroShown; // 처음 왔을 때만 가운데 알림
        private bool regularIntroShown; // 단골 안내는 처음 한 번만
        private WorldMarkersView markers;
        private AimHintView aimHint;
        private RegularTalkView regularTalk;
        private MoldDebugView moldDebug;
        private HomeView homeView;
        private HomeShopView shopView;
        private WorkshopView workshopView;
        private BreadBookView breadBookView;
        private ReviewView reviewView;
        private MachineLabelView machineLabel;
        private ChallengeView challengeView;
        private FeverView feverView;

        /// <summary>작은 표시끼리 안 겹치게 자리를 정함 (매 프레임 Update에서 처음부터)</summary>
        internal LabelLayout Labels { get; } = new LabelLayout();
        private Camera cam;
        private Mold[] molds;

        public GameUISettings Settings => settings;
        public DayManager DayManager => dayManager;
        public UpgradeManager UpgradeManager => upgradeManager;
        public InteractionController Input => input;
        public FirstPersonCamera Look => look;
        public MoldSettings MoldSettings => moldSettings;
        public GamePause Pause => pause;
        public PresenterKeys Presenter => presenter;
        public RushHour Rush => rush;
        public FlipCombo Combo => combo;
        public Weather Weather => weather;
        public NewMenu NewMenu => newMenu;
        public Reputation Reputation => reputation;
        public HomeTrip Home => home;
        public StreetCat Cat => cat;
        public CatFriend CatFriend => friend;
        public HomeShop Shop => shop;
        public StallWorkshop Workshop => workshop;
        public AutoMachine Machine => machine;
        public ReviewPhone Phone => phone;
        public BreadBoard BreadBoard => breadBoard;
        public NewsReporter News => news;
        public Regulars Regulars => regulars;
        /// <summary>포장마차 강화 창이 열려 있음</summary>
        public bool WorkshopOpen => workshop != null && workshop.IsOpen;
        /// <summary>방에서 연 창(강화, 후기)이 있음 (집 안내·이름표는 숨김)</summary>
        public bool RoomWindowOpen => WorkshopOpen || (phone != null && phone.IsOpen) || (breadBoard != null && breadBoard.IsOpen);
        public StallHelper Helper => helper;
        public HelperAdvice HelperAdvice => helperAdvice;
        public DailyChallenge Challenge => challenge;
        public FeverTime Fever => fever;
        public StallRent Rent => rent;
        public GameSave Save => save;
        /// <summary>틀 디버그 표시가 켜져 있음 (F3)</summary>
        public bool MoldDebugShown => moldDebug != null && moldDebug.Shown;
        public Camera Camera => cam != null ? cam : (cam = look != null ? look.GetComponent<Camera>() : Camera.main);
        /// <summary>UI를 그리는 Canvas (다른 UI를 같은 Canvas에 붙이고 싶을 때)</summary>
        public Canvas Canvas { get; private set; }

        private void Awake()
        {
            if (settings == null || dayManager == null || upgradeManager == null || moneyBox == null || input == null)
            {
                Debug.LogError($"[GameUI] {name}: 설정·DayManager·UpgradeManager·MoneyBox·입력 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }

            molds = FindObjectsByType<Mold>(FindObjectsInactive.Exclude);
            UIKit.UseFont(settings.font, settings.fontIsHeavy, settings.fontLineSpacing);
            UIIcons.WarmUp();
            Canvas = BuildCanvas();
            EnsureEventSystem();
            var root = (RectTransform)Canvas.transform;
            // 그리는 순서 = 만드는 순서: 3D 위치 표시가 맨 아래, 화면(타이틀·결과)이 맨 위
            bakeTimers = new BakeTimerView(this, root);
            machineLabel = new MachineLabelView(this, root);
            catMarker = new CatMarkerView(this, root);
            var otherBubbles = new List<RectTransform> { catMarker.Bubble }; // 손님 말풍선이 피할 것
            markers = new WorldMarkersView(this, root, otherBubbles);
            helperBubble = new HelperBubbleView(this, root);
            otherBubbles.Add(helperBubble.Bubble);
            aimHint = new AimHintView(this, root);
            regularTalk = new RegularTalkView(this, root);
            hud = new HudView(this, root);
            challengeView = new ChallengeView(this, root);
            feverView = new FeverView(this, root);
            moldDebug = new MoldDebugView(this, root);
            moldDebug.SetShown(settings.allowMoldDebug && settings.moldDebugOnAtStart);
            shopView = new HomeShopView(this, root);
            workshopView = new WorkshopView(this, root);
            reviewView = new ReviewView(this, root);
            breadBookView = new BreadBookView(this, root);
            screens = new ScreenView(this, root);
            homeView = new HomeView(this, root); // 화면 어두워짐이 맨 위
            shopView.Avoid(homeView.Marker);
        }

        private void OnEnable()
        {
            if (hud == null) return;
            dayManager.DayStarted += OnDayStarted;
            dayManager.ClosingStarted += OnClosingStarted;
            dayManager.DayEnded += OnDayEnded;
            upgradeManager.OffersReady += OnOffersReady;
            moneyBox.Deposited += OnDeposited;
            if (spawner != null) spawner.CustomerArrived += markers.AddCustomer;
            if (moneyDropper != null) moneyDropper.MoneyDropped += markers.AddMoney;
            if (presenter != null) presenter.Used += OnPresenterUsed;
            if (input.ChangeMaker != null) input.ChangeMaker.Finished += OnChangeFinished;
            if (rush != null) rush.RushStarted += OnRushStarted;
            if (combo != null)
            {
                combo.PerfectFlip += OnPerfectFlip;
                combo.Broken += OnComboBroken;
            }
            if (reputation != null) reputation.Changed += OnReputationChanged;
            if (save != null) save.Loaded += OnLoaded;
            if (fever != null) fever.FeverStarted += OnFeverStarted;
            if (challenge != null)
            {
                challenge.ProgressChanged += challengeView.OnProgress;
                challenge.StarEarned += OnChallengeStar;
            }
            foreach (Mold m in molds) m.TakenOut += OnTakenOut;
            if (cat != null)
            {
                cat.Arrived += OnCatArrived;
                cat.Left += OnCatLeft;
            }
            if (friend != null) friend.Fed += OnCatFed;
            if (shop != null)
            {
                shop.Bought += OnBought;
                shop.NotEnough += shopView.OnNotEnough;
            }
            if (workshop != null)
            {
                workshop.OpenChanged += workshopView.OnOpenChanged;
                workshop.Upgraded += OnStallUpgraded;
                workshop.NotEnough += workshopView.OnNotEnough;
            }
            if (phone != null) phone.OpenChanged += reviewView.OnOpenChanged;
            if (breadBoard != null)
            {
                breadBoard.OpenChanged += breadBookView.OnOpenChanged;
                breadBoard.Book.Added += breadBookView.OnAdded;
            }
            if (regulars != null)
            {
                regulars.Came += OnRegularCame;
                regulars.Talked += regularTalk.Say;
                regulars.GiftGiven += OnGiftGiven;
            }
        }

        private void OnDisable()
        {
            if (hud == null) return;
            dayManager.DayStarted -= OnDayStarted;
            dayManager.ClosingStarted -= OnClosingStarted;
            dayManager.DayEnded -= OnDayEnded;
            upgradeManager.OffersReady -= OnOffersReady;
            moneyBox.Deposited -= OnDeposited;
            if (spawner != null) spawner.CustomerArrived -= markers.AddCustomer;
            if (moneyDropper != null) moneyDropper.MoneyDropped -= markers.AddMoney;
            if (presenter != null) presenter.Used -= OnPresenterUsed;
            if (input.ChangeMaker != null) input.ChangeMaker.Finished -= OnChangeFinished;
            if (rush != null) rush.RushStarted -= OnRushStarted;
            if (combo != null)
            {
                combo.PerfectFlip -= OnPerfectFlip;
                combo.Broken -= OnComboBroken;
            }
            if (reputation != null) reputation.Changed -= OnReputationChanged;
            if (save != null) save.Loaded -= OnLoaded;
            if (fever != null) fever.FeverStarted -= OnFeverStarted;
            if (challenge != null)
            {
                challenge.ProgressChanged -= challengeView.OnProgress;
                challenge.StarEarned -= OnChallengeStar;
            }
            foreach (Mold m in molds)
            {
                if (m != null) m.TakenOut -= OnTakenOut;
            }
            if (cat != null)
            {
                cat.Arrived -= OnCatArrived;
                cat.Left -= OnCatLeft;
            }
            if (friend != null) friend.Fed -= OnCatFed;
            if (shop != null)
            {
                shop.Bought -= OnBought;
                shop.NotEnough -= shopView.OnNotEnough;
            }
            if (workshop != null)
            {
                workshop.OpenChanged -= workshopView.OnOpenChanged;
                workshop.Upgraded -= OnStallUpgraded;
                workshop.NotEnough -= workshopView.OnNotEnough;
            }
            if (phone != null) phone.OpenChanged -= reviewView.OnOpenChanged;
            if (breadBoard != null)
            {
                breadBoard.OpenChanged -= breadBookView.OnOpenChanged;
                breadBoard.Book.Added -= breadBookView.OnAdded;
            }
            if (regulars != null)
            {
                regulars.Came -= OnRegularCame;
                regulars.Talked -= regularTalk.Say;
                regulars.GiftGiven -= OnGiftGiven;
            }
        }

        private void Update()
        {
            bool inDay = dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing;
            Labels.Begin();
            bakeTimers.Tick(inDay);
            machineLabel.Tick(inDay);
            catMarker.Tick(inDay);
            helperBubble.Tick(inDay || dayManager.Phase == GamePhase.GoingHome);
            markers.Tick(inDay); // 고양이·조수 말풍선이 자리를 잡은 다음
            regularTalk.Tick(inDay);
            aimHint.Tick(inDay || (home != null && home.IsWalking));
            markers.TickFloaters(inDay); // 다른 표시가 다 자리를 잡은 다음
            challengeView.Tick(inDay);
            feverView.Tick(inDay);
            hud.Tick(Time.unscaledDeltaTime); // 알림·+금액은 일시정지 중에도 사라지게 (게임 시간과 상관없음)
            if (settings.allowMoldDebug && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) moldDebug.Toggle();
            moldDebug.Tick();
            shopView.Tick(Time.unscaledDeltaTime);
            workshopView.Tick();
            reviewView.Tick();
            breadBookView.Tick(inDay);
            screens.Tick();
            homeView.Tick();
        }

        /// <summary>틀 디버그 표시 켜고 끄기 (F3과 같음)</summary>
        public void SetMoldDebug(bool shown)
        {
            if (moldDebug != null) moldDebug.SetShown(shown);
        }

        /// <summary>버튼 소리를 내고 동작 실행 (화면 버튼이 씀)</summary>
        internal void Click(Action action)
        {
            if (sound != null) sound.PlayUiClick();
            action?.Invoke();
        }

        // 이어서 하기: 이미 본 첫 안내는 다시 안 나오게
        private void OnLoaded(SaveData d)
        {
            regularIntroShown = true;
            catIntroShown = d.catVisits > 0;
        }

        private void OnDayStarted(int day, int target)
        {
            // 둘째 줄: 그날 특별한 것 (새 메뉴, 눈), 마지막 줄: 오늘의 도전
            var notes = new System.Collections.Generic.List<string>();
            bool launch = newMenu != null && newMenu.IsLaunchDay(day);
            bool snow = weather != null && weather.IsSnowDay(day);
            if (launch) notes.Add($"새 메뉴 고구마 붕어빵 출시! {UIKit.Won(SweetPotatoPrice())}");
            if (snow) notes.Add(launch ? "눈이 와요" : "눈이 와요 · 보온통 밖 붕어빵이 빨리 식어요");
            string title = $"{day}일차 장사 시작!{(dayManager.IsEndless ? "" : $"  목표 {UIKit.Won(target)}")}";
            if (rent != null && rent.Enabled && rent.IsRentDay(day)) title += $"\n<size=30>오늘은 자릿세 {UIKit.Won(rent.RentFor(day))}을 내는 날이에요</size>";
            Color color = launch ? settings.sweetPotatoColor : snow ? settings.snow : settings.accent;
            if (notes.Count > 0) title += $"\n<size=30>{string.Join(" · ", notes)}</size>";
            if (challenge != null && challenge.Today != null) title += $"\n<size=30>오늘의 도전: {challenge.TaskText(1)}</size>";
            hud.ShowBanner(title, color);
        }

        private void OnFeverStarted() =>
            hud.ShowBanner($"피버 타임!\n<size=30>{Mathf.RoundToInt(fever.Seconds)}초 동안 딱 좋게 꺼내면 모두 황금 붕어빵이에요</size>", settings.golden, settings.shortBannerSeconds);

        private void OnChallengeStar(DailyChallenge c, int star, int reward)
        {
            if (sound != null && sound.Settings != null) sound.Play(sound.Settings.challengeStar);
            string head = c.IsDone ? "오늘의 도전 모두 성공!" : "오늘의 도전 성공!";
            string next = c.IsDone ? "" : $"  ·  다음은 {c.NextGoal}";
            string gift = reward > 0 ? $"저금 +{UIKit.Won(reward)}" : "평판이 올랐어요";
            hud.ShowBanner($"{head} {ChallengeView.Stars(star, c.StarCount, settings.golden)}\n<size=30>{c.TaskText(star)}  ·  {gift}{next}</size>", settings.good, settings.shortBannerSeconds);
        }

        private void OnChangeFinished(Money money, int due, int given)
        {
            Vector3 at = money.transform.position + Vector3.up * 0.5f;
            if (given == due)
                markers.AddFloater(at, $"딱 맞게 거슬러 줬어요!\n<size=26>팁 +{UIKit.Won(input.ChangeMaker.ExactTip)}</size>", settings.good, 30);
            else
                markers.AddFloater(at, $"{UIKit.Won(given - due)} 더 줬어요…", settings.bad, 30);
        }

        /// <summary>딱 좋게 구운 고구마 붕어빵 한 개 값</summary>
        internal int SweetPotatoPrice()
        {
            CustomerSettings cs = spawner != null ? spawner.Settings : null;
            return cs != null ? cs.Round(cs.basePrice * cs.perfectMultiplier * cs.sweetPotatoPriceScale * GameModifiers.StallPrice) : 0;
        }

        private void OnClosingStarted(int day) =>
            hud.ShowBanner("영업 끝! 남은 손님만 받고 돈을 챙기세요", settings.bad);

        private void OnDayEnded(DayResult r) => screens.OnDayEnded(r);
        private void OnOffersReady(System.Collections.Generic.IReadOnlyList<UpgradeOption> offers) => screens.MarkDirty();
        private void OnDeposited(MoneyBox box, int amount, int total) => hud.OnDeposited(amount, total);
        private void OnPresenterUsed(string message) => hud.ShowBanner(message, settings.accent);
        private void OnReputationChanged(float delta, ReputationReason reason) => hud.OnReputationChanged(delta);
        private void OnPerfectFlip(Mold m, int count, int bonus)
        {
            string text = count >= 2 ? $"딱! 콤보 ×{count}" : "딱 좋아요!";
            if (bonus > 0) text += $"\n<size=26>+{UIKit.Won(bonus)}</size>";
            markers.AddFloater(m.transform.position + Vector3.up * 0.35f, text, count >= 2 ? settings.accent : settings.good);
        }

        private void OnBought(HomeDecor item, int price)
        {
            if (sound != null && sound.Settings != null) sound.Play(sound.Settings.moneyCollect);
            shopView.OnBought(item, price);
        }

        private void OnStallUpgraded(StallPart part, int level, int price)
        {
            if (sound != null && sound.Settings != null) sound.Play(sound.Settings.moneyCollect);
            workshopView.OnUpgraded(part, level, price);
        }

        private void OnCatArrived(StreetCat c)
        {
            if (catIntroShown) return;
            catIntroShown = true;
            hud.ShowBanner("길고양이가 왔어요!\n<size=30>식거나 탄 붕어빵을 주면 평판이 오르고 친해져요</size>", settings.accent);
        }

        private void OnRegularCame(RegularState r)
        {
            if (regularIntroShown) return;
            regularIntroShown = true;
            hud.ShowBanner($"단골손님이 왔어요!\n<size=30>날마다 와요. 잘해 주면 ♥가 모이고 {(dayManager.IsEndless ? "다 모으면" : "마지막 날")} 선물을 줘요</size>", settings.regular);
        }

        private void OnGiftGiven(RegularState r)
        {
            if (sound != null && sound.Settings != null) sound.Play(sound.Settings.moneyCollect);
            hud.ShowBanner($"{r.Profile.name}의 선물!\n<size=30>{r.Profile.giftName}</size>", settings.regular);
        }

        private void OnCatFed(CatFriend f)
        {
            string text = "냠냠! 고맙다냥 ♥";
            if (f.Settings.adoptEnabled && f.Feeds <= f.FeedsNeeded) text += $"\n<size=26>친해지기 {f.Feeds} / {f.FeedsNeeded}</size>";
            markers.AddFloater(cat.transform.position + Vector3.up * 0.7f, text, settings.good, 34);
            if (!f.IsFriend || f.Feeds != f.FeedsNeeded) return; // 지금 막 친구가 됨
            bool goHome = dayManager.HasHome && !dayManager.IsFinalDay;
            hud.ShowBanner("고양이와 친구가 됐어요!" + (goHome ? "\n<size=30>장사가 끝나면 집에 같이 가요</size>" : ""), settings.good);
        }

        private void OnCatLeft(StreetCat c)
        {
            if (c.Snack == null) markers.AddFloater(c.transform.position + Vector3.up * 0.7f, "야옹… 다음에 올게요", settings.text, 28);
        }

        private void OnTakenOut(Mold m, BungeoppangData data, Bungeoppang b)
        {
            if (data.golden) markers.AddFloater(m.transform.position + Vector3.up * 0.45f, "황금 붕어빵!", settings.golden, 44);
        }

        private void OnComboBroken(Mold m, int lost) =>
            markers.AddFloater(m.transform.position + Vector3.up * 0.35f, $"콤보 끊김 (×{lost})", settings.bad, 28);

        private void OnRushStarted() =>
            hud.ShowBanner($"러시 타임! 손님이 몰려와요  ·  값 +{Mathf.RoundToInt((rush.PriceBonus - 1f) * 100f)}%", settings.bad);

        private Canvas BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = settings.referenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // 버튼을 누르려면 EventSystem이 필요 (새 Input System용 입력 모듈)
        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }
    }
}
