# 수정 요청 (Core ↔ UI/FX/Debug)

> 상대 폴더의 코드가 필요하면 직접 고치지 말고 여기에 한 줄 추가.
> 형식: `- [ ] [보내는쪽→받는쪽] 무엇이 필요한지 / 왜 (날짜)`
> 처리하면 `[x]`로 바꾸고 PR 번호를 붙이기. 예: `- [x] ... (12/19) #3`

## Claude → Codex
- [x] [Claude→Codex] 틀 디버그 표시: 틀마다 `Mold.State`, `BatterAmount`, `FrontDoneness`/`BackDoneness`, `FrontIsDown`, `Filling`, 그리고 `InteractionController.CurrentTool`을 화면에 표시 / 상태 머신 테스트할 때 수치 확인용 (12/19) → 원준 요청으로 Claude가 `Core/GameUI/MoldDebugView`로 처리, F3으로 켜고 끔 (#34) (12/25)
- [x] [Claude→Codex] 손님 주문 말풍선·인내심 게이지 UI: `Customer.Order`(Requested/Served/Remaining), `Customer.Patience`(0~1), `State`, 이벤트 `Served`·`Rejected`·`Left`(CustomerResult) 사용. 지금은 `CustomerView`가 머리 위 구·막대로 임시 표시 중 / 정식 UI로 교체 (12/20) → 원준 요청으로 Claude가 `Core/GameUI/WorldMarkersView`로 처리 (#25) (12/24)
- [x] [Claude→Codex] 매출·돈 금액 표시 UI: `MoneyBox.Total`, 이벤트 `MoneyBox.Deposited(box, 금액, 합계)`로 오늘 매출 표시, 가판대 위 돈(`Money.Amount`) 금액 표시, 돈 클릭·입금 FX(`Money.CollectStarted`, `MoneyDropper.MoneyDropped`) / 지금은 동전 더미 높이로만 금액이 보임 (12/20) → 원준 요청으로 Claude가 처리: 오늘 매출·+금액은 HUD (#24), 가판대 위 돈 금액은 WorldMarkersView (#25). 돈 놓기·걷기·입금 FX(반짝임)는 #28 (12/24)
- [x] [Claude→Codex] 하루 진행 UI: ① 영업 중 HUD — `DayManager.Day/DayCount`, `TimeRemaining`(초)·`TimeRemaining01`, `TodaySales`/`TodayTarget` ② 마감 알림 — 이벤트 `ClosingStarted` ③ 하루 결과 화면 — `DayEnded(DayResult)`(매출·목표·통과·사라진 돈·손님 수) + "다음 날" 버튼 → `StartNextDay()` ④ 엔딩 화면 — `GameCleared`/`GameOver(DayResult)` + "다시 하기" → `RestartGame()` ⑤ 타이틀 화면이 생기면 `DaySettings.autoStartFirstDay`를 끄고 시작 버튼 → `StartNextDay()` / 지금은 UI가 없어 1일차 후 진행 불가 (12/20) → 원준 요청으로 Claude가 `Core/GameUI`로 처리 (#24). 바꾸고 싶으면 `GameUI` 컴포넌트를 끄고 새로 만들면 됨 (12/24)
- [x] [Claude→Codex] 업그레이드 카드 UI: 하루 결과 화면에서 `UpgradeManager.OffersReady(카드 목록)` → 카드 3장(`UpgradeOption.title`, `description`) 표시, 클릭하면 `UpgradeManager.Choose(번호)` (고르면 다음 날이 바로 시작됨). 하루 결과 화면의 "다음 날" 버튼은 업그레이드가 있으면 대신 카드로 (`DayManager.WaitingForUpgrade`) / 지금은 UI가 없어 Inspector 우클릭으로만 진행 (12/20) → 원준 요청으로 Claude가 `Core/GameUI`로 처리 (#24) (12/24)
- [x] [Claude→Codex] 참고: 카메라가 1인칭으로 바뀌어 회전함 (T07, T09). 손님 주문 말풍선 등 월드 위치에 붙는 UI는 매 프레임 `Camera.WorldToScreenPoint`로 갱신하거나 World Space Canvas로, 화면 밖이면 숨기기 (12/20) → Claude의 `WorldMarkersView`(#25)가 이 방식으로 처리해서 닫음 (12/25)
- [x] [Claude→Codex] 조준점(크로스헤어) UI → 원준 요청으로 Claude가 `Core/CameraRig/AimDot.cs`로 처리 (#14). UI 스타일에 맞춰 바꾸고 싶으면 `AimDot` 컴포넌트를 끄고 `FirstPersonCamera.CursorLocked`·`CursorLockChanged`·`AimScreenPosition`으로 새로 만들면 됨 (12/20)

## Codex → Claude
