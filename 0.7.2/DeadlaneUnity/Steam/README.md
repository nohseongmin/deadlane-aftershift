# DEADLANE AFTERSHIFT · Steam distribution

The Windows x64 executable is `Deadlane.exe`. In Steamworks Launch Options, select Windows and enter `Deadlane.exe` as the executable path relative to the installation folder. [Unity build instructions](../README.md)

The unpacked 0.7.2 game is in `Deadlane-Windows`. If you extracted `DEADLANE-Unity.zip` into the same release folder, open PowerShell at the `DeadlaneUnity` project root and select that build with `.\Steam\New-Depot.ps1 -ContentRoot "..\Deadlane-Windows"`.

## Prepare the Windows depot

Find your game's **App ID** and its Windows **Depot ID** in Steamworks. In PowerShell, switch to the project root, run the command below and enter both numeric IDs when prompted.

```powershell
.\Steam\New-Depot.ps1
```

By default, the script reads `Deadlane-07-Windows` beside the project and writes `Steam/generated/app_build_<AppID>.vdf`. Use `-ContentRoot` to point to a different Windows build. The VDF includes the executable, Unity runtime data and in-game music and effects. Its exclusion rule keeps the Full edition's separate `AudioLibrary` out of the depot. [Depot script](New-Depot.ps1)

To upload, sign in to SteamCMD from the Steamworks SDK with an account that has build permissions. Pass the full path of the generated VDF to `run_app_build`. In Steamworks **Builds**, assign the new Build ID to a test branch. Use the Steam client to verify installation and launch. [SteamPipe upload guide](https://partner.steamgames.com/doc/sdk/uploading)

## Store page and content survey

Store graphics, library assets and gameplay screenshots are grouped by use. [Graphics specifications and file list](StoreArt/README.md)

In the Content Survey, describe the driver ramming the infected, the vehicle's autocannon attacks and the boss fight at the intensity shown in the build. Pre-generated AI content includes portions of the vehicle and infected atlases and the painted desert and city surfaces made with OpenAI ImageGen. The two sky panoramas were drawn using polygon coordinates and color palettes. The 3D vehicles, infected, props, logos, instruments, music and effects were created during development. The game works offline and uses its prebuilt assets at runtime. [Surface atlases](../SourceArt/ActorLivery.md) · [City and desert art](../SourceArt/Roadside.md) · [Steam Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)

## Asset and rights records

- **Art.** The source package includes editable PNGs and production notes. The store art guide records how the logo and library hero were made. [Art sources](../SourceArt/PROMPTS.md) · [Store art](StoreArt/README.md)
- **Audio.** The five in-game tracks and the sound effects were composed and synthesized for DEADLANE. The Full edition's separate sound library contains supplied material and is excluded from the default Steam depot. [Music and effects credits](../Assets/Resources/Sfx/CREDITS.md)
