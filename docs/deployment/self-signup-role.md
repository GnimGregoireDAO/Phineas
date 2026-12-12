# Self-signup role for a demo deployment

New accounts normally remain pending until a Director assigns a role. To let newly
registered users enter a dedicated demo deployment as Sales Advisors, set:

```text
Bootstrap__DefaultSelfSignupRole=SalesAdvisor
```

For the production Heroku app, configure this only after loading synthetic demo data:

```powershell
heroku config:set --app phineas-api Bootstrap__DefaultSelfSignupRole=SalesAdvisor
```

This setting affects only newly synchronized accounts. It does not promote existing
pending accounts; a Director must assign those roles in the Users page. Emails listed
under `Bootstrap__DirectorEmails` still receive the Director role instead.

The setting accepts only `SalesAdvisor`; it cannot grant Director or Mechanic/Preparer
privileges. However, Sales Advisors can access and modify client profiles and transactions.
Because application data is not isolated per signup, enabling this for a public deployment
allows every new account to access the same client and transaction records. Use a dedicated
demo deployment containing synthetic data only, and do not enable this on an instance that
contains real customer, financial, or document data.
