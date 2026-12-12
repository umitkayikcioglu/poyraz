# Lessons

- Preserve existing repository conventions during a framework upgrade: workflow identities, automatic packaging, configuration-specific references, nullable settings and floating versions change only when explicitly requested.
- Apply the latest user correction to implementation, examples and test contracts together. Here that means Release Primitives `10.*` and unchanged independent workflow counters; do not retain obsolete offset or first-patch rules.
- Distinguish framework version, dependency constraint, package version, run counter and channel suffix. Use an exact example when clarifying which component changes.
- When upstream files changed, preserve local work and pull before editing. Never overwrite updated YAML with an older restored copy.
- Verify floating restore and generated nuspec metadata separately using actual packages, an empty cache and the intended build configuration. A successful restore from a populated cache can hide NU1603.
- Characterize existing behavior on both runtime baselines before calling a migration difference a defect. Keep unrelated API repairs separate.
- Keep living Markdown focused on current decisions and reproducible evidence; avoid stacking historical correction notes or claiming a pending review passed.
- Keep permanent automation proportional to ongoing needs. One-off migration probes do not need to become maintained repository tools; retain the CI runner and concise results.
- Adding tests to a solution requires checking the full Debug and Release graphs. Test references must respect the production project's configuration-dependent dependency selection.
- Preserve working examples during upgrades. Limit README edits to compatibility notes and verified corrections.
- Keep existing checkout, tagging and dispatch behavior during SDK upgrades. Use NuGet restore directly unless a separate availability check is requested.
- Preserve configured NuGet sources during upgrades. Verify floating versions with a newer package on a second feed.
