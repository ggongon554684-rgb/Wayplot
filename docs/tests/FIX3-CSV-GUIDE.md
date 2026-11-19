# CSV contact import guide (FIX3)

This is a user guide for the **Contacts → Import CSV** dialog. It describes the current import behaviour; it is not a status report.

## 1. Before you start

- Open the **Contacts** tab and click **Import CSV**. There is no separate Import tab.
- Only an **Agent** or **Tenant Admin** can import. A Branch Manager or Super Admin does not see the button, and the service also refuses them.
- A read-only workspace (inactive subscription) cannot preview or import.
- Use a **UTF-8** `.csv` file. Save it as UTF-8 with or without BOM. Other encodings can produce garbled names and emails.
- The first row must be a header. Header names are trimmed; blank headers appear as `Column 1`, `Column 2`, etc. A UTF-8 BOM on the first header is ignored.
- Comma is the only delimiter. Quote any field containing a comma, quote, or newline; write an embedded quote twice. Example: `"Dela Cruz, Maria"`. Invalid quoting fails the whole file.
- Rows with more fields than the header are rejected. Rows with fewer fields are padded with empty values.

## 2. A valid sample file

```csv
Name,Phone,Email,Source,Consent,Parcel,Agent username
Juan Dela Cruz,0917 123 4567,juan@example.com,Walk-In,yes,Lot 14,ana.a
"Dela Cruz, Maria",+63 918 555 0100,maria@example.com,Facebook,Yes,Lot 14,
Pedro Santos,,pedro@example.com,Referral,yes,,
```

Header names are flexible because you map them in the dialog. The headings above are auto-selected, but you can use others.

## 3. Column mapping

Every field is mapped manually; there is no required spelling. The dialog auto-selects common aliases (spaces and punctuation ignored):

| Field | Auto-selected aliases | Required? |
|---|---|---|
| Name | `name`, `fullname`, `contactname`, `customername` | Yes |
| Phone | `phone`, `mobile`, `phonenumber`, `mobilenumber` | Phone or Email required |
| Email | `email`, `emailaddress` | Phone or Email required |
| Source | `source`, `leadsource` | No; blank means `Import` |
| Consent | `consent`, `consenttomessage`, `consenttobemessaged`, `messagingconsent`, `smsconsent` | No |
| Parcel | `parcel`, `parcellabel`, `lot`, `lotlabel`, `parcelcode` | No |
| Agent username | `agentusername`, `assignedagent`, `agent` | No; Tenant Admin only |

Each field can use only one column. Name is required and at least one of Phone/Email is required, or the whole import is refused.

A column named `Type`, `ContactType`, or `Kind` is special: it is not mapped in the drop-downs, and a row containing `Client` in that column is rejected. All imported contacts are `Customer`.

## 4. Field rules

- **Name:** non-blank, at most 150 characters.
- **Phone:** Philippine mobile, 11 digits starting `09`. Spaces and `+63` are accepted; `0917 123 4567`, `+63 917 123 4567`, and `917 123 4567` normalize the same.
- **Email:** simple address such as `name@host.com`; trimmed and lowercased.
- **Source:** one of `Signboard`, `WalkIn`, `PhoneCall`, `Facebook`, `Referral`, `Other`, `Import`. Matching ignores case, spaces, and punctuation, so `Walk-In` and `walk in` both work. Unknown non-blank values reject the row.
- **Consent:** only the word `yes` (case-insensitive) grants consent. `Y`, `true`, `1`, and blank do not. Consent is recorded only for a channel that has data: `yes` with no phone does not grant SMS consent, and `yes` with no email does not grant email consent.
- **Parcel:** matched by existing parcel label, case-insensitively. A valid label creates a lead at stage `New`. An unknown label is a warning; the contact is still imported without a lead.
- **Agent username:** optional for a Tenant Admin; exact active-agent username, case-insensitive. Not found or ambiguous rejects the row. Agents cannot map this column — their imports are assigned to themselves.

## 5. Preview, duplicates, and rejected rows

1. Click **Choose CSV...**, select the file, and review the status.
2. Adjust the mapping if needed, then click **Preview**. Changing a mapping after preview clears the preview.
3. The preview lists each row's status, reason, and warning. Counts show valid, duplicate, and rejected rows.
4. If rows are invalid, click **Download rejected**. The exported CSV contains the original columns plus `Row number`, `Reason`, and `Warning`; only invalid rows are included. It is UTF-8 with BOM.
5. Click **Import valid rows**. It is enabled only after a successful preview with at least one valid or duplicate row.
6. The summary reports contacts, leads, duplicates, rejected rows, and warnings. After import, the dialog closes with **Done**.

**Duplicates** are detected against existing contacts and earlier rows in the same file, by normalized phone and email:

- Another row in the file: `Duplicate of CSV row N.`
- Existing contact: `Matches existing contact {name}.` (masked for Agents when the contact belongs to someone else).
- No new contact or lead is created for a duplicate; a duplicate inquiry is recorded on the existing contact instead.
- If phone and email match two different contacts, the row is invalid and is not imported.

**Invalid rows are skipped**, not partially imported. Warnings (for example an unknown parcel) do not stop the contact from being imported.

## 6. Runtime checks for this guide

- [ ] A UTF-8 CSV with the sample header loads and auto-selects Name, Phone, Email, Source, Consent, Parcel, and Agent username.
- [ ] Quoted commas such as `"Dela Cruz, Maria"` preview as one name.
- [ ] A `Client` value in `Type`, `ContactType`, or `Kind` rejects that row.
- [ ] Blank Source defaults to `Import`; `Walk-In` previews as `WalkIn`.
- [ ] `yes` grants consent only when the matching phone/email is present.
- [ ] An unknown parcel label imports the contact with a warning and no lead.
- [ ] A duplicate row records a duplicate inquiry and creates no new contact or lead.
- [ ] Download rejected exports only invalid rows with row number, reason, and warning.

These checks are unchecked: this run did not start the app or connect to a database.
