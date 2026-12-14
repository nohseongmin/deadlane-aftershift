# DEADLANE 생성 아트 원본
아래 PNG는 내장 이미지 생성 도구로 제작한 원화다. 게임에 넣은 개별 스프라이트는 원화에서 잘라 `Assets/Resources/Art`에 별도로 저장했다. 인터페이스 글자와 수치·게이지 레이아웃은 엔진이 그린다.

## 런타임 도트 스프라이트

| 대상 | PNG의 긴 변 | 남긴 형태와 색 |
| --- | --- | --- |
| 세단·오토바이·밴 | 24 px | 후방부터 정면까지 30도씩 회전한 별도 그림 일곱 장을 차종마다 만들었다. 게임에서는 좌우 대칭을 포함해 한 바퀴에 12방향을 표시한다. 세단은 주황 두 줄과 낮은 청색 차체, 오토바이는 노란 헬멧과 청록색 프레임, 밴은 크림색 화물칸과 두 짝 뒷문으로 구별한다. |
| 보행종·질주종·중장갑종 | 12 / 14 / 16 px | [감염체 원화](Actors.png)의 모자·황록빛 얼굴, 질주종의 주황 등짐과 큰 보폭, 중장갑종의 보라색 어깨와 돌기를 살렸다. 세 종류 모두 화면 오른쪽을 향한 기본 자세와 반대 발을 딛는 자세가 있다. `walkerStep`, `runnerStep`, `bruteStep`이 각 두 번째 프레임이다. |
| 파쇄왕 | 32 px | 집게와 어깨 철판의 외곽을 살리고 얼굴에 초록 눈과 턱을 찍었다. |
| 교환기·고철·수리함 | 19 / 9 / 12 px | 발광창, 톱니, 수리함의 크림색 십자를 여러 픽셀이 붙은 밝은 덩어리로 묶었다. |
| 장비 아이콘 | 15–18 px | `turret`은 화면 위쪽을 향한 두 포신과 황동 포구가 있는 10×18 자동포다. 엔진 실린더와 코일은 각각 개별 그림이다. 범퍼 카드는 원화의 U자 형상을 쓴다. |
| 교환 유물 | 20 px | `salvageComb`는 갈퀴, `landingBellows`는 붉은 접이식 풀무, `vaporSpool`은 청록색 호스 릴, `copperSuture`는 구리 전극이 달린 보라색 집게다. [장비 원화](Equipment.png) |

착지 연기 `dust`는 [효과 아틀라스](Kit.png)의 중앙 연기만 잘라 13×8 px로 저장했다. 상단 셀에 속한 차선 대시 두 줄은 연기에서 제외했다.

원화의 알파를 반영해 축소한 뒤 용도별 제한 팔레트에 색을 대응시켰다. 주변 색에 섞인 점을 정리하고 얼굴·줄무늬·한두 픽셀의 등화를 찍어 최종 PNG를 저장했다. 그림자는 한 개의 타원과 네 단계 불투명도로 정리했다. 타이틀 배경은 320 × 180, 64색이다. 차량과 감염체는 Unity에서 원본 픽셀을 Point 방식으로 표시한다. 원근상 멀어지는 지면과 건물 표면은 밉맵을 사용한다.

## 3D 도심의 표면 원본

다음은 최종 이미지와 게임 재질을 대조한 제작 기록이다. 각 항목의 설명은 완성된 표면을 묘사한다.

| 원본 | 그림에 담긴 요소 | 게임 적용 |
| --- | --- | --- |
| [Block.png](Block.png) | 차선, 맨홀, 빗물받이와 황색 연석으로 둘러싸인 도심 블록 | 도로 지면에 반복되는 `block` 텍스처 |
| [Architecture.png](Architecture.png) | 셔터가 있는 청록색 공장, 붉은 벽돌 창문, 환기구가 달린 지붕, 콘크리트와 철골 | 3D 건물의 벽·옥상·설비 재질 `garage`, `brick`, `roof`, `plant` |
| [Bridge.png](Bridge.png) | 황색 점선 아스팔트, 리벳 철골, 주황 사선 콘크리트, 화살표 강판 | 고가도로 상판 `deck`, 옆면 `girder`, 교각 `pier`, 경사로 `rampSurface` |

건물과 교량의 높이, 경사, 교량 하부 통로와 충돌은 Unity에서 구성한다. [DistrictGeometry.cs](../Assets/Scripts/DistrictGeometry.cs)

## Rides

초기 고시점 원화의 제작 기록이다. 이후 낮은 시점의 [초기 세단 원화](LowRides.png)를 거쳐 아래의 세 차종을 제작했다.

Production sprite sheet, TRANSPARENT background. Perfect regular square 2-column by 2-row grid with four separate centered equal-size retro arcade pixel sprites in screen-aligned isometric high 55-degree angle looking down on a single chunky steel-blue compact 1980s sedan with vivid orange double stripe on its roof and warm dual headlamps, square brake lights, graphite tires. SAME identical vehicle, orthographic; upper left FRONT facing down toward player, upper right FRONT-RIGHT facing diagonally down and right; bottom left exact SIDE, nose points right; bottom right REAR-RIGHT nose pointing diagonally up and right. Each silhouette isolated in its cell with large margins, 16-bit hand-pixelled pixel clusters, sharp subtle highlights, heavy navy outline, highly readable, no labels no grid no background no shadows. Original commercial game graphics.

## Actors

Original video game sprite atlas transparent background. A strict perfectly regular square 4-column by 4-row uniform grid, exactly 16 isolated centered sprites, equally sized cells, large gutters, no labels. All objects in the same 50-degree high three-quarter orthographic view, expressive premium 16-bit pixel art, deliberate pixel clusters with dark navy outlines, amber and seafoam against petrol blue. Row1 left-to-right: green infected mechanic shambling; crimson infected courier runner; massive purple armored infected brute; enormous vermilion scrapyard boss with hazard-striped shoulders. Row2: gold and violet roadside capsule vending machine with a glowing hopper, small mint scrap gear coin, orange repair toolbox, portable orange-and-white striped road barricade. Row3: blue-steel two-story shuttered mechanic shop; teal corner fuel station; ocher sheet metal warehouse; industrial brick tower with antenna. Row4: distinct bronze engine block artifact; silver lightning coil artifact; emerald magnetic horseshoe artifact; purple reinforced bumper artifact. No cast shadow or floor or text, every object fully inside its own grid cell.

## Road

Square orthographic overhead flat ground tile texture for a commercial original 16-bit pixel art midnight industrial racing game. SEAMLESS tiling in both directions. Entire image is muted dark charcoal petrol-blue asphalt. Spare crisp pixel clusters, occasional subtle fissures, few pale grey aggregate stones, subtle faded wear, extremely low contrast absolutely uniform brightness. No composition, no grids, no markings, no lane lines, no objects, no text, no lights, no cast shadows. Hand-pixelled at low native resolution using eight muted blue-grey shades.

## Kit

Create a precision game VFX / prop sprite atlas on transparent background. Strict equally spaced 3 columns × 3 rows, each of 9 cells contains one isolated centered complete object, no overlap, no grid or labels. Original crisp deliberate 16-bit arcade pixel art at 50-degree high overhead three-quarter view, petrol blue steel, burnt orange, cream highlights, dark outlines. Row 1: REAR VIEW of steel-blue 1980s compact coupe with double orange racing stripe, nose straight UP away from viewer, see roof and red brake lights; a pair of long faded cream dashed road lane markings on transparent ground; a single zebra crosswalk strip with parallel white worn painted bars. Row 2: dark soft-edged pixelated oval contact shadow; a small billowing grey-blue puff of tire smoke; a bright amber jagged starburst impact spark. Row 3: violet branching energy lightning; pointed turquoise nitro flame jet; a short steel and amber striped launch ramp. Huge transparent gutters around every object, no floor, no text. Pixel clusters stay clean and recognizable at gameplay size.

## Title

Widescreen 16:9 finished title-screen background artwork for an original premium pixel arcade survival driving game. Completely original, detailed 16-bit pixel clusters and rich atmospheric purple twilight; a steel-blue compact sports sedan with two vivid orange roof stripes drifting toward viewer at lower right with twin amber headlights, showers of road sparks, dark blue asphalt industrial port, silhouettes of mechanics infected with eerie mint-green eyes chasing in the midground, huge shadow of a scrapyard loader in upper right, chunky buildings and smokestacks, mauve apricot dusk horizon. Dramatic deliberate high three-quarter view. Compose the actual illustration entirely around the right 65% of the canvas and keep left third dark navy in silhouette, to allow UI title placement later. Beautiful hand-dithered shadows, clear pixel edges, original color palette of petrol teal, rust-orange, old gold, cream; no text, letters, logos, no interface, no watermark.

## Surge

A single game VFX sprite on fully transparent background, exact overhead circular ring of electrical force, perfect empty circular center. Outer ring almost fills a square canvas but has a transparent margin; no center fill. One thin sharp jagged torus of alternating warm gold / tangerine electricity with violet sparks, 1990s crisp 16-bit pixel art highlights. Flat top-down, pure circular arc intended as a ground hazard in an original arcade game. No oblique perspective, no lettering, no gradients behind it, absolutely transparent outside and inside ring.

## LowRides

Generate ONE original production game-car direction atlas with EXACTLY SIX equally sized cells, three columns and two rows on fully transparent background. Consistent flat low-resolution pixel-art clusters, bold ink-navy silhouette, moderate-high colour contrast, intended to be legible for actual 24x14 pixel sprites. The same low-slung wide-bodied steel-blue 1980s compact sports sedan, two parallel bright tangerine racing stripes with dark blue gap, boxy 4-door, identical wide track tires, rectangular cream headlamps, twin red clusters of taillights, black and silver bumper, double tailpipe under rear. Fixed 12-degree elevation (almost at bumper height with a small glimpse of roof, much more body than roof); orthographic with no wide-angle perspective. Every car on the SAME camera plane. All cars are WIDER THAN TALL, in a low wide silhouette. Rigid grid, no dividers and considerable gutters between cars. Top left: exactly STRAIGHT REAR view from behind; no visible side panels; cool-blue trunk with two short orange dashes, two horizontal red taillights and cream license plate; both rear tires and exhaust below bumper as silhouette. Top middle: REAR RIGHT 3/4: rear closest to bottom left of that cell, nose away to upper RIGHT, right side visible. Top right: EXACT right-facing side profile, nose to the RIGHT, no near headlight face. Bottom left: FRONT RIGHT 3/4 looking slightly down at the grille and right side, HOOD and lit lamps closest to bottom RIGHT, body stretches to upper LEFT. Bottom middle: STRAIGHT FRONT facing camera, broad dark grille with dual cream headlamps along lower front face, slim hood with two orange stripes above grille, wide windshield, both tires underneath. Bottom right: completely empty transparent area. All vehicles centered in their own cells with at least 10 percent transparent padding on each side and both tires fully visible, no scenery or road, no ground shadows, no captions or text, no halos, no other objects or weapons. Strong angular readable pixel color clusters, saturated navy steel body color and orange stripes. Aperture low enough that the rear windshield is substantially shorter in the image than the rear body from trunk to wheels.

## Equipment

Original DEADLANE AFTERSHIFT scrapyard arcade game equipment atlas with five individual icons in six equal cells arranged in exactly THREE columns by TWO rows, centered individually with ample transparent margins and no overlapping. High three-quarter chunky 16-bit pixel clusters, thick very dark navy contours, 6–10 flat colors per object, designed to stay identifiable at 12–20 pixels. True transparent background. Top left: a cartoon roof-mounted twin-barrel auto-cannon viewed directly from above, barrels pointing UP on the image, two long parallel cobalt steel barrels with golden muzzle tips, small dark circular swiveling base, no vehicle. Top middle: a handheld yellow brass salvage rake-comb with four big long separated metal tines, dark green handle. Top right: a closed scarlet accordion bellows tool with a brass pointed air nozzle and cream ribs on its folded red leather sides. Bottom left: a cyan industrial vapor reel with two ivory circular end plates and prominent winding of turquoise flexible hose. Bottom middle: a violet crescent-shaped copper wire handheld stitcher for repairing vehicles, copper forked jaw to the left with an orange zigzag wire connecting the tips, violet handles to right. Bottom right: intentionally EMPTY, transparent nothing. Each of the five symbols has a different silhouette. Square or landscape sheet, no text, no font, no numbers, no borders, no backgrounds, no glowing aura, no drop shadows.


## 세 차종의 30도 회전 원화

[세단](SedanDirections.png), [오토바이](BikeDirections.png), [밴](VanDirections.png)은 각각 투명 배경으로 생성한 독립 원화다. 낮은 후방 카메라에 맞춰 같은 차량을 같은 높이에서 돌려 보도록 요청했다. 4열 2행에 정후면, 후면에서 30도와 60도, 오른쪽 측면, 전면에서 60도와 30도, 정면이 배치된다. 각 셀의 차체를 분리하고 알파를 반영해 축소한 뒤 차종 전용 팔레트로 정리했다. 도심 아스팔트 위에서도 외곽이 읽히도록 세단의 청색 패널을 한 단계 밝혔다.

