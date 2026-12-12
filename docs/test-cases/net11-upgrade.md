# Test Cases for the Poyraz .NET 11 upgrade

## Metadata

| Field | Value |
|---|---|
| Feature | Both libraries and all three existing test projects on `net11.0` |
| Last Updated | 20261212 |
| Created | 20261212 |
| Status | Phase 2 results and test review approved on 20261212. |
| Author | workflow-tester |

The 48 cases cover 12 acceptance criteria. They include the 43 cases from the .NET 10 baseline and five new cases for package availability and split queries. A case can cover multiple MSTest results or a workflow check.

## Acceptance Criteria Coverage

| ID | Acceptance criterion | Test cases | Evidence |
|---|---|---|---|
| AC-01 | Preserve language, nullable and implicit usings settings while retargeting all five projects. | TC-001, TC-024 | Evaluated project properties and public API comparison |
| AC-02 | Keep automatic packaging enabled on both libraries. | TC-001, TC-004 | Build outputs and package contents |
| AC-03 | Preserve Debug project and Release package references. | TC-002, TC-003, TC-005 | Both restore graphs, loaded assembly identity and clean consumers |
| AC-04 | Preserve the two workflows, channels, permissions and publishing sequence. | TC-006, TC-007, TC-026, TC-ERR07 | YAML comparison and simulated events |
| AC-05 | Continue each independent run counter without reset or offset. | TC-006, TC-026 | Versions for distinct runs and reruns |
| AC-06 | Use stable SDK 11 and floating package versions. | TC-001, TC-002, TC-007, TC-029 | SDK logs, project references and resolved dependency versions |
| AC-07 | Require downloadable stable Primitives 11.x before EF Release restore. | TC-005, TC-026, TC-030, TC-E07, TC-ERR09, TC-ERR10 | Timed source responses, restore calls and failure boundaries |
| AC-08 | Build the solution in Debug and Release without new warnings or NU1603. | TC-003, TC-004, TC-005 | Debug and Release logs, assets and nuspec |
| AC-09 | Pass all 151 existing tests and the new split-query test in both configurations. | TC-003, TC-009–023, TC-025, TC-027–028, TC-E01–06, TC-ERR01–06, TC-ERR08, TC-ERR11 | Per-project test identities and TRX outcomes |
| AC-10 | Enforce at least 80% line coverage independently for each library. | TC-025 | Debug Cobertura union and nine negative checks |
| AC-11 | Preserve public API, JSON, SQL and error behavior except for the [approved split-query change](#ac-11-approval). | TC-005, TC-008–024, TC-027–028, TC-E01–06, TC-ERR01–05, TC-ERR08, TC-ERR11 | API diff, examples, paired .NET 10/11 results and exception evidence |
| AC-12 | Reuse the existing solution, test projects and single CI script. | TC-001, TC-007, TC-008, TC-025 | File inventory, workflow calls and working documentation links |

## Test Cases

All cases are required and high priority. A negative test passes only when the intended failure is observed.

| Scope | Owning artifact | Level and runner | Target |
|---|---|---|---|
| P | [Primitives unit](../../tests/Poyraz.Helpers.Primitives.Unit.Tests/) | MSTest, no Docker | 66 results |
| U | [EF unit](../../tests/Poyraz.EntityFramework.Unit.Tests/) | MSTest, no Docker | 42 results |
| S | [EF integration](../../tests/Poyraz.EntityFramework.Integration.Tests/) | MSTest and Testcontainers.MsSql | 44 results including TC-ERR11 |
| B | [Solution](../../Poyraz.sln) and generated packages | .NET CLI, MSBuild and temporary consumers | Build, API and packaging |
| W | [Primitives workflow](../../.github/workflows/ci-Poyraz.Helpers.Primitives.yml) and [EF workflow](../../.github/workflows/ci-Poyraz.EntityFramework.yml) | Run the actual step logic with controlled inputs and stubbed external calls | Versioning, ordering and publication |
| G | [CI runner](../../tools/verify-net10-upgrade.ps1) and [coverage settings](../../tests/coverage.runsettings) | PowerShell 7, VSTest, TRX and Cobertura | Tests, report validation and Docker failure |

### Shared setup

- Run each configuration separately. Record the commit, SDK, resolved versions, warnings and elapsed time. Use the same SQL image and data on both runtimes.
- The [SQL fixture](../../tests/Poyraz.EntityFramework.Integration.Tests/SqlServerFixture.cs) uses production registration, one SQL Server 2022 container per assembly and a fresh database per test. It checks compatibility level 160 and `SQL_Latin1_General_CP1_CI_AS`.
- For local Release tests, pack a stable Primitives 11.x build into a temporary feed. Map `Poyraz.*` exclusively to it. Use fresh caches, different patch numbers for the two packages and verify hashes. Keep these builds local.
- Run workflow steps with simulated network responses and a controlled clock. Record calls and delays. Disable live publishing, tags and dispatches.

### Functional, integration and release cases

| ID | Scope | Preconditions and steps | Expected result | Actual |
|---|---|---|---|---|
| TC-001 | B | Record the selected SDK and evaluate all five projects in Debug and Release against the baseline. | Stable SDK 11 and only `net11.0`. Both libraries keep `LangVersion=latest`, `GeneratePackageOnBuild=true` and disabled implicit usings. Nullable remains enabled in Primitives and unset in EF. All three tests retain nullable and implicit usings enabled and remain non-packable. No new SDK pin, lock file or central version policy. | Pass |
| TC-002 | B | Inspect direct references, restored assets and package dependencies for every project. | EF Core, Relational and integration-only SqlServer use `11.*` and resolve to the same stable version. Primitives has no EF dependency. Test SDK `18.*`, MSTest `4.*` and Testcontainers `4.*` remain test-only. | Pass |
| TC-003 | B | Restore and build all five projects per configuration. Run all tests, inspect loaded assemblies and compare warnings by source, diagnostic and message. | EF and both EF test projects load one Primitives identity via Debug `ProjectReference` or Release `PackageReference` (`11.*` stable). Both use local EF. Primitives tests always use the local project. No new warnings, suppressed regressions, NU1603, MSB3243 or CS1704. | Pass |
| TC-004 | B | Inspect automatic build packages and CI-style Release packs, including nuspecs. | Unchanged IDs, versions matching each build, README and only `lib/net11.0` library assets. No test files or test dependencies. EF’s Primitives minimum equals the restored stable version. | Pass |
| TC-005 | B | Install stable and preview EF into separate clean `net11.0` consumers without source references. Run Result/JSON, DI and query examples with the matching provider. | Both restore stable Primitives transitively and execute successfully without NU1603. Test the declared minimum in isolation and match package hashes. A `net10.0` control can still consume the prior 10.x packages. | Pass |
| TC-006 | W | Execute both metadata steps with different run numbers. Repeat on master, release-preview, release-qa, develop and a feature branch. | Use `11.0.${GITHUB_RUN_NUMBER}` with no offset or reset. Reruns keep N. Suffixes are respectively absent, `-preview`, `-qa`, `-develop` and `-dev`. Branch controls the channel on EF dispatch. | Pass |
| TC-007 | W | Compare the workflows. Exercise push, manual and dispatch inputs. On EF dispatch provide a full SHA and a branch that can move. | Keep both files, triggers, concurrency, permissions and trusted publishing. Both jobs select `11.0.x` in `dotnet11`. EF checks out the supplied SHA and verifies HEAD. Scoped Debug tests precede Release restore and block delivery on failure. | Pass |
| TC-008 | B | Check the solution, README files, changelog, links, commands and approval records. | Keep two libraries, three test projects and the single runner. Explain the 10.x consumer path, 11.x prerequisites, SQL compatibility, the SqlClient 7 Entra extension and first release order. Keep .NET 10 results historical and record implementation and test reviews separately. | Pass |
| TC-009 | P | Exercise success, failure, implicit null and failed data access. | Success retains its payload. Null becomes `Error.NullValues`. Failed `Data` throws `InvalidOperationException`. | Pass |
| TC-010 | P | Compare errors by code and round-trip arrays with quoted and missing values. | Equality, null operators, `Code`, `Values`, nulls and array order match .NET 10. | Pass |
| TC-011 | P | Run Ensure and Combine with mixed and successful inputs. | Ensure evaluates all predicates in order. Combine retains error order, deduplicates the same instance and returns the first payload on success. | Pass |
| TC-012 | P | Exercise Map, OnSuccess, OnFailure and OnBoth overloads on both states. | Callback counts, payloads, short circuits and error identity match the baseline. | Pass |
| TC-013 | P | Construct and serialize populated and empty ResultList instances. Update writable metadata. | Items, `TotalResults`, `ResultsPerPage`, explicit totals and JSON fields match .NET 10. | Pass |
| TC-014 | U, S | Apply default, compound and mapped ordering. | SQL returns IDs `[2,3,1,4]` by default, `[2,3,4,1]` for Detail ascending then ID descending and `[4,2,3,1]` for Label descending. | Pass |
| TC-015 | S | Search for Alpha via `FullTextSearch` and fallback `Search`, then combine with red. | IDs `[1,3]` exclude the private match on row 2. The combined search returns `[1,3,4]`. | Pass |
| TC-016 | U, S | Project rows ordered by Name with size 2. Read pages 2 and 3. | IDs `[2,4]` then `[]`. Total remains 4 and returned counts are 2 then 0. | Pass |
| TC-017 | U, S | Filter nullable and required dates for Jan 15–16, 2024 and Istanbul timestamps for Jan 15. | SQL returns date IDs `[2,3]` and time IDs `[2,3,4]`. The next midnight and nulls are excluded. | Pass |
| TC-018 | U, S | Filter decimal values from 10 through 20 on both selector types. | Include 10, 15 and 20. Exclude null, 9.99 and 20.01. | Pass |
| TC-019 | U, S | Compose includes, ordering and paging with split queries against unchanged data. Reuse a specification after counting without paging. | The composed SQL case returns row 2, category Eta and children 21 and 22. Removing paging leaves the reused specification unpaged. | Pass |
| TC-020 | S | Exercise single and range adds and removals, update and count. Verify through new contexts and try known and missing external IDs. | Persisted changes match the requested IDs. Known lookups return row 2 and missing lookups return null. | Pass |
| TC-021 | U, S | Register AddUnitOfWork and resolve two production DI scopes with AddDbContext. | Scoped services and repository instances are reused within a scope and distinct across scopes. | Pass |
| TC-022 | S | Pre-cancel single, predicate, external ID, query, projection and save operations. | `OperationCanceledException` propagates and pending row 9000 is absent in an independent context. | Pass |
| TC-023 | S | Commit once, force rollback, then inject a transient failure on the first attempt. | Success writes once. Rollback preserves the original exception and no write. Retry uses two attempts and persists only row 9012. | Pass |
| TC-024 | B | Compare public members and nullable annotations with .NET 10. Compile the documented ResultList, DI and query examples. | No unapproved contract difference. The `totalResults` named argument and documented API usage compile. | Pass |
| TC-025 | G | Run all projects together and by CI scope. Inject missing TRX, zero tests, failed tests, skipped tests, missing attachment, missing coverage, 79.9%, one missing project report and unrelated coverage masking a low result. | Only attached reports from the current run count. Merge lines by source file and line per library. Each needs at least 80%. Exactly 80% passes. Reject all nine invalid cases. | Pass |
| TC-026 | W | Simulate both builds on one push, publishing failures, conditional dispatch and an EF rerun. Inspect the commands and outputs. | Release build, publish and pack use the restored graph and version. Only production publishes to NuGet.org. Dispatch requires a successful build, successful or skipped NuGet publish and an explicit trigger. EF propagates HEAD to its log, tag or release and dispatch. | Pass |
| TC-027 | P | Inspect GetResultWithoutData, the generic Result-returning OnBoth overload and the hash implementation. | The wrapper is `Result<Result>`. The generic OnBoth factory runs once on success. Failure skips it and propagates the original errors. Hash overrides match the baseline. | Pass |
| TC-028 | S | Run the same six [baseline probes](../../tests/Poyraz.EntityFramework.Integration.Tests/BaselineCompatibilityTests.cs) on EF 10 and EF 11. | B1 returns ID 2 in one command. B2 GroupBy/SelectMany and B3 int/long/double throw `InvalidOperationException` before SQL. B4 unknown sort returns null without SQL. Report any difference. | Pass |
| TC-029 | B, W | Inspect dependency graphs, NuGet audits, licenses, source repositories, reports, logs and package contents. | No new high or critical vulnerability, unapproved dependency or exposed credential. Record project, configuration, SDK, resolved versions, duration and source commit. | Pass |
| TC-030 | W | After EF tests, supply a valid index with unsorted versions from different majors, including previews. Return a valid stable 11.x package. Configure a second feed with a newer stable version. | Download the highest stable 11.x by numeric components, validate its ZIP and proceed without delay. No requirement to match N or SHA. Restore EF Release from NuGet.org only. Confirm that the version in assets comes from the allowed feed. Primitives has no wait step. | Pass |

## Edge Cases

| ID | Scope | Preconditions and steps | Expected result | Actual |
|---|---|---|---|---|
| TC-E01 | U | Check defaults, assign sizes 101, 0 and -1, then page four rows by two. | Defaults are 1 and 20. Sizes become 100, 0 and -1. Pages -1, 0 and 1 return `[1,2]`. Zero size or page 3 returns `[]`. | Pass |
| TC-E02 | U | Call pagination, sorting and range helpers with null parameters or empty ranges. | Each returns the original query instance. | Pass |
| TC-E03 | S | Apply empty and reversed date, time and decimal ranges. | Empty ranges retain 5, 6 and 6 rows respectively. Each reversed range returns zero. | Pass |
| TC-E04 | U | Alternate DTO and entity pairs in both orders and in parallel. Exercise mapped sorts and search fallback. | Each pair resolves its own fields. Excluded and numeric fields stay out of the text search. | Pass |
| TC-E05 | P | Try empty Combine and Ensure inputs, empty and `[Error.None]` failure arrays, null items and typed null equality. | Empty inputs throw `IndexOutOfRangeException`. Failure arrays retain identity and failure state. Both null cases throw `NullReferenceException`. | Pass |
| TC-E06 | S | Search separately for `%` and `_` using SQL LIKE. | Both match IDs `[1,2,3,4]` with existing wildcard semantics. | Pass |
| TC-E07 | W | Simulate no stable version, package 404, HTTP 503 and connection failure separately. Then expose a valid package. | Log delays and warn on transient errors. Back off with jitter. Retry only availability and run EF Release restore once after success. | Pass |

## Error Paths

| ID | Scope | Preconditions and steps | Expected result | Actual |
|---|---|---|---|---|
| TC-ERR01 | P | Call single-error failure overloads with `Error.None`, an empty code or an empty string. | Each throws `InvalidOperationException`. TC-E05 covers the array overloads. | Pass |
| TC-ERR02 | P | Deserialize plain text, `[`, `null`, an empty string, a JSON object, a whitespace-prefixed array and `[]`. | Each invalid input becomes one error with the complete original code and null values. `[]` returns no errors. | Pass |
| TC-ERR03 | U | Request `Category.Name asc` directly. | `InvalidCastException` with `Nested properties are not supported in OrderBy.` | Pass |
| TC-ERR04 | U | Apply a date range to a string and try an unsupported range contract. | Both throw `InvalidOperationException` with `Unsupported property type.` | Pass |
| TC-ERR05 | S | Request SingleAsync with zero and multiple matches and a RowGuid lookup on PlainRecord. | Each throws `InvalidOperationException`. Supported missing IDs still return null. | Pass |
| TC-ERR06 | G, S | Force unavailable Docker via `-CheckDockerFailure` and check SQL version, compatibility and collation guards. | The inner run fails with no passes. Wrong SQL settings fail the fixture. No skips or substitute providers. Restore the Docker endpoint. | Pass |
| TC-ERR07 | W | Submit missing, malformed or mismatched EF dispatch SHAs. Simulate duplicate tags, other API errors and failed publishing. | Reject invalid commits before build. Only a duplicate tag (422) at the same commit succeeds. Failed publishing blocks dispatch. | Pass |
| TC-ERR08 | P, U | Pass null services or context. Raise a sentinel exception in callbacks on each applicable path. | `ArgumentNullException` identifies `serviceCollection` or `dbContext`. Invoked callbacks propagate the original exception. Skipped callbacks never run. | Pass |
| TC-ERR09 | W | Test empty, 10.x-only and preview-only indexes, package 404 and request timeouts with a stable package already cached. Then rerun EF. | Stop within the five-minute probe budget inside the 15-minute EF job. No restore or delivery and no cache, project or prerelease fallback. Rerun EF alone with the original SHA and N. | Pass |
| TC-ERR10 | W | Return 401, 403, invalid curl configuration, malformed JSON, multiple documents, invalid versions mixed with valid ones or a corrupt package. Separately fail restore. | Require one index with an array of normalized versions. Reject the entire malformed response before selection. Do not echo response bodies. Permanent errors and failed restore stop immediately without retries or delivery. | Pass |
| TC-ERR11 | S | Force the parent set to change between split commands using the procedure below. | EF 11 propagates `DbQueryConcurrencyException` to the caller. No partial result, swallowed exception or Poyraz retry. Record the EF 10 outcome separately. | Pass |

### AC-11 approval

On 20261212 the user approved the EF Core 11 behavior in TC-ERR11 and the Phase 2 results. The user also approved the subsequent test review.

| After two SQL commands | EF Core 10.0.16 | EF Core 11.0.1 |
|---|---|---|
| No concurrent write | Parent 2 with children 21 and 22 | Parent 2 with children 21 and 22 |
| Parent 1 starts matching before the child query | Parent 2 with an empty child collection | `DbQueryConcurrencyException`, no partial result |

Poyraz propagates the exception. The caller decides whether to retry.

### TC-ERR11 split-query procedure

[ApplySpecification_SplitQueryParentsChange_PropagatesConcurrencyException](../../tests/Poyraz.EntityFramework.Integration.Tests/SpecificationTests.cs) exercises the [production evaluator](../../src/Poyraz.EntityFramework/Specifications/Evaluators/SpecificationEvaluator.cs).

1. Filter for blue parents, order by ID and include children. Enumerate with `ToArrayAsync` and check the unchanged result above.
2. Repeat in a fresh context. Once the reader tracks parent 2, intercept the second SELECT. Commit a change from red to blue for parent 1 on a separate connection before the SELECT runs.
3. Confirm that the filter now matches parents 1 and 2. Child 11 arrives first without a matching root. Require the exact EF 11 exception and two reader commands. The test uses a 30-second cancellation limit and no timing delays.

## Test Execution Summary

| Run date | Environment | Passed | Failed | Blocked | Notes |
|---|---|---|---|---|---|
| 20261129 | .NET 10 Debug and Release, historical | 151 each | 0 | 0 | Zero skips. Debug line coverage was 98.95% for Primitives and 98.93% for EF. |
| 20261212 | .NET 10 Debug comparison | 7 | 0 | 0 | Six TC-028 probes and the TC-ERR11 observation on SDK 10.0.302. |
| 20261212 | .NET 11 Debug | 152 | 0 | 0 | 66 Primitives, 42 EF unit and 44 SQL. Zero skips. |
| 20261212 | .NET 11 Release | 152 | 0 | 0 | Same 152 identities. Zero skips. Local Primitives 11.0.37. |

### Phase 2 evidence

The run used SDK 11.0.101, EF Core, Relational and SqlServer 11.0.1, SqlClient 7.1.2, Test SDK 18.13.0, MSTest 4.5.3 and Testcontainers.MsSql 4.17.0. Both configurations retained the 151 baseline tests and 19 compiler warnings. Both dependency audits found no known vulnerabilities.

| Suite | Debug | Release | Debug line coverage by library |
|---|---|---|---|
| Primitives unit | 9.34 s | 3.30 s | 188/190 (98.95%) |
| EF unit | 10.13 s | 3.83 s | Combined with SQL below |
| EF SQL integration | 110.79 s | 117.93 s | 556/562 (98.93%) across both EF suites |

- Both CI scopes passed. The runner accepted 80%, rejected nine invalid reports and failed as expected without Docker. A fixture copy rejected incorrect SQL compatibility, collation and server version values.
- All six TC-028 outcomes and command counts matched .NET 10. All 230 public API entries matched, including nullability.
- Local EF 11.0.49 and 11.0.49-preview both resolved their declared Primitives minimum of 11.0.37. Package hashes, both 11.x consumers and the 10.x control passed.
- Offline checks covered 60 metadata combinations, eight tag cases, 96 dispatch combinations and 22 NuGet scenarios. EF rejected missing, malformed and mismatched SHAs. Only stable 11.x passed the assets check. No live publication or dispatch ran.

### Reproduction

Run Debug from the solution root with PowerShell 7, Docker and the stable .NET 11 SDK.

```powershell
dotnet --version
dotnet restore Poyraz.sln -p:Configuration=Debug
dotnet build Poyraz.sln -c Debug -t:Rebuild --no-restore
pwsh -NoProfile -File ./tools/verify-net10-upgrade.ps1 -NoRestore -CheckGateFailures -CheckDockerFailure
```

For Release, open a fresh shell in the same directory. Set `$fixtureConfig` to the temporary NuGet configuration from [Shared setup](#shared-setup) and `$emptyCache` to a new package directory.

```powershell
$env:NUGET_PACKAGES = $emptyCache
dotnet restore Poyraz.sln -p:Configuration=Release --configfile $fixtureConfig --packages $emptyCache --no-http-cache
dotnet build Poyraz.sln -c Release -t:Rebuild --no-restore
dotnet test Poyraz.sln -c Release --no-build --no-restore --logger trx
```

Run the CI scopes with the original package cache in a fresh shell. Each command restores its own Debug dependencies.

```powershell
pwsh -NoProfile -File ./tools/verify-net10-upgrade.ps1 -Scope Primitives -CheckGateFailures
pwsh -NoProfile -File ./tools/verify-net10-upgrade.ps1 -Scope EntityFramework -CheckGateFailures
```

Match `TestCategory` values to the case IDs and compare TRX data rows and warnings with the baseline.

## References

- [.NET 10 reference commit 3d52b08](https://github.com/umitkayikcioglu/poyraz/tree/3d52b08061a7a7baaf672b7cd84bdb6c5c211c23)
- Approved design `DD-202612120345-poyraz-net11-yukseltmesi` (20261212)
- [Poyraz .NET 10 test contract and historical results](net10-upgrade.md)
- [EF Core 11 split-query behavior](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes#split-queries-now-throw-when-concurrent-modifications-are-detected)
- [NuGet version index and package downloads](https://learn.microsoft.com/en-us/nuget/api/package-base-address-resource)
- [.NET 11 restore and local package cache](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/11/restore-global-packages-folder-version-search)

## Revision History

| Date | Author | Changes |
|---|---|---|
| 20261212 | workflow-tester | Phase 1 mapped 12 criteria to 48 cases. |
| 20261212 | workflow-tester | Phase 2 added the TC-ERR11 SQL test and verified all 48 cases. |
| 20261212 | workflow-documenter | Recorded AC-11 acceptance, Phase 2 approval and the test review. |
| 20261212 | workflow-developer | Clarified the Debug commands and verified TC-030 with two local feeds. |
