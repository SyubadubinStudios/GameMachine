# Google Play Data Safety Form — Game Machine (`com.syubadubinstudios.gamemachine`)

> Exact answers for **Google Play Console → Policy and programs → App content → Data safety**.

## 1. Overview Questions
| Question | Answer | Notes |
| :--- | :--- | :--- |
| Does your app collect or share any of the required user data types? | **Yes** *(Optional only — if user enables Online Sync / Leaderboards)* | In offline mode (default when no Live Services server is configured), zero data leaves the device. Declaring optional Leaderboard nickname + scores ensures full transparency when Live Services is enabled. |
| Is all of the user data collected by your app encrypted in transit? | **Yes** | `network_security_config.xml` enforces HTTPS/TLS globally (cleartext restricted strictly to `localhost`/`127.0.0.1` developer loopback). |
| Do you provide a way for users to request that their data is deleted? | **Yes** | Local save data can be wiped via Android App Info → Clear Storage; optional online leaderboard records can be deleted via `https://syubadubin.github.io/GameMachine/support.html` or `support@syubadubinstudios.com`. |
| Does your app commit to follow the Play Families Policy? | **Optional / Target Audience 13+** | See `content-rating-iarc.md`. |

## 2. Data Types Collected (Strictly Optional — Online Sync / Netplay Only)
| Data Category | Data Type | Collected? | Shared with 3rd Parties? | Ephemeral / Optional? | Purpose |
| :--- | :--- | :---: | :---: | :--- | :--- |
| **Personal info** | Name (Player Arcade Handle / Nickname, e.g., `ARIANA`) | Optional | No | User-chosen nickname, optional | App functionality (Leaderboards & Netplay Lobby display) |
| **App activity** | Other actions (High scores, game IDs, rollback netplay input frames) | Optional | No | Input frames are ephemeral in memory; scores stored only if Online Sync enabled | App functionality (Leaderboards & Multiplayer sync) |
| **Location** | Approximate / Precise | **No** | No | — | Not collected |
| **Financial info** | Payment / Purchases | **No** | No | — | Free app, no IAP |
| **Contacts / Photos / Audio / Files / Device IDs** | All types | **No** | No | — | Not collected |
| **Diagnostics / Analytics / Ads SDK** | Crash logs / Ad IDs | **No** | No | — | Zero third-party ad or tracking SDKs bundled |

## 3. Permissions Declared in `AndroidManifest.xml`
- `android.permission.INTERNET` — Optional online Leaderboards & GGPO Rollback Netplay (app works 100% offline without internet).
- `android.permission.ACCESS_NETWORK_STATE` — Checks whether connectivity is available before attempting optional Live Services health probe.
- **Zero dangerous/runtime permissions** (no Camera, Microphone, Location, Contacts, Storage, Phone, or Advertising ID permissions!).
