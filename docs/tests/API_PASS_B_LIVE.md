# API Pass B — Live Verification Checklist (Contacts API)

Verifies that **Parcel map** contact search (`ParcelMapPresenter` -> `IContactService.ListAsync`) and the **Team** screen contact list (`TeamAdminPresenter` -> `IContactService.ListPeopleAsync`) route through `WayPlot.api` when `Api:UseContactsApi` is enabled.

## Prerequisites

- Do not edit `WayPlot\appsettings.json` (`Api:UseContactsApi` stays `false` by default).
- Use two separate PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tenant Admin `admin.a`, Agent `ana.a`, password `Demo#2026`.
- `WayPlot.api` will not start without a signing key (`JwtSetup.Read` throws and prints the fix). The key is never in `appsettings.json`.
- The API logs each HTTP request only when you raise `Microsoft.AspNetCore` to `Information`. Both `appsettings.json` and `appsettings.Development.json` set it to `Warning`, so step 1 sets an environment override for the log level. Without it, the request-line checks in steps 2 and 3 cannot pass.

## 1. Start the API first, then start WayPlot with `Api__UseContactsApi=true`

1. In **Terminal 1**, set the signing key and enable request logging, then start `WayPlot.api` (listens on `http://localhost:5039` per `WayPlot.api/Properties/launchSettings.json`):
   ```powershell
   $env:JWT__KEY = "local-dev-check-key-0123456789abcdef"   # 32+ characters, any value
   $env:Logging__LogLevel__Microsoft.AspNetCore = "Information"
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
   Wait until the console confirms the server is listening on `http://localhost:5039`.
2. In **Terminal 2**, set the environment override for Contacts API and start the desktop app:
   ```powershell
   $env:Api__UseContactsApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.a` / `Demo#2026`). Sign-in itself always goes through `WayPlot.api`, so a sign-in failure here means the API is not running or the key is wrong.

## 2. Check Parcel map contact search over the API

- [ ] Open **Parcel map** from the sidebar and select any parcel.
- [ ] Click **Attach lead** to open the **Attach lead** dialog (*"Attach a contact to this parcel"*).
- [ ] Confirm the contact list populates automatically on open and status shows `N contacts found.` (or `1 contact found.`), calling `GET /api/v1/contacts`.
- [ ] Enter a partial name, phone number, or email in **Search** (*"Search name, phone or email"*) and click **Search** (or press Enter).
- [ ] Confirm the list narrows to matching contacts and **Terminal 1** logs the `GET /api/v1/contacts` request line (`Request starting HTTP/1.1 GET http://localhost:5039/api/v1/contacts...`). Every keystroke also re-searches after a 350 ms pause, so expect one request per settled term.
- [ ] Close the **Attach lead** dialog (**Cancel**).

### Optional Agent scope check

- [ ] Sign out, sign in as Agent `ana.a` / `Demo#2026`, open **Parcel map**, select a parcel, and click **Attach lead**.
- [ ] Confirm only contacts within Ana's access scope are returned.
- [ ] Sign back in as `admin.a` / `Demo#2026` before the Team check.

## 3. Check the Team screen over the API

- [ ] Open **Team** from the Admin section of the sidebar.
- [ ] Confirm the screen loads cleanly and status shows `N staff account(s).` (`TeamAdminPresenter.LoadAsync` calls `POST /api/v1/contacts/search` for Customer and Client contacts).
- [ ] In the **Reassign records** card, change **Record type** to **Contact**.
- [ ] Confirm the **Lead/contact/parcel** dropdown is populated with Customer and Client contacts (and the **Also reassign open leads for a contact** checkbox is visible).
- [ ] Confirm **Terminal 1** logs `POST /api/v1/contacts/search` with status code 200.

## 4. Proof step — Stop the API and verify failure

1. Keep the `WayPlot` desktop app running, then go to **Terminal 1** and stop `WayPlot.api` (`Ctrl+C`).
2. **Parcel map proof:**
   - [ ] Open **Parcel map**, select a parcel, and click **Attach lead** (or if the dialog is already open, type a new search term and click **Search**).
   - [ ] Confirm the search fails with the error status:
     `Could not reach the server. Check the connection and try again.`
   - [ ] Close the **Attach lead** dialog.
3. **Team screen proof:**
   - [ ] Navigate to another screen (for example **Parcel map**), then click **Team** again to trigger a fresh load.
   - [ ] Confirm the Team screen fails to load with the error status:
     `Could not reach the server. Check the connection and try again.`
   - [ ] Confirm the **Lead/contact/parcel** dropdown is not populated for **Contact**.

## Cleanup

- In **Terminal 2**, clear the environment variable when returning to default direct-DB mode:
  ```powershell
  Remove-Item Env:Api__UseContactsApi
  ```
- In **Terminal 1**, clear the two overrides with `Remove-Item Env:JWT__KEY` and
  `Remove-Item Env:Logging__LogLevel__Microsoft.AspNetCore` (or close the terminal).
