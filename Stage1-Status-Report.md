# M Lab Stage 1 status report

**Report date:** 2027-01-01

**Project:** `D:\M_Lab_Unity`  
**Unity:** `6000.7.1f1`  
**Android package:** `com.mlab.mobiletrainer`  
**App version:** `0.2.0`  
**Build:** ARM64 / IL2CPP  
**Latest APK:** `Builds/Android/MLab-Stage1.apk` (23,945,510 bytes; built 2027-01-01; not installed on the connected phone in this pass)

## Requested Stage 1 checks

## Follow-up fixes requested

| Request | Status | Evidence / phone check |
| --- | --- | --- |
| Make the movement joystick clearly visible | **NOT TESTED ON PHONE** | High-contrast ring and larger handle are implemented. The updated joystick appearance was not captured on the phone. |
| Verify gyro right-turn direction | **NOT TESTED ON PHONE** | Landscape-left gyro axes were remapped in code; physical turning was not verified. Enable gyro, calibrate while still, then turn the phone right and confirm the view turns right. |
| Reset ammo and reload state when a drill starts | **NOT TESTED ON PHONE** | Drill start resets each weapon's magazine/reserve, selected weapon, reload/trigger state, recoil and ADS. On phone: fire/reload, start a new drill, and confirm the initial ammo and idle reload state return. |
| Keep targets visible; make Flick brief; fix Recoil board and show bullet pattern | **NOT TESTED ON PHONE** | Target spawning checks line of sight; Flick targets expire after 1.35 seconds; Recoil uses a fixed board and visible impact marks. These changes passed Unity script compilation, but were not exercised on the phone. |
| Replace block rifle and hands with a free CC0 model | **NOT TESTED ON PHONE** | The runtime now loads the Quaternius `AssaultRifle_1` model and Drillimpact's gloved first-person arms. Both sources identify the assets as CC0 1.0; in-game fit/visibility still needs a phone check. |
| Push the normal Unity folder tree to GitHub | **NOT DONE** | Local Git cannot find its `remote-https` helper (`git-remote-https`); the GitHub remote could not be queried or pushed from this machine. |

### CC0 model sources

- [Quaternius — Ultimate Guns Pack](https://quaternius.com/packs/ultimategun.html), `AssaultRifle_1.fbx`, CC0 1.0: https://creativecommons.org/publicdomain/zero/1.0/
- [Drillimpact — PSX First Person Arms](https://drillimpact.itch.io/psx-first-person-arms-free), `arms_rig.fbx` and `arms_gloves_01.png`, CC0 1.0.

| Request | Status | Phone evidence / notes |
| --- | --- | --- |
| Force landscape and put the joystick left and fire/scope/reload/gyro right | **DONE** | Installed build opened in landscape (2400x1080 screenshot from the phone); controls are on the requested sides. See [landscape controls](./Stage1-Report/Photos/landscape-controls.png). |
| Add a clear rifle with hands, scope view, recoil, muzzle flash, hit markers, and sounds | **NOT TESTED** | The CC0 rifle and gloved arms are integrated and the Android build succeeded, but this updated model and the effects were not tested on the phone. The existing [scope view](./Stage1-Report/Photos/scope-view.png) shows an earlier build and is not evidence for the new model. |
| Replace capsules with human-shaped targets with head and body hits | **NOT TESTED** | Human-shaped targets and separate head/body hitboxes are visible/implemented. I fired two rounds, but both missed (0 hits / 2 shots); therefore head/body hit registration and hit feedback are not confirmed. See [human targets after the attempted shots](./Stage1-Report/Photos/body-hit-not-confirmed.png). |
| Drag right looks right; horizontal inversion is off by default | **DONE** | Settings showed horizontal inversion OFF. A rightward screen drag moved the arena/targets left, confirming the camera turned right. See the [before](./Stage1-Report/Photos/landscape-controls.png) and [after](./Stage1-Report/Photos/right-drag-after.png) screenshots and [settings](./Stage1-Report/Photos/settings-inversion-off.png). |
| Results popup and top bar show the same stats | **DONE** | The phone screenshot shows `HITS 0 / SHOTS 2` and `ACCURACY 0%` both in the top bar and popup. See [results and top-bar stats](./Stage1-Report/Photos/results-top-popup-stats.png). |
| Show a version number on screen | **DONE** | `v0.2.0` is visible in the top-left subtitle in the landscape gameplay screenshot. |

## Other work in this update

- Forced Android orientation to Landscape Left and disabled portrait autorotation in both runtime and build settings.
- Repositioned the mobile HUD for landscape and arranged the movement control on the left with firing and utility controls on the right.
- Added a scoped circular aperture over the magnified camera view.
- Replaced capsule-only targets with original head, torso, arm, and leg shapes; head and body use separate hitboxes. Headshot counts are saved with session results.
- Added the Quaternius CC0 rifle mesh and Drillimpact CC0 gloved first-person arms; retained the existing scope overlay, muzzle flash, recoil, hit-marker feedback, and generated shot/hit audio.
- Changed the results popup to read the current session's live stats, matching the top bar instead of relying on a prior saved session.
- Added a Unity-oriented `.gitignore` and this short README. Build/cache/log folders, APKs, and common signing/secret files are excluded; report screenshots are kept under `Stage1-Report/Photos`.

## Verification limits and next checks

The updated APK was not installed or observed on the phone in this pass. The following remain unverified on-device:

1. Install the latest APK, inspect joystick visibility and the rifle/arms fit, then test ADS, a shot, recoil, muzzle flash, hit marker, and shot/hit audio.
2. Enable gyro, keep the phone still to calibrate, then turn right/left and up/down to check direction.
3. Use a drill, spend/reload ammunition, then start a new drill and confirm ammo and reload state reset.
4. Confirm Flick targets expire and reappear in visible lanes; fire at the fixed Recoil board and confirm the bullet pattern remains visible.
5. Drag the joystick and confirm the player moves; test a separate head hit and body hit.

The previous Stage 1 checks for pausing, reload ammunition, weapon-specific ammunition retention, and local settings persistence were done before this landscape update and were not repeated here.

## Approval and publishing

Stage 1 remains **unapproved**; Stage 2 has not started. The project is published in the public repository [Hetu7803/M-Lab-Unity-Stage1](https://github.com/Hetu7803/M-Lab-Unity-Stage1).

The existing GitHub upload still has flattened files at the repository root. This follow-up's normal-folder project tree and refreshed archive have not yet been published. The local Git HTTPS transport helper is missing, so the normal `git push` attempt cannot run; the updated project and report still need to be uploaded through GitHub.

The local Git installation still lacks its HTTPS transport helper, so this publication was made through GitHub's upload page rather than `git push`. The latest APK remains on the D: drive and is not included in the repository.
