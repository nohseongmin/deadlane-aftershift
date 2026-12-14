# DEADLANE AFTERSHIFT · 0.8.4

A low-poly vehicle survival game for Windows x64. In the desert, drive between cacti and sandstone outcrops and use ramps to clear the dunes. In the city, switch between street level and elevated roads. The Crusher arrives at 9:00. Defeat it and survive until 10:00 to open the extraction gate. If you are already in the zone, you escape immediately. Otherwise, you have 30 seconds to reach it.

## Play

[Download the Windows x64 demo](https://github.com/nohseongmin/deadlane-aftershift/releases/download/v0.8.4/DEADLANE-Aftershift-0.8.4-Win64.zip) · [Release checksums](https://github.com/nohseongmin/deadlane-aftershift/releases/tag/v0.8.4) · [Development archive](https://github.com/nohseongmin/deadlane-aftershift/tree/history)

Extract the entire download. Open `Deadlane-Windows/Play-Silent.cmd` for silent play, or `Deadlane-Windows/Deadlane.exe` for normal audio. Keep the executable, `Deadlane_Data` and the DLLs together.

![Driving through Badlands](screenshots/Badlands.png)

The garage and pause menus both include **Settings**. The default GUI size is 85%. Set **GUI size** from 75% to 125% in 5% steps. The cockpit preview updates immediately and the game remembers the setting.

## Controls

| Input | Action |
| --- | --- |
| Garage W / S or ↑ / ↓, Enter, Esc | Move through the menu, select an item or go back. Click an item to select it. Press Enter on the first screen to start driving. |
| Garage 1 / 2 | Select Badlands or Port. In the stage menu, ← / → also changes the stage. |
| Vehicle menu | Use ← / → or click to choose the Sedan (100 Hull, 112 km/h), Motorbike (72 Hull, 134 km/h) or Van (155 Hull, 98 km/h). Speeds are for the stock engine. |
| W / S | Accelerate or brake. Keep holding S after stopping to reverse. The transmission shifts automatically. |
| A / D | Steer left or right. In the air, rotate the vehicle for landing. |
| Shift | Hold for nitro boost on the ground or in the air. |
| Space | Apply the handbrake. Sliding through a turn restores nitro. Carry speed over a ramp to launch. |
| Mouse / Q and R | Look around while driving. Q and R rotate the view horizontally. |
| Mouse wheel / middle click | Zoom or reset to the closest chase distance. |
| F | Spend 6 Scrap to choose one of three relics at a single-use exchange, or 2 Scrap at a repair cache to restore up to 28 Hull before relic bonuses. |
| 1 / 2 / 3 | Choose an upgrade or relic. You can also focus a card with WASD or the arrow keys and press Enter, or click it. |
| Esc | Pause or resume. |
| R / T while paused | Restart the current stage or return to the garage. |
| Enter | Confirm the focused card or menu action. |

## Your first run

Ram infected at about 31 km/h or faster. Each kill drops a blue XP crystal. Drive within two lengths of your vehicle on the same road level to collect it. Four crystals unlock your first upgrade. Each kill also has a 25% chance to drop a bronze Scrap nut. Collect six Scrap and press F at a relic exchange. Choose one of three different relics. The station breaks after the purchase. The soundtrack continues during relic and upgrade selection. The small number on a relic icon shows its stack count. When the Crusher signals a discharge, drive clear of its ring.

Cacti, rocks, exchange machines, buildings, bridges, ramps and city barriers can break. Impact damage depends on your vehicle and the speed at which you hit the surface. A broken structure leaves a gap and returns on the next run. Break through the outer city barrier to take the bypass and re-enter on the opposite side. The desert ground and outer cliffs stay solid. Watch the vehicle shadow to judge your landing. The camera shortens its distance near solid scenery.

## Open and build the Unity project

1. Add the cloned repository root to Unity Hub. Use Unity **6000.3.28f1** and Windows Standalone x86_64. [Editor version](ProjectSettings/ProjectVersion.txt)
2. Open `Assets/Scenes/Aftershift.unity` and press Play to enter the garage.
3. Choose **Deadlane → Build Windows player**. The default output is `Deadlane-07-Windows` beside the project. Set `DEADLANE_PLAYER_DIR` before starting Unity to use another directory. [Build script](Assets/Editor/ReleaseBuild.cs)

## Art, audio and source

The garage displays the rotating vehicle model. Vehicles, wheels, infected limbs and roadside objects use 3D meshes. The world renders to a low-resolution framebuffer with 5-bit color channels. At 1280 × 720, the 426 × 240 image is shown at three times its native scale. The interface and speedometer use the game's bitmap lettering.

| Area | Source |
| --- | --- |
| Driving, transmission, drift and air steering | [DriveMotor.cs](Assets/Scripts/DriveMotor.cs) |
| Roads, buildings, bridges and collisions | [DistrictGeometry.cs](Assets/Scripts/DistrictGeometry.cs) |
| Chase camera, vehicle pose and stage dressing | [Yard.cs](Assets/Scripts/Yard.cs) |
| Combat, rounds, upgrades and relics | [DeadlaneRun.cs](Assets/Scripts/DeadlaneRun.cs), [RunBuild.cs](Assets/Scripts/RunBuild.cs) |
| HUD, menus and bitmap lettering | [DashUI.cs](Assets/Scripts/DashUI.cs), [PitLettering.cs](Assets/Scripts/PitLettering.cs) |
| Music, effects and the 24-voice sampler | [DriveAudio.cs](Assets/Scripts/DriveAudio.cs), [SpuEffects.cs](Assets/Scripts/SpuEffects.cs), [bank builder](SourceArt/SpuBank.py) |
| Wheel contact and infected gait | [WheelContact.cs](Assets/Scripts/WheelContact.cs), [InfectedGait.cs](Assets/Scripts/InfectedGait.cs) |
| Original illustrations, models and lettering | [Art notes](SourceArt/PROMPTS.md), [vehicles and infected](SourceArt/ActorLivery.md), [roadside art](SourceArt/Roadside.md), [lettering](SourceArt/PitType.md) |
| Original music and effects | [Audio credits](Assets/Resources/Sfx/CREDITS.md) |
| Steam packaging and store art | [Steam guide](Steam/README.md) |
