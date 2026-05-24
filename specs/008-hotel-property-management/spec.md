# Feature Specification: Hotel Property Management

**Feature Branch**: `008-hotel-property-management`  
**Created**: 2026-05-03  
**Status**: Draft  
**Input**: User description: "Design the Property Management Hotels / Properties module using HotelTables.sql, including the hotel list, add hotel wizard, field layout, validation rules, duplicate-field cleanup, MVP tabs, advanced edit sections, related amenities, media, notifications, integrations, departments, staff access, and review/save behavior."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Browse and Manage Hotels (Priority: P1)

An authorized property administrator opens Property Management, reviews hotels in a searchable list, and performs common hotel actions without seeing duplicate or system-managed fields.

**Why this priority**: Hotel setup is the entry point for room types, rooms, billing, operations, and staff access. Users need a reliable hotel list before they can maintain individual properties.

**Independent Test**: Sign in as an authorized property administrator, open Property Management > Hotels / Properties, search and filter the list, and verify the available grid columns and actions.

**Acceptance Criteria**:

1. **Given** an authorized property administrator is signed in, **When** the user opens Property Management, **Then** Hotels / Properties is available.
2. **Given** the hotel list is open, **When** hotels exist, **Then** the grid shows Hotel Code, Hotel Name, Property Type, Star Rating, City, Primary Phone, Primary Email, Default Currency, Status, Default Hotel, Created On, and Actions.
3. **Given** the hotel list is open, **When** the user searches by hotel code or hotel name, **Then** matching hotels are shown and non-matching hotels are hidden.
4. **Given** the hotel list is open, **When** the user applies Owner, Property Type, City, Status, Is Default Hotel, or Star Rating filters, **Then** the list reflects the selected filters.
5. **Given** a hotel row is shown, **When** the user opens row actions, **Then** View, Edit, Activate or Inactivate, Set as Default, Manage Amenities, Manage Photos, Manage Staff Access, and Delete or Soft Delete actions are available according to permission and hotel state.
6. **Given** the list or form displays hotel identity fields, **When** duplicate schema fields exist, **Then** the user sees Hotel Name, Status, and Created On only once and never sees duplicate labels for Name, Is Active, or Created At.

---

### User Story 2 - Add a Hotel with MVP Wizard (Priority: P1)

An administrator creates a professional first-version hotel record through a six-tab wizard covering basic details, address and contact, operations and policy, billing and tax, number sequences, amenities and media, and review.

**Why this priority**: The MVP wizard captures the minimum complete hotel setup needed before room type and room setup work can begin.

**Independent Test**: Open Add Hotel, complete the required fields across the six MVP tabs, review the summary, save the hotel, and confirm the saved hotel appears in the hotel list.

**Acceptance Criteria**:

1. **Given** the administrator opens Add Hotel, **When** the wizard loads, **Then** the tabs appear as Basic Details, Address & Contact, Operations & Policy, Billing & Tax, Number Sequences, Amenities & Media, and Review & Save.
2. **Given** the Basic Details tab is open, **When** the administrator enters hotel identity details, **Then** the form captures Hotel Code, Hotel Name, Legal Name, Property Type, Star Rating, Description, Established Year, Default Currency, Time Zone, Default Language, Is Default Hotel, Status, and Remarks.
3. **Given** the Address & Contact tab is open, **When** the administrator enters address and contact details, **Then** the form captures one physical address plus Primary Phone, Primary Email, Reservation Email, WhatsApp Number, Website URL, and Contact Person Name.
4. **Given** the Operations & Policy tab is open, **When** the administrator enters operational and booking policy details, **Then** the form captures default check-in and checkout times from operational settings and does not show the legacy hotel check-in or checkout fields separately.
5. **Given** the Billing & Tax tab is open, **When** the administrator enters billing details, **Then** tax fields appear only when Tax Applicable is selected and advance percentage appears only when Advance Payment Required is selected.
6. **Given** the Number Sequences tab is open, **When** the administrator reviews booking and invoice numbering, **Then** Booking and Invoice sequences are required and sequence previews update when sequence values change.
7. **Given** the Amenities & Media tab is open during Add Hotel, **When** media upload is not yet possible because the hotel is unsaved, **Then** the user can select amenities and can see media placeholders with clear post-save upload behavior.
8. **Given** required fields are missing, **When** the administrator attempts Save & Activate, **Then** the form blocks activation and offers Save as Draft when enough draft information is present.

---

### User Story 3 - Validate Hotel Setup Data (Priority: P1)

An administrator receives clear validation while entering hotel, address, contact, operation, policy, billing, tax, and number sequence data.

**Why this priority**: Hotel setup affects booking, billing, taxes, guest communications, and room setup. Invalid hotel data must be caught before it reaches operational workflows.

**Independent Test**: Enter invalid values in each wizard tab, verify field-level messages, correct the values, and complete the save.

**Acceptance Criteria**:

1. **Given** Hotel Code is blank, too long, contains unsupported characters, or duplicates an existing hotel, **When** the administrator leaves the field or saves, **Then** a clear validation message is shown.
2. **Given** Established Year is outside 1800 through the current year, **When** the administrator saves, **Then** the save is blocked.
3. **Given** Latitude or Longitude is outside the valid geographic range, **When** the administrator saves, **Then** the invalid field is identified.
4. **Given** Primary Email or Website URL is invalid, **When** the administrator saves, **Then** the invalid contact field is identified.
5. **Given** Maximum Booking Nights is less than Minimum Booking Nights, **When** the administrator saves, **Then** the save is blocked.
6. **Given** Children Allowed is cleared, **When** the policy section is displayed, **Then** Child Age Limit is disabled and not required.
7. **Given** ID Proof Required is cleared, **When** the policy section is displayed, **Then** ID Proof Required At is disabled and not required.
8. **Given** Default Advance Percentage is entered, **When** the administrator saves, **Then** the value must be between 0 and 100.
9. **Given** a tax registration Effective To date is earlier than Effective From, **When** the administrator saves, **Then** the date range is rejected.
10. **Given** duplicate number sequence types are entered for the same hotel, **When** the administrator saves, **Then** the duplicate sequence is rejected.

---

### User Story 4 - Configure Advanced Hotel Details After Save (Priority: P2)

After creating a hotel, an administrator edits advanced hotel setup areas such as multiple addresses, contacts, tax registrations, number sequences, amenities, media, notifications, integrations, departments, and staff access.

**Why this priority**: Advanced setup is important for complete operations, but it depends on the hotel record already existing.

**Independent Test**: Save a hotel, open Edit Hotel, update each advanced tab independently, and verify the changes persist without requiring unrelated tabs to be saved again.

**Acceptance Criteria**:

1. **Given** a hotel exists, **When** the administrator opens Edit Hotel, **Then** the available sections are Basic Details, Addresses, Contacts, Operations, Booking Policy, Billing Settings, Tax Registrations, Number Sequences, Amenities, Media, Notifications, Integrations, Departments, and Staff Access.
2. **Given** the Addresses section is open, **When** the administrator adds billing, corporate, or mailing addresses, **Then** each address captures Address Type, Address Line 1, Address Line 2, Landmark, City, State, Country, Postal Code / PIN Code, Latitude, Longitude, Map URL, Is Primary, and Status.
3. **Given** the Contacts section is open, **When** the administrator adds contact rows, **Then** supported contact types include Primary Phone, Alternate Phone, WhatsApp, Primary Email, Reservation Email, Support Email, Website, and Manager Mobile.
4. **Given** the Media section is open for a saved hotel, **When** the administrator uploads allowed media files, **Then** logo, invoice logo, header image, and gallery image assets can be stored with preview, alt text, display order, primary flag, status, and actions.
5. **Given** the Integrations section is open, **When** the administrator configures a provider, **Then** actual secret values are not displayed and only masked values or secret references are shown.
6. **Given** Staff Access is opened, **When** the administrator assigns staff, **Then** the user can select a user, employee ID, department, designation, hotel access flag, primary hotel flag, and status.

---

### User Story 5 - Review and Continue Setup (Priority: P2)

An administrator reviews all captured hotel details before saving and then continues to the next logical setup workflow.

**Why this priority**: A review step reduces setup errors and the next-step redirect helps users continue setup in the correct order.

**Independent Test**: Complete the add hotel wizard, open Review & Save, verify the summary, save with each allowed save action, and confirm the post-save navigation option.

**Acceptance Criteria**:

1. **Given** the Review & Save tab is open, **When** required setup details are available, **Then** the summary shows Basic, Address, Contacts, Operations, Billing, Amenities, and Status details.
2. **Given** the administrator chooses Save as Draft, **When** the save succeeds, **Then** the hotel is available in Draft status and can be edited later.
3. **Given** the administrator chooses Save & Activate, **When** all activation-required fields are valid, **Then** the hotel is saved in Active status.
4. **Given** the administrator chooses Save & Add Rooms or Save & Add Room Types, **When** the hotel save succeeds, **Then** the user is taken to the selected next setup area.
5. **Given** the hotel is saved from the add wizard without a specific next action, **When** the save succeeds, **Then** the recommended next step is Room Type Master because room types depend on the hotel.

### Edge Cases

- A hotel code is auto-generated but the user edits it before save.
- The generated hotel code already exists because another user saved first.
- A hotel is set as default while another default hotel already exists.
- A user attempts to activate a hotel with missing activation-required fields.
- The schema contains both Name and HotelName, and only HotelName is shown in user-facing forms.
- The schema contains both IsActive and Status, and only Status is shown in user-facing forms.
- The schema contains both CreatedAt and CreatedOnUtc, and only Created On from CreatedOnUtc is shown in user-facing list or view contexts.
- The schema contains both Pincode and PostalCode, and only Postal Code / PIN Code from PostalCode is shown in user-facing forms.
- Operational defaults exist in both hotel identity and operational settings, and only Default Check-in Time and Default Checkout Time from operational settings are shown.
- The user navigates away with unsaved wizard changes.
- A child table save fails after the core hotel information has passed validation.
- A selected dropdown value becomes inactive while the form is open.
- Media upload includes unsupported file type, oversized file, duplicate file, or more than the recommended gallery limit.
- An integration requires secrets, but the user attempts to enter or view raw secret values.
- A staff assignment references an inactive user or department.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a Property Management menu with Hotels / Properties as the hotel setup entry point.
- **FR-002**: System MUST provide a hotel list with Hotel Code, Hotel Name, Property Type, Star Rating, City, Primary Phone, Primary Email, Default Currency, Status, Default Hotel, Created On, and Actions columns.
- **FR-003**: System MUST let users search hotels by Hotel Code or Hotel Name.
- **FR-004**: System MUST let users filter hotels by Owner, Property Type, City, Status, Is Default Hotel, and Star Rating.
- **FR-005**: System MUST provide hotel list actions for Add Hotel, View, Edit, Activate, Inactivate, Set as Default, Manage Amenities, Manage Photos, Manage Staff Access, and Delete or Soft Delete according to permission and hotel state.
- **FR-006**: System MUST not show duplicate hotel fields in user-facing forms or grids. HotelName, Status, and CreatedOnUtc are the user-facing sources for hotel name, status, and created date.
- **FR-007**: System MUST not show HotelId, OwnerId, Name, IsActive, CreatedAt, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted, DeletedBy, DeletedOnUtc, or RowVersion on Add Hotel forms.
- **FR-008**: System MUST show audit and system-managed fields only on view or audit contexts where they help explain saved history.
- **FR-009**: System MUST provide an Add Hotel wizard with the MVP tabs Basic Details, Address & Contact, Operations & Policy, Billing & Tax, Number Sequences, Amenities & Media, and Review & Save.
- **FR-010**: System MUST support a fuller edit experience after hotel creation with Basic Details, Addresses, Contacts, Operations, Booking Policy, Billing Settings, Tax Registrations, Number Sequences, Amenities, Media, Notifications, Integrations, Departments, and Staff Access sections.
- **FR-011**: System MUST capture Basic Details fields: Hotel Code, Hotel Name, Legal Name, Property Type, Star Rating, Established Year, Description, Default Currency, Time Zone, Default Language, Is Default Hotel, Display Order, Status, and Remarks.
- **FR-012**: System MUST require Hotel Code, Hotel Name, Property Type, Default Currency, Time Zone, Default Language, and Status for company-standard MVP hotel setup.
- **FR-013**: System MUST auto-generate Hotel Code and allow authorized users to edit it before saving.
- **FR-014**: System MUST validate Hotel Code as required, unique, 30 characters or fewer, and limited to uppercase letters, numbers, hyphen, and underscore.
- **FR-015**: System MUST validate Hotel Name as required and 200 characters or fewer.
- **FR-016**: System MUST validate Star Rating from 1 through 5 when entered.
- **FR-017**: System MUST validate Established Year from 1800 through the current year when entered.
- **FR-018**: System MUST validate Default Currency as exactly 3 characters and Default Language as 10 characters or fewer.
- **FR-019**: System MUST allow hotel Status values Draft, Active, Inactive, and Suspended.
- **FR-020**: System MUST capture one physical address during Add Hotel and allow additional address rows after the hotel is saved.
- **FR-021**: System MUST capture Address Type, Address Line 1, Address Line 2, Landmark, City, State, Country, Postal Code / PIN Code, Latitude, Longitude, Map URL, Is Primary, and Status for hotel addresses.
- **FR-022**: System MUST use only Postal Code / PIN Code as the user-facing label and MUST not show Pincode and PostalCode as separate fields.
- **FR-023**: System MUST require Address Line 1, City, State, Country, and Postal Code / PIN Code for MVP hotel setup.
- **FR-024**: System MUST validate Address Line 1 at 300 characters or fewer, City at 100 characters or fewer, State at 100 characters or fewer, Country at 100 characters or fewer, and Postal Code / PIN Code at 20 characters or fewer.
- **FR-025**: System MUST validate Latitude from -90 through 90 and Longitude from -180 through 180 when entered.
- **FR-026**: System MUST capture simplified Add Hotel contacts: Primary Phone, Primary Email, Reservation Email, WhatsApp Number, Website URL, and Contact Person Name.
- **FR-027**: System MUST convert simplified contact fields into contact rows with contact types PrimaryPhone, PrimaryEmail, ReservationEmail, WhatsApp, and Website.
- **FR-028**: System MUST allow advanced contact rows after save with Contact Type, Contact Value, Contact Person Name, Department, Is Primary, Is Verified, Display Order, and Status.
- **FR-029**: System MUST require Primary Phone and Primary Email for MVP hotel setup.
- **FR-030**: System MUST validate Primary Phone at 30 characters or fewer, Primary Email as a valid email at 254 characters or fewer, and Website URL as a valid URL when entered.
- **FR-031**: System MUST capture operational fields: Default Check-in Time, Default Checkout Time, Early Check-in Allowed, Late Checkout Allowed, Minimum Booking Nights, Maximum Booking Nights, Advance Booking Days, Same Day Booking Allowed, Auto Room Assignment, Overbooking Allowed, Housekeeping Required Before Check-in, Default Room Status on Checkout, and Status.
- **FR-032**: System MUST show Default Check-in Time and Default Checkout Time from operational settings and MUST not show the legacy hotel CheckInTime and CheckOutTime as separate Add Hotel fields.
- **FR-033**: System MUST default check-in time to 14:00, checkout time to 11:00, minimum booking nights to 1, same day booking allowed to Yes, overbooking allowed to No, housekeeping required before check-in to Yes, default room status on checkout to Dirty, and operational status to Active unless the user changes allowed values.
- **FR-034**: System MUST require Default Check-in Time, Default Checkout Time, Minimum Booking Nights, Same Day Booking Allowed, Overbooking Allowed, Housekeeping Required Before Check-in, and Default Room Status on Checkout for MVP hotel setup.
- **FR-035**: System MUST validate Minimum Booking Nights as at least 1, Maximum Booking Nights as blank or at least Minimum Booking Nights, and Advance Booking Days as blank or at least 0.
- **FR-036**: System MUST capture booking policy fields: ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Child Age Limit, Pets Allowed, Smoking Allowed, Unmarried Couples Allowed, Local ID Allowed, Default Cancellation Policy, Default No-show Policy, Terms and Conditions, Privacy Policy Text, and Status.
- **FR-037**: System MUST require ID Proof Required, ID Proof Required At when ID proof is required, and Minimum Guest Age for MVP hotel setup.
- **FR-038**: System MUST allow ID Proof Required At values Booking, CheckIn, and Both.
- **FR-039**: System MUST disable Child Age Limit when Children Allowed is false.
- **FR-040**: System MUST disable ID Proof Required At when ID Proof Required is false.
- **FR-041**: System MUST capture billing fields: Default Payment Method, Tax Applicable, Default Tax Profile, Advance Payment Required, Default Advance Percentage, Allow Pay at Hotel, Allow Online Payment, Allow Partial Payment, Invoice Footer Text, Receipt Footer Text, and Status.
- **FR-042**: System MUST require Tax Applicable, Allow Pay at Hotel, Allow Online Payment, and Allow Partial Payment for MVP hotel setup.
- **FR-043**: System MUST require Default Tax Profile only when Tax Applicable is true.
- **FR-044**: System MUST require Default Advance Percentage only when Advance Payment Required is true and MUST validate it from 0 through 100.
- **FR-045**: System MUST capture tax registration fields: Tax Registration Type, Tax Registration Number, Business ID Type, Business ID Number, Legal Billing Name, Place of Supply, State Code, Effective From, Effective To, Is Default, and Status.
- **FR-046**: System MUST support tax registration types GST, VAT, SalesTax, TourismTax, ServiceTax, PAN, FSSAI, and TradeLicense.
- **FR-047**: System MUST validate Effective To as greater than or equal to Effective From when both tax registration dates are entered.
- **FR-048**: System MUST not require tax registration number in the first MVP release.
- **FR-049**: System MUST capture number sequence rows for Booking, Invoice, Receipt, Refund, CreditNote, Guest, and Payment where configured.
- **FR-050**: System MUST require Booking and Invoice number sequences for MVP hotel setup.
- **FR-051**: System MUST capture Sequence Type, Prefix, Suffix, Starting Number, Current Number, Number Length, Reset Frequency, Last Reset Date, Format Preview, and Status for number sequences.
- **FR-052**: System MUST support Reset Frequency values Never, Yearly, Monthly, and Daily.
- **FR-053**: System MUST default Booking prefix to BK, Invoice prefix to INV, Receipt prefix to RCT, Refund prefix to RF, number length to 6, current number to 0, starting number to 1, and reset frequency to Yearly for company-standard setup.
- **FR-054**: System MUST show sequence format preview immediately when sequence values change.
- **FR-055**: System MUST validate Starting Number as at least 1, Current Number as at least 0, Number Length from 3 through 10, and one unique Sequence Type per hotel.
- **FR-056**: System MUST display amenities grouped by category and save selected amenities with Is Available, Is Free, Charge Amount, Description, Display Order, and Status.
- **FR-057**: System MUST set Charge Amount to zero or disable it when an amenity is free.
- **FR-058**: System MUST require Charge Amount when an amenity is not free.
- **FR-059**: System MUST support media asset types HotelLogo, InvoiceLogo, Favicon, HeaderImage, GalleryImage, ExteriorPhoto, ReceptionPhoto, RestaurantPhoto, and PoolPhoto.
- **FR-060**: System MUST allow only jpg, jpeg, png, and webp media files for hotel media.
- **FR-061**: System MUST limit logo files to 2 MB, gallery images to 5 MB each, and gallery images to 20 images unless a later release changes the limit.
- **FR-062**: System MUST store media references and metadata rather than image binary in the hotel setup record.
- **FR-063**: System MUST support notification settings for booking confirmation email, SMS, WhatsApp, check-in reminder, checkout reminder, cancellation notification, sender email name, reply-to email, SMS sender ID, WhatsApp business number, and status.
- **FR-064**: System MUST treat notification settings as advanced settings in MVP unless explicitly opened after hotel creation.
- **FR-065**: System MUST support integration settings for Payment Gateway, Google Maps, Channel Manager, OTA, Email Provider, SMS Provider, and WhatsApp Provider.
- **FR-066**: System MUST not show actual integration secrets and MUST show only masked values or secret references.
- **FR-067**: System MUST support default departments FRONT_OFFICE, HOUSEKEEPING, MAINTENANCE, ACCOUNTS, RESERVATION, SALES, and MANAGEMENT after hotel creation.
- **FR-068**: System MUST support staff access assignment after hotel creation and MUST not require staff assignment during Add Hotel.
- **FR-069**: System MUST show a Review & Save summary for Basic, Address, Contacts, Operations, Billing, Amenities, and Status before final save.
- **FR-070**: System MUST provide Save as Draft, Save & Activate, Save & Add Rooms, Save & Add Room Types, and Cancel actions from the review step.
- **FR-071**: System MUST recommend Room Type Master as the next setup step after saving a hotel.
- **FR-072**: System MUST warn users before discarding unsaved changes in the add wizard or edit sections.
- **FR-073**: System MUST show clear field-level messages for user-correctable validation failures and clear screen-level messages for save, upload, or permission failures.
- **FR-074**: System MUST save Add Hotel wizard information as one complete hotel setup operation so the hotel and selected child setup rows are not left partially saved from the user's perspective.
- **FR-075**: System MUST allow tab-wise save behavior for Edit Hotel after the hotel has already been created.
- **FR-076**: If service contracts change to support these screens, user-facing contract documentation MUST be updated with request fields, response fields, authorization behavior, and error behavior.
- **FR-077**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be enforced outside the user interface.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Existing hotel setup tables are expected to support this module; any missing constraints, lookup data, media storage rules, or audit support MUST be identified during planning before implementation starts.
- **OR-002**: Hotel Code uniqueness and one unique number sequence type per hotel MUST be protected at the system-of-record level in addition to user-facing validation.
- **OR-003**: Add Hotel save MUST leave hotel setup data consistent if any child setup section fails to save.
- **OR-004**: Activation, inactivation, default-hotel changes, soft delete, staff access, integration settings, media changes, and number sequence changes MUST be auditable where the existing audit model supports it.
- **OR-005**: Media upload failure MUST not corrupt hotel setup data or previously saved media.
- **OR-006**: The hotel list MUST handle large hotel counts through search, filtering, and paging or equivalent list controls.
- **OR-007**: Raw integration secrets MUST not be stored or displayed as normal hotel setup text.

### Key Entities *(include if feature involves data)*

- **Hotel**: The core property record containing hotel code, hotel name, legal name, property type, star rating, currency, time zone, language, default-hotel flag, display order, status, description, and remarks.
- **Hotel Address**: A physical, billing, corporate, or mailing address for a hotel, including primary flag, postal details, optional map coordinates, and status.
- **Hotel Contact**: A typed contact method for a hotel, such as phone, email, WhatsApp, website, or manager mobile, with optional person, department, verification, display order, and status.
- **Hotel Operational Settings**: Default operational behavior for check-in, checkout, booking length, same-day booking, room assignment, overbooking, housekeeping requirement, and checkout room status.
- **Hotel Booking Policy Settings**: Guest eligibility and policy rules such as ID proof, guest age, children, pets, smoking, couple policy, local ID, cancellation policy, no-show policy, terms, privacy policy, and status.
- **Hotel Billing Settings**: Payment, tax, advance payment, pay-at-hotel, online payment, partial payment, invoice footer, receipt footer, and status settings.
- **Hotel Tax Registration**: One tax or business registration for a hotel, including registration type, registration number, legal billing identity, place of supply, state code, effective dates, default flag, and status.
- **Hotel Number Sequence**: A hotel-specific numbering rule for bookings, invoices, receipts, refunds, credit notes, guests, or payments.
- **Hotel Amenity**: A selected amenity for a hotel, including availability, free-or-paid behavior, charge amount, description, display order, and status.
- **Hotel Media Asset**: A logo, invoice logo, favicon, header image, gallery image, or property photo associated with a hotel.
- **Hotel Notification Settings**: Guest notification behavior and sender identity settings for booking, check-in, checkout, cancellation, email, SMS, and WhatsApp.
- **Hotel Integration Settings**: A provider connection configuration for payments, maps, channel managers, OTAs, email, SMS, or WhatsApp using references rather than raw secrets.
- **Hotel Department**: A hotel-specific department such as Front Office, Housekeeping, Maintenance, Accounts, Reservation, Sales, or Management.
- **Hotel Staff Assignment**: A user's access relationship to a hotel, including employee ID, department, designation, hotel access, primary hotel flag, and status.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach the Hotels / Properties list from Property Management in no more than two navigation actions.
- **SC-002**: The hotel list shows the required grid columns and filters in 100% of acceptance-test sessions.
- **SC-003**: 100% of Add Hotel acceptance tests show the six MVP wizard tabs in the specified order.
- **SC-004**: An administrator can create a valid draft hotel in under 5 minutes during acceptance testing.
- **SC-005**: An administrator can create and activate a valid hotel in under 8 minutes during acceptance testing when lookup data is available.
- **SC-006**: 100% of duplicate Hotel Code attempts are blocked before or during save with a clear user-facing message.
- **SC-007**: 100% of required-field validation failures identify the field that needs correction.
- **SC-008**: 100% of tested conditional fields are hidden or disabled according to Tax Applicable, Advance Payment Required, Children Allowed, ID Proof Required, and amenity free-or-paid state.
- **SC-009**: 100% of tested number sequence changes update the preview before save.
- **SC-010**: 100% of tested Add Hotel saves either complete all selected setup sections or leave the user with a clear failure message and no misleading success state.
- **SC-011**: 90% of acceptance-test users can complete Add Hotel without developer or database administrator support.
- **SC-012**: Hotel list search and filters return visible results or a clear empty state within 2 seconds under normal operating conditions.

## Assumptions

- The first release uses the six-tab MVP Add Hotel wizard, while the larger detailed tab set is available for edit and advanced post-create configuration.
- Default country is India, default currency is INR, default language is English, and default time zone is Asia/Kolkata unless system-level setup provides different defaults.
- Lookup values for property type, currency, time zone, language, payment methods, tax profiles, cancellation policies, no-show policies, departments, users, and amenities are available or will be planned as dependencies.
- Media upload can be selected during Add Hotel only where the product supports temporary uploads; otherwise, media is uploaded immediately after the hotel is saved.
- Staff access, integrations, departments, notifications, and additional address/contact rows are post-create setup areas and are not required to activate MVP hotel setup unless the business later changes activation rules.
- Soft delete is the expected removal behavior for hotel setup data that may have operational history.
- Room Type Master is the recommended next setup area after hotel save because room types depend on a hotel.
