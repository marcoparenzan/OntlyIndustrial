# OntlyIndustrial checklist

Updated September 17, 2026.

## Completed

- [x] Contract 1.1 and Eventstream routing verified.
- [x] Five typed Eventhouse tables populated.
- [x] KQL functions and diagnostics executed.
- [x] OneLake shortcuts and Lakehouse master data available.
- [x] `PackageJourney`, `PackageLoadedOnTruck`, and `PackageLatestLoad` materialized.
- [x] Conveyor, Motor, Package, and Truck entities configured in the Ontology.
- [x] `drives`, `travelsOn`, and `loadedOn` relationships queried in Graph.
- [x] Static, time-series, and contextualization mappings completed in Digital Twin Builder.
- [x] Digital Twin recalculation completed after the new simulation.
- [x] Graph refresh completed.
- [x] Final query verified: P004, estimated 5.4 A, M02, observed 13.1 A.
- [x] Difference between historical Graph edges and `RunId`-filtered queries documented.
- [x] Technical presentation consolidated and narrative presentation generated.
- [x] Simulation defined in `behavior.py` and executed with embedded PySharp.
- [x] External question catalog created in `Questions/questions.py`.
- [x] External Ontly contract loaded, compiled, and applied to Event Hub payloads.
- [x] `/chat` connected to `RalfAI.Providers` with an evidence trail.

## Required only for a new run

- [ ] Run `03-diagnostics.kql` against the new `RunId`.
- [ ] Run or schedule the `06-lakehouse-derived.sql` notebook.
- [ ] Wait for Digital Twin Builder flows.
- [ ] Refresh Graph once, without overlapping jobs.
- [ ] Run `04-demo.kql` with the run's `RunId`.

## Optional application enhancements

- [x] Read-only C# service for `PackageImpactByTruck`.
- [x] Blazor `/explore` page with RunId selection and evidence trail.
- [x] Read-only `/api/explorer` API shared with the Blazor page.
- [x] Initial catalog of verifiable questions: package impact, motor peak, and truck load.
- [ ] Add the Eventhouse Query URI to the environment configuration.
- [ ] Extend the service with asset and timeline queries.
- [x] Chat based on the same controlled endpoints.
- [ ] Configure the Ralf provider in the environment. Fallback mode already works.
- [x] Generate core entities and scalar value objects with the Ontly analyzer package.
- [x] Protect the existing Fabric envelope with exact JSON compatibility tests.
- [ ] Evaluate generated message DTO consumption only if it can preserve the current flat envelope exactly.
- [ ] Migrate `layout.csx` to PySharp if one definition language is preferred.
- [ ] Add Microsoft Entra authentication and per-source authorization.
- [ ] Add automated tests for queries, units, and the observed/estimated distinction.

No further Fabric mapping changes are required for the current session.
