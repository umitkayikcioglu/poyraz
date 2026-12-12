# Changelog

## Unreleased — .NET 11

- Both libraries and all three test projects target `net11.0`. EntityFramework uses EF Core `11.*`.
- Split queries can now throw `DbQueryConcurrencyException` when concurrent changes leave related rows without a matching parent. See the [upgrade notes](src/Poyraz.EntityFramework/README.md#upgrading-to-11x).
- Both workflows use the .NET 11 SDK and retain independent counters. EntityFramework verifies the dispatch commit and checks for a stable Primitives 11.x download before Release restore.

## .NET 10

- Target .NET 10 in both libraries and update Entity Framework Core references from `8.*` to `10.*`.
- Retain automatic packaging, Debug project / Release package references, both workflows and their independent run counters. Release Primitives uses `10.*`; CI selects the .NET 10 SDK line.
- Add 151 passing MSTest cases, including real SQL Server 2022 integration tests, and enforce per-library coverage in the existing workflows.
- Preserve public C# implementation and verified .NET 8 behavior; correct README examples and simplify the migration test contract.
