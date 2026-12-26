# Soccer Game Pack 승부차기 선수 교체 설계도

**적용 대상**  ·  Unity 6000.3.25f1  ·  `Test` 씬의 3 대 3 승부차기

기존 [Player.prefab](../ShootOut/Assets/Prefabs/Player.prefab)에 들어 있는 **X Bot을 선수마다 하나씩** 사용한다. 초기화할 때 팀 색상을 정하고, 매 턴 같은 모델이 대기 선수, 키커, 골키퍼 역할을 번갈아 맡는다. 선수의 실제 위치와 공의 움직임은 기존 코드가 결정한다. 새 `PlayerView`는 그 결과를 받아 모델의 자세와 표시 위치만 바꾼다.

**차지 중에는 제자리를 지킨다.** 입력을 놓고 슛이 승인되면 도움닫기를 시작하고, 발을 디딘 뒤 다리를 휘둘러 공을 찬다. 오른발이 공에 닿는 프레임에 공이 떠난다. 수비자는 카메라가 골대 뒤에 도착한 뒤 20초 동안 위치와 수비 에너지를 정한다. 이 흐름에 연결된 연출은 [킥 카메라 구현 문서](kick-camera-design.md)에 정리했다.

## 1. 현재 경기 흐름과 연결 지점

[MainMenu](../ShootOut/Assets/Scripts/UI/MainMenu/MainMenuUI.cs)에서 [SinglePlay](../ShootOut/Assets/Scripts/UI/SinglePlay/SinglePlayUI.cs)로 들어가 스테이지를 선택하면 `GameSetting`에 인덱스를 저장하고 [Test.unity](../ShootOut/Assets/Scenes/Test.unity)를 연다. [GameManager](../ShootOut/Assets/Scripts/Game/Manager/GameManager.cs)가 [Referee](../ShootOut/Assets/Scripts/Game/Match/Referee.cs)를 초기화하고 매 프레임 `Tick`, 물리 갱신마다 `FixedTick`을 호출한다.

```mermaid
flowchart TD
    B["BeginTurn · 공 리셋과 역할 배정"] --> A["Aiming · 조준, 이동, 차지"]
    A -->|"유효한 슛"| S["Referee.Shoot"]
    S --> U["RunUp · 목표와 힘 확정, 도움닫기"]
    U -->|"약 0.33초"| W["Swing · 디딤발 고정, 다리 휘두르기"]
    W -->|"약 0.07초"| K["Stadium.Kick · 공 발사"]
    K --> F["InFlight · 공 추적과 시점 회전"]
    F --> D["Defending · 공을 정지하고 20초간 위치와 방어 범위 선택"]
    D --> S1["SaveAttempt · 에너지와 거리 비교 후 수비 동작"]
    S1 -->|"선방"| R["Result · 점수와 결과 표시"]
    S1 -->|"실패"| M["PastKeeper · 골라인 통과 검사"]
    M --> R
    R -->|"0.9초 후"| B
    B -.-> V["PlayerView · 6명 역할과 자세 초기화"]
    A -.-> P["조준 고정 전 이동, 차지 중 제자리"]
    K -.-> T["접촉 자세와 후속 동작"]
    S1 -.-> G["중앙 블록 또는 좌우 다이빙"]
```

실선은 경기 진행, 점선은 선수의 동작을 나타낸다. `Idle`은 초기화 전과 종료 후에만 사용한다. 조준을 취소하거나 목표를 얻지 못하면 `Aiming`에 머문다. 애니메이션의 재생 여부와 종료 시점은 턴을 바꾸지 않는다.

| 담당 | 기존 동작 | 애니메이션 연결 |
| --- | --- | --- |
| [SinglePlaySetup](../ShootOut/Assets/Scripts/Game/Match/SinglePlaySetup.cs) · [PlayerPool](../ShootOut/Assets/Scripts/Game/Controller/Player/PlayerPool.cs) | 씬에 배치한 P1–P3은 Red, P4–P6은 Blue다. P1만 로컬이고 나머지는 봇이다. | 기존 `Init`과 `AssignRoles` 경로를 공유한다. 대기 선수 4명은 `Tick` 대상에서 빠지므로 `SetRole`에서 바로 대기 자세로 전환한다. |
| [PlayerController](../ShootOut/Assets/Scripts/Game/Controller/Player/PlayerController.cs) | 입력 연결, 역할, 위치, 바라보는 방향을 관리한다. | `Init`에서 팀을 전달하고 `SetRole`에서 위치와 회전을 적용한 뒤 자세를 초기화한다. |
| [AttackerController](../ShootOut/Assets/Scripts/Game/Controller/TypeController/AttackerController.cs) | 조준 고정 전 이동, 고정과 해제, 차지, 목표점 확인을 처리한다. | 차지 시간은 힘 게이지와 슛 위력에만 쓴다. 유효한 입력을 놓으면 슛을 요청한다. |
| [DefenderController](../ShootOut/Assets/Scripts/Game/Controller/TypeController/DefenderController.cs) | 수비 시점에서만 마우스와 Space로 위치와 차지를 선택한다. | 시간 종료 시 판정에 사용할 위치·반경·에너지를 제공한다. |
| [Referee](../ShootOut/Assets/Scripts/Game/Match/Referee.cs) · [Stadium](../ShootOut/Assets/Scripts/Game/Stadium/Stadium.cs) | 슛 승인, 발사, 궤적, 공 전체의 골라인 통과, 점수와 제한 시간을 관리한다. | `Shoot`에서 도움닫기를 시작한다. `AdvanceKick`에서 스윙과 접촉을 진행하고 선방 또는 골라인 판정을 마치면 `PlayerPool.EndTurn()`을 호출한다. |

## 2. 프리팹과 팀 색상

기존 `Capsule`에는 메시와 물리 컴포넌트가 함께 있었다. 메시를 제거하고 [X Bot](../ShootOut/Assets/Soccer%20Game%20Pack/Models/X%20Bot.fbx)을 `VisualRoot` 아래로 옮겼다. 기존 프리팹 GUID, 루트, `PlayerController`와 물리 컴포넌트의 참조는 유지했다. 씬의 선수 6명과 [PoolConfig.asset](../ShootOut/Assets/Scripts/Core/Pool/PoolConfig.asset)이 같은 프리팹을 참조한다.

```text
Player                              ← 위치와 방향을 결정하는 기존 루트
├─ PlayerController
├─ PlayerView                       ← 새 컴포넌트
├─ Capsule                          ← 활성 상태 유지
│  ├─ Rigidbody                     ← Kinematic, 중력 꺼짐
│  └─ BoxCollider                   ← 기존 크기와 중심 유지
└─ VisualRoot                       ← 발 높이와 킥 접근 거리 보정
   └─ X Bot                         ← 기존 모델, Animator 1개
      ├─ mixamorig:Hips …           ← 본 계층
      ├─ Beta_Surface               ← 팀 색상
      └─ Beta_Joints                ← 공통 관절 재질
```

1. **팀 색상** · `PlayerController.Init`에서 `PlayerView.SetTeam(team)`을 호출해 `Beta_Surface`의 공유 재질을 [PlayerRed](../ShootOut/Assets/Materials/PlayerRed.mat) 또는 [PlayerBlue](../ShootOut/Assets/Materials/PlayerBlue.mat)로 지정한다. `Beta_Joints`는 두 팀 모두 [PlayerJoints](../ShootOut/Assets/Materials/PlayerJoints.mat)를 쓴다.
2. **충돌체** · 기존 `Capsule`의 `MeshRenderer`, `MeshFilter`와 P4–P6의 재질 오버라이드 3건을 제거했다. 물리 컴포넌트는 활성 상태다. 본에는 추가 충돌체를 달지 않는다.
3. **발 높이와 구도** · 선수 루트는 골대 하단보다 1 m 높다. `VisualRoot.localPosition.y`를 −1 m로 설정해 발바닥을 잔디에 맞췄다. 키커의 발끝까지 보이도록 `Test` 씬의 메인 카메라 X를 −27.228 m에서 −26 m로 옮겼다. 회전과 화각은 유지했다.

## 3. 애니메이션 선별과 임포트

[Animations](../ShootOut/Assets/Soccer%20Game%20Pack/Animations)에는 모델 메시가 없는 FBX 54개가 있다. 모두 X Bot과 같은 65개 본의 이름과 부모 관계를 가지며, 원본 테이크 이름은 모두 `mixamo.com`이다. 아래 **14개 파일**을 [공용 Animator Controller](../ShootOut/Assets/Animations/Player/Player.controller)에 연결했다. 길이는 임포트에서 구간을 자르기 전의 원본 기준이다.

| 역할과 상태 | FBX 파일명 | 원본 길이 | 사용 방식 |
| --- | --- | --- | --- |
| 대기 · 키커 정지 · 조준 고정 | `offensive idle` | 10.57초 | 반복. 대기 선수는 시작 위상을 분산한다. |
| 키커 전진 · 후진 | `jog forward` · `jog backward` | 0.83 · 0.80초 | 반복. 로컬 Z 속도로 혼합한다. |
| 키커 좌 · 우 | `jog strafe left` · `jog strafe right` | 0.70 · 0.73초 | 반복. 로컬 X 속도로 혼합한다. |
| 킥 준비 · 접촉 · 마무리 | `soccer penalty kick` | 1.50초 | 한 클립을 준비와 발사 후 동작으로 나눠 사용한다. |
| 키퍼 정지 | `goalkeeper idle` | 4.63초 | 반복. |
| 키퍼 본인 기준 좌 · 우 | `goalkeeper sidestep` · `goalkeeper sidestep (2)` | 0.53 · 0.50초 | 1D 블렌드 트리에 유지한다. 수비 위치 선택 중에는 정지 자세를 유지한다. |
| 키퍼 본인 기준 좌 · 우 다이빙 | `goalkeeper diving save` · `goalkeeper diving save (2)` | 3.40 · 3.23초 | 각 동작의 도약과 팔을 뻗는 구간만 사용한다. |
| 중앙 하단 · 정면 · 상단 | `goalkeeper catch` · `goalkeeper catch_2` · `goalkeeper catch (4)` | 손 위치에 맞춘 구간 | X Bot 아바타를 공유하고 높이에 따라 접촉 자세를 선택한다. |

나머지 40개는 원본을 보존한다. 중앙 블록은 수비 판정에 맞춰 포구 자세까지 재생하고 공을 필드 쪽으로 쳐낸다.

**권장 임포트 순서**

1. X Bot은 `Humanoid / Create From This Model`로 설정하고 Avatar의 매핑과 기준 자세를 확인한다. 모델에 포함된 테이크는 경기용으로 쓰지 않는다.
2. 먼저 페널티 킥과 양쪽 다이빙을 `Humanoid / Copy From Other Avatar`로 설정해 X Bot Avatar에서 확인한다. 본 경로 오류가 있으면 해당 파일의 Avatar를 별도로 생성해 매핑을 비교한다. 확인 후 나머지 11개에도 적용한다.
3. 클립 이름을 파일별로 구분하고 반복 동작에만 `Loop Time`을 켠다. `Animator`의 `Apply Root Motion`을 끈다. 수평 이동은 루트 궤적으로 분리하고 `Root Transform Position (XZ)`의 `Bake Into Pose`를 끈 상태에서 제자리 재생을 확인한다. 높이 변화는 자세에 남기고, 회전은 시작 방향과 끝 방향을 비교해 보정한다.
4. 원본 FBX의 위치와 GUID를 유지한다. 새 공용 컨트롤러는 `Assets/Animations/Player/Player.controller`에 두고 프리팹이 직접 참조한다. 선수마다 재생 상태를 따로 갖는다. 관중석 스트리밍 설정과 스테이지 카드 로딩은 그대로 둔다.

## 4. Animator와 경기 코드의 연결

`PlayerController`가 [PlayerView](../ShootOut/Assets/Scripts/Game/Controller/Player/PlayerView.cs)의 직렬화된 참조를 보유하고, 역할별 컨트롤러는 매번 전달받은 선수에게만 신호를 보낸다. `PlayerPool`이 공격과 수비 핸들러를 한 개씩 공유하므로 핸들러에 특정 선수의 Animator를 저장하지 않는다.

| 신호 | 상태 또는 파라미터 | 처리 |
| --- | --- | --- |
| `SetRole(role, idlePhase)` | `Waiting` / `AttackMove` / `KeeperMove` | 이전 전환과 일회성 동작을 끊고 속도, 진행도, 보정 위치를 초기화한다. 새 역할의 기본 상태로 즉시 진입한다. |
| `SetMovement(localMovement)` | `MoveX`, `MoveZ` | 실제 이동량을 한 프레임의 최대 이동량으로 나눠 사용한다. 공격은 정지와 4방향을 2D Blend Tree로, 수비는 좌·정지·우를 1D Blend Tree로 구성한다. |
| `BeginRunUp(ballPosition, target, ballRadius)` | `KickReady`, `KickTime` | 승인된 방향에서 발이 닿을 위치를 계산하고 도움닫기로 전환한다. |
| `SetRunUpProgress(progress)` · `SetSwingProgress(progress)` | `KickTime` | 접근 중에만 표시 위치를 이동한다. 도착한 뒤 스윙 구간을 재생한다. |
| `PlayFollowThrough()` | `KickFollow` | 접촉 프레임부터 한 번 재생한다. 마무리 후 현재 표시 위치에서 정지 자세를 취한다. |
| `BeginSave(...)` · `SetSaveProgress(progress)` | `DiveLeft` / `DiveRight` / `BlockLow` / `BlockChest` / `BlockHigh` | `DiveTime`으로 접촉 자세까지 진행한다. |
| `EndTurn()` | 결과 표시 중 | 이동 파라미터를 0으로 돌리고 새 동작을 막는다. 진행 중이던 킥은 마무리하고, 키퍼는 정지 자세로 복귀시킨다. |

상태 전환은 뷰 한 곳에서 관리한다. `KickTime`과 `DiveTime`은 각각 준비와 다이빙 상태의 Motion Time에 연결한다. 왼쪽 다이빙은 원본 16–24프레임, 오른쪽은 14–22프레임만 임포트했다. 두 클립 모두 `DiveTime`을 0에서 1까지 진행한다. 재생 명령은 상태에 들어갈 때만 보낸다.

`ReleaseRole`과 `Shutdown`에서도 잔여 보정을 해제한다. 뷰가 누락된 경우 오류를 기록하고 경기 진행은 유지한다. [로컬 입력](../ShootOut/Assets/Scripts/Game/Controller/Player/LocalPlayerInput.cs), 봇 입력, `IPenaltyRound`, `Stadium`에는 애니메이션 의존성을 추가하지 않는다.

### 키커 · 발사 프레임 맞추기

현재 공격수는 공에서 뒤로 1.5 m, 옆으로 1.2 m 떨어진 지점을 중심으로 반경 0.65 m 안에서 움직인다. 기본 수평 거리가 약 1.92 m이고 움직이면 약 1.27~2.57 m가 된다. 같은 위치에서 제자리 킥을 반복하면 공에 발이 닿지 않는다.

| 시점 | 경기 코드 | X Bot 표현 |
| --- | --- | --- |
| 이동과 조준 | WASD로 이동하고 마우스 왼쪽 버튼으로 조준을 고정하거나 해제한다. | 실제 이동량을 선수 로컬 좌표로 변환한다. 고정되거나 경계에서 멈추면 속도를 0으로 보낸다. |
| 조준 고정 후 Space 누름 | `charging`이 켜지고 `chargeTime`에 따라 힘 게이지가 왕복한다. 봇도 같은 경로를 쓴다. | `AttackMove`의 제자리 대기 자세를 유지한다. |
| 조준 해제 · 목표 획득 실패 | 공은 정지하고 차지가 해제된다. | 도움닫기를 시작하지 않는다. |
| Space 놓음 · 유효한 슛 | `Referee.Shoot`가 현재 키커와 `Aiming`을 확인한다. 목표와 힘을 저장하고 조준 UI를 숨긴다. | `BeginRunUp`에서 목표 방향에 맞춰 도착점을 정한다. |
| 승인 후 0~0.333초 | `RunUp` 동안 공을 정지시킨다. | 원본 10–20프레임에 맞춰 `VisualRoot`를 도착점으로 이동한다. |
| 승인 후 0.333~0.400초 | `Swing` 동안 계속 공을 정지시킨다. | 도착점에서 20–22프레임을 재생한다. |
| 승인 후 0.400초 도달 | `Stadium.Kick`을 한 번 호출해 저장한 목표와 힘으로 발사한다. 이때부터 비행 제한 시간 2초를 잰다. | `KickFollow`를 접촉 자세인 22/45에서 시작한다. 이후 Animator가 마무리한다. |

`Referee.Tick`은 승인 순간부터 흐른 게임 시간으로 두 동작을 진행한다. 프레임이 늦게 들어오면 같은 갱신에서 도착점을 확정하고 남은 구간을 처리한다. 승인 직후부터 다음 턴까지 공격 입력과 중복 슛을 막는다. 수비 입력은 유지하며 봇의 비행 반응은 발사 후부터 계산한다.

**접촉 위치를 맞추는 방법**

1. Unity에서 제자리 재생한 킥의 오른발 발등에 기준점을 잡는다. 후보 접촉 자세에서 `VisualRoot` 기준 발등의 로컬 위치를 한 번 측정한다. 원본 골반의 이동량을 그대로 더하면 수평 이동이 중복된다.
2. 공 중심은 `Stadium.GetBallRigidbody().position`에서 읽는다. 목표 방향으로 공을 찰 때 발등이 닿을 위치는 공 중심에서 슛 방향의 반대로 공 반지름만큼 물러난 표면이다. 현재 [구장](../ShootOut/Assets/Prefabs/Stadium.prefab)의 [공](../ShootOut/Assets/Prefabs/Ball.prefab) 반지름은 약 0.15 m다.
3. 슛 승인 때 접촉점을 선수 로컬 좌표로 바꾸고 발등 위치를 빼서 도착점을 정한다. 도움닫기 동안 `VisualRoot`만 점진적으로 이동한다. 수직 오차는 접촉 프레임과 기본 발 높이로 조절한다. 선수 루트, 공, 충돌체의 위치는 보정하지 않는다.
4. 짧은 탭도 전체 도움닫기와 스윙을 거친다. 애니메이션 이벤트에서 따로 발사하지 않는다.

### 골키퍼 · 위치 선택과 20초 수비 차지

1. 공격자 조준부터 카메라 회전이 끝날 때까지 골키퍼는 준비 자세를 유지한다. P1의 경기 입력 맵은 본인의 조준 시간에만 켠다. P1이 골키퍼인 턴에는 수비 시점에 도착한 뒤 처음으로 켜진다.
2. `CameraAction.DefenderReady`를 받으면 [Referee](../ShootOut/Assets/Scripts/Game/Match/Referee.cs)가 공의 위치·속도·회전 속도를 보관하고 공을 정지시킨다. 이때부터 정상 속도로 20초를 센다. 카메라가 없으면 공이 골라인까지 75% 전진했을 때 수비로 넘어간다. 일시정지 동안 카운트다운은 멈춘다.
3. [DefenseGoal](../ShootOut/Assets/Scripts/Game/Canvas/DefenseGoal.cs)은 골대 뒤에서 본 골문 전체를 실제 가로세로 비율로 그린다. 화면 왼쪽은 골키퍼의 왼쪽이다. 골대 좌표로 변환할 때 가로축만 뒤집는다. 마우스로 클릭해 위치를 고정하고 Space를 누르고 있다가 놓아 방어 에너지를 정한다. 공격과 똑같이 1초마다 0과 100% 사이를 오간다. 다시 클릭하면 새 위치에서 다시 차지할 수 있다. Space만 다시 눌러도 같은 위치에서 재충전한다.
4. [DefenderController](../ShootOut/Assets/Scripts/Game/Controller/TypeController/DefenderController.cs)는 0~1 사이의 에너지에 따라 흰 원의 반경을 0.18~1.10 m로 선형 변환한다. **20초가 끝난 순간** 위치를 고정했고 차지량이 0보다 크며, 공격 목표점이 원 안이나 경계에 있고 수비 에너지가 공격 에너지 이상일 때 선방한다. Space를 누른 채 끝나면 그때의 에너지를 사용한다. [봇](../ShootOut/Assets/Scripts/Game/Controller/Player/BotPlayerInput.cs)도 같은 시간과 규칙을 사용한다. 정지한 공의 위치를 바탕으로 목표를 추측하고 오차를 더한다.
5. [SaveAttempt](../ShootOut/Assets/Scripts/Game/Match/SaveAttempt.cs)는 공의 남은 포물선을 키퍼의 동작과 동기화한다. 0.42초 동안 선방이면 실제 공에, 실패면 지정한 위치에 손을 뻗는다. [KeeperHands](../ShootOut/Assets/Scripts/Game/Controller/Player/KeeperHands.cs)가 X Bot의 손목 위치를 접촉점에 맞춰 보정한다. 좌우는 `DiveLeft`와 `DiveRight`, 중앙은 높이에 따라 `BlockLow`, `BlockChest`, `BlockHigh`를 사용한다. 성공하면 공을 필드 쪽으로 쳐낸다. 실패하면 원래 궤적의 속도로 물리를 재개하고 공 전체가 골라인을 통과해야 득점한다.
6. 동작 시작부터 다음 턴 초기화까지 공과 해당 키퍼의 기존 몸통 충돌만 제외한다. 방어 범위 밖의 공이 몸통 박스에 막혀 선방으로 처리되는 일을 막는다. 골대와 바닥의 충돌은 유지한다. 다음 턴이나 경기 종료 때 공과 선수의 충돌 설정을 복구한다.

## 5. 적용 순서와 완료 기준

| 순서 | 작업 | 다음 단계로 넘어가는 기준 |
| --- | --- | --- |
| 1 | 교체 전 `Test`에서 같은 목표와 힘으로 발사 위치, 초기 속도, 턴 전환을 기록한다. X Bot과 킥, 좌우 다이빙을 먼저 임포트한다. | 기준 자세가 정상이고 발 높이, 좌우, 제자리 재생을 확인했다. |
| 2 | 프리팹에 뷰와 팀 재질을 연결한 뒤 캡슐 표시를 끈다. | 선수마다 X Bot이 한 개씩 보인다. P1–P3과 P4–P6의 팀 색상이 구분되고 기존 충돌체가 활성 상태다. |
| 3 | 역할 초기화와 이동을 연결한다. | 아래 여섯 턴을 두 바퀴 돌려도 이전 선수의 속도, 자세, 접근 위치가 남지 않는다. 대기 중인 P1의 입력이 경기에 영향을 주지 않는다. |
| 4 | 킥과 다이빙을 연결한다. | 짧은 탭, 1초 이상 차지, 취소 후 재시도, 봇 슛에서 승인당 발사 한 번을 확인한다. 키퍼는 수비 시간 전 입력 차단, 위치 재선택, 양쪽 다이빙, 높이별 중앙 동작을 확인한다. |
| 5 | 메인 메뉴 진입부터 득점과 시간 초과까지 비교한다. | 같은 슛의 초기 속도와 판정이 일치한다. 도움닫기 시작 때 [CanvasUI](../ShootOut/Assets/Scripts/Game/Canvas/CanvasUI.cs)의 조준 표시가 사라지고 결과 0.9초 뒤 다음 턴이 시작된다. Animator를 꺼도 경기 흐름은 유지된다. |

**검증용 턴 순서**  ·  각 쌍은 키커 → 키퍼 순서다.

| 1턴 | 2턴 | 3턴 | 4턴 | 5턴 | 6턴 |
| --- | --- | --- | --- | --- | --- |
| P1 → P4 | P4 → P1 | P2 → P5 | P5 → P2 | P3 → P6 | P6 → P3 |

## 6. 초기 에셋 교체 시 Unity 재생 검증 결과

아래 표는 차지와 도움닫기를 분리하기 전의 에셋 교체 검증 기록이다. 작업 폴더의 복사본을 Unity 배치 모드로 열어 확인했다. 프레임 속도는 재생 시간 간격을 고정한 조건이며 성능 측정값은 아니다.

| 재생 조건 | 진입 경로 | 정상 발사 및 결과 | 접촉 오차 최대 절댓값 |
| --- | --- | --- | --- |
| 30 fps | MainMenu → SinglePlay → Test | 12회 / 12턴 | 9.4 mm |
| 60 fps | MainMenu → SinglePlay → Test | 12회 / 12턴 | 9.5 mm |
| 120 fps | Test 직접 시작 | 12회 / 12턴 | 9.5 mm |

원본 30 fps의 0번 프레임부터 세어 22번을 킥 접촉 시점으로 삼았다. `VisualRoot` 기준 접촉점 XZ를 (0.34, 0.29) m로 맞췄다. 오차는 발사 직전 공 중심에서 해당 시점의 선수 메시 중 가장 가까운 정점까지 거리와 공 반지름의 차이다. 경기 중 물리 충돌은 기존 `BoxCollider`로 처리한다.

세 조건에서 팀 색상, 대기 자세, 이동 제한, 차지 취소, 장기 차지, 짧은 탭, 양방향 다이빙과 재입력, 역할 교대를 확인했다. 메뉴에서 시작한 두 조건에서는 키커의 Animator를 꺼도 기존 발사 속도 계산과 다음 턴 진입이 유지됐고, 다른 선수의 슛 요청과 중복 요청은 거부됐다.

## 7. 차지와 도움닫기 분리 후 검증 결과

Unity 6000.3.25f1에서 `Test` 씬 복사본을 재생했다. 키보드와 마우스 입력을 재현해 로컬 키커의 긴 차지, 취소 후 재시도, 짧은 탭과 봇의 슛을 확인했다. 각 조건에서 여섯 역할 조합을 두 번씩 진행했다.

| 재생 간격 | 도움닫기 → 스윙 → 단일 발사 → 결과 | 승인부터 접촉까지 | 접촉 오차 최대 절댓값 |
| --- | --- | --- | --- |
| 30 fps | 12 / 12턴 | 12프레임 · 0.400초 | 9.38 mm |
| 60 fps | 12 / 12턴 | 24프레임 · 0.400초 | 9.18 mm |
| 120 fps | 12 / 12턴 | 48프레임 · 0.400초 | 9.38 mm |

차지 중에는 키커가 제자리에서 대기했다. 승인 후에는 공격 입력을 다시 넣어도 저장된 위력과 목표가 유지됐다. 당시에는 도움닫기 중에도 로컬 키퍼가 다이빙할 수 있었다. 현재 적용된 수비 차지 방식에서는 이 구간의 수비 입력이 차단된다. 공은 22번 프레임의 접촉 자세까지 정지했다. 일반 실행에서는 승인 후 0.4초에 도달한 첫 갱신에 발사한다.

별도의 60 fps 재생에서 키커의 Animator를 끄고도 발사와 턴 전환을 확인했다. 도움닫기 도중 일시정지하면 자세와 공 위치가 유지됐고, 경기 종료 시 미발사 슛이 취소됐다. [카메라와 슬로 모션 검증](kick-camera-design.md#7-검증-기준)은 별도로 기록했다.

## 8. 20초 수비 선택 검증

Unity 6000.3.25f1에서 `Test` 씬의 복사본을 사용했다. P1 이외의 선수는 봇이며, 로컬 수비를 반복하는 조건에서는 같은 슛을 재현하기 위해 P4의 목표와 힘을 지정했다. 마우스와 키보드는 Unity Input System을 통해 입력했다.

| 조건 | 결과 |
| --- | --- |
| 30·120 fps에서 각 6턴 | 각 역할 배치에서 수비 이전 입력 차단, 정지한 공, 20초 종료 시점, 다음 턴의 카메라·시간·공·충돌 복원 확인 |
| 60 fps에서 9턴 | 봇 수비 1턴과 P1 수비 8턴 진행. 낮은 공·정면·높은 공·좌우 다이빙, 재선택, 시간 종료까지 Space 유지, 무입력 확인 |
| 60 fps 예외 상황 3턴 | 수비 선택 중 일시정지와 재개, 비행 중 카메라 비활성화, 다음 턴 정상 복귀 확인 |
| 30 fps 경계 조건 2턴 | 같은 에너지의 선방, 수비 에너지 부족, 반경의 99.9%와 100.1%에서 판정 차이 확인 |

60 fps에서 공격 54%와 수비 87%가 같은 위치일 때 선방했다. 두 지점이 5.00 m 떨어진 경우와 공격 90%·수비 23%가 같은 위치인 경우는 득점했다. 수비 시간은 20초가 지난 첫 화면 갱신에 종료됐다. 프레임 간격을 고정한 테스트에서 최대 차이는 한 프레임이었다.
