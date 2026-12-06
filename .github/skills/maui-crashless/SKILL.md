---
name: maui-crashless
description: >-
  .NET MAUI app stability and crash prevention. Performs project stability audits,
  identifies crash risks, ANR/UI-freeze risks, reliability regressions, and release-only
  failures. Covers global exception safety nets, async correctness, lifecycle management,
  memory leaks, trimming/AOT pitfalls, observability, and resilient coding patterns.
  Use when: analyzing app stability, fixing crashes/ANRs, improving error handling,
  adding observability, auditing async patterns, hardening startup, or preventing
  release-mode failures. Do not use for: UI layout/styling, feature development
  unrelated to stability, or build environment setup.
license: MIT
---

# .NET MAUI Crashless — Stability & Crash Prevention

Build stable, resilient .NET MAUI applications. This skill provides guidance on reducing crashes and ANRs, improving observability, triaging production incidents, and preventing regressions.

## When to Use

- App crashes or ANRs in production or development
- Stability audits and reliability reviews
- Adding global exception handling and safety nets
- Fixing async correctness issues (async void, missing cancellation tokens)
- Investigating memory leaks or lifecycle issues
- Hardening startup and navigation flows
- Preparing for trimming/AOT release builds
- Setting up crash monitoring and observability
- Triaging inherited unstable codebases

## Stability Playbook (Mental Model)

1. **Detect fast** — global handlers + crash monitoring + release health dashboards
2. **Triage smart** — prioritize by affected users and severity, not raw event count
3. **Fix safely** — ship hotfixes on a stabilization branch with rapid cadence
4. **Prevent repeats** — coding standards, CI quality gates, and postmortems

## Project Stability Audit

### Operating Modes

Ask the user which mode they want:
1. **Analyze only** — identify issues, no output beyond summary
2. **Analyze + suggestions** — identify issues with fix recommendations (default)
3. **Analyze + apply safe fixes** — apply minimal, safe code changes
4. **Analyze + apply all agreed fixes** — apply all changes after confirmation

### Audit Scope

Review the codebase for:

1. **Unhandled exceptions** — Missing try/catch in async flows, weak API error handling, null-reference risks
2. **Main-thread blocking / ANR risks** — `.Result`, `.Wait()`, `Thread.Sleep()` in UI paths, expensive startup work
3. **Async correctness** — Misused `async void`, fire-and-forget without exception handling, missing cancellation tokens
4. **Platform-specific crash sources** — Permission checks, manifest/plist mismatches, UI updates off main thread, lifecycle timing
5. **Memory leaks / lifecycle issues** — Event subscriptions without unsubscribe, undisposed resources, long-lived references
6. **Navigation and binding race conditions** — Async updates after disposal, concurrent commands without busy-state guards
7. **Observability gaps** — Missing global exception hooks, missing crash monitoring, missing breadcrumbs/symbols
8. **Trimming / AOT release risks** — Reflection without preservation, missing source-generated serialization, no trim warning enforcement
9. **Testing gaps** — Missing tests for cancellation/failure/offline/navigation churn, no release-mode validation

### Prioritization

Rank findings by affected users, severity, reproducibility, and fix complexity:
- **P0**: Crash/data loss/high user impact
- **P1**: Frequent instability/high regression risk
- **P2**: Important hardening and maintainability
- **P3**: Nice-to-have improvements

### Output Format

#### 1) Executive Summary
- Current stability posture
- Top 3 risks
- Recommended first actions

#### 2) Findings Table
For each issue: Priority, File + symbol, Root cause, User impact, Suggested fix, Safe to auto-apply (Yes/No)

#### 3) Proposed Change Set
- Minimal patch plan grouped by priority
- Dependency or config changes needed
- Validation plan

#### 4) Applied Fixes (if enabled)
- What was changed and why each change is safe
- What still needs manual review

### Editing Guardrails

When applying changes:
- Keep edits minimal and focused on root cause
- Preserve existing architecture/style
- Do not refactor unrelated areas
- Add/adjust tests only near changed behavior
- Avoid introducing new dependencies unless necessary
- If uncertain, ask a precise question

### Validation Checklist

After changes:
- Build in Release where relevant
- Run targeted tests first, then broader suite
- Check for new warnings/errors in touched files
- Summarize residual risks and next steps

## Key Patterns Reference

Refer to `references/Crashless.md` for detailed guidance on:
- Common crash causes and ANR patterns
- Building global safety nets (AppDomain, TaskScheduler, platform-specific handlers)
- Production observability and monitoring setup
- Key metrics to track (crash-free rate, ANR rate, startup time)
- Diagnostic techniques and tools
- Triage methodology for inherited broken apps
- Resilient coding patterns (async, navigation, lifecycle)
- Trimming and AOT pitfalls
- Testing strategies that catch crashes before users
- Building a culture of stability

## Command Examples

- "Run Project Stability Audit in analyze-only mode."
- "Run Project Stability Audit and suggest fixes for P0/P1 only."
- "Run Project Stability Audit and apply safe fixes for async, cancellation, and null-safety issues."
- "Run Project Stability Audit and produce a hotfix plan for this sprint."
- "What global exception handlers should I add to my MAUI app?"
- "Check my app for ANR risks."
- "Help me add crash monitoring to this project."

