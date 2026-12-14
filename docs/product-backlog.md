# Aria Travel Concierge: Product Backlog and Implementation Plan

## Product direction

**Working positioning:** Aria helps travelers turn preferences and constraints into a feasible, editable trip plan, with clear estimates and verifiable travel facts.

The current app is a useful itinerary-generation prototype. The backlog prioritizes trust and feasibility before adding more breadth. Aria is not a booking service in this plan; any future booking handoff is a separate product decision.

## Prioritization

- **P0 — Trust and launch readiness:** resolve risks that could mislead users or make quality and operating cost unmanageable.
- **P1 — Core planning utility:** make plans specific, usable, and continuous across sessions.
- **P2 — Differentiation:** build a focused advantage and improve recommendations from user feedback.

Items are proposed, not committed estimates. Backlog IDs are stable references for planning.

## Backlog

### P0 — Trust and launch readiness

#### ARIA-01 — Ground changeable travel facts

**Story:** As a traveler, I want important travel facts to be sourced and dated so I can tell what to verify before acting.

**Acceptance criteria**

- Identify which facts require verification (for example, entry requirements, opening hours, fares, and availability) and which are general suggestions.
- Recommendations using a data source display its name and last-checked date.
- If a fact cannot be verified, label it as an estimate or tell the traveler to confirm it; do not present invented access, partnerships, or local contacts as real.
- Source integrations are selected only after coverage, licensing, freshness, and cost are reviewed.

#### ARIA-02 — Return itinerary data in a validated structure

**Story:** As the product, I need a structured itinerary response so that plans can be checked, displayed, edited, and measured consistently.

**Acceptance criteria**

- The AI response follows a versioned schema for trip summary, days, activities, cost estimates, assumptions, and source references.
- Invalid, incomplete, or unparsable responses are not shown as complete plans; the user gets a clear retry or recovery path.
- Automated tests cover valid, malformed, incomplete, and provider-truncated responses.
- The UI can render the structured result without relying on Markdown formatting instructions alone.

#### ARIA-03 — Calculate and check budgets deterministically

**Story:** As a traveler, I want to know whether the plan fits my total budget and what the estimate includes.

**Acceptance criteria**

- Costs are represented by category, currency, traveler count, and estimate status.
- Application code calculates totals and per-person amounts; model-generated totals are not treated as authoritative.
- The plan flags missing cost categories, arithmetic mismatches, and totals above the user's budget.
- The plan clearly distinguishes estimates from live prices or quotes and shows assumptions, including exchange rates and their source/date when used.
- A plan that cannot meet the budget is presented as infeasible with concrete trade-offs, not as budget-compliant.

#### ARIA-04 — Explain data handling and protect sensitive trip details

**Story:** As a traveler, I want to understand what trip details are sent to AI providers and retained by Aria.

**Acceptance criteria**

- The privacy notice names the categories of data sent to the configured AI provider and links to applicable provider data practices.
- The product distinguishes “not stored by Aria” from processing or retention by an external provider.
- Data collection and retention are minimized; any future saved-trip feature has an explicit retention and deletion policy.
- Privacy text is reviewed before a public pilot.

#### ARIA-05 — Measure quality, latency, failures, and AI spend

**Story:** As the product team, we need operational signals to detect unreliable plans and uncontrolled AI costs.

**Acceptance criteria**

- Track request outcomes, provider/model, latency, token or cost estimates, validation failures, and timeout rates without logging API keys or unnecessary trip details.
- Configure response-size/token limits and a clear retry policy; users see progress and actionable failure messages.
- Existing per-IP rate limiting is retained and tuned using observed traffic; add spend protection appropriate to the deployment model.
- Dashboard or equivalent report supports review of quality, reliability, and spend per successfully generated plan.

#### ARIA-06 — Establish automated product-quality tests

**Story:** As the team, we need repeatable checks so changes do not silently break essential planning behavior.

**Acceptance criteria**

- Add automated tests for prompt inputs, validation, currency lookup, response parsing, budget arithmetic, and key user flows.
- Maintain a small evaluation set of representative trips, including tight budgets, repeat visitors, allergies, and unsupported or missing data.
- Evaluation checks schema validity, constraint retention, cost arithmetic, and unsupported factual claims; results are reviewed before prompt/model changes ship.
- CI runs the relevant tests on pull requests.

## P0 implementation status

Status after the initial P0 implementation:

| Item | Status | Notes |
|---|---|---|
| ARIA-01 | Partially implemented | Added a travel-fact provider contract and source-reference validation. No external provider is configured, so generated advice and prices are clearly labeled unverified. Provider selection, source coverage, and freshness remain pending. |
| ARIA-02 | Implemented | Added versioned JSON plan parsing, exact-day validation, safe structured rendering, and rejection of truncated or malformed responses. |
| ARIA-03 | Implemented | Application code totals five cost categories and adds a 10% buffer within the all-in maximum. Missing estimates remain unknown; over-budget estimates are flagged. The underlying estimates remain AI-generated, not live prices. |
| ARIA-04 | Implemented for the current stateless app | Added a disclosure of submitted data, provider processing, and operational logs. Jurisdiction-specific legal review remains a pre-public-pilot requirement. |
| ARIA-05 | Partially implemented | Added provider/model, outcome, duration, and token metrics/logs; capped output at 4,096 tokens and prompts at 30,000 characters. No hard spend ceiling or external dashboard was added because deployment topology and spend policy are unknown. |
| ARIA-06 | Partially implemented | Added 16 unit tests for input limits, prompt construction, currency lookup, response parsing, budget math, source references, and provider truncation; GitHub Actions now runs them on pushes and pull requests. A representative live-model quality evaluation set remains outstanding. |

Product decisions captured: six months is represented as **180 days**. The existing **4,096-token** response ceiling is retained because no higher limit was selected; long plans that exceed it are rejected rather than shown as complete.

### P1 — Core planning utility

#### ARIA-07 — Capture trip details at actionable granularity

**Story:** As a traveler, I want to provide dates and places at the level needed for a realistic route.

**Acceptance criteria**

- Support exact dates or a clearly defined flexible date range, including year.
- Support city/region-level destinations and multi-stop itineraries while retaining country-level entry as a quick start.
- Capture relevant departure location (airport or city), party composition, and key planning assumptions.
- Invalid or unsupported combinations are explained before generation.

#### ARIA-08 — Make dietary, accessibility, and other constraints explicit

**Story:** As a traveler with a non-negotiable constraint, I want the plan to respect it throughout and identify what still needs confirmation.

**Acceptance criteria**

- Capture mobility/accessibility needs in addition to the current dietary and avoid-interest options.
- Distinguish allergies and safety-critical restrictions from preferences.
- Carry constraints into every relevant activity and meal; flag recommendations that lack verified compatibility rather than asserting suitability.
- Tests cover conflicting constraints and ensure excluded items do not reappear in alternatives.

#### ARIA-09 — Make the itinerary editable and easy to scan

**Story:** As a traveler, I want to review and adjust a trip by day, not work through one long text response.

**Acceptance criteria**

- Render structured day cards with activity timing, estimated cost, travel time, assumptions, and source links where available.
- Let users remove, reorder, or replace activities and recalculate affected totals.
- Provide a map or route overview for supported destinations, with a useful text-only fallback.
- Preserve accessible keyboard navigation and a responsive mobile layout.

#### ARIA-10 — Save, resume, and share a trip

**Story:** As a traveler, I want to return to a plan and share it with my travel party.

**Acceptance criteria**

- Users can save and resume a plan after leaving the page.
- Users can share a read-only trip view with clear access controls and revoke access.
- Saved plans have an export/print option and display when estimates or source checks were last updated.
- Retention, deletion, and access behavior match the privacy policy in ARIA-04.

### P2 — Differentiation and learning

#### ARIA-11 — Focus the product on a validated traveler segment

**Story:** As the product team, we want to focus on a real unmet need rather than compete as a generic AI itinerary writer.

**Acceptance criteria**

- Interview target users and compare at least two candidate segments, such as repeat visitors seeking fresh destinations or travelers with strict dietary/accessibility needs.
- Select one initial segment based on frequency of need, willingness to use/pay, and ability to serve it reliably.
- Define the core job, non-goals, and success metrics for that segment.
- Prototype the differentiated flow and test it with representative users before expanding scope.

#### ARIA-12 — Learn from corrections with user-controlled preferences

**Story:** As a returning traveler, I want Aria to remember preferences I choose to save and improve from my corrections.

**Acceptance criteria**

- Users can explicitly save, inspect, edit, and delete preferences and past trips.
- Feedback can identify incorrect facts, unsuitable recommendations, and useful suggestions.
- Saved preferences are applied only with user control and are not inferred as permanent facts without confirmation.
- Measure whether feedback improves plan acceptance and reduces repeated edits.

## P1 implementation status

| Item | Status | Notes |
|---|---|---|
| ARIA-07 | Implemented | Added exact dates with year or a flexible departure window, departure airport/city, adult/child counts, and up to five ordered city/region stops while retaining country-level quick start. Stops are scoped to the selected destination country. |
| ARIA-08 | Implemented | Separated food allergies from preferences and added free-text accessibility needs. Prompts and UI warn that compatibility is not verified without independent sources. |
| ARIA-09 | Implemented | Added structured day cards with activity timing, duration, location, travel-time and cost estimates; remove/reorder/replace controls recalculate budgets. Replacements clear old estimates. Route overview is text-only; edits are temporary and not saved. |
| ARIA-10 | Deferred by product decision | Save/resume/share remains out of scope until storage, authentication/access, and retention/deletion policies are selected. |

P1 defaults selected: no map or travel-data provider; no names or exact child ages; replacing an activity clears its timing, location, travel-time, and cost estimates; unknown estimates remain unknown.

## Implementation plan

### Phase 0 — Discovery and guardrails

**Deliver:** ARIA-11 discovery, initial privacy review for ARIA-04, a baseline of current latency/failures/cost where available, and a written quality rubric for ARIA-06.

**Exit gate:** Choose the first user segment, agree on the definition of a feasible plan, and select a pilot scope. Do not select paid data providers until source coverage, licensing, and cost have been checked.

### Phase 1 — Trustworthy generation

**Deliver:** ARIA-01 source policy and first verified-data slice; ARIA-02 structured response contract; ARIA-03 application-calculated budget checks; ARIA-04 user-facing data disclosure; ARIA-06 automated tests.

**Sequence:** Define the schema and estimate semantics first; then add source references and validation; finally show the result and budget status in the UI.

**Exit gate:** Representative evaluation trips pass schema and arithmetic checks, hard constraints are preserved, unsupported claims are labeled or omitted, and privacy text is approved.

### Phase 2 — Reliable pilot operations

**Deliver:** ARIA-05 telemetry, spend limits, latency/error handling, and an evaluation workflow for prompt/model changes.

**Exit gate:** The team can see successful-plan rate, latency, failure causes, and spend per plan without collecting unnecessary personal trip data.

### Phase 3 — Useful trip planning

**Deliver:** ARIA-07 exact dates and city/multi-stop inputs; ARIA-08 accessibility and stronger constraint handling; ARIA-09 structured itinerary, editing, and route overview.

**Sequence:** Add the inputs and validation before the UI depends on them; then support edit-and-recalculate behavior using the validated itinerary structure.

**Exit gate:** Pilot users can create, understand, and revise a trip without relying on a long raw-text response, and totals update after edits.

### Phase 4 — Continuity and differentiated experience

**Deliver:** ARIA-10 save/resume/share with privacy controls, followed by ARIA-12 opt-in preferences and feedback.

**Exit gate:** Users can control saved data, shared access is revocable, and feedback is linked to measurable quality improvements.

## Program management and release measures

- Plan work in two-week sprints as a starting assumption; re-estimate after Phase 0 and data-provider discovery.
- Keep P0 work ahead of broad feature expansion. Ship new destinations or data integrations behind feature flags until their coverage and quality are evaluated.
- Review a small, representative itinerary evaluation set for every material prompt, model, or source change.
- Establish baseline values in the pilot before setting numeric targets for:
  - successful, schema-valid plans;
  - budget arithmetic correctness and budget overrun rate;
  - constraint violations and unsupported factual claims;
  - time to first useful plan, timeout rate, and provider failures;
  - cost per successful plan;
  - plan save/share rate, user edits, and return usage.
- Treat user trust and safety measures as release guardrails, not metrics to trade away for engagement.
