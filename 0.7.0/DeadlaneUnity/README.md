# DEADLANE AFTERSHIFT · 0.7.0

Windows x64용 로우폴리 3D 차량 생존 게임. 사막에서는 선인장과 바위 사이를 질주해 모래언덕, 바위 고원과 점프대를 넘는다. 도시는 지상과 서로 다른 높이의 고가도로를 오간다. 9분에 파쇄왕이 등장한다. 10분까지 파쇄왕을 쓰러뜨리고 버티면 탈출 지점이 열린다. 이미 지점에 있으면 즉시 탈출하며, 밖에 있다면 도착할 시간이 30초 주어진다.

## 시작과 조작

차고에서 회전하는 실제 3D 차종을 고른다. 차체와 바퀴, 감염체의 팔다리, 선인장·바위·교환기를 모두 메시로 표시한다. 월드는 세로 240줄에 가까운 별도 프레임버퍼에 안티앨리어싱 없이 그린 뒤 정수배로 확대한다. 1280×720에서는 426×240을 세 배로 표시한다. 색상은 채널당 5비트로 표현한다. 한글과 영문, 속도계 숫자에도 직접 그린 비트맵 글꼴을 사용한다. 타이틀에서 Enter 한 번으로 출발할 수 있다.

`DEADLANE-Demo.zip` 또는 `DEADLANE-Full.zip`의 압축을 모두 풀고 `Deadlane.exe`를 실행한다. 무음으로 시작하려면 같은 폴더의 `Play-Silent.cmd`를 연다. 이 모드에서는 음악 및 효과음 재생기를 생성하지 않는다. 실행 파일 옆의 `Deadlane_Data`와 DLL 등은 같은 폴더에 둔다. 미리 압축을 푼 배포 폴더에서는 `Deadlane-Windows/Deadlane.exe`로 시작한다. 두 ZIP에는 같은 게임이 들어 있다. 전체 ZIP에서는 `AudioLibrary/index.html`을 열어 WAV 10,606개와 MP3 42곡을 검색하고 재생할 수 있다. Unity 편집용 소스는 `DEADLANE-Unity.zip`에 있다.

| 입력 | 동작 |
| --- | --- |
| 타이틀 ↑ / ↓, Enter, Esc | 메뉴 이동, 선택, 뒤로. 항목 클릭도 지원한다. 첫 화면에서 Enter로 바로 출발한다. |
| 타이틀 1 / 2 | 사막 / 도시 선택. 구역 선택 메뉴에서는 ← / →로도 바꿀 수 있다. |
| 타이틀 차량 선택 | 세단(내구도 100, 112 km/h), 오토바이(72, 134 km/h), 밴(155, 98 km/h) 중 선택. ← / →로 차종을 바꾸거나 메뉴 항목을 클릭한다. 속도는 기본 엔진 기준이다. |
| W / S | 가속 / 제동 후 후진. 자동변속기가 속도에 맞춰 기어를 바꾼다. |
| A / D | 좌우 조향 |
| Shift | 누르는 동안 니트로 부스트 |
| Space | 핸드브레이크. 옆으로 미끄러지며 선회하면 니트로가 충전된다. 경사대 끝에서 속도를 유지하면 자연스럽게 이륙하며 공중에서도 A/D로 차체를 돌릴 수 있다. |
| 마우스 이동 또는 Q / R | 주행 중 마우스로 좌우·상하 자유시점. Q/R로도 좌우를 둘러본다. |
| 마우스 휠 | 카메라 거리 조절 |
| 마우스 휠 클릭 | 차량 뒤에서 진행 방향을 자동 추적하는 시점 복구 |
| F | 교환기 근처에서 고철 6개를 유물 한 개와 교환 |
| 1 / 2 / 3, ↑ / ↓ 후 Enter 또는 항목 클릭 | 레벨업 때 자동포 / 강화 범퍼 / 엔진 튜닝 선택 |
| Esc | 주행 일시 정지·재개 |
| 일시정지에서 R / T | 현재 구역 다시 시작 / 차고로 돌아가 맵 변경 |
| Enter | 유물 획득 창 닫기, 결과 화면에서 다시 출발 |

처음에는 약 31 km/h 이상으로 감염체를 들이받아 경험치와 고철을 모은다. 네 마리를 처치하면 첫 개조가 열린다. 좌측 상단 화살표와 거리가 현재 목표를 가리킨다. 보스가 방전을 예고하면 원 밖으로 달린다. 유물은 중복 획득할 수 있고, 상단 유물 아이콘의 ×숫자가 보유량이다. 무기·범퍼·엔진 강화는 차량 성능에 적용된다.

선인장·바위·교환기·도시 건물·교량·발사대·도시 방벽에는 내구도가 있다. 충돌면을 향하는 속도와 차종에 따라 충격량이 달라지며, 충분한 피해를 주면 잔해 너머로 통과한다. 파괴된 구조물은 다음 판에 복구된다. 도시 외곽에서 방벽을 부수고 우회로로 빠지면 반대편에서 재진입한다. 사막 바닥과 외곽 절벽은 지형이다. 도약하면 지면 그림자로 착지할 곳을 가늠할 수 있다. 카메라는 지형과 구조물을 감지해 시점 거리를 조절한다.

## Unity에서 열기와 재빌드

1. Unity Hub에서 이 폴더를 프로젝트로 추가한다. 편집기 버전은 **6000.3.28f1**이며 빌드 대상은 Windows Standalone x86_64다. [편집기 버전 기록](ProjectSettings/ProjectVersion.txt)
2. `Assets/Scenes/Aftershift.unity`를 열고 Play를 누르면 타이틀부터 실행된다.
3. 상단 **Deadlane → Build Windows player**를 선택한다. 기본 출력은 프로젝트와 나란히 있는 `Deadlane-07-Windows` 폴더다. 다른 위치로 빌드하려면 Unity 실행 전에 `DEADLANE_PLAYER_DIR` 환경 변수에 출력 폴더를 지정한다. [빌드 스크립트](Assets/Editor/ReleaseBuild.cs)

## 수정할 파일

| 바꿀 내용 | 위치 |
| --- | --- |
| 가속·변속·드리프트·공중 조향 | [DriveMotor.cs](Assets/Scripts/DriveMotor.cs) |
| 도로·교량·건물의 형상과 충돌 | [DistrictGeometry.cs](Assets/Scripts/DistrictGeometry.cs) |
| 카메라·차량 자세·배경 배치 | [Yard.cs](Assets/Scripts/Yard.cs) |
| 전투·보스·라운드 / 개조·유물 | [DeadlaneRun.cs](Assets/Scripts/DeadlaneRun.cs) · [RunBuild.cs](Assets/Scripts/RunBuild.cs) |
| 계기판과 메뉴 / 한글 비트맵 글꼴 | [DashUI.cs](Assets/Scripts/DashUI.cs) · [PitLettering.cs](Assets/Scripts/PitLettering.cs) |
| 엔진음·전투·메뉴 효과음 | [DriveAudio.cs](Assets/Scripts/DriveAudio.cs) · [24보이스 재생기](Assets/Scripts/SpuEffects.cs) · [효과음 뱅크 제작](SourceArt/SpuBank.py) |
| 바퀴 접지와 감염체 걸음 | [WheelContact.cs](Assets/Scripts/WheelContact.cs) · [InfectedGait.cs](Assets/Scripts/InfectedGait.cs) |
| 원본 이미지·제작 기록 / 음원 크레딧 | [SourceArt](SourceArt/PROMPTS.md) · [오디오 출처](Assets/Resources/Sfx/CREDITS.md) |
| Steam 배포 준비·상점 이미지 | [Steam 안내](Steam/README.md) |

차량·감염체의 표면과 메시, 두 구역의 표면 원화, 전용 글꼴의 제작 기록을 확인할 수 있다. [차량과 감염체](SourceArt/ActorLivery.md) · [도시와 사막](SourceArt/Roadside.md) · [글꼴](SourceArt/PitType.md) 다섯 곡과 43개 효과음의 출처 및 효과음 재생 방식을 [음원 표](Assets/Resources/Sfx/CREDITS.md)에서 확인할 수 있다.
