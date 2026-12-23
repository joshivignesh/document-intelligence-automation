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

## Project direction

The rule-based classifier is deliberately small. It will be replaced step by step with document extraction, model adapters, validation rules, review actions, and evaluation data rather than one large AI integration.
