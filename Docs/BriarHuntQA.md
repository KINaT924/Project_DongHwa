# 빨간 망토 데모 플레이 기록

> **보존 자료**　아래 수치와 검증 결과는 이 버전의 제작 당시 기록이다. 현재 구현과 공개 목표는 [12월 27일 데모 기준](README.md)에서 확인한다. `Builds/` 아래 경로는 이번 복구본에 없는 당시의 로컬 산출물이다.

[조작과 성장 규칙](BriarHunt.md) · 1분 45초 하이라이트 (`Builds/BriarQA/BriarHighlights.mp4`) · 도입부터 왕전까지 한 판 (`Builds/BriarQA/BriarHunt.mp4`) · 판별 기록 CSV (`Builds/BriarQA/PlaySessions.csv`)

하이라이트에는 무기 비교를 위해 개발 도중 촬영한 장면도 포함했다. 한 판 영상은 LastHunt 기록이다. 두 영상 모두 Unity에서 출력한 프레임과 전투 시각에 따라 다시 배치한 게임 효과음을 사용했다. 화면으로 타이밍을 확인하는 구간에서 입력을 고르는 데 쓴 대기 시간은 영상에 포함하지 않았다.

## 플레이하면서 바꾼 부분

| 오두막에서 검 선택 | 숲에서 한쪽으로 몰려오는 무리 |
|---|---|
| ![오두막의 무기 선택](Demo/BriarHunt/Cabin.jpg) | ![몰려오는 늑대](Demo/BriarHunt/Pack.jpg) |
| **습득 전 표시** | **전투 후 R 교체** |
| ![중복 기술서의 교환 금액](Demo/BriarHunt/Drop.jpg) | ![레어 기술의 추가 효과](Demo/BriarHunt/Skills.jpg) |
| **결과를 감춘 거래** | **왕의 체력 구간 전환** |
| ![할머니의 바구니](Demo/BriarHunt/Basket.jpg) | ![붉은 달과 늑대](Demo/BriarHunt/King.jpg) |
| **지면 파열을 막을 시점** | **반격과 쇄도** |
| ![파열 패링 안내](Demo/BriarHunt/Rift.jpg) | ![쇄도로 정리하는 장면](Demo/BriarHunt/Dash.jpg) |

- 일반 늑대는 몸통과 앞발의 움직임, 상처와 꼬리, 장비로 역할을 구별한다. 수풀이 길을 가리지 않는지, 전투 중 무리 뒤에서 달려오는 적의 윤곽이 읽히는지 확인했다.
- 쌍검의 두 번째 칼날은 별도 타격이다. 짧은 시간에 수치가 겹칠 때 같은 대상에 들어간 피해를 합쳐 보여 준다.
- 성장한 상태에서 왕이 약 14초 만에 쓰러지는 판이 있어 체력을 1,200에서 2,100으로 올렸다. 지면 파열에는 두 표식이 모이는 시점에 정면 패링 안내를 넣었다. 체력과 거래 확률은 초회 플레이 검증 전의 임시 값이다.
- 한 판 영상 5분 52초 부근에서 파열에 대응한다. LastHunt의 10,567~10,700프레임은 화면을 보며 다음 입력을 직접 정했다. 10,612프레임의 안내에 맞춰 왕을 향해 막고 반격과 쇄도를 이었다. 체력은 100을 유지했고 남은 적은 세 마리에서 왕 한 명으로 줄었다.

## 검증 범위

Unity 6000.3.8f1에서 EditMode 67건 (`Builds/BriarQA/Checks/HuntCompleteEdit.xml`)과 PlayMode 136건 (`Builds/BriarQA/Checks/HuntCompletePlay.xml`)이 모두 통과했다. 실제 프로젝트와 분리한 복사본을 사용했다. 반복 주행은 별도 입력 스크립트로 진행했고 일부 구간에서 화면을 보고 프레임 단위로 조작했다. 패드 기록은 입력 시뮬레이션이다.

- FPS로 시작하는 18판은 지도 시드 2개, 검 3종, 초당 30·60·120회 시뮬레이션 조합이다. 모두 왕을 쓰러뜨렸다. 이 숫자는 PC에서 측정한 렌더링 성능이 아니다.
- LiveThorns에서 바구니 앞에 선 뒤 테스트 입력이 RB를 계속 눌러 진행이 멈췄다. 새로 눌러야 한다는 획득 규칙을 유지하고 자동 입력을 수정했다. 동일 시드의 LiveThornsB에서 왕을 쓰러뜨렸다.
- CSV의 combatRooms는 전투가 걸린 방의 수다. uniqueRooms는 방문한 방의 종류가 아니라 방 번호의 고유 개수다. gameSeconds는 메뉴와 연출 중 멈추는 게임 시간이다. bossActionSpan은 처음과 마지막으로 기록된 왕의 행동 사이 간격이다.
- 자동 입력은 동선을 알고 있고 아이템을 읽거나 길을 고민하는 시간이 짧다. 이 기록으로 첫 플레이의 소요 시간이나 난이도를 추정하기 어렵다. 다음 외부 테스트에서는 조작 설명 없이 무기를 고르고 첫 유물을 줍는지, 거래를 거절할 수 있음을 알아보는지, 처음 왕을 찾기까지 몇 번 돌아가는지부터 기록한다.
## 주요 주행 결과

개발 중 기록한 53판 가운데 50판은 왕을 처치했고, 1판은 패배 후 재시작을 확인하려고 왕 앞에서 조작을 멈췄다. 자동 입력 문제로 중단한 2판과 수정 뒤의 재시험도 CSV에 남겼다. 시드와 경로를 반복 사용했고 중간에 전투 수치를 변경했으므로 승률 통계로 쓸 수 없다.

| 기록 | 검과 R | 전투방 | 추격 | 게임 시간 | 남은 체력 |
|---|---|---:|---:|---:|---:|
| LastHunt (`Builds/BriarQA/Checks/LastHunt-trace.txt`) | 대검 · 쇄도 | 14 | 7 | 6분 02초 | 64 |
| LiveThornsB (`Builds/BriarQA/Checks/LiveThornsB-trace.txt`) | 쌍검 · 쌍월 | 23 | 10 | 9분 14초 | 64 |
| LiveAsh (`Builds/BriarQA/Checks/LiveAsh-trace.txt`) | 대검 · 달무리 | 26 | 10 | 10분 22초 | 50 |
| LiveBirch (`Builds/BriarQA/Checks/LiveBirch-trace.txt`) | 한손검 · 강격 | 32 | 11 | 12분 01초 | 110 |

## 잘못 눌러도 괜찮은가

| Enter로 확인 후 F로 줍기 (`Builds/BriarQA/Checks/SmallKeys-trace.txt`) | 패배 후 다음 도전 (`Builds/BriarQA/Checks/ReturnTrial-trace.txt`) |
|---|---|
| ![1024×768의 교환 표시](Demo/BriarHunt/FKey.jpg) | ![한손검으로 패배하고 쌍검 선택](Demo/BriarHunt/NewRun.jpg) |

- SmallKeys에서 물건 32개에 각각 Enter를 누른 뒤 이름이 유지되는 것을 확인하고 F를 눌렀다.
- HeldKeys의 이동 함수가 접근 중 F를 유지하지 않아 범위 안에서 처음 누르는 상황이 됐다. 이 테스트를 중단하고 자동 입력을 수정했다. 같은 지도 331547637의 HeldAgain (`Builds/BriarQA/Checks/HeldAgain-trace.txt`)에서 6회, 다른 지도의 HeldWalk (`Builds/BriarQA/Checks/HeldWalk-trace.txt`)에서 11회, F를 누른 채로 접근해도 자동으로 줍지 않았다.
- PassBy (`Builds/BriarQA/Checks/PassBy-trace.txt`)에서 거래 6건을 모두 거절했다. 참여 표시는 사라지고 체력과 골드는 유지됐다.
- ReturnTrial에서는 왕에게 패배하고 WinReturn (`Builds/BriarQA/Checks/WinReturn-trace.txt`)에서는 승리했다. 두 경우 모두 다시 세 장을 고르고 오두막에 들어갔다. 체력 100, 골드·유물·송곳니·R 경험치 0, 기술 1개, 기본 선택 대검으로 초기화된 뒤 쌍검을 골랐다.

## Windows 배포 확인

Windows x64 ZIP (`Builds/BriarQA/BriarHunt-Windows-x64.zip`)을 모두 풀고 DongHwa.exe를 실행한다. 로컬 테스트 실행본 (`Builds/BriarHunt/DongHwa.exe`)도 같은 버전이다. 기존 플레이 기록과 분리하려고 테스트 제품 이름을 DongHwaBriarHunt로 지정했다. 프로젝트의 제품 이름은 바꾸지 않았다.

압축 파일의 192개 항목을 빌드 원본과 각각 SHA-256으로 대조했다. ZIP과 영상의 체크섬 (`Builds/BriarQA/SHA256SUMS.txt`)을 함께 남겼다. 원본과 압축을 푼 실행본을 각각 D3D11로 62초간 실행했다. 시작 중 오류가 기록되지 않았고, 두 대표 영상의 오디오·비디오 스트림도 끝까지 디코딩해 확인했다. Windows 실기 검사는 시작 구간이고 위의 반복 주행은 Unity PlayMode에서 진행했다. 21:9와 16:10, 4:3 비율에서도 게임 화면은 16:9를 유지하며 바깥에 검은 여백이 생긴다.
## 다음 밸런스 테스트에서 볼 차이

비교 조건을 맞춘 FPS 18판을 검별로 묶었다. 각 검으로 시드 11973에서 쌍월, 시드 1457에서 달무리를 사용했다. 각 조합에 세 가지 시간 간격을 적용했다.

| 검 | 판 수 | 평균 게임 시간 | 종료 시 평균 체력 | 가장 낮았던 종료 체력 |
|---|---:|---:|---:|---:|
| 대검 | 6 | 532.8초 | 27.7 | 9 |
| 한손검 | 6 | 515.8초 | 60.6 | 49 |
| 쌍검 | 6 | 545.3초 | 51.9 | 50 |

한손검은 이 경로에서 가장 빨리 완주했고 체력도 가장 많이 남았다. 대검은 시드 1457에서 세 번 모두 체력 9로 끝났다. 같은 공격 거리와 방어 시점을 고르는 자동 입력은 회복 동작이 짧은 무기에 유리할 수 있다. 실제 플레이어가 대검의 긴 사거리를 활용하는지, 패링을 눌렀을 때 아직 공격 동작 중이었는지 확인한 뒤 수치를 바꾼다.

또한 LastHunt, LiveBirch, WinReturn, PassBy, SmallKeys, HeldWalk, HeldAgain의 왕 행동 기록은 첫 표시부터 마지막 표시까지 15.84~30.20초다. 입장 연출과 마지막 일격을 포함한 전투 시간과는 차이가 있다. 첫 플레이에서도 체력 구간이 너무 빨리 넘어간다면 왕의 체력을 올리기 전에 각 구간의 첫 공격을 보고 피할 기회가 있었는지 확인한다.
