# UGS Leaderboard Kit

Reusable Unity Package (UPM) wrapping **Unity Gaming Services — Authentication + Leaderboards**,
so you can drop leaderboards into any project without re-plumbing sign-in and API calls every time.

## What's included

- `UGSBootstrap` — one-line UGS init + anonymous sign-in, idempotent, safe to call from any scene.
- `LeaderboardManager` — static API: `AddScoreAsync`, `GetAllScoresAsync`, `GetTopScoresAsync`, `GetScoresAroundPlayerAsync`, `GetPlayerScoreAsync`.
- `LeaderboardEntry` / `LeaderboardPage` — plain DTOs, decoupled from the UGS SDK's own types, so games only ever depend on this package's API, not directly on `Unity.Services.Leaderboards`.
- `Samples~/BasicUsage` — a minimal script showing the full flow.

## One-time cloud setup (per Unity project you use this in)

1. In the Unity Dashboard, link the project to a **Unity Gaming Services** project (Project Settings → Services).
2. Enable **Authentication** and **Leaderboards** for that project.
3. In the Leaderboards dashboard, create a leaderboard and note its **Leaderboard ID** (e.g. `highscores`). Set sort order (Ascending/Descending) and score update policy (keep best / keep latest) there — this package doesn't create leaderboards, only reads/writes to ones you've configured.

## Installing into a new game

**Option A — via git URL (recommended):**
Push this folder to its own git repo, then in the target project's Package Manager:
`Add package from git URL` → `https://github.com/<you>/com.tools.ugsleaderboard.git`

**Option B — local package:**
Copy this folder anywhere on disk, then `Add package from disk` → select its `package.json`.

**Option C — embedded:**
Drop the folder directly into the target project's `Packages/` directory.

## Usage

```csharp
await UGSBootstrap.InitializeAsync();

// Submit a score for the signed-in (anonymous) player
await LeaderboardManager.AddScoreAsync("highscores", 4200);

// The whole leaderboard, fetched internally in batches (good for a scroll view)
var everyone = await LeaderboardManager.GetAllScoresAsync("highscores");

// Just one page, if you'd rather page it yourself
var top10 = await LeaderboardManager.GetTopScoresAsync("highscores", 10);

// Scores centered on the current player
var nearMe = await LeaderboardManager.GetScoresAroundPlayerAsync("highscores", 5);

// Just the current player's rank/score (null if they haven't submitted yet)
var mine = await LeaderboardManager.GetPlayerScoreAsync("highscores");
```

## Notes / gotchas

- **Multiple leaderboards per game**: just pass a different `leaderboardId` string to each call — no extra setup in this package.
- **Metadata**: `AddScoreAsync` accepts an optional `Dictionary<string,string>` for extra per-entry data (e.g. character used, level reached) if your leaderboard is configured to accept it.
- **Auth**: this package signs in anonymously by default. If your game needs a richer identity (Sign in with Apple/Google, username/password), swap the sign-in call inside `UGSBootstrap.InitializeInternalAsync` — `LeaderboardManager` doesn't care how the player got signed in, only that they are.
- **Rate limits**: UGS Leaderboards has request-rate limits per project tier; avoid calling `AddScoreAsync` every frame — submit on meaningful events (level complete, match end, etc.).
- **Editor testing**: anonymous sign-in creates a new player identity per device/Editor install unless you persist the player ID, so "your" score may look different across machines during testing — that's expected.
- **`GetAllScoresAsync` has a safety cap** (`DefaultMaxEntries`, 1000) so a huge leaderboard can't stall your UI fetching thousands of rows at once. Raise the `maxEntries` parameter if you genuinely need more, but for very large leaderboards, real pagination (`GetTopScoresAsync`) is usually the better fit than loading everything into a scroll view.
- **`GetScoresAroundPlayerAsync`'s returned `TotalCount` is always `-1`.** The underlying UGS response for that call doesn't include a total count (unlike `GetScoresAsync`), so don't use it to drive "how many pages are left" UI — use `GetAllScoresAsync` or `GetTopScoresAsync`'s result for that instead.
