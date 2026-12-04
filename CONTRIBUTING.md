# Contributing to kraineArcade

Thanks for contributing to **kraineArcade**, a Unity-based Android/iOS minigames app. This document describes the development rules and workflow that humans and automation/agents should follow so changes stay consistent, reviewable, and safe.

## Repository layout

- **`Assets/Core/`** — everything games share: the shell, UI, scores, catalog, home screen, the two scenes and fonts.
- **`Assets/Games/<GameName>/`** — one self-contained game: `Runtime/`, `Tests/`, optional `Resources/` and a `README.md`.
- **`docs/`** — project documentation (for example, [running a desktop simulation on Ubuntu 22.04](docs/RUNNING_ON_UBUNTU.md)).
- **`automation/`** — repo automation scripts (issue polling/agent workflow). Changes here can affect issue/project automation; keep them minimal and well-tested.

## Adding a game

A new game is one new folder; it needs no change to `Core`, no scene and no build setting.

1. `Runtime/Karcade.<Name>.asmdef`, referencing only `Karcade.Core` (and Unity assemblies), with `"autoReferenced": false`.
2. A controller deriving from `GameShell`, which provides pause, the back button and best scores.
3. An entry class that calls `GameCatalog.Register` from a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` method (see `Assets/Games/Snake/Runtime/SnakeEntry.cs`). The `Id` is permanent: saved scores are keyed by it.
4. `Tests/EditMode/` and, for screen flows, `Tests/PlayMode/`, each with its own asmdef (copy Snake's).
5. A `README.md` describing scope, behavior and follow-ups.

If a smaller score is better, set `LowerScoreIsBetter` on both the `GameInfo` and the controller. Prefix `PlayerPrefs` keys with the game's `Id`. Put art under the game's own `Resources/<Name>/` folder, because `Resources` paths are shared across the whole app. Games must not depend on each other. Tests check the folder layout and references, and open every registered game from its home-screen card.

## Development guidelines

### General
- **Follow existing conventions** in the area you change (naming, file organization, patterns, and API style). Match surrounding code rather than introducing a new style.
- **Keep changes focused.** Address the issue or task at hand; avoid unrelated refactors or formatting-only churn.
- **Preserve user/agent work.** Treat unfamiliar files or changes carefully—investigate before deleting or overwriting.
- **No secrets.** Do not commit credentials, tokens, private keys, or environment-specific secrets. Use environment variables or secure local configuration as appropriate.
- **Visual style:** soft pastels on a cream background with rounded corners, for a light and airy feel.
  - Shared colors, radii and type sizes live in `Assets/Core/Runtime/ArcadeTheme.cs`; a game's own colors go in its palette class (see `TetrisPalette`). Use dark text on light surfaces.
  - Build screens from the shared pieces: `UiFactory` (screens, buttons, cards, stat tiles), `ArcadeModal` (pause and results) and `GameShell` (pause, back button, best score).
  - Respect `ArcadeFeedback.ReduceMotion` for movement effects.
  - To add a game to the home screen, add a `GameInfo` entry in `GameCatalog`.
  - Games are meant to be approachable for children: large controls, kind wording, and no ads, tracking or network use.
  - Do not ship another company's game names or look.
- **Unity/C# practices:**
  - Write clear, maintainable C# code compatible with the project’s Unity/editor setup.
  - Prefer small, testable core logic classes (plain C# where possible) alongside Unity `MonoBehaviour` integration code.
  - Add brief comments/XML docs only where they clarify non-obvious behavior; avoid noise.
  - Be mindful of mobile constraints (performance, allocations in hot paths, input/orientation differences) when changing runtime behavior.

### Code generation (for agents and contributors)
- **Understand the issue first.** Read the issue, related PRs/docs, and nearby code before implementing.
- **Prefer minimal, correct implementations** over broad rewrites.
- **Update documentation** when behavior, setup, or developer workflows change.
- **If requirements are unclear or a safe decision cannot be made, ask for clarification** (for example, via an issue comment) rather than guessing on product or architecture decisions.

## Testing and validation

Run the most relevant checks for your change before opening a PR.

- **Unit/core logic tests:** Add or update NUnit tests in the game's (or Core's) `Tests/EditMode/` when changing testable logic. Existing tests use `[TestFixture]`/`[Test]` patterns; follow the same style.
- **Unity validation:** For Unity-scene, prefab, asset, or runtime integration changes, validate in the **Unity Editor** (Play Mode) and, when UI/layout is affected, use the **Device Simulator** as described in [docs/RUNNING_ON_UBUNTU.md](docs/RUNNING_ON_UBUNTU.md).
- **Automation changes:** If you modify `automation/`, sanity-check script behavior locally when feasible (for example, `python3 -m py_compile automation/poll_issues.py`) and describe what was verified.
- **CI:** `.github/workflows/test.yml` runs the EditMode and PlayMode tests on every PR and on `main`. It needs the repository secrets `UNITY_LICENSE` (contents of your `Unity_lic.ulf`), `UNITY_EMAIL` and `UNITY_PASSWORD` ([GameCI activation guide](https://game.ci/docs/github/activation)). PRs from forks are skipped because they cannot use secrets; a maintainer must test those. CI does not cover devices or visuals, so include exact commands/results for manual checks in the PR description.
- **Releases:** see [docs/RELEASING_ANDROID.md](docs/RELEASING_ANDROID.md).

## Branching and commits

- **Branch naming:** Use a descriptive feature branch, typically `feat/issue-<number>-<short-slug>` (for example, `feat/issue-11-contributing-guidelines`). Use `fix/...` or `docs/...` when appropriate.
- **Commit messages:** Write clear, focused commit messages. Reference the issue number when applicable (for example, `docs: add contributing guidelines (#11)` or include `#11` in the message body).
- **Scope:** Prefer small commits that tell a coherent story; avoid mixing unrelated changes.

## Pull request requirements

PRs should make review easy and capture how the change was validated.

### PR title
- Clear and specific (what changed and where), aligned with repo conventions.

### PR description
Include:
- **Issue reference:** `Closes #<issue-number>` (or `Refs #...` if not fully closing). This is required when the PR resolves a tracked issue.
- **Summary:** What changed and why.
- **Key changes:** Bullet list of notable files/behaviors.
- **Testing/validation:** What you ran (commands, Unity Play Mode/Device Simulator checks, manual steps) and the results. If no automated tests apply, explain the manual verification.
- **Screenshots/video:** Required for visible UI/layout changes (include Device Simulator profile/orientation when relevant).
- **Risks/follow-ups:** Known limitations, migration notes, or next steps.

A PR template is provided at `.github/pull_request_template.md`; please fill it out.

### Review readiness
- Ensure the branch is up to date enough to merge cleanly when practical.
- Respond to review feedback with follow-up commits (or clear explanations) and keep the PR description/testing notes current.
- Keep PRs scoped; split large work into follow-up issues/PRs when possible.

## Automation and project workflow notes

Some issues may be worked on by the repository’s automation agent (see `automation/README.md`). Regardless of who authors the change, follow the same contribution rules above: clear branch/commits, relevant testing, and a PR description that includes `Closes #<issue>` and validation details.
