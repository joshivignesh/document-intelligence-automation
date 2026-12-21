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

## Next session — review workflow

Add a review queue with approve, reject, and edit actions, plus audit events.

Do not add Azure credentials, real documents, generated `bin/obj` files, or broad framework scaffolding.
