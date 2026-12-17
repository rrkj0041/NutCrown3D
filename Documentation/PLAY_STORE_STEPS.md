# Nut Crown 3D – Play Store upload, step by step

_Prepared 17 Dec 2026. Rules checked that day: new apps must target API 36 (Android 16); new personal accounts need a closed test with 12 testers for 14 days before production._

## What is already ready

| Item | Where |
|---|---|
| Signed release AAB (versionCode 1, version 1.0, target API 36, 51.5 MB) | `Builds/Android/NutCrown3D.aab` |
| Upload keystore + passwords | `C:\Users\Sam\NutCrownKeys\` (outside the repo, never commit it) |
| App icon 512×512 | `StoreListing/icon-512.png` |
| Feature graphic 1024×500 | `StoreListing/feature-graphic-1024x500.png` |
| Phone screenshots | **You take them** (Step 5a), crop script: `StoreListing/crop-screenshots.ps1` |
| Name, short and full description | `StoreListing/listing-text.md` |
| Privacy policy page | `docs/privacy-policy.html` → goes live after step 1 |

## Step 0 – Back up the key (5 min, do it today)

Copy the whole `C:\Users\Sam\NutCrownKeys` folder to **two** safe places (a private Google Drive folder and a pendrive). Without this key and its password you cannot ship updates. Never share it or put it in git.

## Step 1 – Put the privacy policy online (GitHub Pages)

1. Fill your contact email in `docs/privacy-policy.html` (replace both `CONTACT_EMAIL`), then commit and push.
2. GitHub → repo **NutCrown3D** → **Settings → Pages** → Source: *Deploy from a branch* → Branch `main`, folder `/docs` → Save.
3. After 1–2 minutes this opens: `https://rrkj0041.github.io/NutCrown3D/privacy-policy.html`

## Step 2 – Developer account ($25 one time)

1. Open <https://play.google.com/console/signup> with the Google account you want to own the app.
2. Choose **Yourself (personal account)**.
3. Pay the $25 fee, fill your legal name and address, verify your identity with a government ID (Aadhaar/PAN/passport), verify phone and email.
4. Google also asks you to verify that you have an Android device: install the **Play Console** app on your Note 10+ and sign in.
5. Verification can take a few days.

## Step 3 – Create the app

Play Console → **Create app**
- App name: `Nut Crown 3D`
- Default language: English (United States) – en-US
- App or game: **Game** · Free or paid: **Free**
- Tick the declarations → **Create app**

## Step 4 – App content (left menu: Policy and programs → App content)

| Section | Answer |
|---|---|
| Privacy policy | `https://rrkj0041.github.io/NutCrown3D/privacy-policy.html` |
| App access | All functionality is available without special access |
| Ads | **No, my app does not contain ads** (this build has no ad SDK; it only shows simulated "TEST AD" panels, see note below) |
| Content rating | Start questionnaire → email → category **Game** → answer **No** to violence, sex, language, drugs, gambling, user interaction/chat, sharing location, digital purchases → Submit. Expect rating **Everyone / 3+** |
| Target audience | **13–15, 16–17, 18+**. (Ticking under 13 brings the strict Families policy.) If asked "could your app unintentionally appeal to children", answer honestly; a simple puzzle with cartoon art may trigger a review, that is normal |
| News app | No |
| Data safety | Does your app collect or share user data? **No**. Encryption in transit: not applicable. Account deletion: no accounts. Submit |
| Government app | No |
| Financial features | My app doesn't provide any financial features |
| Health | No health features |

> **Ads note:** the rewarded "ad" for a life is a simulated panel that says TEST AD. That is fine for testing. Before production, either replace it with real AdMob (then change the Ads answer to Yes, update Data safety and the privacy policy), or relabel it as a free bonus. Production AdMob IDs stay out of code.

## Step 5a – Screenshots (10 min)

On the Note 10+, take 4–6 screenshots (Power + Volume down): a level in progress, a nearly solved board, Level Cleared with the crown, the level map, Trophies. Avoid the main menu (it shows the TEST BANNER bar). Note 10+ screenshots are 1440×3040, which is taller than Play allows (max 1:2), so copy them to StoreListing\screenshots\raw and run:

```powershell
powershell -ExecutionPolicy Bypass -File StoreListing\crop-screenshots.ps1
```

The cropped 1440×2880 files appear as StoreListing\screenshots\play_01.png… (Or just send them to Claude and it will crop them.)

## Step 5 – Store listing (Grow users → Store presence → Main store listing)

- App name, short description, full description: copy from `StoreListing/listing-text.md`
- App icon: `StoreListing/icon-512.png`
- Feature graphic: `StoreListing/feature-graphic-1024x500.png`
- Phone screenshots: upload 2–8 `play_XX.png` from `StoreListing/screenshots/`
- Category: Game → **Puzzle**; contact email (shown publicly)
- Save

## Step 6 – Closed test with 12 testers (14 days, mandatory for new personal accounts)

1. Collect **12+ Gmail addresses** of friends/family with Android phones.
2. **Test and release → Testing → Closed testing → Create track** (or use "Alpha").
3. **Testers** tab → Create email list → add the 12+ emails → Save. Copy the **opt-in link**.
4. **Countries/regions**: add India (and others you want).
5. **Create new release** → Play App Signing: keep **"Use Google-generated key"** (recommended) → upload `Builds/Android/NutCrown3D.aab`.
   - Release name: `1.0 (1)` · Release notes: `First test release.`
6. Next → **Save → Send for review** (first review can take a few days).
7. Send testers the opt-in link: they open it, tap **Become a tester**, then install from Play Store. They must **stay opted in for 14 days** in a row and should actually open and play the game a few times.

## Step 7 – Apply for production (after 14 days)

1. Dashboard → **Apply for production** → answer the questions about your test (how many testers, feedback you got, what you changed).
2. When approved: **Production → Create new release** → add the same (or newer) AAB → choose countries → **Send for review**.
3. Live on Play Store usually within a few days of approval.

## Every future update

1. Bump **Bundle Version Code** by 1 (and Version, e.g. 1.0.1) in Player Settings.
2. Close Unity, then build signed AAB (see "Rebuild the AAB" below).
3. Upload to the testing or production track.

## Rebuild the AAB (Unity closed)

```powershell
$p = ((Get-Content C:\Users\Sam\NutCrownKeys\KEYSTORE_PASSWORDS.txt | Select-String '^Keystore pass').Line -split ':\s*',2)[1].Trim()
$env:NUTCROWN_KEYSTORE='C:\Users\Sam\NutCrownKeys\nutcrown-upload.keystore'; $env:NUTCROWN_KEYSTORE_PASS=$p; $env:NUTCROWN_KEY_ALIAS='upload'; $env:NUTCROWN_KEY_PASS=$p
& 'E:\Unity\Editors\6000.3.30f1\Editor\Unity.exe' -batchmode -quit -projectPath C:\Users\Sam\Downloads\NutCrown3D -buildTarget Android -executeMethod NutCrown.EditorTools.BuildScript.BuildAndroidAab -logFile "$env:TEMP\nutcrown_aab.log" | Out-Null
```

Output: `Builds/Android/NutCrown3D.aab`. If the antivirus (Reason Cybersecurity) stalls the build, pause it for the build.
