using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 영업 시간이 아닐 때 화면 (GameUI가 만들고 매 프레임 Tick). 게임 단계(DayManager.Phase)를 보고 바꿈.
    /// - 시작 전: 타이틀 (게임 이름, 하는 법, 5일 장사 → StartNextDay / 계속 장사 → StartEndless / 시연 모드 → StartDemo). 꾸미기는 TitleScreen
    /// - 이어서 하기: 저장한 계속 장사가 있을 때 타이틀에서 "계속 장사"를 누르면 (이어서 → GameSave.Continue / 처음부터 새로 / 뒤로)
    /// - 하루 결과 (집이 있으면 집 안에서): 매출·목표(계속 장사는 빚·자릿세)·손님 수·못 챙긴 돈 + 업그레이드 카드 3장 (→ UpgradeManager.Choose) 또는 다음 버튼
    /// - 클리어: 신문 (NewspaperView) → "가게 성적 보기"를 누르면 성적 (신문이 꺼져 있으면 바로 성적)
    /// - 폐업: 폐업 신문 → "가게 성적 보기"를 누르면 폐업 화면 (처음부터 → RestartGame)
    /// - 장사 중·집에 가는 길·집 안 일시정지(GamePause.IsPaused): 마우스 빠르기 막대, 계속하기 / 처음부터 다시 (계속 장사는 저장되어 있어서 타이틀로)
    /// </summary>
    internal class ScreenView
    {
        private enum Kind { None, Title, Saved, Result, News, Cleared, Bankrupt, Paused }

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject overlay;
        private readonly Image dim;
        private readonly RectTransform card;
        private readonly TitleScreen title;
        private readonly NewspaperView news;

        private Kind shown = Kind.None;
        private bool dirty = true;
        private bool pickingSave; // 타이틀: 저장한 계속 장사를 이어서 할지 고르는 중
        private bool scoreShown; // 엔딩: 신문을 넘기고 가게 성적을 보는 중
        private DayResult last;
        private int totalSales;
        private int totalHappy;
        private int totalAngry;

        public ScreenView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;

            // 화면 전체를 어둡게 + 뒤쪽 클릭 막기
            dim = UIKit.Panel(canvas, "Screens", s.dim, roundedCorners: false);
            dim.raycastTarget = true;
            dim.rectTransform.Stretch();
            overlay = dim.gameObject;
            title = new TitleScreen(ui, dim.transform, () => pickingSave = true); // 카드보다 먼저 만들어서 뒤에 그려짐

            Image c = UIKit.Panel(dim.transform, "Card", s.card).AsCard();
            card = c.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 600f));
            UIKit.Column(c.gameObject, 22f, new RectOffset(70, 70, 56, 56));
            var fit = c.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            news = new NewspaperView(ui, dim.transform, () => scoreShown = true);
            overlay.SetActive(false);
        }

        /// <summary>다음 Tick에 화면 내용을 다시 만듦 (업그레이드 카드가 준비됐을 때 등)</summary>
        public void MarkDirty() => dirty = true;

        public void OnDayEnded(DayResult r)
        {
            last = r;
            if (r.passed) totalSales += r.sales;
            totalHappy += r.happyCustomers;
            totalAngry += r.angryCustomers;
            dirty = true;
        }

        public void Tick()
        {
            Kind want;
            switch (ui.DayManager.Phase)
            {
                case GamePhase.NotStarted: want = pickingSave ? Kind.Saved : Kind.Title; break;
                case GamePhase.DayResult: want = Kind.Result; break;
                case GamePhase.Cleared: want = news.HasPage && !scoreShown ? Kind.News : Kind.Cleared; break;
                case GamePhase.Bankrupt: want = news.HasPage && !scoreShown ? Kind.News : Kind.Bankrupt; break;
                default: want = Kind.None; break;
            }
            if (ui.Pause != null && ui.Pause.IsPaused) want = Kind.Paused;
            if (want == shown && (want == Kind.Title || want == Kind.Saved)) title.Animate(Time.unscaledTime, Time.unscaledDeltaTime);
            if (shown == Kind.News && want == Kind.News) news.Animate(Time.unscaledDeltaTime);
            if (want == shown && !dirty) return;

            shown = want;
            dirty = false;
            for (int i = card.childCount - 1; i >= 0; i--)
            {
                GameObject child = card.GetChild(i).gameObject;
                child.SetActive(false); // 이번 프레임 배치에서 빠지게
                Object.Destroy(child);
            }
            overlay.SetActive(want != Kind.None);
            bool atTitle = want == Kind.Title || want == Kind.Saved;
            title.SetShown(atTitle);
            card.gameObject.SetActive(want != Kind.News);
            news.SetShown(want == Kind.News);
            dim.color = atTitle ? s.titleDim : s.dim;
            card.anchoredPosition = Vector2.zero;

            switch (want)
            {
                case Kind.Title: BuildTitle(); break;
                case Kind.Saved: BuildSaved(); break;
                case Kind.Result: BuildResult(); break;
                case Kind.Cleared: BuildCleared(); break;
                case Kind.Bankrupt: BuildBankrupt(); break;
                case Kind.Paused: BuildPaused(); break;
            }
        }

        // ---- 화면들 ----
        private void BuildTitle()
        {
            title.Build(card);
        }

        /// <summary>저장한 때가 게임에서 언제인지 ("3일차 밤")</summary>
        internal static string SavedWhere(SaveData d) => d.stage == SaveStage.Morning ? $"{d.day + 1}일차 아침" : $"{d.day}일차 밤";

        // 저장한 계속 장사: 이어서 할지, 새로 할지
        private void BuildSaved()
        {
            SaveData d = ui.Save.Found;
            card.sizeDelta = new Vector2(1380f, card.sizeDelta.y);
            Heading("계속 장사", 72, s.accent);
            Line($"<b>{SavedWhere(d)}</b>부터 이어서 할 수 있어요", 38, s.cardText);
            string money = d.stage == SaveStage.DayDone ? $"오늘 매출 {UIKit.Won(d.lastResult.sales)}" : $"저금 {UIKit.Won(d.savings)}";
            string debt = d.debt > 0 ? $"  ·  <color=#{Hex(s.bad)}>빚 {UIKit.Won(d.debt)}</color>" : "";
            string stars = ui.Reputation != null ? $"  ·  평판 {UIKit.Stars(ui.Reputation.Settings.StarsFor(d.reputation), s.accent, s.cardText * 0.3f)}" : "";
            Line(money + debt + stars, 30, s.cardText);
            Line($"저장한 때 {d.savedAt}", 24, s.cardText * 0.7f);
            Spacer(6f);
            ButtonRow(("이어서 하기", s.accent, () => ui.Save.Continue()),
                      ("처음부터 새로", s.bad, () => ui.DayManager.StartEndless()),
                      ("뒤로", s.upgradeCard, () => pickingSave = false));
            Line("새로 시작하면 첫날 장사를 마칠 때 지금 기록이 지워져요", 24, s.cardText * 0.7f);
        }

        private void BuildResult()
        {
            card.sizeDelta = new Vector2(1200f, card.sizeDelta.y);
            if (last == null) return;

            Heading($"{last.day}일차 장사 끝!", 64, s.accent);
            bool endless = ui.DayManager.IsEndless;
            Line(endless ? $"매출 <b>{UIKit.Won(last.sales)}</b>"
                : $"매출 <b>{UIKit.Won(last.sales)}</b>  /  목표 {UIKit.Won(last.target)}   <color=#{Hex(s.good)}>{UIKit.Bold("달성!")}</color>", 36, s.cardText);
            Line($"만족한 손님 {last.happyCustomers}명  ·  화나서 간 손님 {last.angryCustomers}명", 28, s.cardText);
            if (last.uncollectedLost > 0)
                Line($"못 챙긴 돈 {UIKit.Won(last.uncollectedLost)}은 사라졌어요", 26, s.bad);
            ReputationToday();
            ChallengeToday();
            RegularHearts();
            RentToday();
            if (ui.Shop != null && ui.Shop.Enabled && ui.DayManager.HasHome)
                Line($"저금 <b>{UIKit.Won(ui.Shop.Savings)}</b>{SavingsUse()}", 26, s.cardText);

            int next = last.day + 1;
            bool snowNext = ui.Weather != null && ui.Weather.IsSnowDay(next);
            bool menuNext = ui.NewMenu != null && ui.NewMenu.IsLaunchDay(next);
            string forecast = (snowNext ? $"   <color=#{Hex(s.snow)}>{UIKit.Bold("내일은 눈 예보")}</color>" : "") +
                              (menuNext ? $"   <color=#{Hex(s.sweetPotatoColor)}>{UIKit.Bold("내일 새 메뉴 고구마 출시")}</color>" : "");
            string goal = !endless ? $"  ·  목표 {UIKit.Won(ui.DayManager.TargetFor(next))}"
                : ui.Rent != null && ui.Rent.Enabled ? $"  ·  {RentNote(next)}" : "";
            Line($"다음은 {next}일차{goal}{forecast}", 28, s.cardText * 0.8f);
            Spacer(4f);

            IReadOnlyList<UpgradeOption> offers = ui.UpgradeManager.Offers;
            if (offers.Count > 0)
            {
                Line("업그레이드를 하나 골라요", 32, s.cardText, style: FontStyle.Bold);
                UpgradeCards(offers);
            }
            else
            {
                if (endless && last.day == 1 && ui.Save != null && ui.Save.IsCurrentSaved)
                    Line("장사를 마칠 때마다 저절로 저장돼요  ·  그만뒀다가 타이틀에서 이어서 할 수 있어요", 24, s.cardText * 0.8f);
                ButtonRow((ui.DayManager.HasHome ? "확인" : "다음 날", s.accent, () => ui.DayManager.FinishResult()));
            }
        }

        // 계속 장사 하루 결과: 오늘 나간 빚·자릿세 (없으면 안 나옴)
        private void RentToday()
        {
            StallRent rent = ui.Rent;
            RentBill b = rent != null && rent.Enabled ? rent.LastBill : null;
            if (b == null || b.day != last.day) return;
            if (b.repaid > 0)
                Line(b.debt == 0 || b.rent > 0 ? $"빚 {UIKit.Won(b.repaid)}을 갚았어요" : $"빚 {UIKit.Won(b.repaid)}을 갚았어요  ·  남은 빚 {UIKit.Won(b.debt)}", 28, s.good);
            if (b.rent <= 0) return;
            if (b.paid >= b.rent) Line($"자릿세 {UIKit.Won(b.rent)}을 냈어요", 28, s.good);
            else Line($"자릿세 {UIKit.Won(b.rent)} 중 {UIKit.Won(b.rent - b.paid)}이 모자라요  ·  빚 {UIKit.Won(b.debt)}은 번 돈에서 먼저 갚아요", 28, s.bad);
        }

        /// <summary>계속 장사: 다음 자릿세 ("자릿세 3일 뒤 30,000원"). day는 견줄 날</summary>
        private string RentNote(int day)
        {
            StallRent rent = ui.Rent;
            string when = day == ui.DayManager.Day + 1 && rent.IsRentDay(day) ? "그날 자릿세" : $"자릿세 {HudView.RentWhen(rent.DaysLeft(day))}";
            return $"{when} {UIKit.Won(rent.RentFor(day))}";
        }

        // 저금으로 할 수 있는 것 (하루 결과)
        private string SavingsUse()
        {
            bool upgrade = ui.Workshop != null && ui.Workshop.Enabled && ui.Workshop.TotalLevel < ui.Workshop.TotalMaxLevel;
            bool decorate = ui.Shop.OwnedCount < ui.Shop.Items.Count;
            if (upgrade && decorate) return "  ·  방에서 포장마차를 강화하거나 집을 꾸밀 수 있어요";
            return upgrade ? "  ·  방에서 포장마차를 강화할 수 있어요" : decorate ? "  ·  집을 꾸밀 수 있어요" : "";
        }

        private void BuildCleared()
        {
            card.sizeDelta = new Vector2(1100f, card.sizeDelta.y);
            Heading("장사 대성공!", 84, s.good);
            Line($"{ui.DayManager.DayCount}일 동안 목표 매출을 모두 채웠어요", 32, s.cardText);
            Spacer(4f);
            Line($"총 매출 <b>{UIKit.Won(totalSales)}</b>", 40, s.cardText);
            Line($"만족한 손님 {totalHappy}명  ·  화나서 간 손님 {totalAngry}명", 28, s.cardText);
            Achievements();
            ReputationRating();
            EndingButtons();
        }

        private void EndingButtons()
        {
            Spacer(10f);
            if (news.HasPage)
                ButtonRow(("신문 보기", s.accent, () => scoreShown = false), ("처음부터 다시", s.good, () => ui.DayManager.RestartGame()));
            else
                ButtonRow(("처음부터 다시", s.accent, () => ui.DayManager.RestartGame()));
        }

        // 클리어: 그동안 모은 것 (카드가 화면을 넘지 않게 두 개씩 한 줄에)
        private void Achievements()
        {
            var done = new List<string>();
            if (ui.Challenge != null && ui.Challenge.TotalStarCount > 0) done.Add($"오늘의 도전 ★ {ui.Challenge.TotalStars} / {ui.Challenge.TotalStarCount}");
            if (ui.Shop != null && ui.Shop.OwnedCount > 0) done.Add($"집 꾸미기 {ui.Shop.OwnedCount} / {ui.Shop.Items.Count}");
            if (ui.Workshop != null && ui.Workshop.TotalLevel > 0) done.Add($"포장마차 강화 {ui.Workshop.TotalLevel} / {ui.Workshop.TotalMaxLevel}단계");
            if (ui.BreadBoard != null && ui.BreadBoard.Book.Enabled) done.Add($"붕어빵 도감 {ui.BreadBoard.Book.Found} / {ui.BreadBoard.Book.Total}");
            if (ui.Regulars != null && ui.Regulars.GiftCount > 0) done.Add($"단골손님 선물 {ui.Regulars.GiftCount} / {ui.Regulars.All.Count}");
            if (ui.CatFriend != null && ui.CatFriend.IsFriend) done.Add("길고양이와 가족이 됐어요 ♥");
            for (int i = 0; i < done.Count; i += 2)
                Line(i + 1 < done.Count ? $"{done[i]}  ·  {done[i + 1]}" : done[i], 28, s.cardText);
        }

        private void BuildBankrupt()
        {
            card.sizeDelta = new Vector2(1100f, card.sizeDelta.y);
            Heading("폐업…", 84, s.bad);
            if (last != null)
            {
                Line($"{last.day}일차 목표 {UIKit.Won(last.target)}을 못 채웠어요", 32, s.cardText);
                Line($"매출 <b>{UIKit.Won(last.sales)}</b>  ·  <color=#{Hex(s.bad)}>{UIKit.Won(last.target - last.sales)} 부족</color>", 36, s.cardText);
                Line($"만족한 손님 {last.happyCustomers}명  ·  화나서 간 손님 {last.angryCustomers}명", 28, s.cardText);
                if (last.uncollectedLost > 0)
                    Line($"못 챙긴 돈 {UIKit.Won(last.uncollectedLost)}이 아까워요", 26, s.bad);
            }
            ReputationRating();
            EndingButtons();
        }

        private void BuildPaused()
        {
            card.sizeDelta = new Vector2(1000f, card.sizeDelta.y);
            DayManager d = ui.DayManager;
            Heading("잠깐 쉬는 중", 72, s.accent);
            string time;
            if (d.Phase == GamePhase.Open)
            {
                int sec = Mathf.CeilToInt(d.TimeRemaining);
                time = $"남은 시간 {sec / 60}:{sec % 60:00}";
            }
            else time = d.Phase == GamePhase.GoingHome ? "집에 가는 길" : d.Phase == GamePhase.AtHome ? "집에서 쉬는 중" : "마감 중";
            bool inDay = d.Phase == GamePhase.Open || d.Phase == GamePhase.Closing;
            string goal = !d.IsEndless ? $" / {UIKit.Won(d.TodayTarget)}" : ui.Rent != null && ui.Rent.Enabled && inDay ? $"  ·  {RentNote(d.Day)}" : "";
            int sales = inDay || d.LastResult == null ? d.TodaySales : d.LastResult.sales; // 이어서 하면 돈통은 비어 있음
            Line($"{d.Day}일차  ·  {time}  ·  매출 {UIKit.Won(sales)}{goal}", 30, s.cardText);
            Line(inDay ? "굽기·식기·손님 인내심이 모두 멈춰 있어요. Esc를 누르면 이어서 해요" : "Esc를 누르면 이어서 해요", 26, s.cardText * 0.8f);
            Spacer(2f);
            LookSpeedRow();
            Spacer(2f);
            GamePause pause = ui.Pause;
            ButtonRow(("계속하기", s.accent, () => pause.Resume()),
                      (d.IsEndless && ui.Save != null ? "타이틀로" : "처음부터 다시", s.bad, () => pause.RestartGame()));
            if (d.IsEndless && ui.Save != null) SaveNote(inDay);
            bool presenter = ui.Presenter != null && ui.Presenter.Enabled;
            if (presenter && d.Phase == GamePhase.GoingHome)
                Line("발표자 단축키  F7 걷지 않고 바로 집 안으로", 22, s.cardText * 0.7f);
            if (presenter && d.Phase == GamePhase.AtHome)
                Line("발표자 단축키  F7 걷지 않고 바로 자고 다음 날로", 22, s.cardText * 0.7f);
            if (presenter && inDay)
                Line($"발표자 단축키  F1 오늘 장사 끝내기 · F2 {(d.IsEndless ? "자릿세만큼" : "오늘 목표")} 채우기 · F4 손님 부르기 · F5 까다로운 손님 · F6 특이 주문" +
                     (s.allowMoldDebug ? " · F3 틀 디버그 표시" : ""), 22, s.cardText * 0.7f);
        }

        // 계속 장사 일시정지: 지금 나가면 어디부터 이어지는지
        private void SaveNote(bool inDay)
        {
            GameSave save = ui.Save;
            if (save.Failed) Line("저장하지 못했어요  ·  컴퓨터에 빈 자리가 있는지 확인해 주세요", 26, s.bad);
            else if (!save.IsCurrentSaved) Line("첫날 장사를 마치면 저장돼요  ·  지금 나가면 이 장사는 남지 않아요", 26, s.cardText * 0.8f);
            else if (inDay) Line("타이틀로 나갔다가 이어서 하면 오늘 아침부터 다시 해요", 26, s.cardText * 0.8f);
            else Line("여기까지 저장했어요  ·  타이틀에서 이어서 할 수 있어요", 26, s.good);
        }

        // 일시정지: 마우스 빠르기 (바로 적용)
        private void LookSpeedRow()
        {
            FirstPersonCamera look = ui.Look;
            if (look == null || look.Settings == null) return;
            RectTransform row = UIKit.Rect("LookSpeed", card);
            UIKit.Row(row.gameObject, 24f, expandWidth: false);
            row.Layout(preferredHeight: 48f);

            UIKit.Label(row, "Label", "마우스 빠르기", 28, s.cardText, TextAnchor.MiddleRight, FontStyle.Bold).Layout(preferredWidth: 190f);
            Text percent = null;
            UIKit.Slider(row, "Slider", s.barBack * 0.6f, s.accent, look.Settings.SliderOf(look.LookSpeed), v =>
            {
                look.SetLookSpeed(look.Settings.LookSpeedAt(v));
                percent.text = Percent(look.LookSpeed);
            }).Layout(preferredWidth: 400f);
            percent = UIKit.Label(row, "Value", Percent(look.LookSpeed), 28, s.cardText, TextAnchor.MiddleLeft, FontStyle.Bold).Layout(preferredWidth: 100f);
        }

        private static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

        // 하루 결과: 오늘의 도전에서 받은 별과 저금
        private void ChallengeToday()
        {
            DailyChallenge c = ui.Challenge;
            if (c == null || c.Today == null) return;
            string gift = c.EarnedToday > 0 ? $"  ·  저금 +{UIKit.Won(c.EarnedToday)}" : "";
            Line($"오늘의 도전 {ChallengeView.Stars(c.Stars, c.StarCount, s.accent, s.cardText * 0.3f)}  {c.Today.label}{gift}", 26, s.cardText);
        }

        // 하루 결과: 단골마다 모은 ♥
        private void RegularHearts()
        {
            Regulars r = ui.Regulars;
            if (r == null || !r.Enabled) return;
            var parts = new List<string>();
            foreach (RegularState one in r.All) parts.Add($"{one.Profile.name} {RegularTalkView.Hearts(one, r.HeartsNeeded, s.regular)}");
            Line($"단골  {string.Join("  ·  ", parts)}", 26, s.cardText);
        }

        // ---- 평판 ----
        /// <summary>하루 결과: 오늘 평판 변화 + 내일 손님·팁</summary>
        private void ReputationToday()
        {
            Reputation rep = ui.Reputation;
            if (rep == null) return;
            int change = Mathf.RoundToInt(rep.TodayChange);
            string changeText = change > 0 ? $"<color=#{Hex(s.good)}>+{change}</color>" : change < 0 ? $"<color=#{Hex(s.bad)}>{change}</color>" : "±0";
            Line($"평판 {UIKit.Stars(rep.Stars, s.accent, s.cardText * 0.3f)}  <b>{Mathf.RoundToInt(rep.Value)}</b>점 ({changeText})  ·  {rep.Title}", 30, s.cardText);

            // 오늘과 견줌 (첫날은 손님이 적어서, 다음 날은 평판이 그대로여도 손님이 늘어남)
            int customers = Mathf.RoundToInt((rep.NextCustomerScale / Mathf.Max(0.05f, rep.TodayCustomerScale) - 1f) * 100f);
            float tip = rep.NextTipScale;
            if (customers == 0 && Mathf.Abs(tip - 1f) < 0.01f) return;
            string effect = customers > 0 ? $"내일은 소문이 나서 손님이 오늘보다 +{customers}%" : customers < 0 ? $"내일은 손님이 오늘보다 {customers}%" : "내일 손님은 오늘과 비슷";
            effect += $"  ·  팁 ×{tip:0.0#}";
            Line(effect, 26, customers >= 0 ? s.good : s.bad);
        }

        /// <summary>엔딩: 별점 + 칭호 + 항목별 막대 (게임 전체 기록)</summary>
        private void ReputationRating()
        {
            Reputation rep = ui.Reputation;
            if (rep == null) return;
            Spacer(4f);
            Line(UIKit.Stars(rep.Stars, s.accent, s.cardText * 0.25f), 64, s.cardText);
            Line($"{UIKit.Bold(rep.Title)}  <size=26>평판 {Mathf.RoundToInt(rep.Value)}점</size>", 34, s.accent);
            StatRow("손님 만족", rep.Satisfaction01, $"{rep.HappyCustomers}명 만족 · {rep.AngryCustomers}명 화남");
            StatRow("붕어빵 품질", rep.Quality01, $"붕어빵 {rep.BreadsJudged}개");
            StatRow("특별 손님", rep.Special01, $"{rep.SpecialCustomers}명 중 {rep.SpecialSatisfied}명 만족");
        }

        /// <summary>이름 + 막대 + 비율 한 줄 (value가 음수면 "없었어요")</summary>
        private void StatRow(string label, float value, string detail)
        {
            RectTransform row = UIKit.Rect(label, card);
            UIKit.Row(row.gameObject, 18f, expandWidth: false);
            row.Layout(preferredHeight: 36f);

            UIKit.Label(row, "Label", label, 28, s.cardText, TextAnchor.MiddleRight, FontStyle.Bold).Layout(preferredWidth: 180f);

            RectTransform holder = UIKit.Rect("Bar", row);
            holder.Layout(preferredWidth: 360f);
            Image fill = UIKit.Bar(holder, "Back", s.barBack * 0.6f, value >= 0.7f ? s.good : value >= 0.4f ? s.accent : s.bad);
            ((RectTransform)fill.transform.parent).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 20f));
            UIKit.SetFill(fill, Mathf.Max(0f, value));

            string text = value < 0f ? "없었어요" : $"<b>{Mathf.RoundToInt(value * 100f)}%</b>  <size=22>{detail}</size>";
            UIKit.Label(row, "Value", text, 26, s.cardText, TextAnchor.MiddleLeft).Layout(preferredWidth: 330f);
        }

        // ---- 조각 ----
        private void Heading(string text, int size, Color color) =>
            UIKit.Label(card, "Heading", text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);

        private void Line(string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal) =>
            UIKit.Label(card, "Line", text, size, color, align, style);

        private void Spacer(float height) => UIKit.Rect("Spacer", card).gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        private void ButtonRow(params (string label, Color color, System.Action action)[] buttons)
        {
            RectTransform row = UIKit.Rect("Buttons", card);
            UIKit.Row(row.gameObject, 30f, expandWidth: false);
            row.Layout(preferredHeight: 92f);
            foreach (var b in buttons)
            {
                System.Action action = b.action;
                UIKit.Button(row, b.label, b.label, 40, b.color, Color.white, () => ui.Click(action)).Layout(preferredWidth: 380f);
            }
        }

        private void UpgradeCards(IReadOnlyList<UpgradeOption> offers)
        {
            RectTransform row = UIKit.Rect("Upgrades", card);
            UIKit.Row(row.gameObject, 26f, expandWidth: true);
            row.Layout(preferredHeight: 230f);
            for (int i = 0; i < offers.Count; i++)
            {
                int index = i;
                UpgradeOption o = offers[i];
                Button b = UIKit.Button(row, $"Upgrade{i}", null, 0, s.upgradeCard, s.text,
                    () => ui.Click(() => ui.UpgradeManager.Choose(index)));
                // 글자 길이와 상관없이 카드 폭을 똑같이
                LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 10f;
                le.flexibleWidth = 1f;
                UIKit.Column(b.gameObject, 12f, new RectOffset(22, 22, 26, 22), TextAnchor.MiddleCenter);
                UIKit.Label(b.transform, "Title", o.title, 36, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Label(b.transform, "Description", o.description, 26, s.text);
            }
        }

        private static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
