# Poyraz .NET 11 upgrade

## Review and results — 20261212

- [x] Upgrade both libraries and all three test projects. The implementation review passed after the dispatch SHA and NuGet index fixes.
- [x] Verify [48 scenarios](../docs/test-cases/net11-upgrade.md). Debug and Release each passed 152 tests with zero skips.
- [x] Record user approval of [AC-11](../docs/test-cases/net11-upgrade.md#ac-11-approval), Phase 2 and the test review.

## PR #7 follow-up

- [x] Preserve the original README examples and .NET 10 history. Correct the provider, grouping and CI instructions.
- [x] Separate the package availability check from EF Release restore and restrict restore to NuGet.org.
- [x] Verify source selection with two feeds and rerun the affected checks.

All 152 Debug tests passed. EF Release selected 11.0.37 from the allowed local feed, ignored 11.0.38 on the second feed and failed with NU1101 when the allowed feed lacked Primitives.

# Poyraz .NET 10 — Review cleanup

Scope: remove the two one-off verification scripts and their documentation commands; simplify test configuration while preserving useful coverage. Existing YAMLs, counters, production project references and automatic packaging remain unchanged.

- [x] Read the Reviewer workflow, applicable instructions and previous findings.
- [x] Remove the two one-off scripts; keep the CI test runner.
- [x] Resolve the EF test projects' duplicate Primitives reference in Release.
- [x] Remove stale Markdown commands, local-only evidence links and unsupported coverage claims.
- [x] Verify the full solution in Release and the retained CI test/coverage gates in Debug.
- [x] Complete an independent review and record the outcome.

Three test projects remain justified: independent Primitives tests, Docker-free EF unit tests and SQL Server integration tests. No production behavior changes or new test dependencies are planned.

## Review results — 20261129

**Reviewer: PASS.** No remaining Blocker, Major or Minor finding.

- Full-solution Debug and Release restore/build passed; existing 19 warnings, no NU1603 or assembly conflicts. Release used a local stable Primitives fixture feed.
- Both configurations passed 151 tests (66 Primitives unit, 42 EF unit, 43 SQL integration), with zero failures/skips.
- The retained CI runner measured 98.95% Primitives and 98.93% EF coverage and rejected nine invalid report fixtures.
- The 43 test-case IDs, local documentation links, project XML and script syntax validated. Removed script commands and local artifact links are absent.
- Hash comparison confirmed both YAMLs and all production source/project files unchanged during cleanup. Existing counters, automatic packaging and configuration-specific references are preserved.
- Independent review confirmed the test-project split; its Markdown table-formatting note was corrected. Live publication was not exercised.
