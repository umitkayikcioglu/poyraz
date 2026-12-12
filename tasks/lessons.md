# Lessons

- Preserve workflow files, independent counters, automatic packaging, nullable settings and configuration-specific references during upgrades.
- Keep the target framework, dependency range, package version and channel suffix separate. Apply approved changes to examples and tests together.
- When upstream files change, preserve local work and pull before editing.
- Check floating versions with a clean cache. Compare the restored dependency, generated nuspec and packages installed by consumers.
- Verify the Debug and Release dependency graphs for the entire solution, including test projects.
- Compare behavior on both runtimes and record any approved difference. Keep unrelated API fixes separate.
- Keep one-off migration probes out of permanent CI tooling. Document reproducible results and current decisions.
- Check out the dispatch commit and verify HEAD before tagging or publishing. A branch can advance between attempts.
- Validate every NuGet version before filtering. Reject malformed entries even when the index also contains a valid version.
