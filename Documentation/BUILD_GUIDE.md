# Build Guide (Windows + Android)

These steps take you from a clean Windows PC to Nut Crown 3D running on an Android phone.

## 1. Install Unity

1. Download **Unity Hub** from <https://unity.com/download> and install it. Sign in with a free Unity account and activate a **Personal** license (Hub > Preferences > Licenses > Add).
2. In Unity Hub open **Installs > Install Editor** and choose the newest **Unity 6.3 (LTS)** release (version `6000.3.x`).
3. On the modules page tick:
   - **Android Build Support**, together with its children **OpenJDK** and **Android SDK & NDK Tools**
   - **Microsoft Visual Studio Community** (optional, for editing code)
   - **Windows Build Support (IL2CPP)** (optional, only for Windows builds)
4. Accept the Android SDK license and finish the installation (about 10 to 15 GB).

You do not need Android Studio for this. Unity's bundled SDK, NDK and JDK are enough. If you prefer your existing Android Studio SDK, point Unity at it under **Edit > Preferences > External Tools**, but the bundled tools are the tested path.

## 2. Open the project

1. Copy the `NutCrown3D` folder somewhere with a short path, for example `C:\Dev\NutCrown3D`. Long paths can break Android builds on Windows.
2. In Unity Hub choose **Projects > Add > Add project from disk** and pick the `NutCrown3D` folder.
3. Click the project. If Hub reports a different editor version than `6000.3.0f1`, pick your installed 6000.3.x version and confirm. Any 6.3 patch release works.
4. The first import takes a few minutes. When it finishes, the `ProjectSetup` editor script runs once automatically and logs `[NutCrown] Project setup complete` in the Console. It:
   - sets the company and product name, package id `com.nutcrownstudio.nutcrown3d`, portrait orientation, Linear color space, IL2CPP and ARM64 + ARMv7 (Unity 6.3 sets the minimum to Android 7.1, API 25)
   - creates `Assets/Settings/NutCrown_URP.asset` and assigns it as the render pipeline
   - imports **TextMeshPro Essential Resources**
   - creates config assets in `Assets/Resources/NutCrown/` (GameConfig, LevelCatalog, NutColorPalette, SoundSettings, AdsConfig) and the materials it needs
   - creates `Assets/Scenes/Main.unity` and adds it to the build settings
5. If the Console asks you to import TMP Essentials, use **Window > TextMeshPro > Import TMP Essential Resources**. If it says Active Input Handling was changed, restart the editor.
6. You can rerun setup any time with **Nut Crown > Run Project Setup**. It only creates what is missing and never overwrites your edited assets.

## 3. Play in the editor

1. Open `Assets/Scenes/Main.unity`.
2. In the **Game** view's resolution dropdown, add a portrait resolution such as **1080x1920** (or use the Simulator view with any phone).
3. Press **Play**. A mouse click acts as a tap and a click-drag acts as a drag. **Esc** acts as the Android back button.

Your save file is in `%USERPROFILE%\AppData\LocalLow\NutCrown Studio\Nut Crown 3D\`. Delete it to restart progress.

## 4. Run the automated tests

**Window > General > Test Runner**:
- **EditMode > Run All:** 37 tests on rules, solver, generator (all 50 levels), session, undo, stars, economy, daily rewards, ads policy and save system.
- **PlayMode > Run All:** 4 smoke tests that boot the game, play level 1 to completion, and check invalid moves and undo. They back up and restore your save.

## 5. Build an APK and install it on your phone

### 5.1 Prepare the phone

1. On the phone open **Settings > About phone** and tap **Build number** seven times to unlock Developer options.
2. In **Settings > System > Developer options**, turn on **USB debugging**.
3. Connect the phone by USB and accept the "Allow USB debugging?" prompt on the phone.

### 5.2 Build and run in one step

1. **File > Build Profiles** (called Build Settings in older versions), select **Android** and click **Switch Platform**. Wait for reimport.
2. Make sure `Assets/Scenes/Main.unity` is in the scene list (setup adds it).
3. Pick your phone in **Run Device** and click **Build And Run**. Choose an output file such as `Builds/Android/NutCrown3D.apk`.

### 5.3 Or build with the menu and install with adb

1. **Nut Crown > Build Android APK (test)** writes `Builds/Android/NutCrown3D.apk`. It is signed with the debug key unless you set signing variables (see ANDROID_RELEASE_GUIDE.md).
2. Install it from a Command Prompt, using the adb that ships with Unity:

```bat
"C:\Program Files\Unity\Hub\Editor\<version>\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r "C:\Dev\NutCrown3D\Builds\Android\NutCrown3D.apk"
```

Replace `<version>` with your editor folder name, for example `6000.3.2f1`. You can also copy the APK to the phone and open it there, after allowing installs from that file manager.

### 5.4 Command line (CI) build

```bat
"C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -quit ^
  -projectPath "C:\Dev\NutCrown3D" -buildTarget Android ^
  -executeMethod NutCrown.EditorTools.BuildScript.BuildAndroidApk ^
  -logFile "C:\Dev\NutCrown3D\Builds\build.log"
```

**First batch-mode run on a fresh checkout:** TextMeshPro's essentials importer is asynchronous, so a `-quit` run can exit before it finishes. Either open the project once in the editor, or import the package explicitly first:

```bat
"<editor>\Unity.exe" -batchmode -quit -projectPath "C:\Dev\NutCrown3D" ^
  -importPackage "C:\Dev\NutCrown3D\Library\PackageCache\com.unity.ugui@<hash>\Package Resources\TMP Essential Resources.unitypackage"
```

Use `BuildAndroidAab` instead of `BuildAndroidApk` for a Play Store bundle. The command exits with code 1 if the build fails.

## 6. Windows build (optional, development only)

Choose **Windows** in Build Profiles and click **Build**. The game is designed for portrait, so set a windowed resolution such as 540x960 in Player Settings > Resolution and Presentation.

## 7. Troubleshooting

| Symptom | Fix |
|---|---|
| Pink objects | No render pipeline matches the materials. Run **Nut Crown > Run Project Setup**, or check that `Assets/Settings/NutCrown_URP.asset` is assigned in Project Settings > Graphics and in every Quality level. |
| PlayMode tests time out waiting for the main menu | TMP Essentials are missing. Import them (next row). |
| Text missing or squares | Import TMP Essential Resources (Window > TextMeshPro). |
| Taps do nothing | Project Settings > Player > Active Input Handling must be **Input Manager (Old)** or **Both**. |
| "Android SDK not found" | Reinstall the Android modules from Unity Hub > Installs > (gear) > Add modules. |
| Gradle build fails on a long path | Move the project to a shorter path such as `C:\Dev\NutCrown3D`. |
| `adb` shows no device | Replug the cable, re-accept the USB debugging prompt, or install the phone maker's USB driver. |
