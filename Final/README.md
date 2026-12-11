# Final — 도토리 동굴 클럽 (작업 중)

Unity 6.6 (6000.6.0f1), URP. 이 폴더를 별도 Unity 프로젝트로 엽니다. 기말 작업은 `Assets/Final`, 외부 에셋은 `Assets/ThirdParty`에 둡니다.

## 장면

`Assets/Final/Scenes/Final_AcornClub.unity` — 동굴 안 클럽. 동굴 한가운데 계단식 바위 무대 위 의자에 앉은 DJ 우사기, 무대 둘레에 무작위로 선 관중(입구 쪽 통로, 모몽가–카니·하치와레–치이카와는 나란히), 벽의 무빙 라이트 8대(비트마다 색이 바뀌는 빛줄기), 벽 아래 무작위 바위, 천장에서 떨어지는 반짝이.

## 조작 (Play)

| 키 | 동작 |
|---|---|
| WASD + 마우스 | SceneWalker로 관중 사이를 걸어 다님 (클릭: 마우스 고정, Esc: 해제) |
| 시작 | 동굴로 이어진 통로 끝, 나무 문 앞에서 시작 |
| 문 클릭 (가까이서) | 문이 열리고 음악·조명·춤 시작. 밖에서는 소리가 작고 먹먹하다가 안으로 들어갈수록 또렷해짐 (`CaveDoor`) |
| Space | 점프 (0.9 m, 땅에 있을 때만) |
| E (DJ 근처) | 음악 + 조명 + 도토리 문지르기 끄기/켜기 |
| C | 곡선 경로 카메라 ↔ 걷기 카메라 |
| L | 요구 항목 이름표 켜기/끄기 (Play 시작 때는 꺼져 있음, `NameTag`) |

## 요구 항목 위치

| 항목 | 오브젝트 | 코드 |
|---|---|---|
| [기말] ⑥ 곡면 메시 | `Cave` | `Scripts/CaveSurface.cs` (곡선을 축 둘레로 돌린 회전 곡면 + 사인 굴곡) |
| [기말] 코드 메시 | `DJ_Stage` | `Scripts/TieredStage.cs` (층마다 줄어드는 n각 무대, 면별 정점 분할, UV, Base/Normal/Occlusion 맵, 층 수·변 수 Inspector 노출) |
| [기말] ProBuilder 메시 | `DJ_Seat_ProBuilder` | `Editor/FinalClubBuilder.cs` MakeBooth (DJ 버섯 의자: 원기둥 줄기 → 윗면 Extrude 후 테두리를 밖으로 밀어 갓 아랫면 → Extrude 갓 테두리 → Extrude 2번 하며 안으로 모아 둥근 갓 → 아랫면 Extrude 후 밖으로 밀어 밑동, 갓 테두리 정점을 물결 모양으로 올리고 내림, 면별 재질 2개) |
| [기말] ⑤ 조명 1 | `Cave` | `Shaders/Final_CaveRock.shader` (N·L → 차가운/따뜻한 색 램프, 클럽 조명 wrap diffuse + 젖은 글린트) |
| [기말] ⑤ 조명 2 | 인형 재질 | `Shaders/Final_FeltPlush.shader` (Half Lambert + 클럽 조명 색 림) |
| [중간] ④ 변환 | `MovingLight_*` | `Scripts/MovingLightRig.cs` (받침 → 팔 Yaw → 헤드 Pitch, Matrix4x4) |
| [중간] ① 반복문 메시 | `DJ_Acorn` | `Scripts/AcornParts.cs` (도토리·도토리 뚜껑 회전체) |
| [중간] 추가 요소 (① 메시 하나 더) | `Cave_Entrance` | `Scripts/CaveEntrance.cs` (반복문으로 만든 아치 단면을 길이 방향으로 쓸어낸 통로, 둥근 나무 문) |
| [기말] ⑥ 카메라 경로 | `Camera_Path` | `Scripts/SplineCameraPath.cs` |
| [기말] 심화 데칼 | `Floor_Decal_AcornRings` | 직접 생성한 고리 무늬 텍스처 |
| [기말] 심화 VFX | `VFX_AcornSparkle` | `VFX_AcornSparkle.vfx` (원형 스폰, Gravity, 랜덤 색·회전, Additive) |
| (추가) 바위 | `Cave_Rocks` | `Scripts/RockScatter.cs` (정이십면체 분할 + 정점 무작위 변위, 면마다 정점 분리한 로우폴리) |
| (추가) 빛줄기 | `MovingLight_*/…/Beam` | `Shaders/Final_LightBeam.shader` (가산 블렌딩 원뿔, 길이·가장자리 감쇠) |
| [기말] 심화 포스트프로세싱 | `Final_Volume` | `Final_Profile.asset` (ACES, Color Adjustments, Vignette) |

## 캐릭터

사용자가 Mid 과제에서 만든 캐릭터 모델(`Assets/Mid`)을 `Final > Set up characters from Mid prefabs`로 배치합니다. 자세한 내용은 `CHARACTER_GUIDE.md`.
- `DJ_Booth` → `DJBooth.djPrefab`: DJ 캐릭터 프리팹. 도토리는 `handsCentre` 위치에 놓입니다.
- `Crowd` → `CrowdPlacer.crowdPrefabs`: 관중 프리팹. 우클릭 `Rebuild crowd`로 자리표시(캡슐)를 바꿉니다.
- `Costume` 컴포넌트: 프리팹에 모자 프리팹을 씌우고 몸 색을 바꿉니다.
- 인형 재질을 `Final/FeltPlush`로 바꾸면 URP에서 펠트 조명이 적용됩니다.

## 다시 만들기

- `Final > Build Acorn Club scene`: 장면, 재질, 텍스처, 프리팹, Volume Profile, VFX를 다시 생성 (`Editor/FinalClubBuilder.cs`)
- `Final > Render preview stills`: `Recordings/`에 미리보기 저장

## 출처

- `Assets/Final/Course/SceneWalker.cs`: 수업 공용 1인칭 걷기 스크립트 (요구 항목으로 세지 않음)
- 캐릭터 모델: 사용자의 Mid 과제 (`Assets/Mid`, Mid 프로젝트에서 복사)
- 배경음: 사용자가 제공한 곡 (달달쓰, `Assets/ThirdParty/Music/SOURCE.txt`). Track을 비우면 `ClubMusic.cs`가 코드로 합성한 루프
- 돌 텍스처: ambientCG Rock030 (CC0), `Assets/ThirdParty/ambientCG_Rock030` — 동굴 벽과 바위
- 그 밖의 텍스처: 빌더가 코드로 생성 (무대 돌 Base/Normal/Occlusion, 데칼 고리 무늬)
- AI 도움: 장면 빌더, 메시·셰이더·조명 스크립트 작성에 AI(Claude)를 사용함. 보고서 5. 출처에 범위를 적을 것.
