# Build progress

## Day 1 — 2026-12-16 — complete

Commit: `6fd3553 Day 1: add document classification slice`

Delivered:

- .NET 10 solution with Domain, Application, API, and test projects.
- Document aggregate with type, status, confidence, and extracted fields.
- Rule-based classifier behind `IDocumentClassifier`.
- `GET /health` endpoint.
- `POST /documents/classify` endpoint.
- Invoice, purchase-order, identity-document, and unknown classification paths.
- Low-confidence results route to `NeedsReview`.
- Three unit tests pass.
- Local API smoke test passes for health and invoice classification.
- README and 10-day implementation plan added.

## Day 2 — 2026-12-18 — complete

Commit: `b997f03 Day 2: add document intake validation`

Delivered:

- Intake request with file name, content type, size, and idempotency key.
- PDF, PNG, and JPEG allowlist.
- 10 MB maximum document size.
- In-memory intake service.
- Duplicate submissions return the original document ID.
- `POST /documents/intake` endpoint.
- Four additional unit tests; six total tests pass.
- API smoke test confirmed first intake returns `duplicate: false` and the repeated request returns `duplicate: true`.

## Day 3 — 2026-12-19 — complete

Commit: `Add document extraction boundary`

Delivered:

- `IDocumentTextExtractor` shared contract.
- Local `text/plain` extractor.
- Azure Document Intelligence client interface.
- Azure adapter that maps provider output to the common extraction result.
- Fake Azure client in tests; no cloud credentials required.
- Unsupported local content types are rejected.
- Nine unit tests pass.

## Invoice field extraction — complete

Commit: `Add invoice field extraction and validation`

Delivered:

- `InvoiceFields` contract naming the four required invoice fields.
- `IInvoiceFieldExtractor` and a rule-based extractor for invoice number, supplier, invoice date, and total amount.
- Per-field confidence values in the `0.90–0.95` range.
- `ValidationResult` domain model with missing-field and low-confidence reporting.
- `IInvoiceValidator` and `RequiredFieldValidator` with a `0.85` confidence floor.
- `POST /documents/extract-fields` endpoint.
- Six additional unit tests; fifteen tests pass.
- API smoke checks confirmed valid, incomplete, and blank payload handling.

## Review workflow — complete

Commit: `Add review workflow with audit events`

Delivered:

- `ReviewAction` and `AuditEvent` domain model.
- In-memory review queue with approve, reject, and edit decisions.
- Human edits upsert fields at `1.00` confidence and record the previous value.
- Rejections require a note; decided documents leave the queue and cannot be decided twice.
- Append-only audit events with actor, timestamp, action, old value, new value, and note.
- `GET /documents/review-queue`, `POST /documents/review-queue`, and `POST /documents/{id}/review`.
- String enum JSON binding for review actions.
- Seven additional unit tests; twenty-two tests pass.
- API smoke checks: approve, edit, queue removal, 404 for an unknown id, and 400 for invalid input.

## Model service client

- `POST /documents/model-analysis` accepts `{"text": "..."}` and returns `label`, `confidence`, and `flags`.
- Python contract: `POST {BaseUrl}/analyze` with `{"text": "..."}`; response fields `label`, `confidence`, `flags`.
- Retries only transient failures (429, 5xx, timeouts, connection errors) with a bounded attempt count and short backoff; 4xx responses fail immediately.
- `FallbackModelAnalysisClient` uses `LocalRuleModelAnalysisClient` when the primary service fails, so the pipeline runs offline with no credentials and no paid model calls.
- `ModelService:BaseUrl` configures the Python service; default is `http://127.0.0.1:8000`.
- Six additional unit tests; twenty-eight pass.
- Smoke check: health `200`; model-analysis `200` with `local-rule-fallback` when no Python service is running.

## Next session — persistence adapter

Add a persistence adapter for review state and replace the in-memory store. Keep the deterministic fallback and the existing API contract.

Do not add Azure credentials, real documents, generated `bin/obj` files, or broad framework scaffolding.
