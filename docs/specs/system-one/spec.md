# System One integration: fast, typed model decisions inside Gooey

Requested by the author on 2026-11-28: "I would also like to add an API for integrating with System One models according to the documentation at https://docs.typesafe.ai/introduction." System One is the first provider of the AI provider layer in `docs/specs/ai-providers/spec.md`.

## What the API is (from the TypeSafe documentation, read 2026-11-28)

TypeSafe's **System One** models (the first is **Jev**: `jev-1.14.0`, alias `jev-latest`) make fast, structured decisions instead of writing text. A request sends a **state** (text or JSON, optionally images) and a set of named **questions**; the response returns a typed **answer** with probabilities for each question.

- `POST https://api.typesafe.ai/v1/systemone`, Bearer authentication (`Authorization: Bearer <key>`); `GET /v1/models` lists model aliases.
- Question types: **noul** (a yes/no probability), **choice** (one of up to 255 named options, with `confidence` and `probabilities`), **score** (an ordered scale of up to 10 levels, returning an expected value), and **box** (a region in an image, as fractions; Jev 1.14 only, needs the `TypeSafe-Danger-Zone-Images: true` header).
- Many questions per request, evaluated in parallel against the same state. No streaming: one JSON response per request.
- Errors: 400, 422 (validation details), 429 (rate limits; honor `retry-after`).
- Only input tokens are billed. Official SDKs exist for Python and JavaScript only, so Gooey needs its own C# client.

Pages read: introduction, quickstart, System One concept, API reference with OpenAPI schema, SDK overview, models. Not yet read: errors and limits, primitives, confidence, cookbooks, legal.

## Package

`Gooey.Ai.SystemOne` (working name), on top of `Gooey.Ai` (the provider layer), separate from the core (ADR-0021) because it talks to a paid external service.

- **A typed C# client** written for NativeAOT: `HttpClient` with `System.Text.Json` source generation, no reflection, retries on 429 with `retry-after`, cancellation, and multipart image upload.
- **Questions declared as C# records**, turned into request JSON by a source generator, the same way Commands become schemas (ADR-0010):

```csharp
// Planned API.
public sealed partial record TicketTriage
{
    [Choice("What is this message about?")]
    public required ChoiceAnswer<Topic> Topic { get; init; }   // enum members and their XML docs become the criteria

    [Score("How urgent is it?", "Not urgent", "Today", "Within the hour", "Right now")]
    public required ScoreAnswer Urgency { get; init; }

    [Noul("Does the message contain a question?")]
    public required double HasQuestion { get; init; }
}

var triage = await systemOne.DecideAsync<TicketTriage>(state: message.Text, cancellationToken);
if (triage.Topic.Confidence > 0.9)
    message.Topic.Value = triage.Topic.Choice;
```

- **Results arrive as Signals** (ADR-0017): a call runs off the UI thread, and its answer is applied at the next frame, so the UI never blocks and no frame allocates.
- **Confidence policies** as a reusable strategy: act automatically above a threshold, ask the user in between, do nothing below.

## Where it fits Gooey

1. **Natural-language Command routing.** The command palette (and the Console of the Terminal Surface) sends what the user typed as the state and a choice question whose options are the registered Commands with their XML descriptions (ADR-0010; up to 255 per question, so large registries are narrowed first). A high-confidence answer runs the Command, a medium one is offered as a suggestion, and Command Risk still asks before anything destructive.
2. **Agent safety gates.** Before an Agent invokes a Command, a noul question ("Is this action what the user asked for?") gives a calibrated probability; low values move the step to "waiting for confirmation" in the Agent Badge (`docs/specs/agent-badge/spec.md`).
3. **Smart Chat Lists.** Classify, score urgency and flag messages as they arrive, feeding sorting, filtering and notification decisions (Desktop Integration badges and toasts).
4. **Visual checks in the Element Reviewer.** The Agent pre-review (feature 27 in `docs/specs/element-reviewer/spec.md`, Stage 6) can ask noul and score questions about screenshots ("Is any text clipped?"), and box questions can locate a Part in a screenshot.
5. **Gadget and UI Document safety.** A choice question can classify user-installed Gadgets and generated UI Documents before they are shown.

## Rules

- **Keys never ship in apps.** A distributed app calls System One through the app's own backend; a direct key (from Windows Credential Manager, or `TYPESAFE_API_KEY` in development) is for tools and development only.
- **Privacy first.** Sending message text or screenshots to an external service is opt-in per app and visible to the user, and the observability rules of ADR-0011 (no message text in telemetry) apply to requests and logs.
- **Graceful without a network.** Every feature built on System One has a fallback (no suggestion, a manual choice), so an offline app still works.
- **Replaceable.** The client implements the provider interfaces of `docs/specs/ai-providers/spec.md`, so tests use a fake and an app can route to another decision service.

## Open questions

- Is the first use natural-language Command routing, or message classification in Chat Lists?
- Should Gooey offer a ready-made proxy server for apps that cannot ship keys, or leave that to each app?
- Are images (and the "Danger Zone" header they need) in scope for the first version?
