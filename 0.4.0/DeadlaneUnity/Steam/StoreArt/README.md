# DEADLANE AFTERSHIFT · Steam 그래픽

`Store`와 `Library`에는 업로드할 PNG가 들어 있다. [전체 미리보기](ContactSheet.jpg)는 내부 검수용이다.

| Steamworks 항목 | 파일 | 내보낸 크기 |
| --- | --- | --- |
| Header Capsule | [header_capsule.png](Store/header_capsule.png) | 920 × 430 |
| Small Capsule | [small_capsule.png](Store/small_capsule.png) | 462 × 174 |
| Main Capsule | [main_capsule.png](Store/main_capsule.png) | 1232 × 706 |
| Vertical Capsule | [vertical_capsule.png](Store/vertical_capsule.png) | 748 × 896 |
| Library Capsule | [library_capsule.png](Library/library_capsule.png) | 600 × 900 |
| Library Header | [library_header.png](Library/library_header.png) | 920 × 430 |
| Library Hero | [library_hero.png](Library/library_hero.png) | 3840 × 1240 |
| Library Logo | [library_logo.png](Library/library_logo.png) | 1280 × 343, RGBA |

작은 캡슐은 120 × 45 크기에서도 제목을 확인했다. 히어로는 글자가 없는 파노라마이며 로고는 Steam 클라이언트가 별도 레이어로 배치한다. 업로드 후 왼쪽 하단 로고 배치에서 자동차까지 시야가 열리는지 미리보기로 확인한다. [상점 그래픽 규격](https://partner.steamgames.com/doc/store/assets/standard) · [라이브러리 규격](https://partner.steamgames.com/doc/store/assets/libraryassets)

`Screenshots`에는 Steam의 최소 제출 수량인 5장 이상을 충족하는 **1920 × 1080 실제 게임 화면 7장**이 있다. 순서대로 [진입](Screenshots/01-approach.jpg), [고가도로](Screenshots/02-elevated-crossing.jpg), [고가도로 아래](Screenshots/03-underpass.jpg), [도시 점프대](Screenshots/04-city-launch.jpg), [사막 진입](Screenshots/05-desert-start.jpg), [도시 교전](Screenshots/06-city-boss.jpg), [사막 외곽](Screenshots/07-desert-perimeter.jpg)다.

## 제작 기록

상점 캡슐 4종과 라이브러리 캡슐·헤더에는 프로젝트의 [원본 키아트](../../SourceArt/Title.png)를 사용했다. Unity 타이틀과 라이브러리의 로고는 OpenAI 내장 ImageGen으로 생성해 투명 여백을 정리했다. 라이브러리 히어로는 같은 원본 키아트를 참조해 ImageGen으로 별도 생성했다. [키아트 제작 프롬프트](../../SourceArt/PROMPTS.md) · [Unity 타이틀 로고](../../Assets/Resources/Art/logo.png)

**로고 생성 프롬프트**

Create an original game wordmark as a standalone transparent PNG knockout, on a genuinely transparent background. Only two precisely spelled text lines: line 1 DEADLANE, line 2 AFTERSHIFT. Wide, tightly stacked title lockup, horizontal, legible from an 80-pixel thumbnail; all letters aligned on horizontal baselines. DEADLANE has strong off-white ivory faces with very dark navy narrow shadow outline and burnt orange inset along the lower edges. AFTERSHIFT in warm orange, condensed block lettering of about 40 percent main-letter cap height, widely tracked. Strong original condensed slab/industrial workshop-lettering, slight forward shear evoking a speeding tuned car. Extremely simple large silhouettes, gently chipped paint on a few edges only. No background plate, scenery, icons, vehicle, highway, trademarks, extra words, punctuation or taglines. Designed to sit immediately legible over an illustrated dark violet scrapyard racing game. Generous blank transparent perimeter; contain every letter edge.

**라이브러리 히어로 생성 프롬프트**

Recompose the attached original DEADLANE AFTERSHIFT key art into a very wide panoramic Steam Library Hero illustration. Preserve the supplied illustrated, gritty cel-shaded, fine engraved comic/pixel finish, violet-and-orange sunset, same teal compact sedan with orange double hood stripes, same glowing headlights and improvised tuning, same industrial salvage quay full of junk cranes and silhouettes of pursuers. Ultrawide 3.1:1 horizontal composition. Camera low alongside the dock. Put the recognizable hood stripe, front windshield, twin headlights and nearest pursuer's face together around the precise center of the frame inside the middle one-quarter width, middle half height. A smaller entire car spanning only about one-third of the width racing diagonally into the viewer. Wide scenic wing on each side. On the far left, quieter dark quay sheds for a separate overlay placed by the Steam client. No lettering, no logo, no captions, no advertising, no HUD, no split screen, no flat black bars. Detailed scenery visible across the entire image. Edge-to-edge landscape art.

