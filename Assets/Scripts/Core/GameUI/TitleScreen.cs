using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 타이틀 화면 꾸미기 (ScreenView가 씀).
    /// - 카드 위: 포장마차 천막 (빨강·크림 줄무늬, 끝이 둥글게)
    /// - 김이 모락모락 나는 붕어빵 그림 두 개 + 외곽선 제목, 리본 모양 부제목
    /// - 번호 동그라미가 붙은 하는 법, 입체 버튼 (마우스를 올리면 커짐, 하루 길이 안내를 버튼 안에)
    /// - 뒤쪽: 화면 가장자리 어둡게 + 눈송이
    /// 움직임은 Animate (게임 시간과 상관없이). 수치·색은 GameUISettings "타이틀 꾸미기"
    /// </summary>
    internal class TitleScreen
    {
        private const float CardWidth = 1180f;
        private const int Stripes = 16;

        private struct Flake
        {
            public RectTransform rt;
            public Vector2 pos;
            public float speed, sway, phase;
        }

        private struct Puff
        {
            public RectTransform rt;
            public Image image;
            public float offset, x;
        }

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject backdrop;
        private readonly List<Flake> flakes = new List<Flake>();
        private readonly List<(RectTransform rt, float phase)> fishes = new List<(RectTransform, float)>();
        private readonly List<Puff> puffs = new List<Puff>();
        private readonly System.Action pickSave;
        private RectTransform titleText;

        /// <summary>pickSave: 저장한 계속 장사가 있을 때 "계속 장사"를 누르면 (이어서 할지 고르는 화면)</summary>
        public TitleScreen(GameUI ui, Transform overlay, System.Action pickSave)
        {
            this.ui = ui;
            this.pickSave = pickSave;
            s = ui.Settings;

            // 카드 뒤 (overlay의 첫 자식이라 카드보다 먼저 그려짐)
            RectTransform root = UIKit.Rect("TitleBackdrop", overlay).Stretch();
            backdrop = root.gameObject;

            Image vignette = UIKit.Panel(root, "Vignette", Color.white, roundedCorners: false);
            vignette.sprite = TitleArt.Vignette();
            vignette.rectTransform.Stretch();

            RectTransform snow = UIKit.Rect("Snow", root).Stretch();
            for (int i = 0; i < s.titleSnowflakes; i++)
            {
                Image img = UIKit.Panel(snow, "Flake", new Color(1f, 1f, 1f, Random.Range(0.35f, 0.85f)), roundedCorners: false);
                img.sprite = TitleArt.SoftCircle();
                float size = Random.Range(8f, 22f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                var f = new Flake
                {
                    rt = img.rectTransform,
                    pos = new Vector2(Random.value, Random.value),
                    speed = Random.Range(0.025f, 0.07f) * (size / 15f),
                    sway = Random.Range(8f, 26f),
                    phase = Random.Range(0f, 10f)
                };
                f.rt.anchorMin = f.rt.anchorMax = f.pos;
                flakes.Add(f);
            }
            backdrop.SetActive(false);
        }

        public void SetShown(bool shown)
        {
            if (backdrop.activeSelf != shown) backdrop.SetActive(shown);
        }

        /// <summary>카드 안에 타이틀 내용을 만듦 (ScreenView가 카드를 비운 뒤 부름)</summary>
        public void Build(RectTransform card)
        {
            fishes.Clear();
            puffs.Clear();
            card.sizeDelta = new Vector2(CardWidth, card.sizeDelta.y);
            card.anchoredPosition = new Vector2(0f, -40f); // 천막이 위로 튀어나와서 조금 내림

            Awning(card);
            TitleRow(card);
            Ribbon(card);
            Steps(card);

            DaySettings ds = ui.DayManager.Settings;
            RectTransform row = UIKit.Rect("Buttons", card);
            UIKit.Row(row.gameObject, 22f, expandWidth: false);
            row.Layout(preferredHeight: 124f);
            BigButton(row, $"{ds.DayCountFor(false)}일 장사", $"하루 {Mathf.RoundToInt(ds.DayLength(false))}초 · 날마다 목표 매출",
                s.accent, () => ui.DayManager.StartNextDay());
            if (ui.DayManager.Endless != null)
            {
                bool saved = ui.Save != null && ui.Save.HasSave;
                BigButton(row, "계속 장사", saved ? $"{ScreenView.SavedWhere(ui.Save.Found)}부터 이어서" : $"날짜 제한 없음 · {ui.DayManager.Endless.rentEveryDays}일마다 자릿세",
                    s.snow, saved ? pickSave : () => ui.DayManager.StartEndless());
            }
            BigButton(row, "시연 모드", $"하루 {Mathf.RoundToInt(ds.DayLength(true))}초 · {ds.DayCountFor(true)}일 · 목표 낮춤",
                s.good, () => ui.DayManager.StartDemo());

            UIKit.Label(card, "Footer", s.titleFooter, 22, s.cardText * 0.75f);
        }

        // ---- 조각 ----
        private void Awning(RectTransform card)
        {
            RectTransform a = UIKit.Rect("Awning", card);
            a.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            const float overhang = 60f;
            float w = (CardWidth + overhang) / Stripes;
            // 카드 위쪽에 붙임: 둥근 끝이 카드 위로 14만큼 내려옴
            a.anchorMin = new Vector2(0f, 1f);
            a.anchorMax = new Vector2(1f, 1f);
            a.pivot = new Vector2(0.5f, 0f);
            a.sizeDelta = new Vector2(overhang, 118f);
            a.anchoredPosition = new Vector2(0f, -14f);

            for (int i = 0; i < Stripes; i++)
            {
                Color c = i % 2 == 0 ? s.awning : s.awningLight;
                Image stripe = UIKit.Panel(a, $"Stripe{i}", c, roundedCorners: false);
                RectTransform rt = stripe.rectTransform;
                rt.anchorMin = new Vector2((float)i / Stripes, 0f);
                rt.anchorMax = new Vector2((float)(i + 1) / Stripes, 1f);
                rt.offsetMin = new Vector2(0f, w * 0.5f);
                rt.offsetMax = new Vector2(0f, -14f);

                Image scallop = UIKit.Panel(stripe.transform, "Scallop", c, roundedCorners: false);
                scallop.sprite = TitleArt.Circle();
                scallop.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, w));
                var shadow = scallop.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.22f);
                shadow.effectDistance = new Vector2(0f, -6f);
            }

            // 천막을 거는 막대
            Image rod = UIKit.Panel(a, "Rod", s.upgradeCard);
            RectTransform r = rod.rectTransform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(20f, 22f);
            r.anchoredPosition = Vector2.zero;
        }

        private void TitleRow(RectTransform card)
        {
            RectTransform row = UIKit.Rect("TitleRow", card);
            UIKit.Row(row.gameObject, 20f, expandWidth: false);
            row.Layout(preferredHeight: 122f);

            Fish(row, false, 0f);
            // 붕어빵 그림 두 개와 한 줄에 들어가는 크기. 폭이 모자라도 줄을 꺾지 않음
            Text title = UIKit.Label(row, "Title", s.gameTitle, 84, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.42f, 0.2f, 0.07f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
            shadow.effectDistance = new Vector2(0f, -7f);
            titleText = title.rectTransform;
            Fish(row, true, 1.7f);
        }

        /// <summary>붕어빵 그림 + 위로 올라가는 김 세 줄기</summary>
        private void Fish(RectTransform row, bool mirrored, float phase)
        {
            RectTransform holder = UIKit.Rect(mirrored ? "FishRight" : "FishLeft", row);
            holder.Layout(preferredWidth: 128f);

            for (int k = 0; k < 3; k++)
            {
                Image puff = UIKit.Panel(holder, "Steam", new Color(1f, 1f, 1f, 0f), roundedCorners: false);
                puff.sprite = TitleArt.SoftCircle();
                puff.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
                puffs.Add(new Puff { rt = puff.rectTransform, image = puff, offset = k / 3f + phase * 0.13f, x = (k - 1) * 22f });
            }

            Image img = UIKit.Panel(holder, "Fish", Color.white, roundedCorners: false);
            img.sprite = TitleArt.Fish();
            img.preserveAspect = true;
            RectTransform rt = img.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 90f));
            if (mirrored) rt.localScale = new Vector3(-1f, 1f, 1f);
            fishes.Add((rt, phase));
        }

        private void Ribbon(RectTransform card)
        {
            RectTransform wrap = UIKit.Rect("Ribbon", card);
            wrap.Layout(preferredHeight: 58f);
            Image pill = UIKit.Panel(wrap, "Pill", s.upgradeCard);
            Text text = UIKit.Label(pill.transform, "Text", s.gameSubtitle, 30, s.text);
            float width = text.preferredWidth + 110f;
            pill.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 58f));
            text.rectTransform.Stretch();
            // 양 끝 점
            for (int side = -1; side <= 1; side += 2)
            {
                Image dot = UIKit.Panel(pill.transform, "Dot", s.accent, roundedCorners: false);
                dot.sprite = TitleArt.Circle();
                dot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(side * (width * 0.5f - 28f), 0f), new Vector2(14f, 14f));
            }
        }

        private void Steps(RectTransform card)
        {
            Image panel = UIKit.Panel(card, "Steps", s.titleStepsPanel);
            UIKit.Column(panel.gameObject, 8f, new RectOffset(40, 40, 22, 22), TextAnchor.UpperLeft);
            int n = 0;
            foreach (string raw in s.howToPlay.Split('\n'))
            {
                string line = Regex.Replace(raw.Trim(), @"^\d+[\.\)]\s*", ""); // "1. " 같은 번호는 동그라미로
                if (line.Length == 0) continue;
                n++;
                RectTransform row = UIKit.Rect($"Step{n}", panel.transform);
                UIKit.Row(row.gameObject, 18f, expandWidth: false).childAlignment = TextAnchor.MiddleLeft;
                row.Layout(preferredHeight: 40f);

                Image badge = UIKit.Panel(row, "Badge", s.accent, roundedCorners: false);
                badge.sprite = TitleArt.Circle();
                badge.Layout(preferredWidth: 40f);
                UIKit.Label(badge.transform, "Number", n.ToString(), 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold)
                    .rectTransform.Stretch();

                Text text = UIKit.Label(row, "Text", line, 27, s.cardText, TextAnchor.MiddleLeft);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }

        /// <summary>입체 버튼: 아래 진한 받침 + 위 버튼 면 + 윗부분 반짝임. 마우스를 올리면 커짐</summary>
        private void BigButton(RectTransform row, string label, string caption, Color color, System.Action action)
        {
            RectTransform holder = UIKit.Rect(label, row);
            holder.Layout(preferredWidth: 330f);
            holder.gameObject.AddComponent<UIHoverScale>();

            Image lip = UIKit.Panel(holder, "Lip", Color.Lerp(color, Color.black, 0.32f));
            lip.rectTransform.Stretch();
            var shadow = lip.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
            shadow.effectDistance = new Vector2(0f, -5f);

            Button b = UIKit.Button(holder, "Face", null, 0, color, Color.white, () => ui.Click(action));
            var face = (RectTransform)b.transform;
            face.Stretch();
            face.offsetMin = new Vector2(0f, 9f);

            Image shine = UIKit.Panel(face, "Shine", new Color(1f, 1f, 1f, 0.12f));
            shine.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.offsetMin = new Vector2(8f, 0f);
            shine.rectTransform.offsetMax = new Vector2(-8f, -6f);

            Text text = UIKit.Label(face, "Text", $"{label}\n<size=22>{caption}</size>", 42, Color.white).WithShadow(2f);
            text.lineSpacing = 0.92f;
            text.rectTransform.Stretch(6f);
        }

        // ---- 움직임 ----
        public void Animate(float t, float dt)
        {
            for (int i = 0; i < flakes.Count; i++)
            {
                Flake f = flakes[i];
                f.pos.y -= f.speed * dt;
                if (f.pos.y < -0.03f)
                {
                    f.pos.y = 1.03f;
                    f.pos.x = Random.value;
                }
                f.rt.anchorMin = f.rt.anchorMax = f.pos;
                f.rt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.8f + f.phase) * f.sway, 0f);
                flakes[i] = f;
            }

            foreach ((RectTransform rt, float phase) in fishes)
            {
                if (rt == null) continue;
                rt.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 1.7f + phase) * 5f);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f + phase) * 5f);
            }

            foreach (Puff p in puffs)
            {
                if (p.rt == null) continue;
                float k = Mathf.Repeat(t / 2.6f + p.offset, 1f);
                p.rt.anchoredPosition = new Vector2(p.x + Mathf.Sin(k * 6f + p.offset * 10f) * 8f, 30f + k * 84f);
                p.rt.localScale = Vector3.one * (0.5f + k * 0.9f);
                // 크림색 카드 위라 흰색이면 안 보여서 연한 회갈색 김
                p.image.color = new Color(0.84f, 0.77f, 0.7f, Mathf.Sin(k * Mathf.PI) * 0.6f);
            }

            if (titleText != null) titleText.localScale = Vector3.one * (1f + Mathf.Sin(t * 1.4f) * 0.012f);
        }
    }
}
