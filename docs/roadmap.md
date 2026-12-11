# Roadmap

Each phase should end with something usable at home **and** something worth writing about.

| Phase | Deliverable | Article idea |
|---|---|---|
| **0. Design** | Vision, Shopping domain model, first ADRs, C4 context diagram | "Starting a side project on paper first" |
| **1. Shopping core** | Modular monolith: `ShoppingList` aggregate with Event Sourcing (Marten), projections, HTTP API, Given/When/Then tests, .NET Aspire for local dev | "Event Sourcing without the hype" |
| **2. Shopping channels** | Angular PWA, Alexa custom skill, Telegram and/or WhatsApp bot | "One domain, four front doors: Ports & Adapters in practice" |
| **3. Sensors** | ESP32 + BME280/SCD40 → ingestion → Blazor live dashboard | "A family-friendly IoT project" |
| **4. Cloud** | Azure Container Apps, IaC, CI/CD, OpenTelemetry; extract one service with a documented reason | "When (and why) I extracted my first microservice" |
| **5. Receipts & prices** | Receipt photo → AI extraction → match to list items → purchase history, price history | "OCR service vs. multimodal LLM on real receipts" |
| **6. Utilities** | Bill ingestion (PDF), smart meter P1 reading, public energy prices | "Integrating with real-world utility providers" |

## Phase 0 checklist

- [x] Vision
- [x] Shopping domain model (first version)
- [x] ADR-0001 Modular monolith first
- [x] ADR-0002 Domain independent of channels
- [x] ADR-0003 Shopping lists follow "Closing the Books"
- [x] ADR-0004 Closing a list never depends on AI
- [x] ADR-0005 English first, localized interfaces
- [x] ADR-0006 Exactly one open list per owner
- [x] ADR-0007 Lists have one owner and can be shared with other users
- [x] ADR-0008 Sign-in with Google or Microsoft; identity derived from email
- [ ] C4 context diagram
- [ ] Validate Alexa locale and build a "hello world" skill in the developer console (no code)
- [ ] Habit test: use a ready-made list skill for 1–2 weeks with the invocation name
- [ ] Decide first chat channel: Telegram or WhatsApp
- [ ] Decide article language and publishing cadence
