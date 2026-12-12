# Poyraz

Poyraz provides two .NET libraries. Use Primitives to return validation results and EntityFramework to query and save data through EF Core.

## Packages

| Package | Guide | NuGet |
|---|---|---|
| `Poyraz.Helpers.Primitives` | [Results, errors and pagination](src/Poyraz.Helpers.Primitives/README.md) | [![Primitives version](https://img.shields.io/nuget/v/Poyraz.Helpers.Primitives.svg?logo=nuget)](https://www.nuget.org/packages/Poyraz.Helpers.Primitives) ![Primitives downloads](https://img.shields.io/nuget/dt/Poyraz.Helpers.Primitives.svg?logo=nuget&color=yellow) |
| `Poyraz.EntityFramework` | [Repositories, specifications and transactions](src/Poyraz.EntityFramework/README.md) | [![EntityFramework version](https://img.shields.io/nuget/v/Poyraz.EntityFramework.svg?logo=nuget)](https://www.nuget.org/packages/Poyraz.EntityFramework) ![EntityFramework downloads](https://img.shields.io/nuget/dt/Poyraz.EntityFramework.svg?logo=nuget&color=yellow) |

Match the package major version to your target framework. Use 11.x for `net11.0`, 10.x for `net10.0` and 8.x for `net8.0`. Choose one of these commands when 11.x is available on your feed.

```sh
# Result types only
dotnet add package Poyraz.Helpers.Primitives --version "11.*"

# EF Core integration, including Result types
dotnet add package Poyraz.EntityFramework --version "11.*"
```

Before upgrading to EF Core 11, review the [provider requirements and split-query behavior](src/Poyraz.EntityFramework/README.md#upgrading-to-11x).

## Build and test

From the repository root, use the .NET 11 SDK and PowerShell 7. The full suite needs Docker for SQL Server 2022 at compatibility level 160.

```pwsh
dotnet restore Poyraz.sln -p:Configuration=Debug
dotnet build Poyraz.sln -c Debug --no-restore
pwsh -NoProfile -File ./tools/verify-net10-upgrade.ps1 -NoRestore -CheckGateFailures
```

Use `-Scope Primitives` for the Docker-free Primitives suite. The runner writes TRX and Cobertura reports to `artifacts/test-results` and requires 80% line coverage per library.

## Release builds

Debug references the local Primitives project. Release requires a stable Primitives `11.*` package, including for preview builds. For local validation, pack Primitives into a temporary feed first and [restore Release separately](docs/test-cases/net11-upgrade.md#reproduction).

Each workflow uses its own `11.0.${GITHUB_RUN_NUMBER}`. Publish stable Primitives first. EntityFramework waits up to five minutes for the package on NuGet.org. If the wait expires, confirm the download works and rerun only EntityFramework for the same commit.

[.NET 11 test results](docs/test-cases/net11-upgrade.md#test-execution-summary) · [.NET 10 baseline](docs/test-cases/net10-upgrade.md) · [Changelog](CHANGELOG.md)

## Contributing

See the [contribution guide](.github/CONTRIBUTING.md) for issues and pull requests.

## License

[MIT](LICENSE)
