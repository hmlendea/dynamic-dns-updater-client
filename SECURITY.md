# Security Policy

This document describes the security policy for Dynamic DNS Updater Client, including supported versions, vulnerability reporting, and disclosure practices.

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Safe Harbour](#safe-harbour)
- [Recognition](#recognition)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | GitHub Releases | ✅ |
| Latest version | Source build from master branch | ✅ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/dynamic-dns-updater-client/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The original maintainers are not responsible for changes, modifications, or security issues introduced by downstream forks.

The subsequent report categories are in scope for this repository:
- Vulnerabilities in the CLI application code
- Vulnerabilities in configuration handling (appsettings.json, CLI arguments)
- Vulnerabilities in API communication (authentication, request/response handling)
- Vulnerabilities in public IP detection logic
- Vulnerabilities in logging that may expose sensitive data

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Issues in downstream forks or modified distributions
- Issues in the Dynamic DNS Updater API server (separate project)
- Issues in third-party dependencies (NuGet packages) — report to respective maintainers
- Issues in the .NET runtime or SDK
- Denial-of-service attacks requiring excessive resources beyond normal operation

## Automated Scanning

The [Security Scan workflow](./.github/workflows/security.yml) runs on pushes and pull requests targeting `master`, and weekly. It checks vulnerable NuGet packages and runs CodeQL analysis for C# with .NET `10.x`.

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🧾 Safe Harbour

If your research is conducted in good faith, confined to authorised scope, and disclosed responsibly, the maintainers will not pursue action for policy-compliant activity.

## 🙏 Recognition

We appreciate responsible disclosure. Reporters who desire public attribution may be acknowledged in release notes, advisories, or a dedicated acknowledgements section.