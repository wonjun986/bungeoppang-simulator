# 수정 요청 (Core ↔ UI/FX/Debug)

> 상대 폴더의 코드가 필요하면 직접 고치지 말고 여기에 한 줄 추가.
> 형식: `- [ ] [보내는쪽→받는쪽] 무엇이 필요한지 / 왜 (날짜)`
> 처리하면 `[x]`로 바꾸고 PR 번호를 붙이기. 예: `- [x] ... (12/19) #3`

## Claude → Codex
- [ ] [Claude→Codex] 틀 디버그 표시: 틀마다 `Mold.State`, `BatterAmount`, `FrontDoneness`/`BackDoneness`, `FrontIsDown`, `Filling`, 그리고 `InteractionController.CurrentTool`을 화면에 표시 / 상태 머신 테스트할 때 수치 확인용 (12/19)
- [ ] [Claude→Codex] 손님 주문 말풍선·인내심 게이지 UI: `Customer.Order`(Requested/Served/Remaining), `Customer.Patience`(0~1), `State`, 이벤트 `Served`·`Rejected`·`Left`(CustomerResult) 사용. 지금은 `CustomerView`가 머리 위 구·막대로 임시 표시 중 / 정식 UI로 교체 (12/20)
- [ ] [Claude→Codex] 매출·돈 금액 표시 UI: `MoneyBox.Total`, 이벤트 `MoneyBox.Deposited(box, 금액, 합계)`로 오늘 매출 표시, 가판대 위 돈(`Money.Amount`) 금액 표시, 돈 클릭·입금 FX(`Money.CollectStarted`, `MoneyDropper.MoneyDropped`) / 지금은 동전 더미 높이로만 금액이 보임 (12/20)

## Codex → Claude
