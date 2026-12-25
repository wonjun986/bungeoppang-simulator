using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 집에 가는 길·집 안 화면 (GameUI가 만들고 매 프레임 Tick). HomeTrip의 상태만 읽음.
    /// - 위: 지금 할 일 ("집에 가요" / "자고 2일차 장사하기"), 아래: 조작법
    /// - 가서 누를 곳(집 문·이불) 위치 표시. 화면 밖이면 화면 끝에 방향 화살표, 바로 앞에서 조준하면 숨김 (조준 안내가 대신)
    /// - 문을 열고 들어갈 때·잘 때 화면 어둡게 (다른 화면보다 위에 그려지게 GameUI가 맨 나중에 만듦)
    /// </summary>
    internal class HomeView
    {
        private const float MarkerMargin = 150f;
        private const float TopMargin = 200f; // 위 안내 칸과 겹치지 않게

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform root;
        private readonly Text goalText;
        private readonly RectTransform marker;
        private readonly Text markerText;
        private readonly Image fade;
        private readonly Text fadeText;

        /// <summary>문·이불 위치 표시 (방 이름표가 피함)</summary>
        public RectTransform Marker => marker;

        public HomeView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            root = UIKit.Rect("Home", canvas).Stretch();

            Image goal = UIKit.Panel(root, "Goal", s.panel);
            goal.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(940f, 116f));
            goalText = UIKit.Label(goal.transform, "Text", "", 38, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            goalText.rectTransform.Stretch(8f);

            Image hint = UIKit.Panel(root, "Hint", new Color(0f, 0f, 0f, 0.35f));
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(900f, 44f));
            UIKit.Label(hint.transform, "Text", s.homeControlsHint, 24, new Color(1f, 1f, 1f, 0.92f)).rectTransform.Stretch(4f);

            Image m = UIKit.Panel(root, "Marker", s.accent);
            marker = m.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 56f));
            markerText = UIKit.Label(m.transform, "Text", "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            markerText.rectTransform.Stretch(4f);
            root.gameObject.SetActive(false);

            fade = UIKit.Panel(canvas, "Fade", Color.black, roundedCorners: false);
            fade.rectTransform.Stretch();
            fadeText = UIKit.Label(fade.transform, "Text", "", 56, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            fadeText.rectTransform.Stretch();
            fade.gameObject.SetActive(false);
        }

        public void Tick()
        {
            HomeTrip home = ui.Home;
            if (home == null) return;

            bool dark = home.Fade > 0.001f;
            if (fade.gameObject.activeSelf != dark) fade.gameObject.SetActive(dark);
            if (dark)
            {
                fade.color = new Color(0f, 0f, 0f, home.Fade);
                fadeText.text = home.FadeText;
                fadeText.color = new Color(s.text.r, s.text.g, s.text.b, home.Fade);
            }

            ClickSpot target = home.Target;
            bool paused = ui.Pause != null && ui.Pause.IsPaused;
            bool show = target != null && !paused && !ui.RoomWindowOpen;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            DayManager d = ui.DayManager;
            goalText.text = d.Phase == GamePhase.GoingHome
                ? $"{d.Day}일차 장사 끝! {(ui.CatFriend != null && ui.CatFriend.IsFriend ? "고양이랑 같이 " : "")}집에 가요\n<size=26>오른쪽 골목으로 걸어가서 집 문을 눌러요</size>"
                : $"집에서 쉬는 중\n<size=26>{Shopping}{d.Day + 1}일차 장사 시작</size>";
            bool aiming = ui.Input.AimTarget == target;
            if (marker.gameObject.activeSelf == aiming) marker.gameObject.SetActive(!aiming);
            if (!aiming) PlaceMarker(target);
        }

        private string Shopping
        {
            get
            {
                bool decorate = ui.Shop != null && ui.Shop.IsOpen && ui.Shop.OwnedCount < ui.Shop.Items.Count;
                bool upgrade = ui.Workshop != null && ui.Workshop.CanOpen && ui.Workshop.TotalLevel < ui.Workshop.TotalMaxLevel;
                if (!decorate && !upgrade) return "이불을 누르면 자고 ";
                string what = decorate && upgrade ? "집 꾸미기·포장마차 강화" : decorate ? "집 꾸미기" : "포장마차 강화";
                return $"이름표를 눌러 {what}  ·  이불을 누르면 ";
            }
        }

        // 보이면 그 위에, 화면 밖이면 가까운 쪽 끝에 화살표
        private void PlaceMarker(ClickSpot target)
        {
            Camera cam = ui.Camera;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(target.MarkerPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out Vector2 local);
            float halfW = root.rect.width * 0.5f - MarkerMargin;
            float halfH = root.rect.height * 0.5f - MarkerMargin;

            bool onScreen = sp.z > 0.1f && Mathf.Abs(local.x) <= halfW;
            if (onScreen)
            {
                markerText.text = $"{target.Label} ▼";
                marker.anchoredPosition = new Vector2(local.x, Mathf.Clamp(local.y, -halfH, root.rect.height * 0.5f - TopMargin));
                return;
            }
            Vector3 dir = target.MarkerPosition - cam.transform.position;
            bool right = Vector3.Dot(dir, cam.transform.right) >= 0f;
            markerText.text = right ? $"{target.Label} ▶" : $"◀ {target.Label}";
            marker.anchoredPosition = new Vector2(right ? halfW : -halfW, 0f);
        }
    }
}
