# ECHO Scanner Android / AR (Vuforia)

This deliverable is isolated under `Assets/_TheLastShift/AR/`. The app runs on **Vuforia Engine 11.4.4**; it does not use ARCore, AR Foundation or Google Play Services for AR, so it works on phones without ARCore support. The scene builder creates `Scenes/EchoScanner.unity` and an Android Build Profile with only the Scanner scene. It does not change the project's global scene list.

## Generate the Unity scene and profile

Vuforia Engine is not in git: the 138 MB package tarball exceeds GitHub's file limit. Download `com.ptc.vuforia.engine-11.4.4.tgz` from the Vuforia developer portal with your own account and place it in `Packages/` (the manifest references it as `file:com.ptc.vuforia.engine-11.4.4.tgz`).

Open the project in Unity 6000.5.6f1 and run **The Last Shift → ECHO Scanner → Create isolated AR scene and profile**. The builder adds a Vuforia AR Camera, sets Vuforia's ARCore requirement to `DONT_USE`, and wires the Room 204 model and the marker texture into `EchoScannerAppController`. Put the Vuforia license key in Vuforia Engine configuration, or set `VUFORIA_LICENSE_KEY` before running the builder. Install Android Build Support in Unity Hub first if the isolated Android profile is missing.

Select the `ECHO Scanner Android` Build Profile, set the Android application identifier and signing key in its Android Player settings, then build an APK, or run **The Last Shift → ECHO Scanner → Build ECHO Scanner APK**, which builds a development ARM64 APK (Android 10+, portrait) to `Builds/EchoScanner/ECHO-Scanner-204.apk` and restores the Android player settings afterwards. Keep the PC game and Scanner app on the same Wi-Fi network.

## Room 204 flow on the phone

1. **Pair:** tap *QUÉT QR GHÉP VỚI PC* and point the camera at the QR shown at the room 204 station. The QR is decoded with ZXing.Net from the RGB888 frames Vuforia already owns (Vuforia's own barcode observer could not read the dense pairing QR on device).
2. **Recognize:** in phase `RecognizeAA`, centre an AA/AAA battery and tap *QUÉT PIN*. The frame is captured inside Vuforia's state update and sent to the Room 204 model; the result goes to the PC as `recognition.result`.
3. **Marker:** in phase `ScanMarker`, hold the printed marker in view for at least 0.5 s; the app sends `marker.clue_discovered`.
4. **Circuit:** in phase `CircuitReady`, the ECHO 204 device appears in 3D on the marker, with the same layout and rules as the PC bench (`RepairCircuit`). The tray holds only the battery just scanned. Drag the battery into the power bay (the data port is rejected), tap the battery to flip it so + faces the copper contact, drag lead P to post IN and lead OUT to post R, tap the toggle to close the switch, then press *KIỂM TRA THIẾT BỊ*. Moving parts needs the switch open. When `RepairCircuit` reports no fault the app sends `circuit.completed`, the indicator turns green, and the PC records success and continues the game.

## Print the marker

Print `Art/EchoBenchMarker.png` at **16 cm × 16 cm**, at 100% scale, with no page fitting or cropping. Place it flat under even lighting. The app creates a runtime Vuforia Image Target named `echo_204_bench_v1`; the PC contract uses clue `echo_204_wiring_v1`.

## Room 204 recognition model

The app uses Trường's Sentis runtime model and adapter under `Assets/_TheLastShift/DeepLearning/Room204/Android/`. The scene references `Models/room204_scanner.bytes` and `Models/room204_model_manifest.json` directly; the adapter verifies the runtime SHA-256 before loading it.

Vuforia delivers RGB888 frames in the camera sensor's landscape orientation. The controller rotates them to match the screen orientation (portrait = 90° clockwise) before the adapter crops a 224 × 224 square. If a phone's sensor is mounted upside down, set `extraClockwiseRotation` to 180 on `EchoScannerAppController` and verify on the device.

The PC validates the announced version against `Assets/StreamingAssets/EchoScanner/models.json`. Keep its model version, ONNX SHA-256 identity and `batteryAaMinConfidence` in sync with the Android model manifest.

## Device test scene

**The Last Shift → ECHO Scanner → Build Vuforia A14 recognition test** builds `Scenes/VuforiaRoom204DeviceTest.unity` as a standalone APK for checking marker tracking and battery recognition without a PC.
