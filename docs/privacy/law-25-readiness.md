# Privacy and Law 25 readiness

## Status

This is a technical readiness review, not a legal opinion or a declaration of compliance.
It is based on the repository and deployment documentation; production records, provider
contracts, regions, and organizational practices were not inspected. The dealership/client
and its designated privacy officer must validate applicability and approve the operational
policies before real personal information is used.

## Verified application behavior

- Client records contain names and may contain email addresses, phone numbers, and addresses.
- Client and transaction endpoints authorize `Director` and `SalesAdvisor` roles. These records
  are shared across the application; self-signups are not isolated to their own records.
- `SalesAdvisor` can also read sensitive documents. Document downloads and deletions are audited,
  but that audit trail alone does not establish full privacy-law compliance.
- New Production signups receive `SalesAdvisor`, based on the owner's confirmation that the
  deployed database contains test data. That role can access shared client profiles,
  transactions, and sensitive documents. Other environments leave signups pending by default.
  The application does not verify whether data is synthetic; this release assumption must be
  revisited before production contains real records.
- The sign-in page describes data protection but does not claim that the application is
  certified or compliant with Law 25.
- Deployment documentation describes Clerk, Heroku, Cloudflare Pages, and S3-compatible
  document storage. The actual provider regions, contracts, retention settings, encryption
  configuration, and any cross-border-transfer assessments were not verified.

## Required organizational and technical work before real-data use

1. **Governance and accountability:** designate and publish the responsible person for
   personal-information protection; document staff roles, complaint handling, and an incident
   response contact/process.
2. **Collection notice and policy:** publish a clear privacy policy before collecting personal
   information through the website or application. State purposes, required fields, recipients
   and service providers, retention/destruction rules, and how people can exercise their rights.
   Review the sign-up and client-entry screens for appropriate just-in-time notices and consent.
3. **Data inventory and minimization:** identify each personal-data field, its purpose, who may
   access it, where it is stored, and when it is deleted. Remove fields and document uploads
   that are not necessary for those purposes.
4. **Privacy impact assessment (EFVP):** have the responsible person participate in a documented
   assessment of the system, data flows, risks, safeguards, and vendors. Verify provider
   locations and assess any transfer or hosting outside Québec before enabling it.
5. **Least privilege:** keep public self-signups pending on any instance containing real data.
   Review the role-to-field matrix, the broad shared-data access of Sales Advisors, sensitive
   document access, and the requirement for stronger authentication for financial workflows.
   Use a separate deployment and database with synthetic data for portfolio demonstrations.
6. **Retention and rights requests:** approve retention schedules for clients, transactions,
   documents, logs, backups, and assistant audit events. Define secure destruction and a process
   to handle access and correction requests within applicable deadlines. The assistant's
   90-day audit cleanup does not cover the rest of the data.
7. **Incident register and response:** maintain the required confidentiality-incident register,
   triage incidents, and follow the applicable notification process when the serious-harm
   threshold is met. The CAI guidance says incident-register entries must be retained for at
   least five years.
8. **Operational safeguards:** verify TLS, storage/database encryption at rest, key and secret
   handling, backups and restoration, provider access controls, monitoring, dependency updates,
   and security tests against the production configuration. Confirm these with deployment
   evidence, not only repository settings.

## Release gate

Do not use this deployment for real personal, financial, or document data while public
self-signup receives `SalesAdvisor`. If the data changes from synthetic, set
`Bootstrap__DefaultSelfSignupRole=Pending` before that change. The repository setting is not
sufficient to make the application compliant. Obtain privacy-officer and, where appropriate,
legal review of the policy, EFVP, contracts, retention schedule, and procedures before
claiming Law 25 compliance.

## Official guidance

- [CAI — Champ d'application de la Loi pour les entreprises](https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/champ-application-loi_entreprises)
- [CAI — Responsable de la protection des renseignements personnels](https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/responsable-protection-renseignements-personnels-entreprise)
- [CAI — Incidents de confidentialité et mesures de sécurité](https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/incidents-confidentialite-mesures-securite-entreprises)
- [CAI — Guide explicatif pour rédiger une politique de confidentialité](https://www.cai.gouv.qc.ca/uploads/pdfs/CAI_GU_POL_Confidentialite.pdf)
