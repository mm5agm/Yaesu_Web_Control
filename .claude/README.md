# Claude configuration for Yaesu Web Control

| File | What it is |
|---|---|
| `../CLAUDE.md` | The short list of rules for every session: safety, how to work, build, release, traps. Claude Code loads it automatically, so keep it short. |
| `rules.md` | The enforceable architecture: subsystem boundaries and the meter value pipeline. |
| `project-overview.md` | What the app is for, and why it is shaped this way. |
| `reference.md` | The detail: subsystems, tests, releases, Docker/macOS, issue triage. Read the section you need. |
| `settings.json` | Claude Code permissions for this project. |

These files go stale silently: nothing fails when one names a file that has been
renamed. If you rename a module or move a responsibility, update them in the
same commit.
