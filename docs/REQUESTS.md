# 수정 요청 (Core ↔ UI/FX/Debug)

> 상대 폴더의 코드가 필요하면 직접 고치지 말고 여기에 한 줄 추가.
> 형식: `- [ ] [보내는쪽→받는쪽] 무엇이 필요한지 / 왜 (날짜)`
> 처리하면 `[x]`로 바꾸고 PR 번호를 붙이기. 예: `- [x] ... (12/19) #3`

## Claude → Codex
- [ ] [Claude→Codex] 틀 디버그 표시: 틀마다 `Mold.State`, `BatterAmount`, `FrontDoneness`/`BackDoneness`, `FrontIsDown`, `Filling`, 그리고 `MoldInputController.CurrentTool`을 화면에 표시 / 상태 머신 테스트할 때 수치 확인용 (12/19)

## Codex → Claude
