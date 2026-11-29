# Test Cases: Poyraz .NET 10 upgrade

## Metadata

**Feature:** .NET 10 migration of both Poyraz libraries

**Last Updated:** 20261129

**Created:** 20261128

**Author:** workflow-tester (Phase 2)

### Current contract

- Both libraries target `net10.0`; EF references and the Release Primitives reference use `10.*`. Keep `LangVersion=latest`, existing nullable settings, `GeneratePackageOnBuild=true`, Debug ProjectReference and Release PackageReference.
- Keep both existing YAML files, their channels, trusted publishing and independent `10.0.${GITHUB_RUN_NUMBER}` counters. There is no reset, offset, SDK patch pin or mandatory first package patch.
- A stable Primitives 10.x package must be available before the EntityFramework Release restore. Pack records the resolved dependency minimum. A prerelease EntityFramework package still consumes stable Primitives.
- Three MSTest projects use Framework/Adapter `4.*` and Test SDK `18.*`; SQL integration additionally uses SQL Server provider `10.*` and Testcontainers.MsSql `4.*`. Production packages must not acquire test dependencies.
- Primitives unit tests remain independent; EF unit tests run without Docker; EF integration tests own the SQL container lifecycle. EF test projects follow the production Debug ProjectReference / Release PackageReference (`10.*`) choice for Primitives.
- Integration tests use real SQL Server 2022, compatibility 160 and `SQL_Latin1_General_CP1_CI_AS`. Missing Docker, wrong SQL configuration, failed/skipped/zero tests, missing reports or coverage below 80% per production assembly fail validation.
- Production C# behavior is preserved. Existing quirks are characterized against the .NET 8 baseline; fixing them requires a separate implementation decision.

### Test artifacts and execution

| Artifact / owning scope | Level / runner | Scenarios |
|---|---|---|
| `tests/Poyraz.Helpers.Primitives.Unit.Tests` / Primitives | Unit / MSTest | TC-009–013, TC-027, E05, ERR01–02, callback ERR08 |
| `tests/Poyraz.EntityFramework.Unit.Tests` / EntityFramework | Unit / MSTest | E01–02, E04, ERR03–04, registration ERR08; specifications and expression boundaries |
| `tests/Poyraz.EntityFramework.Integration.Tests` / EntityFramework | Integration / MSTest + SQL Server | TC-014–023, TC-028, E03, E06, ERR05–06 |
| `tools/verify-net10-upgrade.ps1` / repository | Test execution + TRX/Cobertura gates / PowerShell | TC-025; all three test projects |
| Migration checks / repository | Build, package, source/API, dependency audit and workflow review | TC-001–007, TC-024, TC-026, TC-029, ERR07 |
| Baseline probes and documentation audit / repository | Archived net8 source + same MSTest cases; Markdown link/case audit | TC-008, TC-024, TC-027–028 |

Test methods carry `TestCategory("TC-...")` for traceability. The table below is the compact case inventory: each row gives the required setup, action and observable result. All core cases have High priority; edge/error cases are mandatory regression coverage.

```pwsh
# .NET 10 SDK and Docker with Linux containers required.
pwsh ./tools/verify-net10-upgrade.ps1 -CheckGateFailures
# Release validation requires a stable Primitives 10.x package in a configured feed.
dotnet restore Poyraz.sln -p:Configuration=Release
dotnet build Poyraz.sln -c Release --no-restore
dotnet test Poyraz.sln -c Release --no-build --no-restore
```

Results are stored in a fresh `artifacts/test-results/<run>/` directory. The gate unions covered source lines across unit/integration reports for each library; it does not average project percentages. CI runs these Debug source tests before its existing Release restore/build so test restores cannot replace the Release package graph used for packing.

### Fixtures and baseline

- Query fixtures contain Alpha/Beta/Alphabet/Gamma, distinct creation dates, red/blue/green search terms, excluded private fields, mapped category names, GUID identities and child collections. Tests assert exact ordered IDs/counts, not only SQL generation.
- Date fixtures include nulls and both sides of inclusive DateOnly and Istanbul local-day UTC boundaries. Decimal fixtures include null, 9.99, 10, 15, 20 and 20.01 using `decimal(18,2)`.
- One SQL container serves an assembly; each test owns a fresh database/context. Retries use a deterministic test-only execution strategy. Tests dispose databases, scopes and the container.
- Baseline source is commit `001186b` (.NET/EF 8); upstream commit `110e465` changes workflows only. B1–B4 run on the baseline and current .NET 10 with matching fixtures and log results/exception types/query counts.

| Baseline | Behavior to preserve / compare |
|---|---|
| B1 | `FindByIdAsync(id, token)` returns ID 2 and executes one SQL command on both EF 8 and EF 10. The provider extracts the cancellation token correctly. |
| B2 | `GroupBy(...).SelectMany(...)` may fail SQL translation. Compare real provider outcomes. |
| B3 | NumberRange with int/long/double selectors uses decimal constants and can reject expression construction. |
| B4 | Unknown nonempty sort on a non-auditable entity can return null. |
| B5 | `GetResultWithoutData` retains a generic runtime wrapper; Result-returning `OnBoth` short-circuits; equal Error codes do not guarantee hash-based deduplication. |
| B6 | README named argument must be `totalResults`, matching the actual `ResultList` constructor. |

## Acceptance Criteria Coverage

| ID | Acceptance criterion | Test cases / automated evidence |
|---|---|---|
| AC-1 | .NET 10 targets; older consumers remain on 8.x | TC-001, TC-005, TC-008 / project/package/README checks |
| AC-2 | EF 10 closure and real SQL Server 2022/160 | TC-002, TC-014–023, TC-028, E03, E06, ERR05–06 / SQL tests and assets |
| AC-3 | Debug/Release build without new warnings | TC-003, TC-029 / build logs versus .NET 8 baseline |
| AC-4 | Correct packages and clean consumers | TC-004–006, TC-026, ERR07 / nupkg inspection, independent-version consumer, workflow behavior checks |
| AC-5 | Critical behavior and error paths covered | TC-009–023, TC-027–028, E01–06, ERR01–05, ERR08 / categorized MSTest methods |
| AC-6 | CI discovers tests and enforces failures/coverage | TC-007, TC-025, ERR06–07 / real runs and negative report fixtures |
| AC-7 | Public API, nullability, data and JSON unchanged | TC-009–013, TC-024, TC-027–028 / baseline/source/API and example checks |
| AC-8 | Current docs and genuine review evidence | TC-008, TC-024 / documentation audit; test Reviewer sign-off remains a separate workflow gate |

## Test Cases

| ID | Setup and steps | Expected result |
|---|---|---|
| TC-001 | Evaluate both project files in Debug and Release. Inspect version/configuration policies. | Only net10.0; latest language and existing nullable/packaging policies; no new SDK pin/CPM/lock file. |
| TC-002 | Restore all test projects; inspect assets and production nupkgs. | EF Core/Relational/SqlServer resolve to aligned 10.x; MSTest 4.x, Test SDK 18.x, Testcontainers 4.x stay test-only. |
| TC-003 | Build the full solution in Debug and Release, with a stable Primitives 10.x package available for Release. Run all test projects in both configurations and compare warning identities with baseline. | Debug project and Release package references remain distinct in production and tests; automatic packaging remains enabled; no duplicate assembly references, new warnings or NU1603. |
| TC-004 | Open both built nupkgs and nuspecs. | Only net10.0 library assets; README included; no test packages/files; EF dependency minimum equals the restored Primitives version. Package counters need not match. |
| TC-005 | Restore stable and prerelease EF packages in separate empty caches with no source references and run a consumer. | Result/JSON/DI/query usage works; Primitives resolves transitively; prerelease EF consumes stable Primitives. |
| TC-006 | Execute each YAML's metadata scripts for existing run numbers, reruns and all branch channels. | Version is 10.0.N with unchanged N; reruns keep N; production has no suffix; preview/qa/develop/dev mapping is preserved. |
| TC-007 | Inspect both YAML identities, triggers, test steps, publish conditions and dispatch. | Existing branch/manual/dispatch routing stays intact; real tests run and failures stop subsequent packaging/publication. |
| TC-008 | Inspect changed Markdown, links, commands and approval record. | No obsolete unified-workflow/reset/fixed-first-patch instructions; implementation Reviewer approval recorded. Test Reviewer approval must be obtained separately, never synthesized. |
| TC-009 | Invoke generic/non-generic success/failure factories, implicit null conversion and Data access. | States, null errors and invalid Data access match existing contracts. |
| TC-010 | Compare Error values/operators; serialize and deserialize JSON. | Code-based equality, JSON fields/values and error-array order remain stable; null/operator cases retain baseline semantics. |
| TC-011 | Exercise Ensure and Combine with success/failure, predicates and multiple errors. | Predicate execution, first/all errors and error order match existing behavior. |
| TC-012 | Exercise every existing Map/OnSuccess/OnFailure/OnBoth overload with explicit delegate types. | Correct callback identity/count, short-circuit and exception propagation; no invented async API. |
| TC-013 | Construct ResultList with items/count and modify metadata. | Items, totalResults, paging and writable metadata are retained. |
| TC-014 | Execute default, compound and attribute-mapped sorting against SQL fixture. | Exact ordered IDs; audit default and aliases agree with baseline. |
| TC-015 | Execute explicit/fallback/excluded-field searches and OR composition. | Exact matching IDs; excluded private fields do not leak into search. |
| TC-016 | Execute projection, paging and counts over SQL fixture. | Projection data and total count reflect pre-page matches; exact page contents. |
| TC-017 | Execute DateOnly and Istanbul DateTime filters around boundaries. | Null handling and inclusive/exclusive day boundaries match baseline. |
| TC-018 | Execute min/max decimal filters over decimal(18,2) fixture. | Exact lower/upper/interior matches; no precision drift. |
| TC-019 | Compose criteria, includes, ordering and paging; disable paging. | Specification evaluator preserves matching rows and established paging mutation. |
| TC-020 | Exercise repository add/range/update/delete/query, existing/missing keys and external IDs. | Saved state and lookup results match contract; B1 is a separate characterization. |
| TC-021 | Resolve production AddUnitOfWork with AddDbContext in two scopes and request repeated repositories. | Scoped unit of work/context; same-scope repository cache, distinct cross-scope instances. |
| TC-022 | Pass cancelled tokens through supported repository/UoW/transaction paths. | Cancellation propagates without unintended persistence. |
| TC-023 | Execute commit, forced rollback and one deterministic transient retry. | Exactly intended data commits; rollback discards writes; delegate retried only as expected. |
| TC-024 | Compare public source/API/nullability baseline and compile documented ResultList/DI/query examples. | No unapproved public API/JSON change; totalResults example compiles. |
| TC-025 | Run actual projects with TRX/Cobertura; inject missing/zero/failed/skipped/79.9% report fixtures. | All projects discover and pass tests; each production library reaches 80%; every invalid fixture fails the gate. |
| TC-026 | Inspect existing job dependencies/artifact paths and actual package metadata with different counters. | Tests/build precede upload/push; production alone reaches NuGet; downstream dispatch waits for success; Primitives is available before EF restore. |
| TC-027 | Characterize Result wrapper, OnBoth exception, empty-error asymmetries and hash behavior. | Existing B5 quirks remain explicit, without normalizing or fixing production code. |
| TC-028 | Run the same B1–B4 test class against archived net8/EF8 and current net10/EF10 with real SQL. | Compare exception types, returned IDs/null and command count; any migration-only difference is reported as a regression. |
| TC-029 | Audit direct/transitive packages and inspect logs/test diagnostics. | No high/critical vulnerability introduced; no connection passwords/tokens in committed artifacts or normal test diagnostics. |

## Edge Cases

| ID | Scenario and steps | Expected result |
|---|---|---|
| TC-E01 | Set zero/negative/oversized page values and query empty/beyond-last pages. | Existing clamping/defaults and empty-page behavior preserved. |
| TC-E02 | Pass null optional sorting/search/filter/paging inputs. | Query is retained or existing default ordering applied as documented. |
| TC-E03 | Use null, empty and reversed date/decimal ranges against SQL. | Existing empty/no-filter/result behavior; no silent bound swapping. |
| TC-E04 | Apply mapping attributes for different DTO/entity pairs in alternating order. | Mapping cache entries do not bleed across identities. |
| TC-E05 | Combine/Ensure empty collections and use single versus collection Error.None overloads. | Existing empty-collection results and overload asymmetry preserved. |
| TC-E06 | Search with SQL LIKE % and _ characters. | Existing wildcard semantics are retained and tested against SQL Server. |

## Error Paths

| ID | Scenario and steps | Expected result |
|---|---|---|
| TC-ERR01 | Pass Error.None to single-error failure overloads. | Existing InvalidOperationException; collection overload characterized separately. |
| TC-ERR02 | Deserialize malformed, object, null and empty JSON. | Existing fallback/error behavior; valid arrays still round-trip. |
| TC-ERR03 | Request direct nested query-string ordering. | Existing unsupported-member failure is explicit. |
| TC-ERR04 | Pass an unsupported range contract/property type. | Existing InvalidOperationException; no coercion added. |
| TC-ERR05 | Request Single with zero/multiple matches and external ID on unsupported entity. | Existing exceptions; valid and missing supported lookups remain distinct. |
| TC-ERR06 | Run a SQL probe with unavailable Docker; verify SQL version/compatibility/collation assertions. | Infrastructure failure fails the test process; no skip, SQLite or InMemory fallback. |
| TC-ERR07 | Execute existing tag script with duplicate same/different SHA and non-422 failures; inspect publish/dispatch dependencies. | Same SHA duplicate is idempotent; mismatch/other error throws; failed publishing cannot dispatch success. Live third-party publication is outside local test authority. |
| TC-ERR08 | Pass null services/context and throw sentinel exceptions from callbacks. | Original validation/exception identity propagates without swallowing. |

## Test Execution Summary

Phase 2 ran on 20261128 with .NET SDK 10.0.302 and Docker Desktop Linux containers. SQL Server 2022/160 checks passed. Resolved dependencies were MSTest 4.5.3, Test SDK/Code Coverage 18.12.0, EF 10.0.15 and Testcontainers.MsSql 4.17.0; these observations do not pin versions.

| Test scope | Passed | Failed / skipped |
|---|---:|---:|
| Primitives unit | 66 | 0 / 0 |
| EF unit | 42 | 0 / 0 |
| EF SQL integration | 43 | 0 / 0 |

Production line coverage, unioned by source file/line: **Primitives 188/190 (98.95%)**, **EntityFramework 556/562 (98.93%)**. Nine invalid report fixtures were rejected. A forced unavailable Docker endpoint failed initialization with zero passes.

Migration checks completed before the cleanup:

- The same 66 Primitives tests and six EF B1–B4 probes matched the .NET 8 baseline. All 23 production C# files were unchanged.
- Production Debug/Release builds, stable/preview package inspection and clean consumers passed with no NU1603. Existing warnings were retained; package auditing reported no vulnerabilities at execution time.
- Workflow metadata, tag behavior and conditions passed 406 assertions across 50 metadata and 280 tag/condition scenarios. The two YAMLs retain their independent counters and publication structure.
- Fixture package versions were deliberately different to check independent counters. They are test data, not release requirements. Production package sources were unchanged.

The follow-up review found a duplicate Primitives assembly reference when building the **full solution** in Release. Both EF test projects now follow the production Debug project / Release package selection. The two one-off migration scripts were removed at the user's request; the CI test runner remains.

Revalidation on 20261129 passed full-solution Debug/Release restore and build, with the existing 19 warnings and no NU1603 or assembly-reference conflicts. All **151 tests passed in each configuration**, with no failures or skips. Release used a local stable Primitives fixture feed. The retained CI runner reproduced the coverage above and rejected all nine invalid report fixtures in Debug.

**Reviewer verdict: PASS.** No remaining Blocker, Major or Minor finding. The two YAMLs and all production source/project files were unchanged during this cleanup; counters, automatic packaging and Debug/Release reference policies remain intact.

Raw reports and packages remain ignored local evidence under `artifacts/`; they are not documentation dependencies. GitHub/NuGet checks covered local scripts and conditions. Live publication, remote permissions and third-party action recovery were not exercised.

## References

- [Project overview and commands](../../README.md)
- [Current task and results](../../tasks/todo.md)
- [Test runner and report gates](../../tools/verify-net10-upgrade.ps1)
- [EF workflow](../../.github/workflows/ci-Poyraz.EntityFramework.yml)
- [Primitives workflow](../../.github/workflows/ci-Poyraz.Helpers.Primitives.yml)
- [NuGet dependency resolution](https://learn.microsoft.com/en-us/nuget/concepts/dependency-resolution)
- [Microsoft code coverage configuration](https://learn.microsoft.com/en-us/visualstudio/test/customizing-code-coverage-analysis)

## Revision History

| Date | Author | Changes |
|---|---|---|
| 20261128 | workflow-tester | Phase 1: 29 core, 6 edge and 8 error cases mapped to AC-1–8. |
| 20261128 | workflow-tester | Phase 2: retained all 43 case IDs; aligned packaging, floating dependency, existing workflows/counters and real test gates with the user's final decisions. Condensed repeated prose and removed obsolete implementation assumptions. |
| 20261129 | workflow-reviewer | Removed two one-off scripts and local artifact links, corrected wildcard coverage wording and aligned EF test references with Debug/Release. |
