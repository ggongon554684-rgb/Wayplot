# Money fixes (copilot/money-fixes)

Run date: 2026-12-14. Branch: `copilot/money-fixes`.

## What changed

1. A Tenant Admin can now reverse a payment that was already confirmed, for example a bounced
   check. The reversal asks for a required reason. The payment keeps its row and becomes
   `Returned`. The deal balance goes back up, and the deal becomes `Current` or `Overdue` again.
   The reversal is refused when landowner payouts already recorded would exceed the confirmed
   payments left, and when a commission or referral bonus for the deal is already marked Paid.
   The reason is kept in the payment history.
2. The deal card and the Statement of Account now show an estimated late penalty in pesos. It is
   the contract's monthly percent, prorated by the days overdue over a 30-day month. It is an
   estimate for display only; nothing is posted.

## Manual checks (desktop)

1. Sign in as `admin.a`. Open Deals & payments and pick a deal with a confirmed payment.
2. Select the confirmed payment. The return button is enabled. Click it.
3. The dialog says **Reverse payment** and asks for a **Reason (required)**. Save with an empty
   reason: it stays open and shows the reason message.
4. Enter a reason and save. The payment row shows `Returned` with the reason. The balance and the
   next due amount go back up. The status is `Current` or `Overdue`, never `FullyPaid`.
5. Try the same payment again: the button is muted, because only a pending or confirmed payment
   can be returned.
6. Open Contacts and the contact's deal card. A confirmed payment now offers **Reverse payment**.
7. On an overdue deal with a monthly penalty percent above zero, the deal card shows
   "Late penalty: N% per month, about ₱X so far". The Statement of Account shows the same line.
   Set that percent when the agent files the Closed request: the dialog now has a **Late penalty
   (% per month)** field from 0 to 100. The service refuses a value above 100 or more than two
   decimal places.
8. A Branch Manager sees no reverse action. A read-only workspace mutes the action.
9. On a deal whose commission is already Paid, a reversal is refused with "The payment cannot be
   reversed: a commission for this deal is already marked Paid. Handle the paid payout first."

## Not covered

- The desktop screens were not viewed by the agent.
- No old data was migrated: payments returned before this run keep their old review note.
- `docs/DESIGN_CONTRACT.md` still says refunds for confirmed payments are outside this phase. The
  run did not allow that file to change; update it in a docs run.
