# Releasing

Versions follow [Semantic Versioning](https://semver.org/). The Logi package
format only allows `major.minor[.build]` with plain numbers, so releases use
`X.Y.Z` without pre-release suffixes (docs/LESSONS.md).

1. Set the version in **both** places:
   * `Directory.Build.props`: `<VersionPrefix>X.Y.Z</VersionPrefix>`
   * `claude-plugin/.claude-plugin/plugin.json`: `"version": "X.Y.Z"`
2. In `CHANGELOG.md`, rename `## [Unreleased]` to `## [X.Y.Z] - YYYY-MM-DD`
   and add a new empty `## [Unreleased]` above it.
3. Run the checks locally: `bash tests/hook/run.sh` and `dotnet test`.
4. Commit, tag `vX.Y.Z` and push the tag.

The `Release` workflow then checks that tag, versions and changelog agree, runs
all tests, and publishes a GitHub release with:

* `SessionPulse_X_Y_Z.lplug4`: the keypad plugin (double-click to install),
  packed and verified with `logiplugintool`.
* `sessionpulse-claude-plugin-X.Y.Z.zip`: the Claude plugin.

Before a public release, check that there is no personal data, host names or
session ids in the repository or its history.

## Marketplace (optional)

Requirements: [Marketplace Approval Guidelines](https://logitech.github.io/actions-sdk-docs/marketplace-approval-guidelines/)
and [Distributing the plugin](https://logitech.github.io/actions-sdk-docs/csharp/plugin-development/distributing-the-plugin/).

1. Test the release `.lplug4` on a device (Windows and macOS).
2. Accept the Marketplace Developer Agreement and submit the `.lplug4` from
   the GitHub release at https://marketplace.logitech.com/contribute.
3. Documents: the developer EULA is [EULA.md](../EULA.md); SessionPulse
   collects no personal data ([privacy.md](privacy.md)), so no privacy policy
   is required. All links on the product page must be reachable.
4. No answer within 10 working days: write to marketplace@logitech.com.
