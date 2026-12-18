# Game Machine — Google Play Store Publishing Kit (`v2.2.0`)

> **Application ID:** `com.syubadubinstudios.gamemachine`  
> **Version:** `2.2.0` (`versionCode: 220`)  
> **Min SDK / Target SDK:** Android 7.0 (`API 24`) / Android 16 (`API 36`)  
> **ABIs:** `arm64-v8a`, `armeabi-v7a`, `x86_64` — **16 KB Memory Page Size Compliant** (`-Wl,-z,max-page-size=16384` + `zipalign -P 16`)  
> **Developer:** Ariana Mischa Fadhila — Syubadubin Studios

---

## 1. Directory Inventory

| Asset / File | Path | Play Console Field |
| :--- | :--- | :--- |
| **Signed Play Store Bundle (`.aab`)** | `release-artifacts/GameMachine-v2.2.0-android-playstore.aab` | Production / Testing Release Upload |
| **Signed Universal APK (`.apk`)** | `release-artifacts/GameMachine-v2.2.0-android-universal.apk` | Direct Device Testing / GitHub Releases |
| **App Icon (512×512 PNG)** | `store/google-play/graphics/app-icon-512x512.png` | Store Listing → App icon |
| **Adaptive Icon Foreground (1024×1024)** | `store/google-play/graphics/adaptive-icon-foreground-1024.png` | Android `mipmap-*` source |
| **Feature Graphic (1024×500 PNG)** | `store/google-play/graphics/feature-graphic-1024x500.png` | Store Listing → Feature graphic |
| **Feature Graphic Clean (No Text)** | `store/google-play/graphics/feature-graphic-clean-1024x500.png` | Localized Promo Variants |
| **Phone & Tablet Screenshots** | `store/google-play/screenshots/` | Store Listing → Phone (16:9), 7-inch & 10-inch Tablet |
| **English Listing (`en-US`)** | `store/google-play/listings/en-US.md` | Main Store Listing (EN) |
| **Indonesian Listing (`id`)** | `store/google-play/listings/id.md` | Store Listing Translation (ID) |
| **Structured Metadata JSON** | `store/google-play/metadata/app-metadata.json` | CI / Fastlane Supply Reference |
| **Data Safety Form Answers** | `store/google-play/forms/data-safety.md` | App Content → Data Safety |
| **IARC & App Content Answers** | `store/google-play/forms/content-rating-iarc.md` | App Content → Content Rating / Ads / Audience |
| **Landing & Legal Web Pages** | `store/google-play/pages/{index,privacy-policy,terms-of-service,support}.html` | Website, Privacy Policy & Data Deletion URLs |

---

## 2. Build & Deploy Commands

```powershell
# 1. Rebuild 16 KB page-aligned Raylib 5.5 Android native libraries (if updating Raylib)
powershell -ExecutionPolicy Bypass -File scripts\build-raylib-android.ps1

# 2. Build & verify Signed Universal APK + Signed Google Play AAB (set the upload keystore password first)
$env:GM_KEYSTORE_PASS = "<your keystore password>"
powershell -ExecutionPolicy Bypass -File scripts\build-android.ps1

# 3. Install & launch on a connected USB-Debugging Android device
powershell -ExecutionPolicy Bypass -File scripts\deploy-android.ps1 -Launch -CaptureScreenshot
```

> **Security Note:** Your upload keystore is stored locally at `installer\android-keystore\gamemachine-upload.keystore` and explicitly ignored by `.gitignore`. Back it up securely in a password manager / encrypted vault before uploading your first AAB to Google Play Console!

---

## 3. Step-by-Step Google Play Console Submission Checklist

- [ ] **1. Publish Legal & Landing Pages**: Host `store/google-play/pages/` (e.g., via GitHub Pages on `https://syubadubin.github.io/GameMachine/`) and verify `privacy-policy.html` and `support.html` return HTTP 200.
- [ ] **2. Create App in Play Console**: App name `Game Machine`, Default language `English (United States)`, App or game: `Game`, Free.
- [ ] **3. App Content Declarations**:
  - Privacy Policy URL → `https://syubadubin.github.io/GameMachine/privacy-policy.html`
  - App Access → All functionality available without special access
  - Ads → No, my app does not contain ads
  - Content Rating (IARC) → Fill using `forms/content-rating-iarc.md`
  - Target Audience → 13+ (or 9+ as preferred)
  - Data Safety → Fill using `forms/data-safety.md`
  - Advertising ID → No
- [ ] **4. Main Store Listing (`en-US` + `id`)**:
  - Copy text from `listings/en-US.md` and add `Indonesian (id)` translation from `listings/id.md`
  - Upload `graphics/app-icon-512x512.png` and `graphics/feature-graphic-1024x500.png`
  - Upload the 8 screenshots of each slot: `screenshots/phone/` (`1920×1080`), `screenshots/tablet-7inch/` (`1920×1200`), `screenshots/tablet-10inch/` (`2560×1600`)
  - `screenshots/device-live/` holds unedited captures from a real Android tablet (Huawei MatePad, 1920×1200) as proof-of-device / optional extra tablet shots
- [ ] **5. Release Upload & Play App Signing**:
  - Opt in to **Play App Signing** (recommended)
  - Upload `release-artifacts/GameMachine-v2.2.0-android-playstore.aab` to Internal / Closed Testing track first, verify Pre-Launch Report (0 crashes, 16 KB page-size badge green), then promote to Production!
  - **New personal developer accounts:** Google requires a closed test with at least 12 opted-in testers for 14 continuous days before you can apply for Production access.
  - Every new upload needs a higher `versionCode`: bump it via `scripts\build-android.ps1 -Version 2.2.1 -VersionCode 221`.

---

## 4. Device Testing Notes

- `scripts\deploy-android.ps1` installs through `scripts\adb-install-autoapprove.py`, which taps through the Huawei/EMUI "install via ADB" warning and security-scan screens automatically (uiautomator cannot read those screens, so they are detected by pixel sampling). On other devices the install simply completes.
- Android asset loading: the APK carries `assets/Assets/**` and `assets/Mods/**`. raylib on Android resolves files through `android_fopen()` (APK assets first, then `{filesDir}/name`), so `AssetManager.RlPath()` hands raylib paths relative to the app files dir, e.g. `Assets/Fonts/NotoSans-Bold.ttf`.
- Verified on 2026-12-18: Huawei MatePad AGS6-W09 (Android 10 / API 29, arm64): hub at 60 FPS, all fonts, 56 textures, 12 GLB models, GLES3 shaders loaded with 0 file-open failures; touch gameplay working.

