# Self-signup role for a demo deployment

In the Production environment, new signups receive the Sales Advisor role. The production
deployment is a demo instance whose database and document storage must contain synthetic
data only. In other environments, new accounts remain pending by default; to configure a
demo environment, set both values after verifying its data:

```text
Bootstrap__DemoDataOnly=true
Bootstrap__DefaultSelfSignupRole=SalesAdvisor
```

To keep production signups pending instead, set the role value to `Pending`:

```powershell
heroku config:set --app phineas-api Bootstrap__DefaultSelfSignupRole=Pending
```

This affects only newly synchronized accounts. It does not promote existing pending accounts;
a Director must assign those roles in the Users page. Emails listed under
`Bootstrap__DirectorEmails` still receive the Director role instead.

The role setting accepts only `SalesAdvisor` or `Pending`; it cannot grant Director or
Mechanic/Preparer privileges. The API refuses to start if a self-signup role is configured
without the explicit `Bootstrap__DemoDataOnly=true` declaration in non-production. Production
is treated as the owner's demo-only deployment; this is an operational assumption, not an
automated scan of the database.

Sales Advisors can access and modify all shared client profiles and transactions, and can
read sensitive documents. The application does not isolate records by signup. Thus, public
production signups can access the same demo records. Do not deploy this setting to an
instance containing real customer, financial, or document data.
