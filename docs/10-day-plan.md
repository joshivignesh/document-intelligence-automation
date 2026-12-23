# 10-day implementation plan

The project will be developed in small commits. Each day ends with a working build, tests, and one pushed commit.

## Day 1 — solution and classification slice ✅

- Domain document model
- Classifier interface and rule-based implementation
- API health and classification endpoints
- Unit tests

## Day 2 — document intake ✅

- Upload metadata contract
- File size and content-type validation
- Idempotency key
- In-memory intake store

## Day 3 — extraction boundary ✅

- `IDocumentTextExtractor` interface
- Local text extractor
- Azure Document Intelligence adapter contract
- Fake adapter for tests

## Day 4 — field extraction and validation ✅

- Invoice fields
- Required-field rules
- Confidence per field
- Validation result model

## Day 5 — review workflow ✅

- Review queue
- Approve, reject, and edit actions
- Audit events
- API tests for review decisions

## Day 6 — Python model service

- Small FastAPI service contract
- .NET HTTP client with timeout and retry rules
- Contract tests and failure handling

## Day 7 — feedback and evaluation

- User correction events
- Evaluation dataset format
- Accuracy and correction-rate metrics
- Regression test set

## Day 8 — persistence and background processing

- PostgreSQL persistence
- Background worker
- Idempotent processing
- Retry and dead-letter behavior

## Day 9 — Angular review screen

- Upload screen
- Extraction result view
- Human review actions
- Processing status updates

## Day 10 — production finish

- Docker Compose
- CI build/test/security scan
- OpenTelemetry traces and metrics
- Architecture diagram
- README and demo walkthrough

## Optional Days 11–12

- Azure deployment adapter
- Azure AI Document Intelligence integration
- Performance test and batch-processing improvements
- Final portfolio entry and interview pack

## Daily commit rule

Every commit should contain one coherent slice. Avoid committing generated files, credentials, sample personal documents, or unfinished framework scaffolding.
