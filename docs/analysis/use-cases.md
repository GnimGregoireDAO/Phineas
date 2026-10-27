# Use Cases — Narrative Description

> Project: Phineas — Dealership Operations Management
> Related document: [`requirements.md`](./requirements.md)

---

## Use Case: Sign In

**Actors:** Sales/F&A Director, Sales Advisor, Mechanic/Preparer
**Identity provider:** Clerk

**Objective:** Authenticate a staff member and synchronize their application profile.

**Description (nominal scenario):**
1. The user opens the sign-in page and authenticates through Clerk.
2. Clerk verifies the credentials and issues a signed session.
3. The frontend requests a Clerk session JWT and calls `PUT /api/v1/auth/me`.
4. The API validates the JWT and synchronizes the profile using its signed subject and email claims.
5. The API returns the local profile; the frontend can then request protected application features.

**Exception scenarios:**
- Invalid or expired session: Clerk or the API rejects the request; the user must authenticate again.
- Missing required claims: the API rejects profile synchronization with `401 Unauthorized`.
- Email already linked to another local profile: the API returns `409 Conflict`.
- No local profile exists yet: `GET /api/v1/auth/me` returns `404 Not Found` until synchronization succeeds.

Passwords, account recovery, email verification, and optional multi-factor authentication are handled by Clerk, not by the Phineas API.

---

## Use Case: Public Sign-Up and Profile Creation

**Actors:** New staff member, Clerk, Phineas API

**Objective:** Allow initial self-service onboarding while keeping identity verification and local profile creation separate.

**Description (nominal scenario):**
1. During initial onboarding, a new user opens the sign-up page and creates an account through Clerk.
2. Clerk verifies the account and issues a signed session JWT.
3. The frontend calls `PUT /api/v1/auth/me` with that session token and the selected account type.
4. The API creates a local profile from the verified token claims and returns `201 Created`.
5. The API validates the selected account type and assigns that role to the local profile.

**Exception scenarios:**
- Invalid or expired session: the API rejects profile synchronization with `401 Unauthorized`.
- Email conflicts with another local profile: the API returns `409 Conflict`.

The current onboarding permits self-selection of all roles, including Director. Restrict role assignment to invitations or administrator approval before enabling role-protected features or production deployment.

---

## Use Case: Manage Vehicle Inventory

**Actors:** Sales/F&A Director, Sales Advisor

**Objective:** Allow creating, viewing, editing, and deleting vehicles in the inventory

**Initiation Rule (IR):** User clicks the "Inventory" navigation link

**Description (nominal scenario):**
1. The user logs into their account.
2. The site displays the Dashboard; the user clicks the "Inventory" navigation link.
3. The site displays the list of existing vehicles.
4. The user clicks the icon for the desired action (edit, delete) on an existing vehicle, or clicks the "Add Vehicle" button.
5. If deleting, the site asks for confirmation; otherwise, the user is directed to the vehicle creation or edit page.
6. The user enters/edits the vehicle's information (make, model, year, mileage, etc.) and saves.
7. The vehicle's data is saved in the database. If the vehicle is newly created, a unique QR code is generated and associated with it.

**Termination Rule (TR):** User is redirected to the inventory list, reflecting the change

**Description (exception scenarios):**
1. Incorrect or incomplete data entry:
   - The user enters incomplete or incorrect vehicle information.
   - The site displays an error message and asks the user to correct the information.
   - The user corrects the information and saves again.
2. Connection issue:
   - The user's internet connection is interrupted while managing the vehicle.
   - The site displays an error message indicating the changes could not be saved.
   - The user restores the connection and retries the operation.

---

## Use Case: Scan QR Code and Update Vehicle Status

**Actors:** Mechanic/Preparer, Sales Advisor

**Objective:** Allow an authorized user to scan a vehicle's QR code to identify it and update its status

**Initiation Rule (IR):** User clicks the "Scan QR Code" button from their dashboard

**Description (nominal scenario):**
1. The user logs into their account.
2. The site displays the Dashboard; the user clicks the "Scan QR Code" button.
3. The site activates the device's camera through the web/mobile-responsive scanning interface.
4. The user scans the vehicle's QR code.
5. The site identifies the vehicle and displays its current information and status.
6. The user selects the new status (e.g. "Inspection Completed", "Cleaning in Progress") and confirms.
7. The site updates the vehicle's status in the database, logs the change (user, date/time), and triggers a real-time notification to connected dashboards via SignalR.

**Termination Rule (TR):** User is redirected to their dashboard; the vehicle's new status is reflected instantly across all connected dashboards

**Description (exception scenarios):**
1. QR code not recognized:
   - The scanned code does not match any vehicle in the database.
   - The site displays an error message indicating the code is invalid or unrecognized.
   - The user retries scanning or manually searches for the vehicle.
2. Insufficient permissions:
   - The user attempts to set a status they are not authorized to assign.
   - The site displays an access-denied message.
   - The user contacts a user with the appropriate role.

---

## Use Case: View Real-Time Dashboard

**Actors:** Sales/F&A Director, Sales Advisor, Mechanic/Preparer

**Objective:** Allow users to view a dashboard that updates instantly when a vehicle's status changes

**Initiation Rule (IR):** User logs in and lands on their dashboard

**Description (nominal scenario):**
1. The user logs into their account.
2. The site displays the Dashboard with the vehicles relevant to their role (the Director sees the full inventory; others see a scoped view).
3. The site establishes a real-time connection (SignalR) with the server.
4. When another user updates a vehicle's status, the site pushes the update to the dashboard without requiring a page refresh.
5. The dashboard reflects the new status immediately.

**Termination Rule (TR):** User continues working from an up-to-date dashboard

**Description (exception scenarios):**
1. Real-time connection lost:
   - The SignalR connection is interrupted.
   - The site displays a notification indicating the dashboard may be out of date.
   - The site attempts to automatically reconnect; once reconnected, it refreshes the dashboard state.

---

## Use Case: Upload and Manage Secure Documents

**Actors:** Sales Advisor, Sales/F&A Director

**Objective:** Allow uploading documents associated with a client file and/or vehicle, with access restricted by role

**Initiation Rule (IR):** User clicks the "Upload Document" button from a client or vehicle file

**Description (nominal scenario):**
1. The user logs into their account.
2. The user navigates to the relevant client or vehicle file.
3. The user clicks "Upload Document" and selects a file (PDF or image).
4. The user clicks "Upload".
5. The site validates the file format and size, stores the document, and associates it with the client/vehicle file.
6. The site logs the upload action in the audit trail.

**Termination Rule (TR):** User is redirected to the file's document list, which now includes the uploaded document

**Description (exception scenarios):**
1. Invalid file format or size:
   - The user selects a file that is not a PDF or image, or exceeds the maximum allowed size.
   - The site displays an error message and rejects the upload.
   - The user selects a valid file and retries.
2. Unauthorized access to financial documents:
   - A user without the appropriate role attempts to view or upload a financial document.
   - The site denies access and displays a permissions error.

**Description (alternative scenarios):**
1. Viewing a document (audited access):
   - An authorized user opens an existing document from a client/vehicle file.
   - The site logs the access (user, date/time, document) in the audit trail before displaying the document.

---

## Use Case: Generate AI Vehicle Listing

**Actors:** Sales Advisor

**Objective:** Allow a Sales Advisor to generate a vehicle sales description using an AI service, then review and edit it before use

**Initiation Rule (IR):** User clicks "Generate Listing" from a vehicle's detail page

**Description (nominal scenario):**
1. The user logs into their account and navigates to the desired vehicle's detail page.
2. The user clicks the "Generate Listing" button.
3. The site sends the vehicle's base characteristics (make, model, year, mileage, etc.) to the external AI API.
4. The AI API returns a generated description.
5. The site displays the generated description in an editable text field.
6. The user reviews and edits the content as needed.
7. The user clicks "Save Listing".
8. The site saves the final, user-approved description and associates it with the vehicle.

**Termination Rule (TR):** User is redirected to the vehicle's detail page, now showing the approved listing

**Description (exception scenarios):**
1. AI service unavailable:
   - The call to the external AI API fails or times out.
   - The site displays an error message indicating the listing could not be generated.
   - The user retries later or writes the description manually.
2. Attempt to publish unreviewed content:
   - The user attempts to save the AI-generated content without having opened/edited the review field.
   - The site requires explicit confirmation that the content has been reviewed before saving.

---

## Use Case: Approve Transaction

**Actors:** Sales/F&A Director

**Objective:** Allow the Director to review and approve a vehicle sale/financing transaction

**Initiation Rule (IR):** Director clicks on a pending transaction from their dashboard

**Description (nominal scenario):**
1. The Director logs into their account.
2. The site displays the Dashboard with a list of pending transactions.
3. The Director selects a transaction to review.
4. The site displays the transaction details, including associated client, vehicle, and financial documents.
5. The Director clicks "Approve".
6. The site updates the transaction status to "Approved" and logs the action.

**Termination Rule (TR):** Director is redirected to the transaction list, which no longer shows the item as pending

**Description (exception scenarios):**
1. Missing required documents:
   - The Director attempts to approve a transaction with incomplete required documents.
   - The site displays an error message and blocks the approval until documents are provided.

**Description (alternative scenarios):**
1. Rejecting a transaction:
   - The Director reviews the transaction and clicks "Reject" instead of "Approve".
   - The site asks for a reason for rejection.
   - The Director enters the reason and confirms.
   - The site updates the transaction status to "Rejected" and logs the action.

---

## Use Case: Switch Interface Language

**Actors:** Sales/F&A Director, Sales Advisor, Mechanic/Preparer

**Objective:** Allow a user to change the application's display language (FR/EN/ES)

**Initiation Rule (IR):** User clicks the language selector in the application header

**Description (nominal scenario):**
1. The user clicks the language selector, visible from any page.
2. The site displays the available languages (French, English, Spanish).
3. The user selects a language.
4. The site reloads the interface with all labels, menus, and messages localized in the selected language.

**Termination Rule (TR):** User continues navigating the application in the selected language

**Description (exception scenarios):**
1. Missing translation:
   - A specific label or message has no translation available in the selected language.
   - The site falls back to the default language (e.g. French) for that specific element only.