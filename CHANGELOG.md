# Changelog

## Unreleased — .NET 10

- Target .NET 10 in both libraries and update Entity Framework Core references from `8.*` to `10.*`.
- Retain automatic packaging, Debug project / Release package references, both workflows and their independent run counters. Release Primitives uses `10.*`; CI selects the .NET 10 SDK line.
- Add 151 passing MSTest cases, including real SQL Server 2022 integration tests, and enforce per-library coverage in the existing workflows.
- Preserve public C# implementation and verified .NET 8 behavior; correct README examples and simplify the migration test contract.
