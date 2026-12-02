# Run SC1 — Service cases

## Setup

- Use a test tenant with Agent accounts `ana.a` and `ben.a`, Tenant Admin `admin.a`, a Branch Manager, and a Super Admin session.
- Prepare an Ana-owned contact with a Closed lead, a Lost lead, an Available parcel, a Client contact with a deal, and a landowner with a parcel.
- Do not use a customer or landowner login; they are records, not users.

## Agent and contact detail

- As `ana.a`, open the Ana-owned customer's detail and record an Inquiry, Complaint, and Feedback. Give Feedback a rating from 1 to 5.
- Record another case linked to the Closed lead and one linked to the Lost lead. Verify neither lead reopens.
- Open the Client detail and record a case linked to its deal.
- Open the landowner detail, including an owner-only person row, and record a complaint without a contact.
- Verify case cards show kind, status, age, summary, rating when applicable, and only role-allowed actions.
- As `ben.a`, verify Ana's cases are absent from contact detail and the applicable case lists/counts.
- Record a complaint naming Ana. Verify it is invisible to Ana in contact detail, lists, and counts, while `admin.a` can see it.
- Verify an Agent can resolve only an Inquiry they recorded and must supply a resolution note.
- Try invalid transitions (resolve an Open complaint, start review twice, resolve a Feedback case, and reopen Feedback); each must be refused without changing status.

## Tenant Admin review

- As `admin.a`, verify Open complaints are listed in Review. Start review, assign an active Agent or Tenant Admin who is not the subject, and resolve with a note.
- Attempt to assign the complaint to its subject; verify refusal.
- Resolve a complaint naming a Tenant Admin. Verify the subject cannot resolve it and that a different active Tenant Admin can. With no other active Tenant Admin, verify the clear refusal message.
- Reopen a resolved Inquiry or Complaint. Verify status returns to Open and resolution time/actor are cleared.
- Verify an admin can see cases recorded by both Agents, including Ana-subject complaints.

## Branch and platform roles

- As a Branch Manager with an assigned branch, verify cases in branch scope are readable but Details and ResolutionNote are absent. Verify there are no mutation controls and direct service mutations are refused.
- As a Branch Manager without an assigned branch, verify the existing no-assigned-branch refusal.
- As Super Admin, verify case lists and mutations are refused and no tenant case data is returned.

## Inquiry conversion and legacy interactions

- As `ana.a`, create an Inquiry on a contact and choose Create lead with an Available parcel. Verify the new lead is linked to the contact and parcel, the case is Resolved with a note, and neither row is duplicated after refresh.
- Try converting an owner-only case, a non-Inquiry, a non-Open Inquiry, and a case outside the Agent's scope; each must be refused.
- Open an older lead with legacy Complaint/Feedback interactions. Verify the timeline and lead file display existing rating and complaint status without making the rows editable or backfilling cases.
- Open Log interaction. Verify Complaint and Feedback are no longer offered; direct `InteractionService.LogAsync` attempts for either kind are refused with “Use Record case.”
