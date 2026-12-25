# Document Intelligence Automation

A .NET application for processing business documents and routing uncertain results to human review.

The first version will support document classification, field extraction, validation, feedback, and a small Angular review screen. Azure services and Python models will sit behind interfaces so the application can run locally without paid cloud resources.

## Current slice

- .NET 10 solution with Domain, Application, API, and test projects
- Rule-based document classifier
- Confidence threshold that sends uncertain documents to review
- Rule-based invoice field extraction with per-field confidence
- Required-field validation with a low-confidence floor
- In-memory review queue with approve, reject, and edit decisions
- Append-only audit events with actor, old value, and new value
- `GET /health`
- `POST /documents/classify`
- `POST /documents/extract-fields`
- `GET /documents/review-queue`
- `POST /documents/review-queue`
- `POST /documents/{id}/review`
- Twenty-two passing unit tests

## Run locally

```bash
dotnet run --project src/DocumentIntelligence.Api
```

Then send:

```http
POST http://localhost:5000/documents/classify
Content-Type: application/json

{"fileName":"invoice-001.pdf","text":"Invoice amount due 1200 EUR"}
```

## Review endpoint walkthrough

The review flow is in-memory and needs no cloud credentials. From the repo root, with the API running:

```bash
DOC=$(curl -s -X POST http://localhost:5000/documents/review-queue \
  -H 'Content-Type: application/json' \
  -d '{"fileName":"invoice-001.pdf","contentType":"application/pdf"}' \
  | python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])')

curl -s -X POST "http://localhost:5000/documents/$DOC/review" \
  -H 'Content-Type: application/json' \
  -d '{"action":"Edit","actor":"reviewer@example.com","fieldName":"supplier","newValue":"Correct Supplier"}'
```

`action` is a string because the API registers `JsonStringEnumConverter`. Use `"Approve"` for an approval or `"Reject"` with a `note` for a rejection; an edit records the old value, new value, actor and timestamp as an append-only audit event. Unknown document ids return `404`, and a rejection without a note returns `400`.

## Model analysis endpoint

`POST /documents/model-analysis` accepts `{"text": "..."}` and returns `label`, `confidence`, and `flags`. The .NET client calls a Python service at `ModelService:BaseUrl` (default `http://127.0.0.1:8000`), retries only transient failures, and then falls back to a deterministic local rule when that service is unavailable. No credentials or paid model calls are required.

```bash
curl -s -X POST http://localhost:5000/documents/model-analysis \
  -H 'Content-Type: application/json' \
  -d '{"text":"Invoice 1200 EUR"}'
```

## Local implementations and seams

| Concern | Registered locally | Seam / not yet wired |
| --- | --- | --- |
| Classification | `RuleBasedDocumentClassifier` | — |
| Field extraction and validation | `RuleBasedInvoiceFieldExtractor`, `RequiredFieldValidator` | — |
| Text extraction | `LocalTextExtractor` (request text) | `AzureDocumentTextExtractor` behind `IAzureDocumentIntelligenceClient`; adapter only, no credentials or live calls |
| Review state | `InMemoryReviewService` | Persistence adapter not implemented |
| Model analysis | `LocalRuleModelAnalysisClient` fallback | `PythonModelAnalysisClient` with bounded timeout and retry rules |

## Project direction

The rule-based classifier is deliberately small. It will be replaced step by step with document extraction, model adapters, validation rules, review actions, and evaluation data rather than one large AI integration.
