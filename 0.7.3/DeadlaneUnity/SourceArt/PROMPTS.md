# DEADLANE source art and generation prompts
The PNGs below are original paintings made with the built-in image generator. Individual game sprites were cut from them and saved under `Assets/Resources/Art`. The engine draws the interface lettering, numbers and gauges.

## Original runtime sprites

| Subject | Longest side | Shapes and colors retained |
| --- | --- | --- |
| Sedan, Motorbike, Van | 24 px | Each vehicle had seven separate drawings from rear to front at 30-degree intervals. Mirroring produced 12 headings around a full turn. The Sedan had twin orange stripes and a low blue body, the Motorbike a yellow helmet and teal frame, and the Van a cream cargo compartment with split rear doors. |
| Walker, runner, brute | 12 / 14 / 16 px | The [infected source sheet](Actors.png) supplied the cap and yellow-green walker face, the runner's orange pack and long stride, and the brute's purple shoulders and spikes. Each type had a right-facing base pose and a second step with the opposite foot planted. The second frames were `walkerStep`, `runnerStep` and `bruteStep`. |
| Crusher | 32 px | The pincers and shoulder plates kept their outlines. Green eyes and a jaw were picked out on the face. |
| Exchange, scrap, repair kit | 19 / 9 / 12 px | The lit monitor, gear teeth and cream cross on the kit were drawn as bright clusters of connected pixels. |
| Equipment icons | 15–18 px | `turret` was a 10×18 Autocannon with two upward-facing barrels and brass muzzles. The engine cylinder and coil had separate sprites. The bumper card used the U-shaped design in the original art. |
| Exchange relics | 20 px | `salvageComb` was a rake, `landingBellows` a red folding bellows, `vaporSpool` a teal hose reel, and `copperSuture` a purple clamp with copper electrodes. [Equipment source art](Equipment.png) |

The `dust` landing puff used the center smoke from the [effects atlas](Kit.png), cropped to 13×8 pixels. The two road dashes in the tile above were excluded.

The sprites were downsampled with their alpha channels intact, then mapped to a limited palette for each use. Stray color specks were removed before faces, stripes and one- or two-pixel lights were touched up in the final PNGs. Shadows used a single oval with four opacity levels. The title background measured 320×180 with 64 colors. In this sprite version, Unity displayed vehicles and infected with point filtering. Ground and building surfaces used mipmaps as they receded into the distance.

## Source paintings for the 3D city

These production notes match each finished painting to its role in the game.

| Source | Elements in the painting | In-game use |
| --- | --- | --- |
| [Block.png](Block.png) | City block with lane markings, manholes, storm drains and yellow curbs | Repeating `block` road texture |
| [Architecture.png](Architecture.png) | Teal factory with shutters, red-brick windows, roof vents, concrete and structural steel | `garage`, `brick`, `roof` and `plant` materials for walls, roofs and equipment |
| [Bridge.png](Bridge.png) | Yellow dashed asphalt, riveted beams, concrete with orange diagonal stripes and steel plates with arrows | `deck` roadway, `girder` sides, `pier` supports and `rampSurface` approaches |

Unity defines the building and bridge heights, slopes, underpass clearance and collision geometry. [DistrictGeometry.cs](../Assets/Scripts/DistrictGeometry.cs)

## Rides

This is the prompt for the first high-angle vehicle art. It was followed by the [early low-angle Sedan](LowRides.png) and the three vehicle turnaround sheets below.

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


## Three vehicle turnarounds at 30-degree intervals

The [Sedan](SedanDirections.png), [Motorbike](BikeDirections.png) and [Van](VanDirections.png) were generated as separate transparent sheets. The brief called for each vehicle to rotate at a fixed elevation suited to a low chase camera. The 4×2 grid held a rear view, 30- and 60-degree rear views, a right profile, 60- and 30-degree front views, and a straight front view. Each body was isolated, downsampled with alpha intact and mapped to its vehicle palette. The Sedan's blue panels were lightened one step to keep its silhouette visible against the city asphalt.

