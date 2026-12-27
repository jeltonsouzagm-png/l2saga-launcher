# Code signing policy

**Current status** — unsigned review candidate. No certificate has been granted and no production signing workflow is authorized. No file from this repository should be presented as signed by the Foundation at this stage.

## People and responsibilities

- **Author and committer** — [@jeltonsouzagm-png](https://github.com/jeltonsouzagm-png) maintains the launcher, updater, installer, and build workflows.
- **Reviewer** — [@jeltonsouzagm-png](https://github.com/jeltonsouzagm-png) reviews changes proposed by external contributors before merging.
- **Release approver** — [@jeltonsouzagm-png](https://github.com/jeltonsouzagm-png) will review each signing request manually against the source revision, build logs, files and version before approving it. No production signing is active.

This is a single-maintainer project. MFA is required for all project access on GitHub and SignPath. Repository protections and the production environment must be reviewed before enabling signing.

## Signing provider

We are seeking enrollment in the [SignPath Foundation](https://signpath.org/) program. Current [test packages](https://github.com/jeltonsouzagm-png/l2saga-launcher/releases/tag/v1.6.1-preview.1) are unsigned. Only after approval and successful signing will the following attribution apply to signed releases:

> Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

See our [privacy policy](PRIVACY.md) for details about network activity, file access and local data.

## Scope

The default request covers exactly `SagaLauncher.exe` and `Saga.Updater.dll`. Third-party libraries keep their upstream licensing and signatures. The external game client, game DLLs, anti-cheat, server tools, unsigned review builds, and arbitrary files from contributors are outside the request.

The optional Inno Setup workflow requires explicit confirmation of its eligibility by the Foundation. Its generated uninstaller and installer each require a separate approval. Keep it disabled unless the terms for those files, including embedded components and the Inno runtime, have been reviewed.

## Enrollment and controls

1. Review the license and all distribution rights. Publish the reviewed OSS version with build instructions, privacy information, a working release and accurate unsigned status. Maintain verifiable evidence of use. Apply via [SignPath Foundation](https://signpath.org/apply). Ask about the external game download and installer scope explicitly.
2. After acceptance, connect only the reviewed GitHub repository using the [official GitHub integration](https://docs.signpath.io/trusted-build-systems/github). Authorize GitHub-hosted runs on the protected main branch and the signing workflow only. Require a manual approval on every request in the signing policy.
3. Have the project administrator validate and import [launcher.xml](../signpath/launcher.xml) under slug `launcher`. The optional slugs `uninstaller` and `setup` use [uninstaller.xml](../signpath/uninstaller.xml) and [setup.xml](../signpath/setup.xml). Each XML is a draft until validated by the service. Preserve the required product and version checks.
4. In the protected GitHub environment `signpath`, restrict deployments to the reviewed main branch and require approval. Configure `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG` and `SIGNPATH_POLICY_SLUG` as variables. Store `SIGNPATH_API_TOKEN` only as an environment secret with submitter rights. Never store credentials or certificate material in source. Keep human approver access separate.
5. Only after these controls are active, set repository variable `SIGNPATH_ENABLED` to `true`. Leave `SIGNPATH_INNO_APPROVED` unset until installer scope is confirmed. Both switches are evaluated before the job starts. Workflow dispatch requires the full reviewed commit SHA at the tip of main.

## Release checks

The unsigned workflow builds and tests without signing credentials. The [manual workflow](../.github/workflows/sign.yml) rebuilds from the chosen revision. Review each request against the repo, exact commit, build logs, trigger, file list and version in `Directory.Build.props`. Never approve an unexpected request. The approval timeout is 30 minutes per request.

The first approval signs the two project binaries. The portable archive is assembled with an explicit list of files. With optional installer approval enabled, the Inno compiler first creates a precompiled uninstaller using [SignedUninstaller](https://jrsoftware.org/inno-setup/documentation/topic_setup_signeduninstaller.htm). The next request signs that stub. The same compiler repacks the verified result with the signed launcher and the third request covers the final installer.

The verifier requires the expected product name, company, version and a valid, timestamped Authenticode signature from SignPath Foundation on each requested output. Confirm the actual certificate identity and timestamp policy with the provider before enabling signing. The workflow collects packages for inspection and has no release publishing step. Before distributing, check extracted files, Authenticode, hashes, install and uninstall behavior on a disposable Windows test machine. Publish the exact reviewed files with their SHA-256 checksums and source commit. Never repackage a signed executable.

A signed launcher provides no security guarantee for a separately downloaded client. Report unexpected requests, revoked certificates, changed feeds or suspicious files to the project owner immediately. Disable signing and pause distribution pending investigation.
