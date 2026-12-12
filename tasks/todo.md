# Poyraz .NET 11 upgrade

## Work completed

- [x] Retarget both libraries and the three test projects to `net11.0`. Keep floating versions, automatic packaging and the Debug project and Release package references.
- [x] Keep both CI workflows and their independent counters. Verify the dispatch SHA and require a valid NuGet index and downloadable stable Primitives 11.x package before EF Release restore.
- [x] Add TC-ERR11 to the SQL suite and compare EF 10 and 11. Check both configurations, CI scopes, package consumers and public APIs.
- [x] Record the AC-11 decision and both review approvals.
- [x] Simplify the upgrade documentation and verify examples, links and test mappings.

## Review and results

| Review on 20261212 | Outcome |
|---|---|
| Implementation review | PASS. The user approved the SHA and NuGet fixes. |
| [AC-11](../docs/test-cases/net11-upgrade.md#ac-11-approval) and Phase 2 | The user approved the EF 11 split-query exception and Phase 2 results. |
| Test review | PASS. The user approved the verdict. |
| Documentation | Both package guides compiled against the local 11.x packages. Local links and all 12 acceptance criteria were verified. |

All 48 scenarios passed. Debug and Release each passed 152 tests with zero skips. See the [test contract](../docs/test-cases/net11-upgrade.md) for coverage, compatibility and CI evidence. No packages were published.

## .NET 10 review cleanup (historical)

### Review results — 20261129

**Reviewer: PASS.** No remaining Blocker, Major or Minor finding.

- Both configurations passed 151 tests (66 Primitives unit, 42 EF unit, 43 SQL integration), with zero failures/skips.
- Independent review confirmed the test-project split. [Historical test results](../docs/test-cases/net10-upgrade.md)
