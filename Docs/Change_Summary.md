# 프로젝트 변경 요약

## 2026-12-20 · 2단계 전 캐릭터와 오두막 보완

- [32방향 시선·보행](RedHood/DirectionWalk.mp4)과 전투 시트를 함께 수정했다. 앞·뒤 의상, 후드, 팔과 발의 방향을 조정했다.
- [오두막](RedHood/CottageFull.mp4)을 전경으로 바꾸고 할머니와 소녀, 창을 든 왕을 배치했다. 낡은 검은 바닥에 떨어져 있으며 숙여서 줍는다.
- 네발 늑대를 절반으로 줄이고 [지휘관](RedHood/PackRally.mp4)과 키 2배의 늑대인간 왕을 추가했다.
- [인수인계서](Handover.md#6-검증과-전달)에 자동 검사 77개와 녹화 조건을 정리했다. 보스 전용 공격과 빨간 망토의 주력 R은 후속 작업이다.

## 2026-12-20 · 1단계 오두막 회상과 동화

- [은발 소녀](RedHood/CottageResistance.png)가 늑대 왕에게 저항하는 장면을 실제 오두막에 배치했다. 현재로 돌아오면 검은 머리의 주인공이 두 대사를 하고 빨간 망토의 옷을 입으며 [검을 집어 든다](RedHood/CottageDraw.png).
- [오두막 전환](../Assets/_Project/Scripts/Zone/CottageCutscene.cs)에서 스킵 시점을 하나의 보행 시작 상태로 연결했다. 추격과 피격, HUD, 검과 가시 문, 전투방 조작 복귀를 함께 관리한다.
- [시트 제작 도구](../Tools/BakeCottage.ps1), [정상 재생](RedHood/CottageFull.mp4), [스킵 영상](RedHood/CottageSkip.mp4), [PlayMode 테스트](../Assets/_Project/Tests/PlayMode/CottageTests.cs)를 추가했다. [검증 결과](Handover.md#6-검증과-전달)는 EditMode 47/47, PlayMode 26/26이다.

## 2026-12-20 · 0단계 프로젝트 안정화

기준 커밋은 황혼 숲 HUD 반영본 `0af4d51`이다.

- [구역 진행](../Assets/_Project/Scripts/Zone/ZoneRun.cs)에서 보스 처치와 플레이어 사망을 한 번만 처리한다. 같은 프레임에 둘 다 쓰러지면 클리어 횟수가 늘지 않는다. 종료 시 진행 중인 공격과 투사체를 정리한다.
- [영구 기록](../Assets/_Project/Scripts/Common/SaveSystem.cs)에 버전과 파일 교체 및 복구 절차를 추가했다. 기록을 저장하지 못해도 플레이어는 시련의 방으로 복귀한다.
- [던전 규칙](../Assets/_Project/Scripts/Zone/ZoneRules.cs)이 일반 전투방 5~7개와 보스방 1개를 직접 만든다. 스토리방과 휴식방을 만들었다가 제거하던 단계를 없앴다.
- [빌드 설정](../ProjectSettings/EditorBuildSettings.asset)에서 사라진 전역 입력 에셋 참조를 제거했다. 기존 씬별 조작과 키 배치는 유지한다.
- [검증 결과](Handover.md#6-검증과-전달)는 EditMode 47개와 PlayMode 13개 통과다. 회상 연출과 2페이즈 분기, 런 이어하기는 [후속 작업](Combat_Roadmap.md)에 남겨 두었다.

## 이전 변경 · 황혼 숲 HUD 반영

`5f55e30`에서 `0af4d51`까지의 변경 내역이다.

### 제목

```text
feat(run): 빨간 망토 황혼 숲 잠입과 동화 전환, 32방향 전투 및 HUD 구현
```

### 본문

```text
- 체스판을 빌드에서 제외하고 시련의 방에서 황혼 숲으로 직행하도록 변경
- 늑대 순찰, 지형별 시야 차단, 경계 누적, 화면 밖 증원과 추격 구현
- 오두막 자동 진입, 회상 스킵, 빨간 망토 동화와 필수 보행을 순차 전투방에 연결
- Input System 기반 이동과 조준 분리, 32방향 보행·회피와 단검 5연타 개편
- 1타 돌파 후 적중 대상 연계 조준, 빨간 망토 대검·정면 패링과 반격 적용
- 전투 효과와 투사체 재사용, 단검 휘두르기·타격 효과음 10종 제거
- Run 편집 화면에 실제 숲·주인공·HUD 배치 및 시작 카메라 정렬 메뉴 추가
- 장 제목, 거리별 자막, 경계·입구 안내, 루비 체력바와 참격 쿨다운 아이콘 적용
- 보행·전투 시트 생성 도구, 회귀 테스트, 기획서와 인수인계 자료 갱신
```

### 포함 범위 확인

- 새 파일 중 [입력 액션](../Assets/_Project/Resources/DongHwa.inputactions), [Flash 시트와 프레임 좌표](../Assets/_Project/Art/Flash), [숲 및 HUD](../Assets/_Project/Art/RedHood), 추가 스크립트와 Unity .meta, [생성 도구](../Tools), Docs 안의 신규 문서와 미리보기를 확인한다.
- 이전 음원 삭제와 연결 해제를 함께 반영한다. ChessBoard 씬 파일은 보관 상태다. SaveSystem 변경으로 런 이어하기가 추가되지는 않았다.
- 루비 HUD 반영본에서 EditMode 34개, PlayMode 9개 통과. 1280×720 [준비](RubyReady.png)와 [피격·쿨다운](RubyCooldown.png)은 Unity 카메라로 상태를 지정해 렌더링한 예시다.
- 회상 전용 연출, 분기형 2페이즈, 늑대 왕 전용 패턴, 완전 동화와 임시 저장은 [후속 작업](Combat_Roadmap.md)이다.
