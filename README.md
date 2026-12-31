# Taxonomic Notification Pattern

> *An extension of Martin Fowler’s Notification pattern that adds hierarchical taxonomic classification, canonical identity, and canonical-based localization for domain operation outcomes.*

---

## Pattern Summary

| | |
|---|---|
| **Name** | Taxonomic Notification |
| **Classification** | Behavioral / Communication |
| **Intent** | Classify, identify, and enable localization of domain operation outcomes using a hierarchical taxonomy, enabling granular observability and deployment-agnostic communication |
| **Also Known As** | Taxonomic Notification |
| **Extends** | Notification (Fowler) |
| **Related Patterns** | Problem Details (RFC 9457), OperationOutcome (FHIR/HL7), Domain Event (DDD) |

---

## Intent

Provide a structured, classifiable, and localizable mechanism for communicating domain operation outcomes — both errors and warnings — across service boundaries without coupling to transport, language, or deployment model.

---

## Motivation

Martin Fowler's Notification pattern solves a fundamental problem: *how do I collect errors without throwing exceptions?* It returns a list of error strings from an operation, allowing callers to inspect and react.

This works well within a single service. But at scale, several problems emerge:

1. **Flat severity**: Fowler uses error/warning/info. When you have hundreds of error types across dozens of services, flat severity isn't enough to route, filter, or alert.
2. **Anonymous messages**: Error strings have no stable identity. Changing the English text breaks any code or monitoring that matches against it.
3. **Language coupling**: The message text is the identity. Localization requires maintaining parallel message sets with no shared key.
4. **Boundary blindness**: A notification returned in-process looks nothing like an error returned over HTTP. Cross-service tracing requires manual correlation.

The Taxonomic Notification pattern addresses all four by introducing three structural extensions.

---

## Structure

### Participants

```
TaxonomyItem                    // immutable, value-equal taxonomy node
├── SuperClass: string?         // parent classification (e.g., "error")
├── Class: string               // this classification (e.g., "record-not-found")
└── TaxonomyPath: string        // computed: "error/record-not-found"

TaxonomicClassification         // static registry of foundation taxonomy items
├── Error
│   ├── ValidationError         // → error/validation
│   ├── RecordNotFound          // → error/record-not-found
│   ├── TimeoutError            // → error/timeout
│   ├── ConcurrencyError        // → error/concurrency
│   │   └── UpdateAttemptWithOutdatedDataVersionError
│   ├── Unauthorized            // → error/unauthorized
│   ├── Forbidden               // → error/forbidden
│   └── UnexpectedError         // → error/unexpected
├── Warning
└── Success

OutcomeMessage                  // immutable notification atom
├── Canonical: string           // taxonomy-first globally unique identifier
├── Text: string                // English default text
├── TaxonomyPath: string        // hierarchical classification
└── BoundedContext: string?     // owning bounded context metadata

OutcomeEnvelope                 // immutable notification envelope
├── Canonical: string           // response identity ("outcome-envelope")
├── Message: OutcomeMessage     // primary notification
├── SecondaryMessages: IReadOnlyList<OutcomeMessage>
├── Content: object?            // typed payload (RecordNotFoundContent, ForbiddenContent, ExceptionContent, FieldMessagesContent)
├── ContentCanonical: string?   // payload type identity
├── FieldMessages               // convenience view when Content is FieldMessagesContent
├── TryGetContent<T>()          // unified in-process & JSON-deserialized content accessor
└── FindMessage(...)            // lookup across primary, secondary, and field messages
```

### Class Diagram

```
┌─────────────────────────┐          ┌─────────────────────────┐
│   TaxonomyItem          │          │ TaxonomicClassification │
│                         │          │   (static registry)     │
│  SuperClass             │◄─────────│  Error / Unexpected     │
│  Class                  │          │  RecordNotFound         │
│  TaxonomyPath           │          │  ValidationError        │
└──────────┬──────────────┘          │  ConcurrencyError       │
           │                         │  Unauthorized/Forbidden │
           │ classifies              │  Warning / Success      │
           ▼                         └─────────────────────────┘
┌──────────────────────┐
│   OutcomeMessage     │
│                      │
│  Canonical           │
│  Text                │
│  TaxonomyPath        │
│  BoundedContext      │
└──────────┬───────────┘
           │ contained in
           ▼
┌──────────────────────┐
│   OutcomeEnvelope    │
│                      │
│  Canonical           │
│  Message             │
│  SecondaryMessages   │
│  Content             │
│  ContentCanonical    │
└──────────────────────┘
```

---

## Three Extensions over Fowler's Notification

### 1. Hierarchical Classification (Taxonomy)

Fowler uses flat severity (error/warning/info). This taxonomy is a **tree**:

```
error
├── validation
├── record-not-found
├── timeout
├── concurrency
│   └── update-attempt-with-outdated-data-version
├── unauthorized
├── forbidden
└── unexpected
warning
success
```

Callers match at any granularity using `IsOrDescendantOf`, which ensures null-safe, delimiter-safe matching (exact match or `/`-delimited descendant):
- `TaxonomicClassification.Error.IsOrDescendantOf(taxonomyPath)` — catches all errors
- `TaxonomicClassification.RecordNotFound.IsOrDescendantOf(taxonomyPath)` — catches a specific subtree
- `TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath)` — catches all concurrency issues

New error types slot into the hierarchy via `new TaxonomyItem("my-child", TaxonomicClassification.Error)` without breaking existing handlers. Fowler's model requires the caller to inspect each error individually.

### 2. Canonical Identity

Each `OutcomeMessage` has a globally unique, **taxonomy-first** `Canonical`:

```
com.company/error/record-not-found/payroll/employee-not-found
```

Canonical structure (`{org}/{taxonomyPath}/{boundedContext}/{suffix}`):
- `com.company` → organization segment shared across domains
- `error/record-not-found` → taxonomy path (enables uniform prefix-matching across all domains and `core`)
- `payroll` → bounded-context segment (also exposed on `OutcomeMessage.BoundedContext`)
- `employee-not-found` → specific message case

This canonical is:
- **Machine-parseable** across services (in-process and HTTP)
- **Prefix-matchable across domains** — alert or aggregate on `com.company/error/concurrency/` across every bounded context, including `core`
- **Stable** — survives text changes, translations, and refactoring
- **Deployment-agnostic** — identical whether the call is in-process or over HTTP

Fowler's notifications are anonymous strings. Changing the English text breaks monitoring.

### 3. Designed for Localization

Fowler's model returns English strings — the text *is* the identity. In this implementation, the `Canonical` itself is the localization identity, so presentation can change without changing message classification or routing:

```csharp
OutcomeMessage.From(
    TaxonomicClassification.RecordNotFound,
    "Employee not found",                           // English default
    "payroll",                                    // organization segment is added by OutcomeMessage
    nameof(EmployeeNotFound)
);
```

The same `OutcomeMessage` works across languages without changing the canonical or taxonomy. The English text is a fallback, not the identity.

> **Note:** Localization resolution can use `Canonical` as the lookup key. The resolution infrastructure (e.g., a service mapping canonical values to translated strings per locale) is intentionally left to the consuming application. See *Future Work* below.

---

## Applicability

Use the Taxonomic Notification pattern when:

- Your system has **multiple bounded contexts** that need to communicate operation outcomes
- You need **observability** across services — structured alerting, metrics by error category, cross-service tracing
- Your application supports **multiple languages** and needs stable error identities across translations
- You have **deployment flexibility** — the same domain logic runs in-process or behind HTTP, and outcomes must be identical
- You want to **avoid exception-driven control flow** for expected business outcomes (not found, validation failure, concurrency conflict)

Do not use this pattern when:
- A simple boolean or exception is sufficient
- You have a single service with no observability requirements
- Error messages don't need localization or stable identity

---

## Consequences

### Benefits

1. **Granular observability**: Alert on `error/concurrency/*` across all services without knowing specific messages
2. **Stable monitoring**: Canonicals don't change when someone edits the English text
3. **Deployment-agnostic tracing**: Same canonical in embedded and HTTP deployment models
4. **Hierarchical routing**: Controllers map taxonomy to HTTP status codes (`RecordNotFound → 404`, `ValidationError → 422`)
5. **Localization decoupling**: Add languages without touching domain logic
6. **Type-safe content**: `RecordNotFoundContent` carries structured payload alongside the notification

### Liabilities

1. **Upfront cost**: Every business outcome needs a `OutcomeMessage` with canonical and taxonomy — more ceremony than throwing an exception
2. **Taxonomy governance**: The classification tree must be maintained as a shared concern across teams
3. **Learning curve**: Developers must understand the taxonomy hierarchy and canonical conventions
4. **String-based matching**: Taxonomy matching relies on string conventions. While `IsOrDescendantOf` provides delimiter-safe matching (preventing `"error/record-not-found-extended"` from falsely matching `"error/record-not-found"`), the taxonomy path strings themselves have no compile-time validation. A typo in a taxonomy class name produces a valid but incorrect path that won't be caught until runtime.

### Security & Disclosure Control

The pattern enables **fail-closed, immutable, environment-aware disclosure control** following OWASP Error Handling Principles. Exception details are captured in `TaxonomicNotification.Content.ExceptionContent` for logging and allow-listed development environments, then stripped from HTTP responses by `OutcomeDisclosureControl` (returning a new redacted envelope via `WithoutContent()` without mutating the original).

The core library provides shared `CoreOutcomeMessages` covering the full foundation taxonomy using uniform `{org}/{taxonomyPath}/core/{suffix}` canonicals:

```csharp
// In TaxonomicNotification.CoreOutcomeMessages
public static readonly OutcomeMessage Exception = OutcomeMessage.From(
    TaxonomicClassification.UnexpectedError,
    "An unexpected error occurred",
    "core",
    nameof(Exception)
);
// Canonical: com.company/error/unexpected/core/exception
```

The `OutcomeEnvelope.Exception()` factory captures exception details in `ExceptionContent` (using `Type.FullName ?? Type.Name` and nullable `StackTrace`):

```csharp
catch (Exception ex)
{
    outcomeEnvelope = OutcomeEnvelope.Exception(ex);
    return false;
}
```

Both `ControllerBase.ToActionResult` (MVC) and `OutcomeEnvelope.ToResult` (Minimal API) stash the **pre-redaction** envelope in `HttpContext.Items` before applying fail-closed disclosure control. Only explicitly allow-listed environments (default: `Development` only, configurable via `OutcomeHttpOptions.AllowedExceptionDisclosureEnvironments`) receive `ExceptionContent` over HTTP — unknown or custom environments (`UAT`, `Canary`, `Prod-EU`, or missing `IHostEnvironment`) are redacted automatically. Meanwhile, `OutcomeEnvelopeLoggingMiddleware` reads the pre-redaction envelope from `HttpContext.Items` with zero response-body buffering and logs the full exception diagnostics at `LogError`:

**Logged envelope (all environments via `OutcomeEnvelopeLoggingMiddleware`):**
```json
{
    "canonical": "outcome-envelope",
    "message": {
        "canonical": "com.company/error/unexpected/core/exception",
        "text": "An unexpected error occurred",
        "taxonomyPath": "error/unexpected",
        "boundedContext": "core"
    },
    "secondaryMessages": [],
    "content": {
        "exceptionType": "Microsoft.Data.SqlClient.SqlException",
        "exceptionMessage": "Connection timeout expired",
        "stackTrace": "at PayrollService.DeleteEmployee() in PayrollService.cs:line 45...",
        "innerException": "Timeout expired from server 'db-prod-02.internal'"
    },
    "contentCanonical": "com.company/outcome-envelope/content/exception"
}
```

**HTTP response (allow-listed `Development`):** same as logged — full exception details included for debugging.

**HTTP response (all other environments — fail-closed):**
```json
{
    "canonical": "outcome-envelope",
    "message": {
        "canonical": "com.company/error/unexpected/core/exception",
        "text": "An unexpected error occurred",
        "taxonomyPath": "error/unexpected",
        "boundedContext": "core"
    },
    "secondaryMessages": [],
    "content": null,
    "contentCanonical": null
}
```

**Benefit**: Developers get rich debugging signals in `Development` and structured logs across all environments, while infrastructure secrets never leak over HTTP in `Production`, `Staging`, or custom environments.

---

## Implementation

### Defining Outcome Messages (Domain Layer)

```csharp
public static class OutcomeMessages
{
    public const string BoundedContext = "payroll";

    public static readonly OutcomeMessage EmployeeNotFound = OutcomeMessage.From(
        TaxonomicClassification.RecordNotFound,
        "Employee not found",
        BoundedContext,
        nameof(EmployeeNotFound)
    );
}
// Canonical: com.company/error/record-not-found/payroll/employee-not-found
```

`OutcomeMessage` prepends the organization segment and taxonomy path internally (see *Canonical Prefix Configuration* below), so domain code only supplies the bounded context and suffix.

### Canonical Prefix Configuration

The organization prefix (`com.company` by default) is process-wide configurable via `CanonicalConfiguration.OrganizationPrefix`. Set it at application startup before any `OutcomeMessage` static fields are evaluated:

```csharp
// Program.cs — set before building the app
CanonicalConfiguration.OrganizationPrefix = "com.contoso";
```

An optional `organizationPrefix` argument on `OutcomeMessage.From`, `Error`, `Warning`, and `Success` provides per-call override without affecting the global default:

```csharp
var message = OutcomeMessage.From(
    TaxonomicClassification.Error,
    "External provider unavailable",
    "payroll",
    "ProviderUnavailable",
    convertCanonicalSuffixToKebabCase: true,
    organizationPrefix: "com.partner");
// Canonical: com.partner/error/payroll/provider-unavailable
```

### Field-Attributed Outcomes

Use `OutcomeEnvelope.WithFieldMessages` and `TaxonomicNotification.Content.FieldMessage` to attach classified outcomes to specific fields, nested paths (e.g., `"deductions[0].amount"`), or entity-level items (`FieldMessage.ForEntity(...)`, `FieldId == ""`):

```csharp
// 422 Unprocessable Entity — field validation errors
var validationEnvelope = OutcomeEnvelope.WithFieldMessages(
[
    new FieldMessage("payPeriodEnd", OutcomeMessages.PayPeriodEndBeforeStart),
    new FieldMessage("amount", OutcomeMessages.NegativeDeduction, path: "deductions[0].amount"),
]);

// 200 OK — success with field-attributed warning
var warningEnvelope = OutcomeEnvelope.WithFieldMessages(
    OutcomeMessages.PayslipProcessed,
    [new FieldMessage("salary", OutcomeMessages.SalaryBelowMinimumWage)]);
```

- Distinct field messages are automatically deduplicated into `SecondaryMessages` (preserving order and excluding duplicates of `Message`).
- Any `error`-descendant field or secondary message requires an `error`-descendant primary `Message`; warnings are allowed under `success`, `warning`, or `error`.
- `FieldMessage` intentionally never echoes submitted user input values.

### Service Layer — Sync (Try Pattern)

```csharp
public bool TryDeleteEmployee(
    Guid employeeId,
    [NotNullWhen(false)] out OutcomeEnvelope? outcomeEnvelope)
{
    var employee = _dbContext.Employees.FirstOrDefault(e => e.Id == employeeId);

    if (employee is null)
    {
        outcomeEnvelope = OutcomeEnvelope.RecordNotFound(
            OutcomeMessages.EmployeeNotFound, "employee", employeeId);
        return false;
    }

    // ... perform deletion ...

    outcomeEnvelope = null;
    return true;
}
```

### Service Layer — Async (Tuple Pattern)

```csharp
public async Task<(bool Success, OutcomeEnvelope? Response)> DeleteEmployeeAsync(
    Guid employeeId,
    CancellationToken cancellationToken = default)
{
    var employee = await _dbContext.Employees
        .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

    if (employee is null)
    {
        return (false, OutcomeEnvelope.RecordNotFound(
            OutcomeMessages.EmployeeNotFound, "employee", employeeId));
    }

    // ... perform deletion ...

    return (true, null);
}
```

### HTTP Layer — Unified Taxonomy-Driven Dispatch (MVC & Minimal API)

`OutcomeHttpStatusMapper` maps `OutcomeEnvelope` to HTTP status codes consistently across MVC (`ControllerBase.ToActionResult`) and Minimal APIs (`OutcomeEnvelope.ToResult`), evaluating DI-configured `OutcomeHttpOptions` custom rules (most-specific `TaxonomyPath` first) before built-in defaults:

| Taxonomy | HTTP Status |
|---|---|
| `RecordNotFound` (or descendant) | 404 Not Found |
| `ConcurrencyError` (or descendant) | 409 Conflict |
| `Unauthorized` (or descendant) | 401 Unauthorized |
| `Forbidden` (or descendant) | 403 Forbidden |
| `TimeoutError` (or descendant) | 504 Gateway Timeout |
| `UnexpectedError` (or descendant) | 500 Internal Server Error |
| `Success` / `Warning` (or descendant) | 200 OK |
| Any other `Error` / fallback | 422 Unprocessable Entity |

Register options via `AddTaxonomicNotification` when customizing status rules or allowed disclosure environments:

```csharp
builder.Services.AddTaxonomicNotification(options =>
{
    options.Map(CustomTaxonomies.RateLimited, StatusCodes.Status429TooManyRequests);
});
```

**MVC Controller** (route all envelope responses — including `200 OK` with warnings — through `ToActionResult` so logging middleware observes them):

```csharp
[HttpPost("employees/{employeeId:guid}/payslips")]
public async Task<IActionResult> ProcessPayslip(Guid employeeId, [FromBody] ProcessPayslipRequest request, CancellationToken ct)
{
    var (success, response) = await _payrollService.ProcessPayslipAsync(
        employeeId, request.PayPeriodStart, request.PayPeriodEnd, ct);

    if (response is not null)
        return this.ToActionResult(response);

    return success ? Ok() : UnprocessableEntity();
}
```

**Minimal API** (`ToResult()` automatically resolves `HttpContext.RequestServices` on execution):

```csharp
app.MapPost("/api/minimal/payroll/employees/{employeeId:guid}/payslips", async (
    Guid employeeId,
    ProcessPayslipRequest request,
    IPayrollService payrollService,
    CancellationToken ct) =>
{
    var (success, response) = await payrollService.ProcessPayslipAsync(
        employeeId, request.PayPeriodStart, request.PayPeriodEnd, ct);

    return response is not null ? response.ToResult() : Results.Ok();
});
```

### HTTP Client Layer — Transport Round-Tripping

All core types (`TaxonomyItem`, `OutcomeMessage`, `OutcomeEnvelope`, and `TaxonomicNotification.Content.*`) support `System.Text.Json` round-tripping with `[JsonConstructor]`, and `TryGetContent<T>()` works identically for both in-process instances and deserialized `JsonElement` payloads:

```csharp
private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

public async Task<(bool Success, OutcomeEnvelope? Response)> ProcessPayslipAsync(
    Guid employeeId,
    DateOnly payPeriodStart,
    DateOnly payPeriodEnd,
    CancellationToken cancellationToken = default)
{
    var httpResponse = await _httpClient.PostAsJsonAsync(
        $"api/payroll/employees/{employeeId}/payslips",
        new { payPeriodStart, payPeriodEnd },
        cancellationToken);

    if (httpResponse.IsSuccessStatusCode)
    {
        var envelope = httpResponse.Content.Headers.ContentLength > 0
            ? await httpResponse.Content.ReadFromJsonAsync<OutcomeEnvelope>(WebJsonOptions, cancellationToken)
            : null;
        return (true, envelope);
    }

    var errorEnvelope = await httpResponse.Content.ReadFromJsonAsync<OutcomeEnvelope>(WebJsonOptions, cancellationToken);
    if (errorEnvelope is not null && errorEnvelope.TryGetContent<RecordNotFoundContent>(out var notFound))
    {
        // Typed access to notFound.RecordType and notFound.RecordId over HTTP
    }

    return (false, errorEnvelope);
}
```

### Testing — Canonical-Based Assertions

The same canonical identity that makes monitoring stable also makes test assertions stable. Tests can compare against shared `OutcomeMessages` declarations rather than duplicating literal strings, so a renamed message is caught at compile time rather than silently breaking assertions:

```csharp
[Fact]
public void TryDeleteEmployee_WhenEmployeeDoesNotExist_MessageMatchesEmployeeNotFound()
{
    var success = _service.TryDeleteEmployee(Guid.NewGuid(), out var response);

    Assert.False(success);

    // Compare against the shared declaration — not a raw string.
    Assert.Equal(OutcomeMessages.EmployeeNotFound.Canonical, response!.Message.Canonical);
}
```

Taxonomy-aware assertions use `IsOrDescendantOf` to validate classification without naming a specific message. This is useful for cross-cutting tests that should pass for an entire error category:

```csharp
[Fact]
public void TryDeleteEmployee_WhenEmployeeDoesNotExist_TaxonomyIsRecordNotFound()
{
    var success = _service.TryDeleteEmployee(Guid.NewGuid(), out var response);

    Assert.False(success);

    Assert.True(
        TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
            response!.Message.TaxonomyPath));
}
```

See `Payroll/Payroll.zero-buffering observability infrastructure through `OutcomeEnvelopeLoggingMiddleware` (in the `TaxonomicNotification.AspNetCore` package), which reads the pre-redaction `OutcomeEnvelope` stashed in `HttpContext.Items` by `ToActionResult` or `ToResult`:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddTaxonomicNotification();

var app = builder.Build();
app.UseOutcomeEnvelopeLogging(); // zero-buffering structured logging + optional Activity tags
app.MapControllers();
```

Without buffering response streams into memory, the middleware enriches the log scope with `OutcomeEnvelope.Canonical`, `OutcomeEnvelope.TaxonomyPath`, `OutcomeEnvelope.MessageCanonical`, `OutcomeEnvelope.BoundedContext`, `OutcomeEnvelope.ContentCanonical`, and `OutcomeEnvelope.SecondaryMessageCount`, logs unredacted `ExceptionContent` at `LogError` even when stripped from HTTP responses, logs warnings at `LogWarning`, and optionally attaches low-cardinality tags (`outcome.taxonomy`, `outcome.canonical`, `outcome.bounded_context`) to `System.Diagnostics.Activity.Current`.

### Logging & Alerting

```
// Fowler: flat string, requires parsing
"Employee not found"

// Taxonomic Notification: structured, filterable
{
    "canonical": "com.company/error/record-not-found/payroll/employee-not-found",
    "taxonomyPath": "error/record-not-found",
    "boundedContext": "payroll",
    "text": "Employee not found"
}
```

Alert on `TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath)` — or prefix-match `com.company/error/concurrency/` — across every service without knowing the specific error messages.

### Metrics & Dashboards

The taxonomy hierarchy maps directly to metric dimensions:
- Count of `error/*` per service per hour → error rate
- Count of `error/record-not-found/*` → data consistency issues
- Count of `error/concurrency/*` → contention hotspots
- Count of `warning/*` → degradation trends

### Cross-Service Tracing

The same `com.company/error/record-not-found/payroll
    public T? Value { get; init; }
    public OutcomeEnvelope? Response { get; init; }
}
```

This has real advantages:
- **Compile-time invariants**: consumers can standardize around one success/failure shape instead of remembering tuple conventions
- **Clearer success payload handling**: query-style operations can return a value without inventing extra tuple positions
- **Extensibility**: metadata such as timing, correlation identifiers, or partial-success markers can be added without redesigning every call site

But it also carries real costs:
- **Framework coupling**: every consumer must reference a shared abstraction rather than relying on built-in language primitives
- **Generic ceremony**: command-style operations with no value need a `Unit`, `VoidResult`, or similar placeholder type
- **Broader surface area**: domain, controller, and client layers all become coupled to a custom result contract that must now be versioned and maintained

For this repository, that tradeoff is too heavy. The tuple and Try-pattern keep the pattern lightweight, dependency-minimal, and idiomatic for .NET. If the project scope changes toward a shared framework, this choice can be revisited.

### Tuple (Chosen)

```csharp
public async Task<(bool Success, OutcomeEnvelope? Response)> DeleteEmployeeAsync(Guid employeeId)
```

**Chosen.** The boolean is unambiguous (no null-means-success confusion), the `OutcomeEnvelope` is only present on failure (or on success with metadata), and the tuple uses built-in language primitives — no framework dependency. The sync variant (`bool TryX(out OutcomeEnvelope?)`) follows established .NET conventions.

---

## Observability Gains

The pattern provides concrete observability infrastructure through `OutcomeEnvelopeLoggingMiddleware` (in the `TaxonomicNotification.AspNetCore` package), which enriches structured logs with taxonomy metadata from response bodies:

```csharp
var app = builder.Build();
app.UseOutcomeEnvelopeLogging(); // enrich logs with taxonomy
app.MapControllers();
```

The middleware inspects JSON responses for `OutcomeEnvelope` structure and adds `OutcomeEnvelope.Canonical`, `OutcomeEnvelope.TaxonomyPath`, and `OutcomeEnvelope.MessageCanonical` to the log scope.

### Logging & Alerting

```
// Fowler: flat string, requires parsing
"Employee not found"

// Taxonomic Notification: structured, filterable
{
    "canonical": "com.company/payroll/error/record-not-found/employee-not-found",
  "taxonomyPath": "error/record-not-found",
    "text": "Employee not found"
}
```

Alert on `TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath)` across every service without knowing the specific error messages.

### Metrics & Dashboards

The taxonomy hierarchy maps directly to metric dimensions:
- Count of `error/*` per service per hour → error rate
- Count of `error/record-not-found/*` → data consistency issues
- Count of `error/concurrency/*` → contention hotspots
- Count of `warning/*` → degradation trends

### Cross-Service Tracing

The same `com.company/payroll/error/record-not-found/employee-not-found` appears whether:
- `MyAccountApi` calls `PayrollService` in-process (embedded)
- `MyAccount-HttpPayroll-Api` calls `PayrollApi` over HTTP

A trace search for that canonical finds the same business outcome across both deployment models.

---

## Status

This repository is a **demo/reference implementation** of the pattern, not evidence of broad production adoption.

> **Status:** Per the "Rule of Three" in pattern literature (a pattern requires at least three independent implementations to demonstrate generality), this should currently be treated as a **proto-pattern**. The structure, forces, and consequences are documented here to invite independent validation. General applicability would need to be established through additional independent adoptions across different domains and organizations.

---

## Related Patterns
supports multiple secondary/field-attributed messages, and covers non-error outcomes (`warning`, `success`). Because converting an `OutcomeEnvelope` into a flat `ProblemDetails` object loses secondary classifications, bounded-context metadata, and structured content contracts, this library intentionally does not ship a lossy `ToProblemDetails` adapter
| Pattern | Relationship |
|---|---|
| **Notification** (Fowler) | Foundation — Taxonomic Notification extends it with classification, identity, and localization |
| **Problem Details** (RFC 9457) | RFC 9457's `type` URI field represents a parallel evolution toward hierarchical error identity — both patterns recognize that errors need stable, machine-parseable identifiers beyond human-readable text. Taxonomic Notification generalizes this to transport-agnostic use (RFC 9457 is HTTP-specific), adds canonical-based localization, and provides a severity hierarchy beyond error (warning, success). In HTTP deployments, the two are complementary: a `OutcomeEnvelope` can be serialized as a Problem Details payload. |
| **OperationOutcome** (FHIR/HL7) | Similar structure (severity + code + diagnostics). Taxonomic Notification adds canonical identity and localization |
| **Domain Event** (DDD) | Domain Events publish domain facts that something occurred. Taxonomic Notifications communicate classified operation outcomes returned to a caller, which may represent failure, warning, or structured success metadata. |
| **Result/Either** (FP) | Algebraic success/failure. Taxonomic Notification adds classification and observability to the failure path |
| **gRPC Status Codes** (google.rpc) | Structured error codes with `Any` payloads and cross-service propagation. gRPC status codes are a flat enum (16 codes) coupled to the gRPC protocol. Taxonomic Notification provides a finer-grained hierarchy (tree, not enum), localization support, and transport independence — the same classification works in-process, over HTTP, or over gRPC. |

---

## Key Insight

Fowler's Notification pattern addresses *"how do I collect errors without throwing?"*

Taxonomic Notification builds on that foundation and explores *"how can domain outcomes be classified, routed, and observed more consistently at scale?"*

The observability gains aren't incidental — they're a natural consequence of having a classification system that's richer than a severity level.

---

## Future Work

- **Localization resolution**: This implementation uses `Canonical` as the localization lookup key, but the resolution infrastructure (mapping canonical values to translated strings per locale) is intentionally left to consuming applications.
- **OpenTelemetry integration**: Extend the logging middleware to emit custom metrics and trace annotations using the taxonomy hierarchy, enabling out-of-the-box dashboards.

---

## Author

[Ezequiel Schneider Santana](https://github.com/ezequielsantana/taxonomic-notification-pattern) — 2026
