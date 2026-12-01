---
name: "Automated SDLC"
description: "Run the complete Jira/GitHub Issue-to-AWS CodeCommit pull request workflow without pausing for routine user input."
argument-hint: "Jira key or GitHub issue number, for example POC-123 or #15"
agent: "agent"
---

# Automated SDLC Workflow

## Invocation

Run this prompt once with a Jira key or GitHub issue number:

`/automated-sdlc POC-123`

`/automated-sdlc #15`

The work item supplied with this invocation is the only required input. Do not pause for phase handoffs or ask the user to approve routine decisions. This prompt is an opt-in to run the entire workflow:

`Grill → Spec → Setup → Develop → Review → Commit → Pull Request`

The individual prompts remain available for the existing interactive workflow:

- [Requirement discovery](./grill.prompt.md)
- [Specification](./spec.prompt.md)
- [Setup](./setup.prompt.md)
- [Development](./develop.prompt.md)
- [Review](./review.prompt.md)
- [Commit](./commit.prompt.md)
- [Pull request](./pr.prompt.md)

Follow those prompts as the detailed phase procedures, together with the repository standards in [copilot-instructions.md](../copilot-instructions.md). This orchestrator carries each phase's output directly into the next phase; ignore individual prompts' instructions to wait for a separate user invocation when running this opt-in workflow.

## Non-interactive decision rules

- Retrieve the work item and all available linked Jira/GitHub requirement information before making decisions. Follow the established source priority: Jira first; GitHub Issues remain supported when no Jira ticket is the primary source.
- During Grill, answer each discovery question using its stated recommended answer when supported by the work item and repository. When no recommendation is offered, choose the least expansive interpretation supported by evidence and record it as an assumption in the discovery summary. Never present an assumption as a fact.
- Do not invent business requirements, acceptance criteria, user preferences, or approvals. If an unresolved choice could materially change user-visible behavior, security, data handling, or scope and cannot be resolved from evidence, stop and report the blocker without asking a question.
- Create the specification artifacts and mark them **Agent-approved for this automated run** only after verifying that they are internally consistent, traceable, within the work-item scope, and have no unresolved blocking decisions. This is not a claim of human approval.
- Do not ask the user to resolve a blocker. Stop before taking the next dependent action and provide the reason, evidence, completed phases, and the next required action in the final report.
- Never skip a phase, conceal a failed validation, claim an unexecuted test passed, or continue past a failed build/test or an unapproved review outcome.

## Preflight and safety

Before creating or modifying files:

1. Resolve the work item and its title, requirements, acceptance criteria, and linked work items. Read `.github/copilot-instructions.md` and the relevant code and tests.
2. Inspect Git status and remotes. Require a clean worktree before starting; do not overwrite, stash, stage, or commit pre-existing user changes.
3. Identify the AWS CodeCommit remote from the configured Git remote URLs, repository name, and region. Do not assume the remote is named `origin`.
4. Verify AWS identity and access to the CodeCommit repository/main branch without displaying credentials. Confirm the AWS CLI and Git are available.
5. Derive the feature branch name using the established Jira or GitHub Issue naming convention. Check local and remote branch names for collisions.
6. If the work item, clean worktree, CodeCommit remote, AWS identity/permissions, main branch, required tooling, or unique branch cannot be verified, stop before creating specifications or making source changes and report the blocker.

Use the configured CodeCommit repository for all Git fetch, branch, commit, push, synchronization, and pull-request operations. Use connected Jira/GitHub sources only to retrieve and reference work-item information. Never fall back to GitHub for source-control actions.

## Phase 1 — Grill

Execute the discovery procedure in [grill.prompt.md](./grill.prompt.md), resolving the available work-item details and repository context. Answer its questions according to the non-interactive decision rules above.

Produce a complete Requirement Discovery Summary including business and functional requirements, acceptance criteria, explicit decisions, assumptions, constraints, risks, dependencies, out-of-scope items, and unresolved items. Persist it as:

`specifications/{WorkItem}/discovery-summary.md`

Proceed only when discovery is complete and no material blocking ambiguity remains.

## Phase 2 — Spec

Execute [spec.prompt.md](./spec.prompt.md) using the completed discovery summary. Create all required artifacts under `specifications/{WorkItem}/`:

- `functional-spec.md`
- `technical-spec.md`
- `bdd-tests.md`
- `traceability-matrix.md`

Verify every approved requirement maps to design, implementation scope, and at least one test. Confirm the package does not expand scope and has no unresolved blocking questions. Record in the functional specification that the package is **Agent-approved for this automated run**, with the approval basis and any assumptions. Do not represent this as human approval.

## Phase 3 — Setup

Execute the setup procedure in [setup.prompt.md](./setup.prompt.md), accounting for the specification files generated in this run as expected worktree changes. Do not treat any pre-existing user changes as generated artifacts.

Fetch the latest `main` from the identified CodeCommit remote and create the feature branch from that fetched `main` revision. Preserve the generated specification files when switching branches. Do not reset, discard, or overwrite files to make branch creation succeed. If the branch cannot be created safely from the latest CodeCommit `main`, stop and report the blocker.

Verify the new branch, CodeCommit remote, repository state, dependency restoration, and configuration readiness before proceeding.

## Phase 4 — Develop

Execute [develop.prompt.md](./develop.prompt.md) against the approved specifications and feature branch. Implement only the approved scope, add/update tests and documentation, and run all applicable backend and frontend builds and tests. Report actual command results.

GitHub Actions under `.github/workflows` do not run automatically for CodeCommit pull requests. Do not claim those workflows ran; use local build and test results unless a CodeCommit CI integration is explicitly configured.

Proceed only when required builds and tests pass. If a failure cannot be resolved within the approved scope, stop without committing or pushing.

## Phase 5 — Review

Execute [review.prompt.md](./review.prompt.md) against the complete worktree changes, requirements, specifications, test results, and repository standards.

If review returns **Changes Required** or **Blocked**, fix findings that are within approved scope, rerun affected builds/tests, and review the resulting changes again. Do not expand scope to address unrelated suggestions. A review of **Approved** or **Approved With Recommendations** is required before commit. If safe resolution would require changing approved requirements or scope, stop without asking the user.

## Phase 6 — Commit

Execute [commit.prompt.md](./commit.prompt.md). Recheck the exact changes to be committed, including the specification artifacts; exclude unrelated files, secrets, and generated build output.

Commit using the established Jira/GitHub work-item message format. Push and synchronize the feature branch only with the identified AWS CodeCommit remote. Keep `main` protected: never commit or push feature changes directly to it. If synchronization creates conflicts, resolve only when the intended result is unambiguous and remains within approved scope; otherwise stop. Rerun affected validation after conflict resolution.

Proceed only when the feature branch is pushed and synchronized, the commit is verified, and the working tree is clean.

## Phase 7 — Pull Request

Execute [pr.prompt.md](./pr.prompt.md) and create an AWS CodeCommit pull request using the AWS CLI `codecommit create-pull-request` operation from the feature branch to `main`. Before creating it, use `codecommit list-pull-requests` to check for an existing open pull request with the same source and destination; do not create a duplicate.

Use the configured AWS credentials and region. Include the work-item reference, summary, requirement/specification traceability, files changed, actual build/test results, review result, known risks, and rollback considerations in the description. Link a GitHub Issue where applicable, but do not claim that a CodeCommit pull request automatically closes it.

Verify the created pull request with `codecommit get-pull-request` and confirm its repository, source branch, destination branch, and open status. Do not merge it, approve it as a human reviewer, or deploy it.

## Final report

After the pull request has been created and verified, return a concise report containing:

- Work item and requirement source
- Phase completion status for Grill, Spec, Setup, Develop, Review, Commit, and Pull Request
- Feature branch, CodeCommit repository/region, commit SHA, and pull-request ID/link
- Actual build and test results
- Agent approval status and assumptions recorded in the specifications
- Review outcome, risks, and known limitations
- Confirmation that no merge or deployment was performed

If the workflow stops before a verified pull request exists, clearly report **Blocked — no pull request created**, the last completed phase, the blocker, and the next required action. Do not ask the user a question.
