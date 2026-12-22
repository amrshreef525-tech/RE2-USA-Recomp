# v1.0.2-rc3 validation

## Player changes

Dark Room choices now preserve the native directions until the dialogue closes. Free movement resumes automatically. The portable package changes only one movement call per pinned framework object. Both campaign markers have changed so an existing build cannot silently skip the fix.

The repository has a launcher badge and a manifest for two US disc inputs, offline preparation, direct Play or menu, settings, saves and mods. The standalone menu remains available. There is no built-in updater to disable.

## Evidence and limits

- Loaded Leon A 03 Dark Room from a supplied memory card in PCSX-ReARMed with the original US disc. Added the missing Special Key to volatile test inventory. The old steering function turned Right into Forward. With the new steering function, Right and Left selected their respective outfits and Original restored the uniform from each. A later horizontal input resumed free travel. This harness uses game RAM and steering code, not a Windows campaign executable.
- Simulated keyboard, D-pad and analog horizontal input for both campaigns, 120 samples per direction per mode. Tested immediate movement after dialogue and both conditions in the portable adapter. Build test_prompt.cpp with dialog.c compiled as C. Build test_steering_sim.cpp separately with RE2_DISC=1 and 2.
- Verified both original data tracks against the manifest sizes and CRC32 from DiscSetup.cs and build.py, and both executable and audio hashes. Checked the manifest against the upstream schema. Built the portable C# launcher under Mono. Checked the standalone window, --show-menu, incomplete setup and all four direct campaign/movement combinations with test child processes and simulated ready files.
- Cross-compiled dialog.c for Windows x64. Linked both Windows framework sets with five stand-in game dispatch functions. These test binaries and all user data are excluded. No actual end-to-end Windows build, installed RecompLauncher session, Claire locker playthrough or east office regression playthrough was performed. Keep this a prerelease pending those checks.

## Remaining work

- Additional disc formats for easier imports include single BIN (medium) and CHD or ISO with correct audio handling (large).
- Native Linux and macOS builds would improve portability (large).
- A movable data root would simplify library transfers (large).
- Commented settings and additional diagnostics would help troubleshooting (medium).
- Standalone command-line importing without separate preparation would simplify scripting (small).
- [Recomp Achievements](https://github.com/elripalda/RecompAchievements) would add online achievements, Beaten and Mastered tracking and leaderboards (large). Existing trophies are local.

Use the [developer dashboard](https://recomplauncher.com/dev) to manage the listing and review reports.
