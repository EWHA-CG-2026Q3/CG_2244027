# 캐릭터 모델 배치 가이드 (Final_AcornClub)

## 지금 들어가 있는 것 (자동 배치)

Mid 프로젝트의 `*_Expressions` 프리팹 12개와 그 메시·재질·셰이더·스크립트를 `Assets/Mid`로 복사했고,
메뉴 `Final > Set up characters from Mid prefabs`(`Assets/Final/Editor/FinalCharacterSetup.cs`)가 다음을 합니다.

- Mid 재질 52개를 `Final/FeltPlush`로 변환 (털 재질은 정점 색 + 양면)
- `Assets/Final/Prefabs/Characters/`에 감싼 프리팹 생성: 모든 캐릭터의 머리 꼭대기 높이를 같게(이전 평균의 1.15 × 1.2배, 관중 배치 때 크기 무작위 변화 없음), 목(NeckPivot)을 옮겨 머리 중심을 몸 중심 바로 위에, 얼굴이 +Z, 발이 y=0. Mid 원본 프리팹은 바꾸지 않음 (중첩 프리팹)
- `Final_AcornMob`: 치이카와 모델 + 눈·입·볼터치 숨김 + 회색 몸(`Final_MobGrey`) + 도토리 뚜껑
- `Final_DJ_Usagi`: 우사기 + 도토리 뚜껑, ProBuilder 버섯 의자에 앉은 자세(발을 앞으로 돌리고 몸을 의자 높이 `DJBooth.SeatHeight`로), 한 손에 풀잎(코드 메시 `Final_Leaf`), 다른 손에 도토리
- 장면: `DJ_Booth.djPrefab` = DJ 우사기 (`DJ_Seat_ProBuilder` 의자 위), `Crowd` = Scatter 배치(최소 간격 1.25 m, 모브 27명, 입구 쪽 통로 비움): 모몽가–카니, 하치와레–치이카와는 `Pairs`로 나란히, 나머지 친구 7명은 무대 가까운 쪽 무작위, 그 밖은 모브. `Seed`를 바꾸고 Rebuild crowd 하면 다른 배치

모델을 Mid에서 고친 뒤 다시 가져오면 이 메뉴를 한 번 더 실행하면 됩니다. 아래는 직접 바꾸고 싶을 때의 수동 방법입니다.

## 1. Mid 프로젝트에서 모델 가져오기

1. Unity Hub에서 Mid 프로젝트(`컴퓨터 그래픽스 2026/Mid`)를 엽니다.
2. Project 창에서 `Assets/Mid/Prefabs` 안의 쓸 프리팹들을 선택합니다 (DJ용 1개, 관중용 여러 개).
3. 우클릭 → `Export Package…` → **Include dependencies 체크** → Export. 메시(`Generated`, `Models`), 재질, 셰이더, 스크립트가 함께 묶입니다.
4. Final 프로젝트를 열고 `Assets > Import Package > Custom Package…`로 그 파일을 가져옵니다. `Assets/Mid/...` 경로 그대로 들어옵니다.

## 2. 분홍색 재질 고치기 (Built-in → URP)

Mid는 Built-in 파이프라인이라 Final(URP)에서는 재질이 분홍색으로 보입니다.

1. Project 창에서 `Assets/Mid` 폴더(또는 프리팹·재질)를 선택합니다.
2. 메뉴 `Final > Convert selected materials to FeltPlush`를 누릅니다.
3. 색과 텍스처는 그대로 두고 셰이더만 `Final/FeltPlush`로 바뀝니다. 클럽 조명이 털 가장자리에 림으로 묻어나며, 이것이 ⑤ 조명 2 항목입니다. (Ctrl/Cmd+Z로 되돌릴 수 있음)

## 3. 프리팹 확인 (한 번만)

프리팹을 열어(더블클릭) 확인합니다.

| 확인할 것 | 이유 |
|---|---|
| 피벗이 발밑(바닥 높이 y=0)에 있음 | 바닥에 서도록 배치하기 때문 |
| 얼굴이 +Z(파란 화살표) 방향 | 관중은 +Z가 DJ를 보도록 회전됨, DJ는 +Z가 관중 쪽 |
| 키 약 0.8–1.2 m | 관중 간격(약 1.6 m)과 자리표시 캡슐(1 m)에 맞춘 크기 |

다르면 프리팹 루트 아래에 빈 오브젝트를 두고 모델을 그 자식으로 옮겨 위치·회전·크기를 맞추면 됩니다.

## 4. DJ 넣기

1. Hierarchy에서 `DJ_Booth`를 선택합니다.
2. Inspector의 `DJ Booth` → **Dj Prefab** 칸에 DJ 프리팹을 끌어다 놓습니다.
3. Play를 누르면 `DJ_StandPoint` 자리에 관중을 바라보고 섭니다.
4. 도토리를 손에 맞추려면 `DJ Booth` → **Hands Centre**(StandPoint 기준 위치, 기본 (0, 0.55, -0.25))를 조절합니다. Play 중에 바꿔 보고, 맞는 값을 기억했다가 Play를 끈 뒤 다시 입력하세요.

## 5. 관중 넣기

1. Hierarchy에서 `Crowd`를 선택합니다.
2. Inspector의 `Crowd Placer` → **Crowd Prefabs** 배열 크기를 정하고 프리팹을 끌어다 놓습니다. 여러 개면 자리마다 돌아가며 씁니다.
3. `Crowd Placer` 컴포넌트 제목 옆 ⋮(또는 우클릭) → **Rebuild crowd**. 캡슐이 프리팹으로 바뀝니다.
4. 간격 조절: `Rings`(줄 수, 기본 3), `First Radius`(첫 줄 반지름 3.5), `Ring Gap`(줄 간격 1.45), `Spacing`(옆 사람 간격 1.6), `Aisle Half Angle`(입구 쪽 통로 폭). 바꾼 뒤 다시 **Rebuild crowd**.
5. 프리팹에 Collider가 없으면 자동으로 캡슐 Collider가 붙어 걸어 다닐 때 부딪힙니다.

## 6. 모자·몸 색 입히기 (Costume 컴포넌트)

모델 자체를 고치지 않고 프리팹 위에 의상을 얹는 컴포넌트입니다.

1. 관중 프리팹을 우클릭 → `Create > Prefab Variant`로 변형 프리팹을 만듭니다 (원본은 그대로 유지).
2. 변형 프리팹을 열고 루트에 `Costume` 컴포넌트를 추가합니다.
3. 설정:
   - **Hat Prefab**: `Assets/Final/Prefabs/Final_AcornCap` (도토리 뚜껑)
   - **Head Anchor**: 모델의 머리 오브젝트 (비우면 루트)
   - **Hat Offset / Hat Euler / Hat Scale**: 머리에 맞게 위치·각도·크기 조절
   - **Tint Body** 체크 + **Body Color**: 몸 색 (기본 회색). 눈·입 등 칠하면 안 되는 부분이 있으면 **Body Renderers**에 몸 렌더러만 넣습니다.
4. 컴포넌트 ⋮ → **Apply costume**으로 에디터에서 바로 확인합니다 (Play 때도 자동 적용).
5. 이 변형 프리팹을 `Crowd Prefabs`에 넣습니다.

DJ에게 도토리 뚜껑을 씌울 때도 같은 방법을 씁니다. 손에 드는 도토리는 장면의 `DJ_Acorn`이 맡습니다.

## 7. 저장과 다시 만들기

- `Cmd+S`로 장면을 저장합니다.
- `Final > Build Acorn Club scene`으로 장면을 다시 만들어도 **Dj Prefab**, **Hands Centre**, **Crowd Prefabs**, **Featured Prefabs** 칸은 유지됩니다. 그 밖에 장면에서 손으로 바꾼 것(Hands Centre 값, 따로 놓은 오브젝트 등)은 사라지므로, 모델을 넣은 뒤에는 이 메뉴를 쓰지 않는 것이 안전합니다.

## 8. 배경음

- `Club_Music` 오브젝트의 `Club Music` → **Track**에 노래(`Assets/ThirdParty/Music/AcornClub_HouseClub.mp3`)가 들어가 있습니다. 비우면 코드로 만든 루프가 나옵니다.
- **Bpm 128**, **Beat Offset 0.1**은 노래를 분석해 맞춘 값이라, 조명이 이 박자마다 색을 바꿉니다. 다른 노래로 바꾸면 이 두 값도 바꿔야 합니다.
- 노래 출처(달달쓰)는 보고서 5. 출처에 적으세요. 영상을 공개할 때는 원작자의 이용 조건을 확인하세요.

## 리듬 타기 (`BeatDancer`)
- 캐릭터 프리팹마다 붙음. `ClubMusic.Beats`(128 BPM, 곡에서 측정)를 따라 몸 튀기·흔들기, 머리 끄덕임/갸웃(코사인 곡선으로 부드럽게, 모든 관절은 목표 자세로 서서히 따라가서 튀지 않음), 팔(Arm*)은 어깨 기준, 발(Foot*)은 발등 기준으로 움직임
- 캐릭터마다 박자 어긋남(최대 1/3박), 절반 속도 여부, 흔들림 크기·주기, 비틀기/기울이기, 끄덕/갸웃이 다름. 팔 동작 6가지(양팔·번갈아·한 팔·흔들기·앞으로 찌르기·느슨하게)와 다리 동작 3가지(걷기·차기·고정)가 8박마다 캐릭터별로 바뀜
- 음악이 꺼져 있으면 천천히 숨 쉬는 정도만
- DJ 우사기(`rubLeaf`): 의자에 앉아 배 앞에 옆으로 눕힌 도토리(`DJBooth.holdTilt`) 위로 오른손 풀잎을 박자마다 쓸어 문지름, 도토리도 같이 흔들림(`DJBooth`). 머리 끄덕임, 발 까딱임
- 녹화(`Time.captureFramerate`) 중에는 박자를 게임 시간으로 계산: 녹화는 실시간보다 느리게 진행돼서, 오디오 위치를 쓰면 영상 속 동작이 빨라 보임
