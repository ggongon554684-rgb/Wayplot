# Git status and branch map

Recorded 2026-11-28 by the consolidation run, before anything was merged. Read-only inventory:
nothing was pushed, no branch or tag was deleted, and `master` was not modified.

## Starting point

- `master` = `723ae3b` "Fix overlapping pipeline summary controls".
- `origin/master` = `f7d29b4` "D0: doc fixes". **`master` is 8 commits ahead of `origin/master`.**
- Run started on `copilot/p1-tier-b-rules` (`07e099a`). The working tree held two untracked
  files from an earlier task (`WayPlot_CRM_Documentation_v4.docx`, `docs/WayPlot_CRM_UseCase_Diagram_v4.png`);
  both were moved to `..\wayplot-backup-20261128\` so the run could start from a clean tree.
- 15 local branches, no tags, one stash (`stash@{0}`, "DB1 WIP before FIX3", on `copilot/ui-overhaul`),
  three worktrees: this one, `..\wayplot-copilot` (`copilot/fix-ui-errors`) and an opencode worktree
  at `copilot/pipeline-summary`.

## Ref repair

`refs/codex` state before the backup:

| Ref | Object |
| --- | --- |
| `refs/codex/turn-diffs/captures/1795010162809/25672fb6-396a-4836-9e08-29aa28fdabe5/base` | `19241f2` (tree, exists) |
| `refs/codex/turn-diffs/checkpoints/11ca7ab3…/454a4eec…/1795007391282/d963e114-…` | `3da0963` (tree, exists) |
| `refs/codex/turn-diffs/checkpoints/4458f13a…/2d24cd10…/1795011636236/8f942c12-…` | `81527de` (tree, exists) |
| `refs/codex/turn-diffs/checkpoints/48a2ff18…/157645ba…/1794971569140/5d015ebc-…` | `19c0d72` (tree, exists) |
| `refs/codex/turn-diffs/checkpoints/11ca7ab3…/8a167c85…/1794999918544/0b1d62c1-…` | **missing** (loose ref file was 41 NUL bytes) |

The broken ref made every `--all` operation fail (`fatal: bad object refs/codex/…`), including
`git bundle create --all`. `git update-ref -d` refused it ("reference broken"), so the single loose
ref file was removed. The four valid refs were left untouched.

Backup: `..\wayplot-backup-20261128.bundle`, `git bundle create … --all`, 45 MB,
`git bundle verify` → "The bundle records a complete history."

## Graph (trimmed)

```
* 723ae3b (master, copilot/pipeline-ui-consistency) Fix overlapping pipeline summary controls
* 443bb07 Preserve in-progress work before pipeline UI layout fix
* 864bae8 (copilot/ui-loading-and-layout-fixes, copilot/pipeline-summary,
           copilot/add-40-demo-seed-data) Seed expanded demo dataset
* f625666 Seeder: fix demo reset and report record count
* a4b05fa T1: finish Tier A (lean)
* f29a483 X1: cleanup from audits
* de70803 L2: deal and parcel documents
* f950f6b L1: landowner payouts
* f7d29b4 (origin/master) D0: doc fixes
* aa2cd23 S1: contact email uniqueness and duplicate-capture race handling
*   d1dbaeb Merge branch 'codex/ad2-fixes'
|\
| * af16106 (codex/ad2-fixes) Parcel map stale click, log redaction, async void guards
| * 2aaa633 Close the stage switch-off race
| * 996546d Remove junk files and restore FIX2 checklist
| * 2997927 (copilot/ad2) Add configurable pipeline stages
| * c4ec3a8 (codex/ad1-fixes) Pipeline view edits
| * d1c7066 Pipeline view edits
| * eedcf10 Pipeline view edits
* | bafadb7 Untrack WayPlot.csproj.user
* | a4c5da1 (copilot/fix-ui-errors) Fix admin and detail panel UI errors
* | 6bb60c3 Merge branch 'codex/ad1-fixes'
|\|
| * db2bc8e (origin/codex/ad1-fixes) Repair merge of master into AD1 fixes
…
```

Above `master`: `copilot/ui-overhaul` (`958a78a`, 16 commits) and `copilot/p1-tier-b-rules`
(`07e099a`, those 16 plus 2).

## Branches

| Branch | Tip | Base with master | Ahead | Behind | Contained in | On origin |
| --- | --- | --- | --- | --- | --- | --- |
| `master` | `723ae3b` | — | 0 | 0 | — | yes (`f7d29b4`, +8 local) |
| `copilot/ui-overhaul` | `958a78a` | `723ae3b` | **16** | 0 | — | no |
| `copilot/p1-tier-b-rules` | `07e099a` | `723ae3b` | **18** | 0 | — | no |
| `copilot/ad2` | `2997927` | `2997927` | 0 | 17 | `master` | no |
| `codex/ad2-fixes` | `af16106` | `af16106` | 0 | 14 | `master` | no |
| `copilot/fix-ui-errors` | `a4c5da1` | `a4c5da1` | 0 | 19 | `master` | no |
| `codex/ad1-fixes` | `c4ec3a8` | `c4ec3a8` | 0 | 18 | `master` | yes |
| `copilot/fix1` | `c478606` | `c478606` | 0 | 29 | `master` | no |
| `codex/fix2` | `c875530` | `c875530` | 0 | 26 | `master` | yes |
| `copilot/ad1` | `4f28ea8` | `4f28ea8` | 0 | 26 | `master` | yes |
| `copilot/t1` | `6fdb6c5` | `6fdb6c5` | 0 | 30 | `master` | no |
| `copilot/add-40-demo-seed-data` | `864bae8` | `864bae8` | 0 | 2 | `master` | no |
| `copilot/pipeline-summary` | `864bae8` | `864bae8` | 0 | 2 | `master` | no |
| `copilot/ui-loading-and-layout-fixes` | `864bae8` | `864bae8` | 0 | 2 | `master` | no |
| `copilot/pipeline-ui-consistency` | `723ae3b` | `723ae3b` | 0 | 0 | `master` (same commit) | no |

## Migrations

No branch adds or edits a migration or the model snapshot: `git diff master...<branch> -- '*Migrations*'`
is empty for all 15 branches. `master` already carries one linear chain with one snapshot:

1. `20261117130000_RunA_StaffForeignKeys`
2. `20261118053644_AddParcelPhotoData`
3. `20261118090246_AddDealTermination`
4. `20261119035759_S1_ContactEmailUnique`
5. `20261119041938_L1_LandownerPayouts`
6. `20261119045039_L2_Documents`
7. `TenantDbContextModelSnapshot.cs` (one)

**No migration collision.** This stays true for the merge plan below, because both merging branches
are built on top of `master`'s chain.

## Proposed merge order

The expected order in the run message was `copilot/ad2` → `codex/ad2-fixes` → `copilot/fix-ui-errors`
→ `copilot/ui-overhaul` → `copilot/p1-tier-b-rules`. The graph corrects the first three: they are
**already ancestors of `master`** (`master` contains `d1dbaeb` "Merge branch 'codex/ad2-fixes'" and
`6bb60c3` "Merge branch 'codex/ad1-fixes'"), so merging them again is a no-op.

Plan:

1. `copilot/ui-overhaul` — 16 commits on top of `master`.
2. `copilot/p1-tier-b-rules` — its 2 commits sit on top of `ui-overhaul`, so it merges second.

Not in the plan, and why: `copilot/ad2`, `codex/ad2-fixes`, `copilot/fix-ui-errors`, `codex/ad1-fixes`,
`codex/fix1`, `codex/fix2`, `copilot/ad1`, `copilot/t1`, `copilot/add-40-demo-seed-data`,
`copilot/pipeline-summary`, `copilot/ui-loading-and-layout-fixes` and `copilot/pipeline-ui-consistency`
add no commit that `master` does not already contain. They stay where they are; nothing is deleted.

## Files that should not be tracked

At `master`, `copilot/ui-overhaul` and `copilot/p1-tier-b-rules`:

- `WayPlot.api/WayPlot.api.csproj.user`

At the older tips `copilot/ad2` and `codex/ad1-fixes` (not at any tip in the plan):

- `WayPlot/WayPlot.csproj.user`
- `WayPlot/UI.zip`, `WayPlot/Views.zip`, `WayPlot/Presenters.zip`

No `bin/`, `obj/`, `.vs/`, `*.private.json`, `*.pem`, `*.pfx`, `.env*`, `*.mdf` or `*.ldf` is tracked
at any tip. `WayPlot.infrastructure.zip` was added historically and is gone from every tip.

The three zips on the old tips are redundant. They are CRLF snapshots of `WayPlot/` source at
`eedcf10`: after newline normalisation 17 of 22 `UI`, 63 of 68 `Views` and 7 of 7 remaining
`Presenters` files are byte-identical to that commit's tree at their normal paths. Their only unique
content is `ContactsPresenter.cs` and `PipelinePresenter.cs`, which `eedcf10` deleted and `c4ec3a8`
restored — so nothing exists only inside a zip.

## Secret scan (paths only)

- `WayPlot.api/obj/Debug/net10.0/HotReload/browser-tools-key.private.json` — a committed private key
  file (2,287–2,387 bytes across revisions). Added in `54a1da9`, changed in `d2cba54` and `3fc82a1`,
  deleted in `e287645` ("Baseline before AD1"). All four commits are ancestors of `origin/master`,
  so the file is in published history but in no current tip.
- No PEM private key, no `Password=` or `User ID=` connection string, and no `sk-…`, `ghp_…` or
  `AKIA…` token pattern anywhere in the history reachable from branches and remotes. The scan covered
  `refs/heads` and `refs/remotes`; the `refs/codex` checkpoint trees were not scanned.

See `docs/GIT_SECRET_CLEANUP.md` — that is a humans-only runbook and has not been run.

## Housekeeping done on this branch

`.gitignore` now also ignores `*.user`, `*.private.json` and `.env*`, and the tracked
`WayPlot.api/WayPlot.api.csproj.user` was removed from the index with `git rm --cached` (the file
stays on disk). `AGENTS.md` states that enums are stored as text, never numbers, and carries the
standing rules for agents.

## How the tree was consolidated

Done on `integration/consolidate`, after the Part 1 hygiene commit (`bed3a59`) and the docs commit
(`2987e35`). Both merges were `--no-ff` with no conflicts.

| Order | Merge commit | Branch merged | Build | Tests |
| --- | --- | --- | --- | --- |
| 1 | `e3b89d5` | `copilot/ui-overhaul` | 0 warnings, 0 errors | 546 passed, 0 failed |
| 2 | (see `git log`) | `copilot/p1-tier-b-rules` | 0 warnings, 0 errors | 593 passed, 0 failed |

No migration or model snapshot conflict occurred: neither branch adds or edits a migration, and the
tenant chain stayed linear with one snapshot. `master` was not modified and nothing was pushed.
