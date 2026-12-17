# Android Release Guide

This guide covers what to do between "it runs on my phone" and "it is live on Google Play". Follow BUILD_GUIDE.md first.

> **Status:** A debug-signed test APK has been built successfully with Unity 6000.3.30f1 (51 MB, targetSdk 36, arm64-v8a + armeabi-v7a). No release-signed build has been made, and real ads have not been integrated or tested. Everything below describes steps you need to do on your own machine and accounts.

## 1. Identity and versioning

In **Project Settings > Player**:

| Setting | Default from ProjectSetup | Change it to |
|---|---|---|
| Company Name | NutCrown Studio | Your studio name |
| Product Name | Nut Crown 3D | Keep or rename |
| Package Name | `com.nutcrownstudio.nutcrown3d` | A reverse domain you own. **It cannot change after the first upload.** |
| Version | 1.0.0 | Bump for each release |
| Bundle Version Code | 1 | Increase by 1 for **every** upload |
| Minimum API Level | 25 (Android 7.1, Unity 6.3's minimum) | Keep |
| Target API Level | Automatic (highest installed) | Must meet Google Play's current requirement. Check the Play Console's "Target API level" page and install that SDK platform through Unity if needed. |
| Scripting Backend | IL2CPP | Keep (required for 64-bit) |
| Target Architectures | ARM64 + ARMv7 | Keep. ARM64 is mandatory |

Also set an app icon under **Player > Icon** (Adaptive and Legacy). The project does not ship an icon image. A 1024×1024 PNG of the crown logo on the purple gradient works well.

## 2. Create an upload keystore (once)

1. **Project Settings > Player > Publishing Settings > Keystore Manager > Create New > Anywhere**, save it **outside** the project folder (for example `C:\Keys\nutcrown-upload.keystore`).
2. Pick a strong keystore password, create an alias (for example `upload`) with its own password and a validity of 25+ years.
3. Back it up somewhere safe. If you lose it you need Google's upload-key reset process.

`.gitignore` already excludes `*.keystore` and `*.jks`. Never commit keys or passwords.

### Signing through BuildScript

`Nut Crown > Build Android App Bundle (AAB, release)` and the command line build read these environment variables:

```bat
set NUTCROWN_KEYSTORE=C:\Keys\nutcrown-upload.keystore
set NUTCROWN_KEYSTORE_PASS=********
set NUTCROWN_KEY_ALIAS=upload
set NUTCROWN_KEY_PASS=********
```

If `NUTCROWN_KEYSTORE` is not set, the build is signed with the debug key, which Google Play rejects. Set the variables, then start Unity from that same Command Prompt so the editor inherits them.

## 3. Release build settings

- **Development Build:** off.
- **Build App Bundle (Google Play):** on (the AAB menu item sets this).
- **Player > Other Settings > Managed Stripping Level:** Low or Medium. Test the stripped build on a device.
- **Player > Publishing Settings > Minify:** Release with R8 is optional. Test it on a device if you enable it, especially with AdMob.
- Check that `Assets/Resources/NutCrown/GameConfig.asset` has your real **Privacy Policy URL** and **Terms URL**.
- Replace the template texts in `Assets/Scripts/Core/LegalTexts.cs` with your own reviewed privacy policy and terms.

Build with **Nut Crown > Build Android App Bundle (AAB, release)**. The output is `Builds/Android/NutCrown3D.aab`.

## 4. Ads (Google AdMob), optional

The game runs with **simulated test ads** by default (`AdsConfig.Mode = SimulatedTest`). They are an on-screen panel with no SDK and no network traffic. To ship real ads:

1. Create an AdMob account at <https://admob.google.com>, add an Android app, and create three ad units: **Rewarded**, **Interstitial**, **Banner**.
2. Install the **official Google Mobile Ads Unity plugin** from Google's GitHub releases (<https://github.com/googleads/googleads-mobile-unity/releases>), or through OpenUPM as described in Google's docs (<https://developers.google.com/admob/unity/quick-start>). Let the External Dependency Manager resolve Android dependencies (**Assets > External Dependency Manager > Android Resolver > Force Resolve**).
3. **Assets > Google Mobile Ads > Settings:** enter your **AdMob Android App ID**. While testing you can use Google's sample app ID from their docs.
4. **Project Settings > Player > Other Settings > Scripting Define Symbols (Android):** add `NUTCROWN_ADMOB`. This compiles `AdMobAdsProvider.cs`.
5. Open `Assets/Resources/NutCrown/AdsConfig.asset`:
   - set **Mode** to `AdMob`
   - keep **Use Test Ad Units** ticked while testing. This uses Google's published sample ad units
   - paste your production ad unit IDs into the three fields. Production IDs are kept in this asset, never in code
6. Test on a real device with test units, and register your phone as a test device in AdMob. Check that:
   - the rewarded ad grants coins only after it is watched to the end
   - the interstitial appears only after Continue on the Level Cleared screen, at the configured frequency
   - the banner appears only on the main menu and level select
7. Only for the final release build, untick **Use Test Ad Units**. Never click your own live ads.

**Consent (required for EEA/UK users):** this project does **not** include a consent flow. Before serving personalized ads, integrate Google's **User Messaging Platform (UMP)**, which is included in the Google Mobile Ads plugin, and configure a GDPR message in AdMob > Privacy & messaging. Until then, keep ads disabled or limit them to non-personalized requests in regions that need consent.

`AdMobAdsProvider.cs` follows the plugin's documented API (`MobileAds.Initialize`, `RewardedAd.Load`, `InterstitialAd.Load`, `BannerView`). It has **not been compiled or run** against the plugin. Expect to check it the first time you enable `NUTCROWN_ADMOB`, especially if the plugin's API has changed.

## 5. Google Play Console

1. Create a developer account (one-time fee) at <https://play.google.com/console>.
2. **Create app:** name, default language, App, Free.
3. Complete **App content**:
   - Privacy policy URL (required when ads are on)
   - Ads declaration ("Contains ads" if AdMob is enabled)
   - Data safety form. Local save only. If AdMob is on, declare the data the Google Mobile Ads SDK collects (device or advertising ID, diagnostics), following Google's own guidance.
   - Target audience. Choosing ages under 13 brings Families policy requirements, including Families-certified ad settings.
   - Content rating questionnaire (IARC)
4. **Store listing:** short and full description, 512×512 icon, 1024×500 feature graphic, at least 2 phone screenshots (portrait).
5. **Testing > Internal testing:** create a release, upload `NutCrown3D.aab`, add testers, roll out. Install from the opt-in link on a real phone.
6. Enable **Play App Signing** when asked. Google keeps the app signing key and you keep the upload key.
7. Some new personal developer accounts must run a closed test with a minimum number of testers for a set period before production access. Check the current requirement in your Play Console.
8. Promote to **Production** when ready.

## 6. Pre-release checklist

- [ ] Plays from level 1 to 50 on a low-end and a high-end phone, with no stutter on the Level Cleared showcase
- [ ] Back button: closes popups, returns to menu, double press quits
- [ ] Pause and resume (home button, incoming call) keeps the level state and audio
- [ ] Save survives an app kill and a reinstall over the top. Progress is lost on uninstall (no cloud save)
- [ ] Settings for music, sound, vibration and language persist
- [ ] Daily reward claims once per day, and changing the device date backwards does not grant extra coins
- [ ] Notch and punch-hole phones: the HUD stays inside the safe area
- [ ] Ads: test units, frequency caps, no ads during gameplay, consent flow (if EEA)
- [ ] Privacy policy URL and in-game text are final
- [ ] Version code bumped
