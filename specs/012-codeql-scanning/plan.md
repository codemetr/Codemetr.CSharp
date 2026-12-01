# CodeQL implementation plan

Both tool repositories are public. GitHub's default CodeQL setup is currently
unconfigured, and the analysis API shows no prior scans. Use a checked-in
workflow in each repository so the triggers and permissions receive review
through the normal CI process.

Use the official CodeQL Action and its standard query suite. Run C# in `none`
build mode and GitHub Actions analysis in a separate matrix job. Publish each
result under its own language category. Preserve CodeQL output in GitHub's
Security tab alongside the existing CI and Codacy reports.

Lint both workflow files. Submit independent pull requests, wait for their
current-head CI and security scans, and verify that the merged `main` commits
produce both analysis records. Inspect any new alerts surfaced by the scans.
