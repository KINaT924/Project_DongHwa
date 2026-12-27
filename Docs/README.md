# 동화 | 2026년 12월 27일 빨간 망토 데모

**현재 기준**　12월 27일 `b3b0b73` 이후 긴급 복구부터 씬 편집과 파일 정리까지 반영했다. [오늘 변경 요약과 커밋 문안](Change_Summary.md#2026-12-27-작업-요약) · [인수인계서](Handover.md) · [확정 사항](Demo_Decisions.md#확정된-방향)

- **편집**　Unity 6000.3.8f1에서 **DongHwa → 씬 작업실**을 열면 다섯 씬을 플레이 전에 수정할 수 있다. [씬별 사용법과 화면](Scene_Editing.md)을 참고한다.
- **실행**　처음부터 확인할 때는 Title을 연다. 로컬 Windows 확인본은 `Builds/SceneWork/Win64/DongHwa.exe`다. 빌드와 검사 로그는 Git에 포함되지 않는다.
- **검증**　[Unity 307건과 Windows 가상 입력 6판](Demo_Release_QA.md#씬-편집-후-회귀-검사)을 확인했다. [다음 검수](Combat_Roadmap.md#다음-세션-체크리스트)는 편집값 저장과 재열기, 실물 장치, 초행자 플레이, Steam 설치다.

## 구현과 공개 목표

| 구간 | 12월 27일 최종 작업본 | 공개 데모 기준 |
|---|---|---|
| 시작과 카드 | Title → Tutorial → TrialHall. 뒷면 6장 중 3장을 차례로 고른 뒤 별도로 입장한다. | 첫 공개는 어디를 골라도 빨간 망토다. 나머지 두 이야기와 최종 시련은 본편 범위다. |
| 오두막 | 기본형으로 눈을 뜨고 주변을 살핀 뒤 위쪽 제단으로 걷는다. | 제단에서 대검·한손검·쌍검 중 하나를 확정하면 흰빛 속에서 동화되고 북문이 열린다. 한 판 동안 검을 바꿀 수 없다. |
| 숲 | 기본 교전 34곳과 우물가 빈터·상점·왕의 방 각 1곳. 직행·우회, 두 대장간, 세 이야기 장소가 있다. | 각성은 승리 조건이 아니다. [도축장과 상자 추첨](Demo_Progression.md#도축장과-상자-추첨)은 2단계에서 분리했다. |
| 승리 | 마지막 무기에서 나온 [빨간 망토의 유령](Demo/Farewell/World04_Bow.png)이 감사 인사를 하고 모험가의 몸으로 흡수된다. [결과](Demo/Farewell/Results1.png)에서 기다린다. | 왕의 방에서 한 번만 전수한다. 결과는 재도전·타이틀·종료 중 하나를 선택한다. |
| 실패와 포기 | 체력 0이면 패배가 확정된다. 동시 사망도 패배다. 2.7초 후 카드 테이블로 돌아간다. | 실패는 전수와 승리 결과를 건너뛰고 다시 세 장을 뽑는다. 포기를 확인하면 타이틀로 간다. |
| 저장 | 승리마다 완료 횟수 +1. 전투 중 앱을 닫으면 현재 도전이 끝난다. | 판 진행은 완료 횟수만 저장한다. 기록관·개별 도전 기록·이어하기는 후속이다. 설정과 서장 스킵 해금은 별도다. |

**20분은 초회 완주 목표**다. 새 게임 시작부터 결과 화면이 열릴 때까지 잰다. 첫 실패와 재도전 시간은 따로 기록한다.

## 분야별 기준 문서

| 판단할 내용 | 먼저 읽을 문서 | 확인 근거 |
|---|---|---|
| 범위·한 판의 흐름 | [데모 기획서](Demo_Design.md) · [확정 사항과 시험값](Demo_Decisions.md) | [카드와 여정](../Assets/_Project/Scripts/Common/TrialDeck.cs) · [시련의 방 설정](../Assets/_Project/Scenes/TrialHall.unity) |
| 대본·시점·동화 | [스토리](Story_Dungeon.md) · [프롤로그 연출](Tutorial_Art_Brief.md) · [오두막과 교전](RedHood/Phase1.md) | [제단 동화](../Assets/_Project/Scripts/Zone/Cottage/CottageCutscene.cs) · [제단 검사](../Assets/_Project/Tests/PlayMode/CottageTests.cs) |
| 전투·왕 | [전투 수치](Combat_Design.md) · [왕의 결전](Demo_Boss.md) | [플레이어](../Assets/_Project/Scripts/Zone/Player/Player.cs) · [왕](../Assets/_Project/Scripts/Zone/King/KingBattle.cs) |
| 지도·드롭·재도전 | [진행과 보상](Demo_Progression.md) | [지도](../Assets/_Project/Scripts/Zone/Map/TrialMap.cs) · [편성·보상](../Assets/_Project/Scripts/Zone/Encounters/WoodsEncounter.cs) · [종료](../Assets/_Project/Scripts/Zone/Flow/ZoneRun.cs) |
| 얼굴·복장·실루엣 | [아트 기준](Art_Concept.md) · [8방향 동작 비교](Demo/Carry/Index.html) · [전투 기록](Demo/Combat152/README.md) | [Pixel152 표시](../Assets/_Project/Scripts/Common/StrideView.cs) · [원화 제작 기록](Demo/ArtSources.md) |
| 검증·인계 | [출시 검증표](Demo_Release_QA.md) · [인수인계](Handover.md) · [변경 이력](Change_Summary.md) | [종료 검사](../Assets/_Project/Tests/PlayMode/RunEndTests.cs) · [0단계 결과](Handover.md#0단계-회귀-검사) |

기획 변경은 의사결정 기록과 해당 분야 문서, 검증표, 인수인계서를 함께 갱신한다. 기획과 실제 동작이 다르면 양쪽을 구분하고 재현 조건을 남긴다. 수치와 실제 조작은 해당 코드와 검사를 대조한다. 대사·동작 시안과 조정 중인 수치는 기획자 승인 전까지 확정으로 올리지 않는다.

## 단계와 완료 기준

| 단계 | 상태 | 완료 기준 |
|---|---|---|
| 0 · 긴급 복구 | 완료 | 충돌 정리, 활성 씬 5개, Unity 편집 115개·플레이 171개 통과 |
| 1 · 기획서와 문서 통일 | 완료 | 기준 문서와 과거 자료를 구분하고, 결정 05·37·38 및 현재 동작과 목표의 차이를 기록 |
| 2 · 전체 동작 검증 | 자동 검증 완료 | 타이틀부터 왕까지 입력으로 진행했다. 사망·포기·재도전과 도축장 선행 경로는 [2단계 검증 기록](Handover.md#2단계-동작-검증)을 참조한다. |
| 3 · 그래픽 검수 | 수정·자동 검사 완료 | [세 검과 후드의 8방향](Demo/Carry/Directions.png), 발 디딤과 구르기, 동화 직후의 검과 왕의 첫 화면을 수정했다. [실기 검수](Demo_Release_QA.md#방향과-얼굴-픽셀)는 남아 있다. |
| 4 · 배포 안정화 | 구현·자동 검증 완료 | [Windows 검증 기록](Handover.md#4단계-배포-안정화)과 [공개 전 확인](Demo_Release_QA.md#공개-필수-결말과-저장)을 구분한다. 실물 장치, 초회 플레이와 Steam 설치 검수는 남아 있다. |
| 5 · 플레이테스트 | 내부 검수 및 수정 | [창 조작과 완주 기록](Handover.md#5단계-플레이테스트)에서 결말과 조작을 확인했다. 외부 초행자와 실물 장치 검수, Steam 설치는 남아 있다. |
| 후속 · 그래픽과 씬 편집 | 내부 검증 완료 | [종료 버퍼 경고 수정](Handover.md#그래픽-경고-후속-검수) 후 [씬 작업실](Scene_Editing.md)과 파일 정리를 반영했다. Direct3D 12 진단 정보 조회 경고 1건이 남았다. |

## 보존 자료 사용법

아래는 기능별 제작 당시의 기록이다. 당시 시험값, 화면, 테스트 수, 실행 파일은 해당 버전에 한정한다. `Builds/` 경로는 로컬 산출물의 위치를 뜻하며 Git으로 전달되지 않는다.

- **기능별 기록**　[타이틀](Nocturne.md) · [카드와 숲 UI](Velvet.md) · [숲 확장](WildWoods.md) · [상자와 추격](CrimsonHunt.md) · [세 검과 거래](BriarHunt.md) · [탐색 실험](Pathfinder.md) · [사냥터](Thicket.md) · [고유 장소와 각성](Vesper.md) · [공명](Gloam.md) · [붉은 숲](Bramble.md)
- **그림의 출처**　[카드와 UI](VelvetArt.md) · [사냥터](ThicketArt.md) · [대장간](VesperArt.md) · [지형](GloamArt.md) · [식생과 동작](BrambleArt.md)
- **당시 관찰 및 제안**　[버전별 플레이](Demo_Playtest.md) · [세 검 QA](BriarHuntQA.md) · [공개 전 개선 제안](RedHood_PublicDemo_Review.md)
- **독립 실험과 폐기안**　[HuntingCamp](HuntingCamp.md)는 단검으로 시작하는 전투 시험 씬이다. Run 안의 사냥꾼의 야영지와 구분한다. [체스판](ChessBoard_Art_Brief.md)은 [별도 보관](../Archive/BeforeSceneEditing)하고 빌드 목록에서 뺐다. [과거 잠입](RedHood/Phase1.md#폐기된-잠입-실험)의 필수 회상·검 획득·자동 보행과 32방향 시트는 현행 데모에 적용하지 않는다.
