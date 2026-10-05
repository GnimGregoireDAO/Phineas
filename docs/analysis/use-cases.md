# Use Cases — Narrative Description

> Project: Phineas — Dealership Operations Management
> Related document: [`requirements.md`](./requirements.md)

---

## Use Case: Log In

**Actors:** Sales/F&A Director, Sales Advisor, Mechanic/Preparer

**Objective:** Allow a staff member to log into their existing account

**Initiation Rule (IR):** User enters their credentials in the login form

**Description (nominal scenario):**
1. The site displays the login page.
2. The user enters their username/email and password in the login form.
4. The user clicks the "Log In" button.
5. The site verifies the entered credentials.
6. The credentials are correct.
7. The user is logged in and redirected to their role-specific dashboard.

**Termination Rule (TR):** User is redirected to their dashboard

**Description (exception scenarios):**
1. Incorrect credentials:
   - The user enters incorrect credentials.
   - The site displays an error message and asks the user to verify their credentials.
   - The user re-enters their credentials and clicks "Log In" again.
   - The site re-verifies the information.
2. Account does not exist:
   - The user enters a username or email not found in the database.
   - The site displays a message indicating the account does not exist.
   - The user contacts the Director to request an account, or checks the entered information.
3. Forgotten password:
   - The user clicks the "Forgot Password" link.
   - The site asks the user to enter their email for password recovery.
   - The user enters their email and clicks "Send".
   - The site sends a password recovery email to the provided address.

**Description (alternative scenarios):**
1. Login with two-factor authentication:
   - The user enters their credentials in the login form.
   - The site asks the user to enter a validation code sent to their phone or email.
   - The user enters the validation code and clicks "Validate".
   - The site verifies the code and logs the user into their account.
   - The user is redirected to their dashboard.

---

## Use Case: Create Staff Account

**Actors:** Sales/F&A Director

**Objective:** Allow the Director to create accounts for new staff members (Sales Advisor, Mechanic/Preparer) and assign them a role

**Initiation Rule (IR):** Director clicks the "Add Employee" button on the account management page

**Description (nominal scenario):**
1. The Director logs into their account.
2. The site displays the Dashboard; the Director clicks the "Manage Accounts" navigation link.
3. The site displays the list of existing staff accounts.
4. The Director clicks the "Create Account" button.
5. The Director enters the new employee's information and selects their role (Sales Advisor or Mechanic/Preparer).
6. The Director clicks "Create".
7. The site validates the information, creates the account, assigns the selected role, and sends login credentials to the new employee's email.

**Termination Rule (TR):** Director is redirected to the staff accounts list, which now includes the new account

**Description (exception scenarios):**
1. Incomplete or incorrect information:
   - The Director enters incomplete or incorrect information.
   - The site displays an error message and asks the Director to correct the information.
   - The Director corrects the information and clicks "Create" again.
2. Account already exists:
   - The Director enters an email already associated with an existing account.
   - The site displays a message indicating the account already exists.
   - The Director verifies the information or edits the existing account instead.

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