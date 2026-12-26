using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 영업 중 화면 (GameUI가 만들고 매 프레임 Tick).
    /// 왼쪽 위 날짜 / 가운데 위 남은 시간 / 오른쪽 위 오늘 매출·목표 (계속 장사는 목표 대신 자릿세) / 왼쪽 아래 손에 든 도구 / 아래 조작법 /
    /// 가운데 알림(하루 시작·마감·목표 달성) / 돈이 들어오면 +금액 / Esc로 커서가 풀리면 안내
    /// </summary>
    internal class HudView
    {
        private class Popup
        {
            public Text text;
            public float age;
            public Vector2 basePos;
        }

        private const float PopupSeconds = 1.3f;

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject root;

        private readonly Text dayText;
        private readonly RectTransform dayPanelRect;
        private readonly Text reputationText;
        private readonly Image[] stars = new Image[5];
        private float pendingReputation;
        private int shownStars = -1;
        private readonly Text timeText;
        private readonly Image timeFill;
        private readonly Text salesCaption;
        private readonly Text salesText;
        private readonly Text rentCaption;
        private readonly Text rentText;
        private readonly Image salesFill;
        private readonly RectTransform salesPanel;
        private readonly Image toolIcon;
        private readonly Text toolText;
        private readonly CanvasGroup banner;
        private readonly Image bannerPanel;
        private readonly Text bannerText;
        private readonly GameObject escNotice;
        private readonly GameObject comboPanel;
        private readonly Text comboText;
        private readonly Image rushBadge;
        private readonly Image snowBadge;
        private readonly Text rushText;
        private readonly GameObject changePanel;
        private readonly Text changeText;
        private readonly GameObject viewBadge;
        private readonly Text viewText;

        private readonly List<Popup> popups = new List<Popup>();
        private float bannerTimer;
        private bool targetReachedShown;
        private int shownDay = -1;

        public HudView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            root = UIKit.Rect("HUD", canvas).Stretch().gameObject;
            Transform r = root.transform;

            // 왼쪽 위: 날짜 + 평판 별
            Image dayPanel = UIKit.Panel(r, "Day", s.panel);
            bool hasReputation = ui.Reputation != null;
            dayPanelRect = dayPanel.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f),
                new Vector2(250f, hasReputation ? 128f : 96f));
            dayText = UIKit.Label(dayPanel.transform, "Text", "", 40, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            dayText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(238f, 84f));
            RectTransform reputation = UIKit.Rect("Reputation", dayPanel.transform)
                .Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(214f, 34f));
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = UIKit.Icon(reputation, "Star", UIIcons.Get(UIIcon.Star));
                stars[i].rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 32f, 0f), new Vector2(32f, 32f));
            }
            reputationText = UIKit.Label(reputation, "Value", "", 28, s.text, TextAnchor.MiddleRight);
            reputationText.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(54f, 34f));
            reputation.gameObject.SetActive(hasReputation);

            // 가운데 위: 남은 시간
            Image timePanel = UIKit.Panel(r, "Time", s.panel);
            timePanel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(360f, 96f));
            timeText = UIKit.Label(timePanel.transform, "Text", "", 44, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            timeText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(340f, 64f));
            timeFill = UIKit.Bar(timePanel.transform, "Bar", s.barBack, s.accent);
            ((RectTransform)timeFill.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(316f, 12f));

            // 시계 오른쪽 옆: 러시 타임 표시 (아래에 두면 가운데 손님 말풍선과 겹침)
            rushBadge = UIKit.Panel(r, "Rush", s.bad);
            rushBadge.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(196f, -30f), new Vector2(230f, 96f));
            rushText = UIKit.Label(rushBadge.transform, "Text", "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            rushText.rectTransform.Stretch(4f);
            rushBadge.gameObject.SetActive(false);

            // 눈 오는 날: 날짜 칸 오른쪽 (아래에 두면 고개를 숙였을 때 왼쪽 손님 말풍선과 겹침)
            snowBadge = UIKit.Panel(r, "Snow", s.snow);
            snowBadge.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(296f, -30f), new Vector2(250f, 96f));
            UIKit.Label(snowBadge.transform, "Text", "눈 오는 날\n<size=22>밖은 빨리 식어요</size>", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold)
                .rectTransform.Stretch(4f);
            snowBadge.gameObject.SetActive(false);

            // 오른쪽 위: 오늘 매출 / 목표
            Image sales = UIKit.Panel(r, "Sales", s.panel);
            salesPanel = sales.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(430f, 120f));
            UIKit.Icon(sales.transform, "Coin", UIIcons.Get(UIIcon.Coin)).rectTransform
                .Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(66f, 66f));
            salesCaption = UIKit.Label(sales.transform, "Caption", "", 22, s.text * 0.85f, TextAnchor.MiddleLeft);
            salesCaption.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -8f), new Vector2(320f, 30f));
            salesText = UIKit.Label(sales.transform, "Text", "", 36, s.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            salesText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -38f), new Vector2(326f, 46f));
            // 계속 장사: 같은 칸 오른쪽에 자릿세 (칸 높이는 그대로. 말풍선이 HUD 바로 밑까지 옴)
            rentCaption = UIKit.Label(sales.transform, "RentCaption", "", 22, s.text * 0.85f, TextAnchor.MiddleRight);
            rentCaption.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -8f), new Vector2(210f, 30f));
            rentText = UIKit.Label(sales.transform, "RentText", "", 26, s.text, TextAnchor.MiddleRight, FontStyle.Bold);
            rentText.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -40f), new Vector2(150f, 44f));
            salesFill = UIKit.Bar(sales.transform, "Bar", s.barBack, s.accent);
            ((RectTransform)salesFill.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(386f, 12f));

            // 왼쪽 아래: 손에 든 도구
            Image toolPanel = UIKit.Panel(r, "Tool", s.panel);
            toolPanel.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 70f), new Vector2(300f, 72f));
            toolIcon = UIKit.Icon(toolPanel.transform, "Icon", null);
            toolIcon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(56f, 56f));
            toolText = UIKit.Label(toolPanel.transform, "Text", "", 30, s.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            toolText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(214f, 60f));

            // 아래 가운데: 거스름돈 주는 중
            Image changeBg = UIKit.Panel(r, "Change", s.panel);
            changeBg.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(640f, 84f));
            changeText = UIKit.Label(changeBg.transform, "Text", "", 30, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            changeText.rectTransform.Stretch(4f);
            changePanel = changeBg.gameObject;
            changePanel.SetActive(false);

            // 오른쪽 아래: 가까이 보기 중 (시점 전환)
            Image viewBg = UIKit.Panel(r, "View", s.panel);
            viewBg.rectTransform.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 70f), new Vector2(330f, 72f));
            viewText = UIKit.Label(viewBg.transform, "Text", "", 28, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            viewText.rectTransform.Stretch(4f);
            viewBadge = viewBg.gameObject;
            viewBadge.SetActive(false);

            // 왼쪽 아래 도구 위: 뒤집기 콤보 (2콤보부터)
            Image comboBg = UIKit.Panel(r, "Combo", s.panel);
            comboBg.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 152f), new Vector2(300f, 56f));
            comboText = UIKit.Label(comboBg.transform, "Text", "", 30, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            comboText.rectTransform.Stretch(4f);
            comboPanel = comboBg.gameObject;
            comboPanel.SetActive(false);

            // 아래: 조작법
            if (s.showControlsHint)
            {
                Image hintPanel = UIKit.Panel(r, "ControlsHint", new Color(0f, 0f, 0f, 0.35f));
                hintPanel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1600f, 44f));
                UIKit.Label(hintPanel.transform, "Text", s.controlsHint, 24, new Color(1f, 1f, 1f, 0.92f)).rectTransform.Stretch(4f);
            }

            // 가운데 알림
            bannerPanel = UIKit.Panel(r, "Banner", s.panel);
            bannerPanel.rectTransform.Place(new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 110f));
            banner = bannerPanel.gameObject.AddComponent<CanvasGroup>();
            banner.alpha = 0f;
            bannerText = UIKit.Label(bannerPanel.transform, "Text", "", 46, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            bannerText.rectTransform.Stretch(10f);

            // Esc로 커서를 풀었을 때
            Image esc = UIKit.Panel(r, "EscNotice", s.panel);
            esc.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 120f));
            UIKit.Label(esc.transform, "Text", "커서가 풀렸어요 (시간은 계속 흘러요)\n게임 화면을 클릭하면 다시 조작해요", 30, s.text)
                .rectTransform.Stretch(10f);
            escNotice = esc.gameObject;
            escNotice.SetActive(false);
        }

        public void Tick(float dt)
        {
            DayManager d = ui.DayManager;
            bool inDay = d.Phase == GamePhase.Open || d.Phase == GamePhase.Closing;
            if (root.activeSelf != inDay) root.SetActive(inDay);
            if (!inDay)
            {
                ClearPopups();
                return;
            }

            if (shownDay != d.Day)
            {
                shownDay = d.Day;
                targetReachedShown = false;
            }

            dayText.text = d.IsEndless ? $"{d.Day}일차" : $"{d.Day}일차 <size=26>/ {d.DayCount}일</size>";
            UpdateReputation();

            // 남은 시간
            if (d.Phase == GamePhase.Open)
            {
                int sec = Mathf.CeilToInt(d.TimeRemaining);
                timeText.text = $"{sec / 60}:{sec % 60:00}";
                bool hurry = d.TimeRemaining <= s.hurrySeconds;
                Color c = hurry ? Color.Lerp(s.bad, s.text, Mathf.PingPong(Time.time * 2f, 1f)) : s.text;
                timeText.color = c;
                timeFill.color = hurry ? s.bad : s.accent;
            }
            else
            {
                timeText.text = "마감 중";
                timeText.color = s.bad;
            }
            UIKit.SetFill(timeFill, d.TimeRemaining01);

            if (d.IsEndless) UpdateRent(d);
            else UpdateTarget(d);

            FlipCombo combo = ui.Combo;
            FeverTime fever = ui.Fever;
            bool comboOn = combo != null && combo.Combo >= 2 && (fever == null || !fever.IsFever); // 피버 중에는 그 자리에 남은 시간 (FeverView)
            if (comboPanel.activeSelf != comboOn) comboPanel.SetActive(comboOn);
            if (comboOn)
                comboText.text = fever != null && fever.Enabled ? $"콤보 ×{combo.Combo}  <size=23>피버까지 {fever.ComboLeft}</size>" : $"뒤집기 콤보 ×{combo.Combo}";

            ChangeMaker cm = ui.Input.ChangeMaker;
            bool changeOn = cm != null && cm.IsActive;
            if (changePanel.activeSelf != changeOn) changePanel.SetActive(changeOn);
            if (changeOn)
                changeText.text = $"거스름돈 <color=#{ColorUtility.ToHtmlStringRGB(s.accent)}>{UIKit.Won(cm.Due)}</color>  ·  준 돈 {UIKit.Won(cm.Given)}" +
                                  $"\n<size=22>거스름돈 접시에서 1,000원·500원·100원을 눌러요 (남은 {UIKit.Won(cm.Remaining)})</size>";

            Weather weather = ui.Weather;
            bool snowOn = weather != null && weather.IsSnowing;
            if (snowBadge.gameObject.activeSelf != snowOn) snowBadge.gameObject.SetActive(snowOn);

            RushHour rush = ui.Rush;
            bool rushOn = rush != null && rush.IsRush;
            if (rushBadge.gameObject.activeSelf != rushOn) rushBadge.gameObject.SetActive(rushOn);
            if (rushOn)
            {
                rushText.text = $"러시 타임\n<size=24>값 +{Mathf.RoundToInt((rush.PriceBonus - 1f) * 100f)}%</size>";
                rushBadge.color = Color.Lerp(s.bad, s.accent, Mathf.PingPong(Time.unscaledTime * 2f, 1f));
            }

            FirstPersonCamera view = ui.Look;
            bool closeOn = view != null && view.IsCloseView;
            if (viewBadge.activeSelf != closeOn) viewBadge.SetActive(closeOn);
            if (closeOn) viewText.text = $"{view.CurrentViewName} 보기\n<size=20>휠 뒤로 · 오른쪽 클릭: 전체 보기</size>";

            UpdateTool();
            UpdateBanner(dt);
            UpdatePopups(dt);

            FirstPersonCamera look = ui.Look;
            bool released = look != null && look.IsReleasedByEscape && ui.Input.InputEnabled;
            if (escNotice.activeSelf != released) escNotice.SetActive(released);
        }

        // 5일 장사·시연: 오늘 매출 / 목표
        private void UpdateTarget(DayManager d)
        {
            int sales = d.TodaySales, target = d.TodayTarget;
            bool reached = target > 0 && sales >= target;
            salesCaption.text = "오늘 매출 / 목표";
            salesText.text = $"{UIKit.Won(sales)} <size=26>/ {UIKit.Won(target)}</size>";
            salesText.color = reached ? s.good : s.text;
            rentCaption.text = rentText.text = "";
            salesFill.color = reached ? s.good : s.accent;
            UIKit.SetFill(salesFill, target > 0 ? (float)sales / target : 0f);
            if (reached && !targetReachedShown)
            {
                targetReachedShown = true;
                ShowBanner("오늘 목표 매출 달성!", s.good);
            }
        }

        // 계속 장사: 오늘 매출 + 다음 자릿세 (빚이 있으면 합쳐서). 막대는 모은 돈(저금 + 오늘 매출)
        private void UpdateRent(DayManager d)
        {
            salesCaption.text = "오늘 매출";
            salesText.text = UIKit.Won(d.TodaySales);
            salesText.color = s.text;
            StallRent rent = ui.Rent;
            bool on = rent != null && rent.Enabled;
            if (!on)
            {
                rentCaption.text = rentText.text = "";
                UIKit.SetFill(salesFill, 0f);
                return;
            }
            int left = rent.DaysLeft(d.Day), needed = rent.Needed;
            bool enough = rent.Gathered >= needed;
            rentCaption.text = $"{(rent.Debt > 0 ? "빚+자릿세" : "자릿세")} {RentWhen(left)}";
            rentText.text = UIKit.Won(needed);
            rentText.color = enough ? s.good : left == 0 ? s.bad : s.text;
            salesFill.color = enough ? s.good : s.accent;
            UIKit.SetFill(salesFill, needed > 0 ? (float)rent.Gathered / needed : 1f);
        }

        /// <summary>"오늘", "내일", "3일 뒤"</summary>
        internal static string RentWhen(int daysLeft) => daysLeft <= 0 ? "오늘" : daysLeft == 1 ? "내일" : $"{daysLeft}일 뒤";

        /// <summary>가운데 알림을 잠깐 띄움. seconds를 안 정하면 GameUISettings.bannerSeconds</summary>
        public void ShowBanner(string message, Color color, float seconds = 0f)
        {
            bannerText.text = message;
            bannerPanel.rectTransform.sizeDelta = new Vector2(1000f, 110f + 43f * (message.Split('\n').Length - 1)); // 줄이 늘면 판도 높게
            bannerPanel.color = new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, 0.9f);
            bannerTimer = Mathf.Max(0.1f, seconds > 0f ? seconds : s.bannerSeconds);
        }

        /// <summary>평판이 바뀜 → 같은 프레임에 바뀐 것을 모아서 날짜 칸 아래에 +/− 표시</summary>
        public void OnReputationChanged(float delta) => pendingReputation += delta;

        private void UpdateReputation()
        {
            Reputation rep = ui.Reputation;
            if (rep == null) return;
            reputationText.text = Mathf.RoundToInt(rep.Value).ToString();
            if (rep.Stars != shownStars)
            {
                // 별이 바뀌면 날짜 칸을 살짝 튀게
                if (shownStars >= 0) dayPanelRect.localScale = Vector3.one * 1.12f;
                shownStars = rep.Stars;
                for (int i = 0; i < stars.Length; i++) stars[i].color = i < shownStars ? s.golden : new Color(1f, 1f, 1f, 0.22f);
            }

            int shown = Mathf.RoundToInt(pendingReputation);
            if (shown == 0) return;
            pendingReputation -= shown; // 반올림하고 남은 건 다음에 보탬
            Text t = UIKit.Label(root.transform, "ReputationPopup", $"평판 {(shown > 0 ? "+" : "")}{shown}", 30,
                shown > 0 ? s.good : s.bad, TextAnchor.MiddleLeft, FontStyle.Bold).WithShadow();
            var pos = new Vector2(40f, -168f);
            t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(240f, 40f));
            popups.Add(new Popup { text = t, basePos = pos });
        }

        /// <summary>돈통에 돈이 들어옴 → 매출 칸 아래에 +금액</summary>
        public void OnDeposited(int amount, int total)
        {
            if (!root.activeInHierarchy) return;
            Text t = UIKit.Label(root.transform, "Popup", "+" + UIKit.Won(amount), 34, s.good, TextAnchor.MiddleRight, FontStyle.Bold)
                .WithShadow();
            var pos = new Vector2(-40f, -160f);
            t.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), pos, new Vector2(300f, 44f));
            popups.Add(new Popup { text = t, basePos = pos });
            // 매출 칸을 살짝 튀게
            salesPanel.localScale = Vector3.one * 1.08f;
        }

        private void UpdateTool()
        {
            HandTool tool = ui.Input.CurrentTool;
            FillingType filling = tool.ToFilling();
            if (ui.Input.IsDragging) ShowTool("붕어빵 들고 있음", TitleArt.Fish());
            else if (tool == HandTool.Batter) ShowTool("반죽", UIIcons.Get(UIIcon.Batter));
            else if (filling != FillingType.None) ShowTool(GameUISettings.FillingName(filling), UIIcons.Get(UIIcons.Of(filling)));
            else ShowTool("빈손", null);
        }

        // 그림이 없으면(빈손) 옅은 동그라미
        private void ShowTool(string name, Sprite icon)
        {
            toolText.text = name;
            toolIcon.sprite = icon != null ? icon : TitleArt.Circle();
            toolIcon.color = icon != null ? Color.white : new Color(1f, 1f, 1f, 0.18f);
        }

        private void UpdateBanner(float dt)
        {
            if (bannerTimer > 0f) bannerTimer -= dt;
            float target = bannerTimer > 0f ? 1f : 0f;
            banner.alpha = Mathf.MoveTowards(banner.alpha, target, dt * 4f);
            salesPanel.localScale = Vector3.MoveTowards(salesPanel.localScale, Vector3.one, dt * 0.6f);
            dayPanelRect.localScale = Vector3.MoveTowards(dayPanelRect.localScale, Vector3.one, dt * 0.6f);
        }

        private void UpdatePopups(float dt)
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                Popup p = popups[i];
                p.age += dt;
                float t = p.age / PopupSeconds;
                if (t >= 1f)
                {
                    Object.Destroy(p.text.gameObject);
                    popups.RemoveAt(i);
                    continue;
                }
                p.text.rectTransform.anchoredPosition = p.basePos + new Vector2(0f, -t * 60f);
                Color c = p.text.color;
                c.a = 1f - t * t;
                p.text.color = c;
            }
        }

        private void ClearPopups()
        {
            foreach (Popup p in popups)
            {
                if (p.text != null) Object.Destroy(p.text.gameObject);
            }
            popups.Clear();
            pendingReputation = 0f;
            bannerTimer = 0f;
            banner.alpha = 0f;
        }
    }
}
