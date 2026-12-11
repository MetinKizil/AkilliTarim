# Product

<!-- impeccable:product-schema 1 -->

## Platform

Windows desktop (WinForms + DevExpress). Impeccable's platform list has no desktop value; the nearest web guidance is used only for layout and type principles. Native Windows controls and DevExpress skins are the material.

## Users

Primary user: the **olive grower / field owner**. They open the app to see at a glance which parcels need water or nutrients and act on them with one click. The opening "Bugün" (Today) page answers "what should I do now?": a one-sentence field status, the map, and a to-do list where every item carries the button that does it.

Secondary user: the **course instructor** watching the live demo. The persistent left menu (Bugün, Tarla, Sulama ve takviye, İşlem geçmişi, Saha notları, Tarım danışmanı, Raporlar, Ayarlar) makes every required feature findable within seconds without a guided tour.

Decided on 2026-12-11 after comparing three mockups: the grower-focused content of mockup A combined with the evaluation-friendly left menu of mockup B (mockup C).

## Product Purpose

"Akıllı Zeytin Tarlası" is a term project for an Object-Oriented Programming course. It simulates a 6x6 olive field (36 parcels) with virtual sensors that measure moisture, nitrogen, phosphorus, potassium, iron, zinc and pH every minute. It scores each parcel's yield 0-100, recommends watering or supplement amounts, applies them on the user's command (one parcel or many at once), and keeps a history. Success: maximise yield across every parcel, and pass the course evaluation.

## Positioning

A single screen that turns per-parcel sensor readings into a concrete action with an amount ("give parcel 12 1,526 L"), with an AI assistant (Gemini, with a rule-based fallback) that explains priorities in Turkish.

## Operating Context

- Shown mainly on the student's laptop screen (about 1920x1080 with Windows scaling); the live demo is likely run from the same laptop.
- The interface language is Turkish.
- Data is simulated; weather can be switched to Normal, Rainy or Drought to make the field change during a demo.

## Capabilities and Constraints

- DevExpress WinForms controls are mandatory (course rule). Access is not allowed as a database; SQLite with EF Core is used.
- Existing features that must stay: 2D map and rotatable 3D field, parcel detail with measurements, chart, intervention history and field notes; single and bulk watering/supplement; ideal-range settings; AI analysis window; PDF and Excel reports; automatic measurement every minute.
- Layered code (Core, Data, UI, Tests); UI changes must not move business logic into forms.
- Deadline: target 2026-12-27, hard limit 2027-01-03. DevExpress trial ends around 2027-01-08.

## Brand Commitments

Product name "Akıllı Zeytin Tarlası". No logo or brand assets exist.

## Evidence on Hand

Simulated sensor data in the local SQLite database; real Gemini responses work when GEMINI_API_KEY is set. No real field data, users or testimonials exist; none should be invented.

## Product Principles

1. Every problem shown must come with the action that fixes it.
2. The field is the centre: parcel state should be readable at a glance, before any table.
3. Nothing is applied to the field without the user's explicit command.
4. Show the source of every recommendation (rule or AI).

## Accessibility & Inclusion

Parcel state must not rely on colour alone (score number and short problem labels accompany colour).
