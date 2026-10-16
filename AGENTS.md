# Repository Guidelines

## Project Structure & Module Organization

This is a Unity 6.3 LTS project targeting a physics-driven, side-view stick-fighter game.

- `Assets/Scripts/KeyboardCube.cs` contains the current keyboard movement prototype; `Assets/Scenes/SampleScene.unity` is the existing scene.
- `Packages/manifest.json` and `packages-lock.json` define dependencies; `ProjectSettings/` holds shared configuration.
- `Docs/README.md` indexes the Vietnamese design documents. Consult `Docs/11-mvp1-scope.md`, `12-mvp1-plan.md`, and `13-qa-playtest.md` before implementing MVP features.
- `Assets/_Project/Runtime/`, `Content/`, `Scenes/`, and `Tests/` are the proposed gameplay layout, not existing implementations. Create these as needed.

## Build, Test, and Development Commands

Use Unity Editor **6000.3.16f1**, matching `ProjectSettings/ProjectVersion.txt`.

- Open the repository through Unity Hub, load `SampleScene`, and enter Play Mode for the current prototype.
- Use **File > Build Profiles** to configure an Android build and build/run on a physical device. No custom build command exists yet.
- Use **Window > General > Test Runner** for EditMode and PlayMode tests.
- Run `git diff --check` before submitting to catch whitespace errors; use `git status --short` to review changed files.

## Coding Style & Naming Conventions

Follow the existing C# style: four-space indentation, braces on separate lines, PascalCase classes/methods, and camelCase private fields. Match MonoBehaviour filenames to class names. Prefer private `[SerializeField]` fields over public mutable configuration. No repository formatter or linter is configured.

Keep input, skill evaluation, physics actuation, combat resolution, and presentation separate. Future fighter movement must use forces/motors; do not copy the prototype's Transform movement into articulated combat.

## Testing Guidelines

Unity Test Framework `1.6.0` is installed; no project tests or coverage threshold currently exist. Add meaningful tests for nontrivial rules. Use EditMode tests for interpolation, validation, gestures, and damage; PlayMode tests for lifecycle, reset, and contact integration. Name tests descriptively, for example `SkillEvaluatorTests` and `Evaluate_AtKeyTime_ReturnsKeyAngle`. Follow the device and playtest gates in `Docs/13-qa-playtest.md`; Editor results alone do not establish mobile performance.

## Commit & Pull Request Guidelines

History contains only `Initial check-in`, so no established commit convention exists. Use concise imperative subjects. PRs should explain behavior changes, reference relevant requirements/issues, list validation and limitations, and include screenshots or video for UI/physics changes.

Commit asset `.meta` files. Exclude generated directories and builds per `.gitignore`. Preserve unrelated local changes; avoid incidental package upgrades or project-setting churn.
