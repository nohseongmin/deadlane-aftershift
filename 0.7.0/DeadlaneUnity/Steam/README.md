# DEADLANE AFTERSHIFT · Steam 배포

Windows x64 실행 파일은 `Deadlane.exe`다. Steamworks의 실행 옵션에서 운영체제를 Windows로, 실행 파일을 설치 폴더 기준 `Deadlane.exe`로 지정한다. [Unity 빌드 방법](../README.md)

0.7.0 배포 폴더의 `Deadlane-Windows`에는 압축을 푼 게임이 들어 있다. 같은 배포 폴더에 `DEADLANE-Unity.zip`을 풀었다면, `DeadlaneUnity` 프로젝트 루트에서 `.\Steam\New-Depot.ps1 -ContentRoot "..\Deadlane-Windows"`로 이 실행본을 지정한다.

## Windows 디포 준비

게임의 **App ID**와 Windows 콘텐츠를 배포할 **Depot ID**를 Steamworks에서 확인한다. PowerShell에서 프로젝트 루트로 이동한 뒤 다음 명령을 실행하고, 요청되는 두 값에 해당 숫자를 입력한다.

```powershell
.\Steam\New-Depot.ps1
```

스크립트는 기본적으로 프로젝트 옆의 `Deadlane-07-Windows`를 읽어 `Steam/generated/app_build_<AppID>.vdf`를 만든다. 별도로 내보낸 Windows 빌드는 `-ContentRoot`로 지정할 수 있다. VDF는 실행 파일과 Unity 런타임 데이터, 게임에서 재생하는 전용 음악과 효과음을 디포에 담는다. Windows 전체 ZIP용 원본 음원 보관함 `AudioLibrary`에는 제외 규칙이 적용된다. [New-Depot.ps1](New-Depot.ps1)

업로드할 때는 Steamworks SDK의 SteamCMD에 빌드 권한이 있는 계정으로 로그인한 뒤 `run_app_build`에 생성한 VDF의 전체 경로를 전달한다. Steamworks의 **Builds**에서 새 Build ID를 테스트 브랜치에 연결한 후 Steam 클라이언트로 설치·실행을 확인한다. [SteamPipe 업로드 안내](https://partner.steamgames.com/doc/sdk/uploading)

## 상점과 콘텐츠 설문

상점·라이브러리 이미지와 플레이 스크린샷은 용도별 폴더에 있다. [그래픽 규격과 파일 목록](StoreArt/README.md)

Content Survey에는 운전자가 감염체를 들이받거나 차량의 자동포로 공격하는 장면, 보스와의 전투를 실제 표현 수위에 맞게 기재한다. 사전 제작한 AI 콘텐츠에는 OpenAI ImageGen으로 만든 차량·감염체 아틀라스 일부와 사막·도시의 표면 원화가 있다. 두 하늘 파노라마는 폴리곤 좌표와 색상표로 그렸다. 3D 차량·감염체, 소품, 로고 및 계기판을 포함한 그래픽과 음악·효과음은 개발 단계에서 제작했다. 게임은 실행 중 생성형 AI 서비스에 연결하지 않는다. [표면 아틀라스](../SourceArt/ActorLivery.md) · [시가지와 사막](../SourceArt/Roadside.md) · [Steam 콘텐츠 설문](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)

## 권리 확인 자료

- **그림** — 편집 가능한 PNG 원본과 제작 기록을 보관했다. 로고와 라이브러리 히어로 제작 내역도 상점 그래픽 문서에 있다. [원본 아트](../SourceArt/PROMPTS.md) · [상점 아트](StoreArt/README.md)
- **소리** — 플레이어에 내장하는 5곡과 효과음은 직접 작곡·합성했다. 전체 ZIP의 별도 오디오 보관함은 사용자가 제공한 자료로, Steam 디포 기본 구성에서 제외된다. [음악과 효과음](../Assets/Resources/Sfx/CREDITS.md)
