# Secret cleanup runbook (humans only)

**This file is a plan. It has not been run, and it must not be run by an automated agent.**

## What was found

`WayPlot.api/obj/Debug/net10.0/HotReload/browser-tools-key.private.json` was committed in
`54a1da9`, changed in `d2cba54` and `3fc82a1`, and deleted in `e287645`. The file is not in any
current branch tip, but all four commits are ancestors of `origin/master`, so it is part of the
published history of a public repository. Its contents are not reproduced anywhere in this
repository or in the reports.

## Order matters. Follow it strictly.

### 1. Revoke or rotate the key first

Go to the service that issued the key and revoke it or rotate it. If the key encrypts or signs
something, reissue it and update the application configuration on every machine that uses it.

Do this before anything else. Removing the file from history does not make a published key safe:
the repository is public, so the file may already be cloned, forked, indexed by search engines or
copied into someone's notes. Rotation is the only action that actually protects the account.

### 2. Make the repository private

In the host's settings (GitHub: **Settings → General → Danger Zone → Change visibility → Make
private**), make the repository private until the history is clean. This stops further copying by
strangers. It does not undo copies that already exist.

### 3. Optional: rewrite the published history

Only if the maintainer still wants the file gone from history, and only after steps 1 and 2.

```bash
# Work on a fresh clone, never on the original working copy.
git clone https://github.com/ggongon554684-rgb/Wayplot.git wayplot-clean
cd wayplot-clean

git filter-repo --invert-paths \
  --path "WayPlot.api/obj/Debug/net10.0/HotReload/browser-tools-key.private.json" \
  --path-glob "*.private.json"

# Inspect the result before publishing it.
git log --oneline --all | head
git log --all --oneline -- "*.private.json"
```

Then force-push each branch that exists on the remote (the branches are rewritten, so every one of
them needs pushing; `master` cannot be fast-forwarded):

```bash
git push --force origin master
git push --force origin <each-other-remote-branch>
```

After that:

- **Every clone and worktree must be re-cloned.** Existing clones still contain the old objects, and
  a `git pull` on them will either fail or reintroduce the old history. This includes
  `C:\Users\gabny\source\repos\wayplot-copilot` and the opencode worktree at
  `C:\Users\gabny\.local\share\opencode\worktree\50d753\pipeline-summary`.
- **Forks and cached views remain** until the host purges them. Ask the host's support team to drop
  forks of the repository and any cached views or search results. Forks of a public repository are
  independent copies that the maintainer cannot delete.
- Any CI cache, release asset or build artefact that contains the old commit still contains the key.
- Assume the key is compromised regardless of the outcome, and keep the rotated key in step 1 in
  place permanently.
