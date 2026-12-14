# Run SA_RESET_PASSWORD — Reset a Tenant Admin password

New action in the Admin Panel: **Reset password...** on the **Tenants and subscriptions** tab.
It gives a tenant's Tenant Admin login a new one-time password and shows it once. The Super
Admin uses it when the first password was lost. No schema change.

## What to retest

### 1. Reset password from the Admin Panel

1. Start `WayPlot.api`, then the desktop app. Sign in as `superadmin`.
2. Open **Admin Panel**, then the **Tenants and subscriptions** tab.
3. Select a tenant that is **Active**. Click **Reset password...**.
4. Expect: a yes/no question names the tenant and says the old password stops working. Answer
   **Yes**.
5. Expect: a **Password reset** dialog shows the tenant, the username and the new temporary
   password. It has no paid-until row, because a reset changes no subscription. The note says the
   Tenant Admin can change the password after sign-in.
6. Copy the password with **Copy** or read it, then close the dialog.
7. The status line must not show an error.

### 2. The new password works and the old one does not

1. Sign out. Sign in with the tenant's username and the **new** password. Expect success.
2. Sign out. Sign in with the **old** password. Expect "Invalid username or password."

### 3. Lockout is cleared

1. Sign in as `superadmin` again and reset that tenant's password.
2. Before using the new password, try the wrong password five times for the tenant admin, so
   the account locks.
3. Reset the password again from the Admin Panel.
4. Sign in with the newest password. Expect success: the reset clears the lockout.

### 4. Muted action on the wrong rows

- Select a tenant that is **Provisioning** or **Failed**. Expect **Reset password...** to be
  muted, with a tooltip that says only a tenant with an active workspace can be reset.
- Select no row. Expect the button muted with "Select a tenant."

### 5. Role isolation

- Sign in as `admin.a` and `mgr.mandaluyong.c`. Expect no **Admin Panel** tab.
- With a tenant token, `POST /api/v1/admin/tenants/{id}/reset-admin-password` must return
  HTTP 403, and the service must refuse with "Only a Super Admin can use the Admin Panel."

## Which login is reset

The login that approval created is named after the business (for example `santos.land.brokers`),
and retries may append digits. The reset picks that name. A login another admin added later is
left alone. When the tenant has no such login, the reset picks the first active Tenant Admin
login by name.

## Not covered

- Live sign-in with the new and the old password was not run by the agent.
- The lockout check in item 3 depends on the Identity lockout setting (5 failures, 5 minutes).
