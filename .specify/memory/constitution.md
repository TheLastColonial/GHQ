# GHQ Constitution

GHQ (General Headquarters) is a kriegspiel-styled online game.

## Core Principles

### I. Hidden Information Integrity

- The server MUST be the sole authority on game state and rule adjudication.
- A client MUST receive only the information its player is entitled to know. Hidden state MUST NOT
  be sent to a client and merely concealed by the interface.
- Every channel that carries game data, including messages, errors, logs visible to players and
  replays of games in progress, MUST obey the same visibility rules.
- Every feature that exposes game state MUST include tests proving what each player cannot see.

Rationale: kriegspiel is defined by incomplete information. A single leak makes the game void.

### II. Behaviour-Driven and Test-First (NON-NEGOTIABLE)

- Each feature's behaviour MUST be described as Given/When/Then scenarios, in domain language,
  before implementation starts.
- Those scenarios MUST be automated as executable tests that verify the feature's behaviour.
- Production code MUST be written only in response to a failing test.
- Work MUST follow red, green, refactor. Refactoring is assessed after every green and performed
  only when it adds value.
- Tests MUST verify behaviour through public interfaces, not implementation details.
- Test data MUST come from factory functions that use the real types and schemas.

Rationale: scenarios confirm the right thing is built; test-first confirms it is built correctly.

### III. Deterministic Rules Engine

- Game rules MUST be pure logic, independent of networking, storage and user interface.
- The same initial state and the same ordered inputs MUST produce the same result. Time and
  randomness MUST be passed in as inputs.
- A completed game MUST be reproducible from its recorded initial state and inputs.

Rationale: determinism makes adjudication testable, disputes checkable and replays possible.

### IV. Typed Boundaries and Immutable Data

- Static type checking MUST run in its strictest mode. Untyped escape hatches and unjustified type
  assertions MUST NOT be used.
- All data crossing a trust boundary MUST be validated against a schema before use.
- Domain data MUST be immutable. State changes MUST produce new values.

Rationale: every player input is untrusted, and immutable state keeps game history reliable.

### V. Small Increments and Simplicity

- Each change MUST be small and leave the codebase working.
- Features, abstractions and dependencies MUST serve a current, specified need.
- Code SHOULD explain itself through names and structure; comments SHOULD be reserved for what
  the code cannot express.

Rationale: small, plain changes are easier to review and reverse.

### VI. Feature Branches and Pull Requests

- Every change MUST be made on a feature branch.
- Changes MUST reach `main` only by merging a pull request. Direct pushes to `main` MUST NOT be
  made.
- A pull request MUST NOT be merged until all tests and static type checks pass in GitHub Actions.
- An approving review is not required, because the project has a single developer.
- `main` MUST be protected in GitHub so that these rules are enforced, not only agreed.

Rationale: `main` stays releasable, and every change is verified before it arrives.

### VII. Living Documentation

- Flows, code structure, states and any other diagrams MUST be written in PlantUML (`.puml`).
- Diagrams of the system MUST be kept under `docs/architecture/`, in a folder for each type, such
  as `c4/`, `sequence/`, `state/` or `class/`.
- Domain rules and context MUST be written in Markdown under `docs/domain/`. Diagrams that explain
  the domain MUST be kept there with them.
- A change to documented behaviour or structure MUST update the documentation in the same pull
  request.
- Domain terms used in code, tests and specifications MUST match those in `docs/domain/`.

Rationale: text-based documentation is versioned and reviewed with the code it describes.

## Technology and Architecture Constraints

- Web app: React with TypeScript.
- Server: .NET.
- Database: Azure SQL Database, using its free allowance. It MUST be configured to pause, not
  bill, when the monthly allowance is used up.
- Hosting: Azure.
- CI/CD: GitHub Actions. Builds, tests and deployments MUST run through it.
- Cost: the project SHOULD cost nothing to run. It MUST NOT depend on introductory offers, trial
  credits or time-limited free allowances. Any paid resource MUST be justified and approved by the
  maintainer before it is created.
- Secrets MUST NOT be committed. Configuration that differs between environments MUST be supplied
  by the environment.

## Development Workflow and Quality Gates

- Significant features MUST have a specification and an implementation plan before code.
- Every commit MUST have the maintainer's approval.
- Reviews MUST check compliance with these principles, Principle I first for any change that
  touches game state.
- Significant architectural decisions SHOULD be recorded as ADRs under `docs/`.

## Governance

- This constitution takes precedence over other project practices.
- Amendments MUST be made by changing this file, stating the reason, and obtaining the
  maintainer's approval. An amendment that invalidates existing work MUST include a migration plan.
- Versioning is semantic: MAJOR for removing or redefining a principle, MINOR for adding a
  principle or section or materially expanding guidance, PATCH for clarifications.
- Every implementation plan and review MUST check compliance. Any exception MUST be justified in
  writing in the plan.

**Version**: 1.2.0 | **Ratified**: 2026-12-14 | **Last Amended**: 2026-12-14
