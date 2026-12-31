# AiP contributor workflow

These instructions apply throughout the Autonomous Intelligence Planner repository.

## Scope

- Develop the offline planner using synthetic scenarios, manually supplied inputs and independent simulations. Keep recommendations available for human review.
- Live BTD6 integration is suspended for single-player and multiplayer. Do not add or test live capture, game hooks, state extraction, input automation or gameplay control. The feasibility study records historical proposals.
- Keep game files, third-party modding documentation, Mod Helper, AssetStudio, archives, build output and personal trial logs out of commits.

## From branch to review

1. Check the working tree and the current upstream `main`. Preserve existing work and history. Use a separate feature branch for each significant feature or fix.
2. Limit changes to the task. Avoid unrelated refactoring. Make small commits, each covering one logical change. Use descriptive conventional messages such as `fix(planner): enforce the cash reserve`. Related commits may share one PR.
3. Run relevant tests **before each commit**. For planner changes, build with `dotnet build AiP.csproj -warnaserror`, run `dotnet run --project AiP.csproj`, run the state checks with `dotnet run --project tests/StateChecks.csproj` and test affected cases with synthetic inputs. For documentation, check links and exercise changed examples. Report failures and anything left untested.
4. Inspect the staged diff and run `git diff --cached --check`. Before requesting review, audit the entire branch diff against the base, verify the file list and compare the reported results with actual output.
5. Push the feature branch and open a **draft pull request** against `main` using the template below. Keep it in draft for review. **Never merge without explicit human approval.** Passing checks or approval to open a PR does not authorize a merge.
6. If distributing a build, consider GitHub Releases for generated artifacts.

## Pull request template

```markdown
### Objective
What problem does this solve?

### Changes
What changed?

### Validation
Which tests and checks passed or failed?

### Risks
What could break?

### Limitations
What remains untested or out of scope?

### Rollback
How can a reviewer safely revert the change?
```
