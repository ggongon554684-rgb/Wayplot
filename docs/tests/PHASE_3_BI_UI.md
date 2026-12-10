# Phase 3 — Business Intelligence UI corrections (manual checklist)

Covers the five Phase 3 items. No API and no database change is needed; start the API only because
sign-in always goes through it.

## Setup

1. Start `WayPlot.api` (see `docs/tests/API_PASS_B_LIVE.md` step 1 for `JWT__KEY`).
2. Start `WayPlot`, sign in as **admin.a / Demo#2026**.
3. Open **Business intelligence** from the sidebar.

## 1. Enlarged view from a graph

- [ ] Click a bar in **Collections and commissions**. The table for that month opens, as before.
- [ ] Click the chart **background** (or focus the chart and press **Enter**). The enlarged view opens:
      the chart drawn large, every row of that table, and a "Selected row" box.
- [ ] Confirm the table has more rows than the single month you clicked.
- [ ] Select a row. The box shows three labelled lines: `What this is`, `How it is worked out`,
      `What a Tenant Admin can do`.
- [ ] Confirm the text only repeats numbers that are already on that row, and the action names a
      real screen.
- [ ] Press **Esc** or **Close**.

## 2. KPI card -> table -> row explanation

- [ ] Click **Collected**. The table opens with its description at the top.
- [ ] Select a row. The same three labelled lines appear for that payment.
- [ ] Click **Pending commissions** and select a row. The action line names the **Review** screen.
- [ ] Click **Lead conversion** and select a row. The action line names **Pipeline summary**.
- [ ] Confirm the total line at the bottom still matches the card.

## 3. Custom timeframe

- [ ] Tick **Custom range**. The **From** and **To** pickers become enabled and the dashboard
      reloads.
- [ ] Set **From** to the 1st of last month and **To** to today.
      Confirm every KPI, chart and table follows, and the caption under the charts shows
      `MMM d, yyyy – MMM d, yyyy · all agents`.
- [ ] Set **To** earlier than **From**. Confirm the end follows the start instead of failing.
- [ ] Choose a preset in **Period**. Confirm the custom range turns off and the preset reloads.
- [ ] Open any table. Confirm its total matches the custom window, not the preset one.
- [ ] Confirm the custom window survives **Refresh** and a different **Agent** choice.

## 4. Customer satisfaction dialog

- [ ] Click the **Customer satisfaction** chart background, or click a slice and then the chart.
- [ ] Confirm the table columns are: `Logged by`, `Who`, `What`, `Kind`, `When`, `Where`, `Why`,
      `Status`.
- [ ] Confirm **Logged by** shows a staff name, **Where** shows the channel plus the parcel when the
      case names one, and **Why** shows the case details.
- [ ] Select a complaint row and confirm the three-line explanation appears.
- [ ] Sign in as a Branch Manager and repeat. **Why** must read `Hidden for your role.`

## 5. Alignment

- [ ] On the KPI cards the caption and note are left aligned and the value is right aligned.
- [ ] In every table, text columns are left aligned and amount columns are right aligned, in both
      the table dialog and the enlarged view.
- [ ] Tab through the chart, the table and the buttons. Every control is reachable and Enter works.

## Cleanup

- [ ] Sign out. Leave `appsettings.json` unchanged.
