# ✈️ Trip Planner — meet **Aria**, your AI travel concierge

A polished ASP.NET Core **Razor Pages** app (.NET 10) that turns trip preferences into
a structured itinerary outline. Aria is an AI travel-planning assistant powered by
your choice of **OpenAI** or **Anthropic (Claude)**.

---

## ✨ What it does

- **Actionable trip inputs** — origin airport or city, destination country with up to
  five ordered city/region stops, exact dates or a flexible departure window, trip
  length, adults/children counts, budget, accommodation, pace, and interests.
- **Explicit constraints** — food allergies are separate from dietary preferences;
  travelers can also describe accessibility or mobility needs. AI suggestions do not
  verify allergy or accessibility compatibility.
- **First-timer vs. repeat-visitor personalization**
  - First-timers can pick **"Must-sees you don't want to miss"** for the chosen
    destination — Aria anchors the itinerary on those.
  - Repeat visitors can tick **"Places you've already visited"** — Aria deliberately
    routes around them and surfaces fresh ground.
- **Quick-start presets** — one-click trip ideas (Romantic Italy, Family Japan,
  Solo Thailand, Foodie France, Kiwi Adventure, Dubai Luxe) and a "Try an example"
  button.
- **No-key sample preview** — view a clearly labeled illustrative itinerary in the
  production results layout without configuring an AI provider or sending trip data.
- **Structured and validated plans** — provider responses must match a versioned JSON
  contract and include every requested day before they are shown. Day cards include
  activity timing, duration, location, travel-time estimates, and per-activity costs
  when available.
- **Editable itinerary** — remove, reorder, or replace activities; budget totals are
  recalculated by the app. A replacement clears its old estimates. Edits are temporary
  and are not saved after leaving the page.
- **Text route overview** — shows the requested stop order without claiming a verified
  route; no map or live routing provider is connected.
- **Calculated budget check** — the app totals model-estimated flights, accommodation,
  food, local transport, and per-activity costs, then adds a 10% buffer and compares
  the total with the all-in budget. Missing estimates are shown as unknown; over-budget
  plans are flagged rather than presented as feasible.
- **Clear estimate status** — no live travel-data provider is currently configured.
  Recommendations and prices are AI-generated and must be independently verified.
- **Provider usage telemetry** — records provider/model, request and schema-validation
  outcomes, duration, and provider-reported token counts without logging trip text or API keys.
- **Multi-provider AI client** — OpenAI Chat Completions or Anthropic Messages,
  switchable via configuration. Provider-aware key validation, truncation detection,
  response-size limits, and user-safe error messages.
- **Production niceties** — `/health` endpoint, per-IP rate limiting (20/min),
  AI/privacy disclosure, copy / print / "plan another" actions, Dockerfile.

---

## 🧱 Tech stack

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core **Razor Pages** on **.NET 10** |
| Language | C# 14 |
| UI | Bootstrap 5 + Bootstrap Icons + Google Fonts (Inter, Playfair Display) |
| AI providers | OpenAI Chat Completions API · Anthropic (Claude) Messages API |
| Configuration | `IOptions<AiOptions>` bound to the `Ai` section, user-secrets in dev |
| Rate limiting | `Microsoft.AspNetCore.RateLimiting` (FixedWindow, per-IP) |
| Health checks | `Microsoft.Extensions.Diagnostics.HealthChecks` (`/health`) |
| Tests | xUnit unit tests for plan validation, budget calculations, and truncated provider responses |
| Hosting | Self-hosted Kestrel · Docker (multi-stage `Dockerfile`) |

---

## 🚀 Run it locally (5-minute setup)

### 1. Prerequisites

| Tool | Version | Notes |
|---|---|---|
| **.NET SDK** | **10.0** or newer | <https://dotnet.microsoft.com/download> |
| **Git** | any recent | <https://git-scm.com/downloads> |
| **An LLM API key** | OpenAI **or** Anthropic | see step 4 |
| **IDE** *(optional)* | Visual Studio 2026 / 2022 (17.12+) or VS Code with C# Dev Kit | the project also runs from a plain terminal |

Verify your SDK:

```powershell
dotnet --version
# expected: 10.0.x
```

### 2. Clone the repo

```powershell
git clone https://github.com/<your-org>/TripPlannerV1.git
cd TripPlannerV1
```

### 3. Restore & build

```powershell
dotnet restore
dotnet build
```

### 4. Get an API key (pick one)

#### Option A — OpenAI

1. Go to <https://platform.openai.com/api-keys> and create a key. It will start with `sk-…`.
2. Recommended models: `gpt-4o-mini` (fast & cheap), `gpt-4o` (higher quality).

#### Option B — Anthropic (Claude)

1. Go to <https://console.anthropic.com/settings/keys> and create a key. It will start with `sk-ant-…`.
2. Recommended models: `claude-3-5-sonnet-latest`, `claude-3-5-haiku-latest`, `claude-3-opus-latest`.

### 5. Store the key with **dotnet user-secrets** (do NOT commit it)

The project ships with `<UserSecretsId>trip-planner-v1-7f6a2b3c</UserSecretsId>` in
the csproj, so user-secrets work out of the box.

```powershell
cd TripPlannerV1     # the project folder, not the repo root

# --- For OpenAI ---
dotnet user-secrets set "Ai:Provider" "OpenAI"
dotnet user-secrets set "Ai:ApiKey"   "sk-...your-key..."
dotnet user-secrets set "Ai:Model"    "gpt-4o-mini"

# --- For Anthropic (Claude) ---
dotnet user-secrets set "Ai:Provider" "Anthropic"
dotnet user-secrets set "Ai:ApiKey"   "sk-ant-...your-key..."
dotnet user-secrets set "Ai:Model"    "claude-3-5-sonnet-latest"

# Optional tuning
dotnet user-secrets set "Ai:MaxTokens"    "4096"
dotnet user-secrets set "Ai:Temperature"  "0.7"

# Verify
dotnet user-secrets list
```

> **Alternative for CI / containers:** set environment variables instead.
> The double-underscore notation maps to nested config keys.
>
> ```powershell
> $env:Ai__Provider = "Anthropic"
> $env:Ai__ApiKey   = "sk-ant-..."
> $env:Ai__Model    = "claude-3-5-sonnet-latest"
> ```

### 6. Run

```powershell
cd TripPlannerV1
dotnet run
```

Open the URL Kestrel prints (typically `https://localhost:5001`) and plan a trip.
Health probe: `GET /health` returns `Healthy`.

---

## ⚙️ Configuration reference

Bound to the `Ai` section via `IOptions<AiOptions>`:

| Key | Type | Default | Description |
|---|---|---|---|
| `Ai:Provider` | string | `"OpenAI"` | `"OpenAI"` / `"GPT"` or `"Anthropic"` / `"Claude"` (case-insensitive) |
| `Ai:ApiKey` | string | — | Provider API key. **Never commit this.** Use user-secrets / env vars. |
| `Ai:Model` | string | provider default | OpenAI: `gpt-4o-mini`. Anthropic: `claude-3-5-sonnet-latest` |
| `Ai:MaxTokens` | int | `4096` | Response token cap. Valid range: 256–4096. |
| `Ai:MaxPromptCharacters` | int | `30000` | Prompt length cap. Valid range: 1024–30000 characters. |
| `Ai:Temperature` | double | `0.7` | Sampling temperature, 0.0 – 2.0. |

### Trust, estimates, and privacy

- Aria does not claim firsthand experience, private relationships, or source verification.
- No independent travel-data sources are connected by default. AI-generated facts,
  travel advice, and prices are **not verified**; confirm current requirements,
  availability, opening hours, safety guidance, and prices before acting.
- The all-in budget covers the whole party and includes international flights,
  accommodation, food, local transport, activities, and a 10% buffer. The buffer is
  calculated by the app and included within the entered maximum.
- Trip submissions, including dates, locations, budget, allergy, and accessibility
  details, are sent to the configured AI provider. Aria does not persist trip
  submissions or edits in application storage; provider processing and retention are
  governed by that provider's terms and settings. Avoid names and diagnoses.
  Operational logs exclude trip text and API keys.
- Editing is limited to the current page; save/resume/share is not implemented.
- Trip length is limited to 180 days. A response that is truncated or fails validation
  is not displayed as a complete itinerary.
- Review privacy and provider terms for your jurisdiction before public deployment.

---

## 🐳 Run in Docker

```powershell
docker build -t trip-planner .
docker run --rm -p 8080:8080 `
  -e Ai__Provider=Anthropic `
  -e Ai__ApiKey=sk-ant-... `
  -e Ai__Model=claude-3-5-sonnet-latest `
  trip-planner
```

Open <http://localhost:8080>.

---

## 🛠️ Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| AI planning is unavailable | Check that `Ai:Provider` and `Ai:ApiKey` are configured with `dotnet user-secrets` in the `TripPlannerV1` folder; inspect server logs for provider/configuration details. |
| `Ai:ApiKey looks too short …` | You pasted a placeholder. Replace with the real key. |
| `Ai:ApiKey does not look like an Anthropic key` | Either the key isn't from Anthropic, or `Ai:Provider` is set wrong. |
| OpenAI returns `401` | A `Bearer ` prefix or stray quotes around the key. Re-set the secret cleanly. |
| A plan exceeds the response limit | The app rejects truncated output rather than showing an incomplete plan. Try fewer days or reduce trip details. `Ai:MaxTokens` cannot exceed 4096. |
| Port already in use | `dotnet run --urls "https://localhost:7080;http://localhost:7081"` |

---

## 📄 License

Add your preferred license (MIT, Apache-2.0, …) and a `LICENSE` file at the repo root.
