# Process

## Branches

- `main` is the integration branch.
- After the initial skeleton commit, changes land through pull requests only.
- Branch names: `feature/<kebab-case>`, `fix/<kebab-case>`, `chore/<kebab-case>`, `docs/<kebab-case>`, `test/<kebab-case>`.

## Commits

Use Conventional Commits in English:

```
feat: add task comments
```

- Subject is at most 72 characters, no trailing period.
- One commit is one logical change.
- Commit after a finished step.
- Run unit tests before commit. If the change touches API, database, or events, also run integration tests.
- Do not commit `bin/`, `obj/`, secrets, logs, `.env`, local avatar files, or Compose volume data.

## Pull requests

- One PR per branch.
- Squash merge.
- Merge only when CI is green and review findings are resolved.
- Do not force-push `main`.

## Finished step

A step is done when a vertical slice works, for example solution skeleton, auth, projects, tasks, comments, sync listener, Rabbit listener, or Docker. After the step: tests, then one or more logical commits.
