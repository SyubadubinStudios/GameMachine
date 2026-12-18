# Google Play IARC Content Rating & App Content Answers — Game Machine

> Exact answers for **Google Play Console → App content** declarations (`Content rating`, `Ads`, `Target audience`, `App access`, `News/COVID/Gov/Financial`).

## 1. IARC Content Rating Questionnaire
- **Category:** Game
- **Email address for rating certificate:** `support@syubadubinstudios.com`

| Section / Question | Answer | Explanation |
| :--- | :---: | :--- |
| **Violence:** Does the game contain any violence? | **Yes (Mild / Fantasy Arcade Violence)** | Retro cartoon/arcade combat in Beat'em Up, Fighting, Run & Gun, and Light Gun 3D modes (enemies vanish into colorful neon sparks/pixels). |
| — Does it depict realistic violence against humans? | **No** | Stylized cel-shaded/arcade characters and cyber robots/aliens. |
| — Does it contain blood, gore, dismemberment, or suffering? | **No** | Zero blood or gore; defeated enemies pop into arcade score numbers & particle bursts. |
| — Frequency / Intensity | **Mild / Cartoon / Fantasy** | Classic 1980s–1990s family arcade hall tone. |
| **Fear / Horror:** Intense horror or frightening imagery? | **No** | Bright Midnight Candy neon palette. |
| **Sexuality / Nudity:** Any suggestive themes or nudity? | **No** | None. |
| **Gambling:** Simulated gambling, loot boxes, or real-money wagering? | **No** | Arcade Tokens are earned purely through gameplay and never purchased or wagered. |
| **Language:** Profanity or crude humor? | **No** | Clean all-ages arcade copy (EN & ID). |
| **Controlled Substances:** Alcohol, tobacco, or drugs? | **No** | None. |
| **Online Interaction:** Does the app allow users to interact or exchange content online? | **No unstructured chat / Optional game input sync only** | No voice chat, no free-text chat, no user-uploaded public photos; optional Rollback Netplay exchanges 12-byte controller inputs only. |
| **Shares user location / Digital purchases / Unrestricted web access?** | **No** | None. |

### Expected IARC Ratings
- **ESRB:** Everyone (E) / Everyone 10+ (Fantasy Violence)
- **PEGI:** PEGI 7 (Mild Violence)
- **USK:** USK 6
- **IARC Generic:** 7+

## 2. Other App Content Declarations
| Play Console Section | Answer |
| :--- | :--- |
| **Ads** | **No, my app does not contain ads.** |
| **App access** | **All functionality is available without special access** (no login wall; 105 games immediately playable on launch). |
| **Target audience & content** | Select **13–15, 16–17, 18 and over** (or include 9–12 if desired; selecting 13+ avoids extra COPPA/Families SDK review delays while remaining family-friendly). |
| **News app / Government app / Financial features / Health** | **No** to all. |
| **Advertising ID declaration** | **No** — app does not use `AD_ID`. |
| **16 KB Memory Page Size Compliance** | **Compliant** — all native `libraylib.so` binaries (`arm64-v8a`, `armeabi-v7a`, `x86_64`) compiled with `-Wl,-z,max-page-size=16384` and APK zipaligned with `-P 16`. |
