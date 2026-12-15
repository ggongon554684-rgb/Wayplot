# Run SA_FIXES — Super Admin follow-up fixes

Two changes: a new Tier C tenant gets its branches during approval, and the stale
"no change-password screen" text is corrected in the credentials dialog and in
`RegistrationRules`. Nothing else in the Admin Panel changed.

## What to retest

### 1. Tier C tenant gets its branches at approval (main check)

1. Start `WayPlot.api`, then start the desktop app and sign in as `superadmin`.
2. From the sign-in screen (or in a second window) click **Register your business** and
   submit a request for a new business on a **Tier C** plan. Use a fresh email address and
   any payment reference text.
3. In **Admin Panel > Registrations**, select that request and click **Approve...**.
   Tick **Payment received**, type the same payment reference, choose **1** paid month.
4. Expect: the approval succeeds and the credentials dialog shows the username and the
   one-time password.
5. **Do not restart the API.** Sign out, then sign in as the new Tenant Admin with those
   credentials. Open **Branches**. Expect: the Tier C branches are there (no empty screen).
6. Open **Team** and add a Branch Manager. Expect: the branch list is not empty, and the
   Branch Manager can be created.
7. Sign out, restart `WayPlot.api`, then sign in again as that Tenant Admin and open
   **Branches**. Expect: no duplicates; the branch count is the same.

Before this fix, step 5 and step 6 failed until the API was restarted.

### 2. Credentials dialog wording

- During the approval in step 3, read the **Note** row of the **Tenant created** dialog.
- Expect: "This password is shown only once. The Tenant Admin can change it after sign-in:
  click the name in the top bar, then Change password."
- It must not say that there is no change-password screen.

### 3. The change-password path the note describes

1. Sign in as the new Tenant Admin.
2. Click the name in the top bar, then **Change password**.
3. Enter the one-time password as the current password and a new password.
4. Expect: the change succeeds. Sign out and sign in with the new password.

### 4. Unchanged behavior (quick regression)

- Approve a Tier A or Tier B registration. Expect: no branches screen is used and the
  approval still succeeds.
- Open **Admin Panel > Overview** and **Tenants and subscriptions**. Expect the same
  figures as before the change.

## Not covered by this checklist

- No automated test covers the branch step at approval: it writes to a real tenant
  database, so only a live approval proves it.
