# Resident Evil 2 USA Recomp

<a href="https://recomplauncher.com/game/re2-usa-recomp"><picture><source media="(prefers-color-scheme: dark)" srcset="https://recomplauncher.com/assets/press/launcher/badge-light.svg"><img alt="Get it on RecompLauncher" src="https://recomplauncher.com/assets/press/launcher/badge-dark.svg" height="48"></picture></a>

## How to play the Windows v1.0.2-rc3 candidate

Extract the Windows ZIP to a writable folder. Back up Saves, Awards, Discs and display.ini before upgrading. Keep both USA discs installed. RC3 rebuilds both campaigns once. Use RecompLauncher Easy Setup with Disc 1 and Disc 2 in order, or open RE2-Launcher.exe to import ZIPs. Play starts the selected campaign directly. Choose Show RE2 menu to open the standalone menu.

Camera-relative movement now passes directional input through during the Dark Room dialogue. Use Left, Right or Cancel and return to the locker to choose Original. F4 remains available as a fallback. See VALIDATION.md for test coverage.

To package on Windows, run `python package.py path/to/original-v1.0.1-Windows-x64.zip` with Python 3 and .NET Framework 4.5+ compiler. The pinned runtime objects use portable.py to route the movement mode check to dialog.c, compiled locally during setup. Full source builds use the same guard in steering.h.

**A Windows build kit by Amr Shreef** for the original US PlayStation release. Choose Leon or Claire in an English CRT-style launcher. Both campaigns share memory cards and a collection of 50 local trophies.

![English launcher with the two campaign choices](preview/Launcher.png)

## Windows update v1.0.1

The [Windows x64 release](https://github.com/amrshreef525-tech/RE2-USA-Recomp/releases/latest) includes the offline build tools. It retries a stalled disc read that could leave the screen black after entering the blue double doors to the RPD east office. The game reloads the requested data and resumes play. The retry takes about three seconds at normal speed.

Close the game and launcher. Back up `Saves`, `Awards` and `Discs` outside your installation. Extract the full Windows ZIP over the existing installation, replacing files. Open `RE2-Launcher.exe` and let it rebuild both campaigns once. It reuses the installed tracks. If you use a fresh folder, restore the three folders before launching. Try the affected state or a save from before the doors.

The instructions below cover building from source. The packaged Windows setup uses `DiscSetup.cs` to manage local upgrades. Build `test_disc_retry.cpp` twice with `-DRE2_DISC=1` and `-DRE2_DISC=2` to check the recovery logic without game data.

## What you need

- Windows x64, .NET Framework 4.x and a GPU with OpenGL 3.3 for the enhanced renderer.
- The PSXRecomp tools and framework from the Crash2Recomp package, including OpenBIOS. The default location is `C:\Recomp Library\crash2recomp\recompiler`. Set `RE2_TOOLS` to the parent of `recompiler` if installed elsewhere.
- The RetComm cmake-clang-v1 toolchain with Python, Clang, CMake, Ninja, SDL3 and zlib. The default location is `%USERPROFILE%\.local\share\retcomm\toolchains\cmake-clang-v1\latest`. For a custom path, set `RE2_TOOLCHAIN` to the folder containing `python`, `bin` and `deps`.
- Your own two original US disc archives. The European and Dual Shock editions use different game code.

| Disc | Serial | Required ZIP filename |
| --- | --- | --- |
| Leon | SLUS-00421 | `Resident Evil 2 (USA) (Disc 1).zip` |
| Claire | SLUS-00592 | `Resident Evil 2 (USA) (Disc 2).zip` |

Each ZIP must have one CUE and two BIN tracks at its root. Match the archive name without the .zip extension, adding ` (Track 1)` and ` (Track 2)` before the respective .bin extensions. The builder verifies names, CRCs and executable hashes.

## Build and play

1. Extract this kit to a short writable path such as `C:\RE2USA`.
2. Place both ZIPs in a new `Discs` folder beside `Rebuild.cmd`, or drag the folder containing both ZIPs onto `Rebuild.cmd`.
3. Run `Rebuild.cmd` if you used the Discs folder. Keep the window open while both campaigns compile. A later build creates a separate, timestamped folder.
4. Open `Play\RE2-Launcher.exe`. Select a campaign and choose **New Game** on the title screen. Allow the game to use the memory card for saves.

This kit contains source, patches, launcher artwork and shader sources. Supply the game archives and build tools locally. The tools patch specific framework sources. A different runtime revision may require changes. For troubleshooting, inspect the latest log in `Build-Play` or its campaign folders.

## Graphics

![Four graphics effects with Recommended, Cinema and All off presets](preview/Graphics-Mods.png)

In **Graphics Mods**, choose **Recommended** for AMD RCAS sharpening, SweetFX Vibrance and Curves. **Cinema** replaces Vibrance with Technicolor 2. **All off** disables those four effects. Resolution, texture filtering, FXAA, lighting and PGXP are separate controls. Changes take effect on launch.

The 9× setting renders 320 × 240 scenes at 2880 × 2160 with the original 4:3 framing. Background images, 3D meshes and movies use the original game assets. Presentation up to 144 Hz uses interpolation and depends on the GPU and display. For motion artifacts, try 60 Hz. Software rendering disables the OpenGL enhancements.

## Controls and trophies

- Switch between camera-relative movement and classic controls with **F4**. The Controls page tests SDL-compatible gamepads.
- Use **F1–F3** for health, loaded ammunition and ink ribbons. **F10** toggles the inventory summary.
- Collect 27 bronze, 17 silver and 5 gold trophies to unlock the platinum. Trophies are offline and remain active with cheats. Back up both `Saves` and `Awards` before switching builds.
- See [the player guide](Guide.txt) for all shortcuts, graphics settings and save behavior.

![The final five trophies, including Raccoon City Legend](preview/Trophies.png)

## Credits and distribution

Project and launcher by **Amr Shreef**. Unofficial fan project, unaffiliated with Capcom or Sony. Resident Evil and its characters belong to their respective owners.

PSXRecomp by Matthew Stan uses the [PolyForm Noncommercial license](PSXRecomp-LICENSE.txt). See the [SDL3 license](SDL3-LICENSE.txt) and [graphics credits](SOURCES.txt) for additional notices. Distribute the source kit separately from your disc archives, generated game code, compiled games, BIOS files and personal data.

