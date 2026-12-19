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

## Next session — field extraction and validation

Add invoice fields, required-field rules, confidence per field, and a validation result model.

Do not add Azure credentials, real documents, generated `bin/obj` files, or broad framework scaffolding.
