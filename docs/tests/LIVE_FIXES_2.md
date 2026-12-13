# Test checklist: LIVE-FIX-2 (LIVE2 defects D1 to D6)

Branch `copilot/live-fix-2`. Six small fixes from `docs/review/LIVE_TEST_2.md`. No schema change, no migration.

Build both projects before the manual pass:

- `dotnet build WayPlot/WayPlot.csproj`
- `dotnet build WayPlot.api/WayPlot.api.csproj`

## D1. Tenants grid header is no longer clipped

1. Sign in as `superadmin`, open **Admin Panel**, choose **Tenants and subscriptions**.
2. Expect every header to read in full: **Tenant**, **Plan**, **Tier**, **Tenant status**, **Schema version**, **Subscription**, **Paid until**, **Days left**, **Monthly price**, **Suspended reason**.
3. Expect the value under **Schema version** to stay right aligned and to show 20 for each Active tenant.
4. Expect a horizontal scrollbar when the ten columns do not fit. Scroll to the last column and read it.

## D2. Branch Manager lists are not empty in Tenant C

1. Sign in as `admin.c`, then sign out (the demo seeding step repairs branch ownership at sign-in).
2. Sign in as `mgr.mandaluyong.c`. Open **Contacts**: expect the tenant's contacts, not "0 people".
3. Open **Deals & payments** and **Branches & splits**: expect Mandaluyong parcels and open leads, not 0.
4. Confirm the manager still sees only her own branch, and no Create, Edit, Approve or Delete button.
5. Confirm `ana.c` still sees her own work and `admin.b` (Tier B) is unchanged.

## D3. Complaints come first in Review

1. Sign in as `admin.b`, open **Review**.
2. Expect the groups in this order: **Open cases**, **Closed requests waiting for confirmation**, **Payments waiting for confirmation**, **Commissions and referral bonuses pending or approved**, **Archived cases**.
3. Expect the counts to match the rows under each group.

## D4. Review list has no second scrollbar

1. With the same screen open, expect the **Waiting for review** list to fill its card.
2. Expect one vertical scrollbar only, and no horizontal scrollbar.
3. Select a row and confirm the **Selected item** card still shows its summary.

## D5. Each Business intelligence dialog names its own chart

1. Sign in as `admin.b`, open **Business intelligence**.
2. Open the **Deals by status** chart. Expect the window title to read `Deals by status — Business intelligence`.
3. Open a KPI card. Expect the window title to name that card.
4. Open **Customer satisfaction** and confirm the same, then check the task bar shows different titles.

## D6. Custom range starts from a month, not a single day

1. Open **Business intelligence** and click **Custom range** with today still in both pickers.
2. Expect **From** to move to 30 days back and **To** to stay on today, and the charts to show data.
3. Pick an exact range and confirm the charts and the period caption follow it.
4. Choose a preset and confirm the custom range turns off.
