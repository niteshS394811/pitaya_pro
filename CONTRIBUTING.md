# Contributing to Pitaya Pro

To keep our codebase clean and organized, please follow these guidelines when contributing to the project.

## Branches
| Branch | What it holds |
|---|---|
| `dev` | The integration branch. All new work is merged here first. |
| `staging` | Code from `dev` that is running fine, waiting for the tester to check it |
| `main` | Code the tester has confirmed works as intended |

Never work directly on `dev`, `staging` or `main`. Create your own branch off `dev`.

## Branch Naming Convention
Use the following prefixes:
* `feature/` for new features (e.g., `feature/user-authentication`)
* `bugfix/` for resolving bugs (e.g., `bugfix/login-crash`)
* `docs/` for documentation updates
* `refactor/` for code refactoring without adding features

## Commit Message Guidelines
* Keep the first line under 50 characters.
* Use the imperative mood (e.g., "Add farm block model", not "Added farm block model").
* Provide a brief description of the change in the commit body if necessary.

## Pull Request (PR) Process
1. Branch off the latest `dev` and push your branch to the GitHub repository.
2. Open a Pull Request against **`dev`**.
3. In the PR description, clearly explain what was changed and link to any relevant tasks or issues.
4. Request a review from at least one other team member.
5. Address any requested changes.
6. Once approved and all CI checks pass, merge into `dev`.

## Release Flow: `dev` → `staging` → `main`
1. **`dev` → `staging`:** when everything on `dev` is running fine, open a PR from `dev` into `staging` and merge it.
2. **Testing on `staging`:** the tester tests the `staging` build. Anything that doesn't work as intended is fixed on a branch off `dev` and comes through `dev` → `staging` again.
3. **`staging` → `main`:** once the tester confirms everything works as intended, open a PR from `staging` into `main`. It needs **approval from someone** before it's merged.

Don't merge straight from a feature branch into `staging` or `main`.

## Before You Open a PR
* Backend: `cd backend && dotnet test PitayaPro.slnx` passes.
* Mobile: `flutter analyze` reports no issues and `flutter test` passes (in `mobile/pitaya_pro`).
* Docs: if you changed an endpoint, a table or a setup step, update the matching file in `docs/` or the README in the same PR.
* No secrets in the code or in committed config. Real values go in your local `.env`.
