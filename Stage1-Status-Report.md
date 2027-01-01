# M Lab Stage 1 status report

**Report date:** 2026-12-26  
**Project:** `D:\M_Lab_Unity`  
**Unity:** `6000.7.1f1`  
**Android package:** `com.mlab.mobiletrainer`  
**App version:** `0.2.0`  
**Build:** ARM64 / IL2CPP  
**Latest APK:** `Builds/Android/MLab-Stage1.apk` (23,409,294 bytes; built 2026-12-26 and installed on the connected phone)

## Requested Stage 1 checks

| Request | Status | Phone evidence / notes |
| --- | --- | --- |
| Force landscape and put the joystick left and fire/scope/reload/gyro right | **DONE** | Installed build opened in landscape (2400x1080 screenshot from the phone); controls are on the requested sides. See [landscape controls](./Stage1-Report/Photos/landscape-controls.png). |
| Add a clear rifle with hands, scope view, recoil, muzzle flash, hit markers, and sounds | **NOT TESTED** | Rifle/hands and a circular magnified scope view were visible on the phone. Recoil, muzzle flash, and hit-marker effects were not conclusively observed during a shot. Procedural shot/hit audio is present in code, but audible playback was not verified. See [scope view](./Stage1-Report/Photos/scope-view.png). |
| Replace capsules with human-shaped targets with head and body hits | **NOT TESTED** | Human-shaped targets and separate head/body hitboxes are visible/implemented. I fired two rounds, but both missed (0 hits / 2 shots); therefore head/body hit registration and hit feedback are not confirmed. See [human targets after the attempted shots](./Stage1-Report/Photos/body-hit-not-confirmed.png). |
| Drag right looks right; horizontal inversion is off by default | **DONE** | Settings showed horizontal inversion OFF. A rightward screen drag moved the arena/targets left, confirming the camera turned right. See the [before](./Stage1-Report/Photos/landscape-controls.png) and [after](./Stage1-Report/Photos/right-drag-after.png) screenshots and [settings](./Stage1-Report/Photos/settings-inversion-off.png). |
| Results popup and top bar show the same stats | **DONE** | The phone screenshot shows `HITS 0 / SHOTS 2` and `ACCURACY 0%` both in the top bar and popup. See [results and top-bar stats](./Stage1-Report/Photos/results-top-popup-stats.png). |
| Show a version number on screen | **DONE** | `v0.2.0` is visible in the top-left subtitle in the landscape gameplay screenshot. |

## Other work in this update

- Forced Android orientation to Landscape Left and disabled portrait autorotation in both runtime and build settings.
- Repositioned the mobile HUD for landscape and arranged the movement control on the left with firing and utility controls on the right.
- Added a scoped circular aperture over the magnified camera view.
- Replaced capsule-only targets with original head, torso, arm, and leg shapes; head and body use separate hitboxes. Headshot counts are saved with session results.
- Added a procedural rifle model with sleeves/gloved hands, a scoped optic, muzzle flash light/mesh, recoil animation, hit-marker feedback, and generated shot/hit audio clips.
- Changed the results popup to read the current session's live stats, matching the top bar instead of relying on a prior saved session.
- Added a Unity-oriented `.gitignore` and this short README. Build/cache/log folders, APKs, and common signing/secret files are excluded; report screenshots are kept under `Stage1-Report/Photos`.

## Verification limits and next checks

The phone can be controlled by ADB for taps and screenshots, but that does not verify sound by listening or gyro response by physically turning the device. The following remain unverified on-device:

1. Confirm an actual head hit and body hit separately: start a drill, place each hitbox under the reticle, fire once, and confirm the respective `HEADSHOT` / `BODY HIT` feedback.
2. Hold FIRE and observe the muzzle flash and visible recoil; confirm the hit marker after a successful hit.
3. Enable sound on the phone and listen for the shot and hit sounds.
4. Enable gyro, keep the phone still to calibrate, then turn the phone right/left and up/down to check direction.
5. Drag the joystick and confirm the player moves; joystick movement was not exercised in this pass.

The previous Stage 1 checks for pausing, reload ammunition, weapon-specific ammunition retention, and local settings persistence were done before this landscape update and were not repeated here.

## Approval and publishing

Stage 1 remains **unapproved**; Stage 2 has not started. The project is published in the public repository [Hetu7803/M-Lab-Unity-Stage1](https://github.com/Hetu7803/M-Lab-Unity-Stage1).

The GitHub web uploader placed the individual project files at the repository root instead of preserving their folders. Use [M_Lab_Unity_Stage1_Source.zip](./M_Lab_Unity_Stage1_Source.zip) and extract it before opening the project in Unity; the archive preserves the correct Unity folder layout, report, and screenshots. It contains 64 tracked project files (about 1.57 MiB uncompressed), excluding Unity caches, build outputs, APKs, and credentials.

The local Git installation still lacks its HTTPS transport helper, so this publication was made through GitHub's upload page rather than `git push`. The latest APK remains on the D: drive and is not included in the repository.
