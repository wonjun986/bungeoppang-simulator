using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 영업 시간이 아닐 때 화면 (GameUI가 만들고 매 프레임 Tick). 게임 단계(DayManager.Phase)를 보고 바꿈.
    /// - 시작 전: 타이틀 (게임 이름, 하는 법, 장사 시작 → StartNextDay / 시연 모드 → StartDemo)
    /// - 하루 결과: 매출·목표·손님 수·못 챙긴 돈 + 업그레이드 카드 3장 (→ UpgradeManager.Choose) 또는 다음 날 버튼
    /// - 클리어 / 폐업: 엔딩 (처음부터 → RestartGame)
    /// - 장사 중 일시정지(GamePause.IsPaused): 계속하기 / 처음부터 다시
    /// </summary>
    internal class ScreenView
    {
        private enum Kind { None, Title, Result, Cleared, Bankrupt, Paused }

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject overlay;
        private readonly RectTransform card;

        private Kind shown = Kind.None;
        private bool dirty = true;
        private DayResult last;
        private int totalSales;
        private int totalHappy;
        private int totalAngry;

        public ScreenView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;

            // 화면 전체를 어둡게 + 뒤쪽 클릭 막기
            Image dim = UIKit.Panel(canvas, "Screens", s.dim, roundedCorners: false);
            dim.raycastTarget = true;
            dim.rectTransform.Stretch();
            overlay = dim.gameObject;

            Image c = UIKit.Panel(dim.transform, "Card", s.card);
            card = c.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 600f));
            UIKit.Column(c.gameObject, 22f, new RectOffset(70, 70, 56, 56));
            var fit = c.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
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
                case GamePhase.NotStarted: want = Kind.Title; break;
                case GamePhase.DayResult: want = Kind.Result; break;
                case GamePhase.Cleared: want = Kind.Cleared; break;
                case GamePhase.Bankrupt: want = Kind.Bankrupt; break;
                default: want = Kind.None; break;
            }
            if (ui.Pause != null && ui.Pause.IsPaused) want = Kind.Paused;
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

            switch (want)
            {
                case Kind.Title: BuildTitle(); break;
                case Kind.Result: BuildResult(); break;
                case Kind.Cleared: BuildCleared(); break;
                case Kind.Bankrupt: BuildBankrupt(); break;
                case Kind.Paused: BuildPaused(); break;
            }
        }

        // ---- 화면들 ----
        private void BuildTitle()
        {
            card.sizeDelta = new Vector2(1100f, card.sizeDelta.y);
            Heading(s.gameTitle, 84, s.accent);
            Line(s.gameSubtitle, 30, s.cardText);
            Spacer(6f);
            Line(s.howToPlay, 27, s.cardText, TextAnchor.MiddleLeft);
            Spacer(10f);
            DaySettings ds = ui.DayManager.Settings;
            ButtonRow(("장사 시작", s.accent, () => ui.DayManager.StartNextDay()),
                      ("시연 모드", s.good, () => ui.DayManager.StartDemo()));
            Line($"장사 시작: 하루 {Mathf.RoundToInt(ds.DayLength(false))}초 · {ds.DayCountFor(false)}일    " +
                 $"시연 모드: 하루 {Mathf.RoundToInt(ds.DayLength(true))}초 · {ds.DayCountFor(true)}일 · 목표 낮춤",
                24, s.cardText * 0.8f);
        }

        private void BuildResult()
        {
            card.sizeDelta = new Vector2(1200f, card.sizeDelta.y);
            if (last == null) return;

            Heading($"{last.day}일차 장사 끝!", 64, s.accent);
            Line($"매출 <b>{UIKit.Won(last.sales)}</b>  /  목표 {UIKit.Won(last.target)}   <color=#{Hex(s.good)}><b>달성!</b></color>", 36, s.cardText);
            Line($"만족한 손님 {last.happyCustomers}명  ·  화나서 간 손님 {last.angryCustomers}명", 28, s.cardText);
            if (last.uncollectedLost > 0)
                Line($"못 챙긴 돈 {UIKit.Won(last.uncollectedLost)}은 사라졌어요", 26, s.bad);

            int next = last.day + 1;
            bool snowNext = ui.Weather != null && ui.Weather.IsSnowDay(next);
            bool menuNext = ui.NewMenu != null && ui.NewMenu.IsLaunchDay(next);
            string forecast = (snowNext ? $"   <color=#{Hex(s.snow)}><b>내일은 눈 예보</b></color>" : "") +
                              (menuNext ? $"   <color=#{Hex(s.sweetPotatoColor)}><b>내일 새 메뉴 고구마 출시</b></color>" : "");
            Line($"다음은 {next}일차  ·  목표 {UIKit.Won(ui.DayManager.TargetFor(next))}{forecast}", 28, s.cardText * 0.8f);
            Spacer(4f);

            IReadOnlyList<UpgradeOption> offers = ui.UpgradeManager.Offers;
            if (offers.Count > 0)
            {
                Line("업그레이드를 하나 골라요", 32, s.cardText, style: FontStyle.Bold);
                UpgradeCards(offers);
            }
            else
            {
                ButtonRow(("다음 날", s.accent, () => ui.DayManager.StartNextDay()));
            }
        }

        private void BuildCleared()
        {
            card.sizeDelta = new Vector2(1100f, card.sizeDelta.y);
            Heading("장사 대성공!", 84, s.good);
            Line($"{ui.DayManager.DayCount}일 동안 목표 매출을 모두 채웠어요", 32, s.cardText);
            Spacer(4f);
            Line($"총 매출 <b>{UIKit.Won(totalSales)}</b>", 40, s.cardText);
            Line($"만족한 손님 {totalHappy}명  ·  화나서 간 손님 {totalAngry}명", 28, s.cardText);
            Spacer(10f);
            ButtonRow(("처음부터 다시", s.accent, () => ui.DayManager.RestartGame()));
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
            Spacer(10f);
            ButtonRow(("처음부터 다시", s.accent, () => ui.DayManager.RestartGame()));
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
            else time = "마감 중";
            Line($"{d.Day}일차  ·  {time}  ·  매출 {UIKit.Won(d.TodaySales)} / {UIKit.Won(d.TodayTarget)}", 30, s.cardText);
            Line("굽기·식기·손님 인내심이 모두 멈춰 있어요. Esc를 누르면 이어서 해요", 26, s.cardText * 0.8f);
            Spacer(10f);
            GamePause pause = ui.Pause;
            ButtonRow(("계속하기", s.accent, () => pause.Resume()),
                      ("처음부터 다시", s.bad, () => pause.RestartGame()));
            if (ui.Presenter != null && ui.Presenter.Enabled)
                Line("발표자 단축키  F1 오늘 장사 끝내기 · F2 오늘 목표 채우기 · F4 손님 부르기 · F5 까다로운 손님 · F6 특이 주문" +
                     (s.allowMoldDebug ? " · F3 틀 디버그 표시" : ""), 22, s.cardText * 0.7f);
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
