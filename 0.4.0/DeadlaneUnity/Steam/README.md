# DEADLANE AFTERSHIFT · Steam 배포

Windows x64 실행 파일은 `Deadlane.exe`다. Steamworks의 실행 옵션에서 운영체제를 Windows로, 실행 파일을 설치 폴더 기준 `Deadlane.exe`로 지정한다. [Unity 빌드 방법](../README.md)

이번에 검증한 0.4.0 실행본은 프로젝트 옆 `Deadlane-0.4-Windows`에 있다. 이 배포본을 그대로 사용하려면 프로젝트 루트에서 `.\Steam\New-Depot.ps1 -ContentRoot ..\Deadlane-0.4-Windows`를 실행한다.

## Windows 디포 준비

게임의 **App ID**와 Windows 콘텐츠를 배포할 **Depot ID**를 Steamworks에서 확인한다. PowerShell에서 프로젝트 루트로 이동한 뒤 다음 명령을 실행하고, 요청되는 두 값에 해당 숫자를 입력한다.

```powershell
.\Steam\New-Depot.ps1
```

스크립트는 기본적으로 프로젝트 옆의 `Deadlane-Windows`를 읽어 `Steam/generated/app_build_<AppID>.vdf`를 만든다. 별도로 내보낸 Windows 빌드는 `-ContentRoot`로 지정할 수 있다. VDF는 실행 파일과 Unity 런타임 데이터, 게임에서 재생하는 선별 음원을 디포에 담는다. Windows 전체 ZIP용 원본 음원 보관함 `AudioLibrary`에는 제외 규칙이 적용된다. [New-Depot.ps1](New-Depot.ps1)

업로드할 때는 Steamworks SDK의 SteamCMD에 빌드 권한이 있는 계정으로 로그인한 뒤 `run_app_build`에 생성한 VDF의 전체 경로를 전달한다. Steamworks의 **Builds**에서 새 Build ID를 테스트 브랜치에 연결한 후 Steam 클라이언트로 설치·실행을 확인한다. [SteamPipe 업로드 안내](https://partner.steamgames.com/doc/sdk/uploading)

## 상점과 콘텐츠 설문

상점·라이브러리 이미지와 플레이 스크린샷은 용도별 폴더에 있다. [그래픽 규격과 파일 목록](StoreArt/README.md)

Content Survey에는 운전자가 감염체를 들이받거나 차량의 자동포로 공격하는 장면, 보스와의 전투를 실제 표현 수위에 맞게 기재한다. 생성형 AI 항목에서 **Pre-Generated**에 해당하는 내용은 개발 중 OpenAI ImageGen으로 제작한 차량·감염체·아이템·효과 이미지, 도시와 교량 표면, 사막 지형·선인장·바위, 타이틀·상점 아트다. 게임 실행 중에는 이미 저장된 그래픽과 오디오를 재생한다. [제작 기록](../SourceArt/PROMPTS.md) · [사막 원화](../SourceArt/Desert.md) · [Steam 콘텐츠 설문](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)

## 권리 확인 자료

- **그림** — 편집 가능한 PNG 원본과 제작 기록을 보관했다. 로고와 라이브러리 히어로 제작 내역도 상점 그래픽 문서에 있다. [원본 아트](../SourceArt/PROMPTS.md) · [상점 아트](StoreArt/README.md)
- **소리** — 사용자 제공 Universal Sound FX·CelerisLab 샘플, 자체 합성한 점프·착지 효과음, SUNO SLOP 폴더에서 받은 「083 레이싱 - 네온 고속도로」를 사용했다. 상업 출시 전에는 제공자가 보유한 효과음 라이선스와 곡의 Steam 게임 배포 권리를 대조한다. 곡 제작에 AI를 사용했는지는 제공자의 제작 기록을 확인해 설문에 반영한다. [사용 음원 목록](../Assets/Resources/Sfx/CREDITS.md)
