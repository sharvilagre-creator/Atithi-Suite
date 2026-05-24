# Communication Module Help

This help file explains each screen under **Communication** and how hotel admin, manager, or operations staff should use it.

Recommended setup order:

1. Configure **Provider Settings**.
2. Create **Templates**.
3. Configure **Rules**.
4. Configure **Reminders**.
5. Use **Manual Send** when a custom message is needed.
6. Monitor **Queue**, **Logs**, **In-app Notifications**, and **Dashboard**.

## Dashboard

Use the Dashboard to get a quick health view of notification activity.

Fields and cards:

| Item | Meaning | How to use |
| --- | --- | --- |
| Failed | Notifications that could not be sent | Open Queue or Logs and review provider errors. |
| Pending | Notifications waiting for dispatch | Check if workers/providers are running. |
| Sent Today | Notifications sent today | Use as daily delivery volume indicator. |
| Unread In-app | In-app notifications not yet read | Review staff/admin inbox activity. |
| Active Templates | Templates available for use | If low or zero, create templates first. |
| Active Rules | Rules that can trigger notifications | If zero, automatic notifications may not fire. |
| Enabled Reminders | Reminder schedules currently enabled | Use Reminders page to add or adjust schedules. |
| Skipped Today | Notifications intentionally skipped | Review if expected or caused by rules/preferences. |
| Queue Health | Healthy or needs review | If needs review, inspect failed queue records. |
| Channel Readiness | Email, SMS, WhatsApp, In-app, Push indicators | Confirm expected channels are configured. |

## Templates

Use Templates to define reusable message content for Email, SMS, WhatsApp, and In-app notifications.

Tabs:

| Tab | Purpose |
| --- | --- |
| Email Templates | Email subject and body templates. |
| SMS Templates | Short text templates for SMS. |
| WhatsApp Templates | WhatsApp message templates. |
| In-app Templates | Templates for admin/staff portal notifications. |

Filter fields:

| Field | Meaning | How to use |
| --- | --- | --- |
| Search | Finds templates by code or name | Enter part of a template code or name, then Search. |
| Template Type | Business purpose, such as booking confirmation | Select one type to narrow the list. |
| Channel | Email, SMS, WhatsApp, Push, or InApp | Use channel tabs for common filtering. |
| Status | Active or Inactive | Use Active for currently usable templates. |
| Hotel | Global or hotel-specific template | Select a hotel for property-specific templates. |

Template form fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Template Code | Unique code for the template | Use stable codes like `BOOKING_CONFIRMATION_EMAIL`. |
| Template Name | Human-readable name | Example: `Hotel Booking Confirmation Email`. |
| Template Type | Functional category | Match the notification event purpose. |
| Channel | Delivery channel | Email, SMS, WhatsApp, or InApp. |
| Language Code | Language/culture code | Example: `en`, `en-IN`, `hi-IN`. |
| Hotel | Scope of template | Use Global unless the wording is hotel-specific. |
| Status | Active or Inactive | Only Active templates should be used in live rules. |
| Is Default Template | Marks the default template for that type/channel | Use one default per common event/channel. |
| Subject | Email or in-app title | Usually blank for SMS. |
| Body | Main message text | Include variables such as `{{GuestName}}`. |
| Available Variables | Allowed merge fields | Add variables used in the subject/body. |

How to use:

1. Select the channel tab.
2. Click **Add Template**.
3. Enter code, name, type, channel, subject, and body.
4. Add allowed variables.
5. Save the template.
6. Use Rules or Manual Send to reference the template.

## Reminders

Use Reminders to schedule automatic notifications before or after hotel events.

Tabs:

| Tab | Purpose |
| --- | --- |
| Check-in Reminders | Remind guests before arrival. |
| Checkout Reminders | Remind guests before departure. |
| Payment Due Reminders | Remind guests or staff about pending payments. |
| Hold Expiry Reminders | Notify before booking holds expire. |
| No-show Reminders | Alert staff about pending no-show handling. |
| Housekeeping Reminders | Alert staff for cleaning task timing. |
| Maintenance Reminders | Alert staff for maintenance task timing. |
| Daily Manager Summary | Schedule daily summary delivery. |

Reminder setting fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Property for this schedule | Select the hotel that owns this reminder. |
| Channel | Delivery channel | Email, SMS, WhatsApp, Push, or InApp. |
| Recipient | Who receives the reminder | Guest, Staff, Manager, Department, User, etc. |
| Trigger | Event timing basis | Example: `BeforeCheckIn`, `BeforeCheckout`, `DailyTime`. |
| Offset Minutes | Minutes before/after trigger | `1440` means one day before. `0` means on the event time/date. |
| Save Setting | Saves the schedule | Creates or updates the reminder schedule. |

Daily Manager Summary fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Send Time | Local time to send summary | Example: `08:00 AM`. |
| Channel | Delivery channel | Email for detailed summaries; WhatsApp/SMS for short summaries. |
| Recipient Email | Email address for summary | Required when sending email to a direct address. |
| Save Summary | Saves manager summary schedule | Creates or updates the daily summary rule. |

How to use:

1. Select the reminder tab.
2. Select hotel and channel.
3. Confirm recipient, trigger, and offset minutes.
4. Click **Save Setting**.
5. Check the schedule table for the saved rule.

## In-app Notifications

Use In-app Notifications for messages shown inside the admin/staff portal.

Tabs:

| Tab | Purpose |
| --- | --- |
| Inbox | Review in-app notifications. |
| Staff Notifications | Review staff-facing alerts. |
| Broadcast Message | Send a direct in-app notification. |

Inbox and staff filter fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Filters notifications by hotel | Use All Hotels for cross-property view. |
| Priority | Low, Normal, High, Urgent | Use Urgent or High to find important alerts. |
| Read State | All, Unread, Read | Use Unread for pending attention. |
| Event Code | Business event code | Example: `BROADCAST_MESSAGE`. |
| Search | Applies the filters | Click Search after setting filters. |
| Clear | Resets filters | Returns to default list. |

Notification card fields:

| Field | Meaning |
| --- | --- |
| Title | Notification title. |
| User Id | Recipient user identifier. |
| Priority | Business priority. |
| Read/Unread | Whether the recipient has read it. |
| Message | Notification body. |
| Event Code | Source event. |
| Created Date | When it was created. |
| Deep Link | Optional route to open related screen. |
| Mark Read | Marks the notification as read. |

Broadcast fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Global or hotel-specific message | Use Global for all-system messages. |
| Recipient User Id | User who receives the notification | Required for direct user message. |
| Priority | Low, Normal, High, Urgent | Use Urgent only for time-sensitive alerts. |
| Event Code | Event/category for this notification | Example: `STAFF_NOTIFICATION`. |
| Deep Link | App route opened from notification | Example: `/admin/property/dashboard`. |
| Title | Notification title | Short and clear. |
| Message | Notification body | Avoid sensitive personal or payment data. |
| Send Broadcast | Creates the notification | Sends to in-app inbox. |

## Queue

Use Queue to monitor notifications waiting to be sent, failed, cancelled, skipped, or processing.

Tabs:

| Tab | Purpose |
| --- | --- |
| Pending | Messages waiting for dispatch. |
| Failed | Messages that failed and may need action. |
| Retry | Messages being processed/retried. |

Filter fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Event | Business event code | Example: `BOOKING_CONFIRMED`. |
| Channel | Delivery channel | Email, SMS, WhatsApp, Push, InApp. |
| Status | Queue state | Pending, Processing, Sent, Failed, Cancelled, Skipped. |
| Recipient | Email/mobile/user address | Search by recipient address. |
| Search | Applies filters | Use after entering filter values. |
| Clear | Resets filters | Returns to default list. |

Queue table fields:

| Field | Meaning |
| --- | --- |
| Schedule | Scheduled send time and created time. |
| Event | Business event code and related entity. |
| Channel | Delivery channel. |
| Recipient | Recipient name/type and address. |
| Status | Current queue status. |
| Attempts | Attempt count against maximum attempts. |
| Last Error | Latest provider or processing error. |
| View | Opens queued message details. |
| Retry | Queues the message for retry. |
| Cancel | Cancels the queued message. |
| Skip | Marks the message as skipped. |

How to use:

1. Start with the Failed tab if the dashboard shows failures.
2. Open View to inspect body/provider details.
3. Use Retry for temporary provider/network failures.
4. Use Cancel when the message should not be sent.
5. Use Skip when the message is intentionally ignored.

## Logs

Use Logs to review delivery history after notifications leave the queue.

Tabs:

| Tab | Purpose |
| --- | --- |
| All Logs | Combined delivery history. |
| Email Logs | Email delivery history. |
| SMS Logs | SMS delivery history. |
| WhatsApp Logs | WhatsApp delivery history. |
| In-app Logs | In-app delivery history. |

Filter fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Event | Business event code | Example: `PAYMENT_RECEIVED`. |
| Channel | Delivery channel | Use tabs for quick channel filtering. |
| Status | Delivery status | Sent, Delivered, Failed, Skipped, Cancelled. |
| Recipient | Email/mobile/user address | Search by recipient. |
| Search | Applies filters | Use after changing filters. |
| Clear | Resets filters | Returns to default list. |

Log table fields:

| Field | Meaning |
| --- | --- |
| Date | Created, delivered, or failed timestamp. |
| Event | Business event and subject. |
| Channel | Delivery channel. |
| Recipient | Recipient name/type and address. |
| Status | Delivery result. |
| Provider | Provider name and provider message id. |
| Related Entity | Booking, payment, room, task, or other linked entity. |
| Error | Provider/processing error, if any. |
| View | Opens full log details. |
| Resend | Creates a new queue entry from the log. |

How to use:

1. Use channel tabs to narrow history.
2. Filter by event or recipient.
3. Open failed logs to see provider errors.
4. Use Resend only when the original notification should be sent again.

## Manual Send

Use Manual Send for one-off messages that are not automatically triggered by rules.

Tabs:

| Tab | Purpose |
| --- | --- |
| Send Email | Send a manual email. |
| Send SMS | Send a manual SMS. |
| Send WhatsApp | Send a manual WhatsApp message. |
| Send In-app Notification | Send a manual in-app notification. |

Composer fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Global or hotel-specific context | Select hotel when message belongs to a property. |
| Template | Optional template | Select a template to fill subject/message. |
| Recipient Type | Guest, Customer, Staff, Manager, etc. | Helps categorize the recipient. |
| Recipient Email/Mobile/Address | Destination address | Required. Label changes by channel. |
| Recipient Name | Display name | Optional, useful for logs. |
| Recipient User Id | Internal user id | Useful for in-app notifications. |
| Related Entity Type | Linked module/entity | Example: `Booking`, `Payment`, `Room`. |
| Related Entity Id | Id of linked record | Useful for audit/history. |
| Subject | Email or in-app subject/title | Disabled for SMS. |
| Message | Message body | Required. Keep SMS short. |
| Variables | Key-value pairs for templates | Use one per line, e.g. `GuestName=Raj`. |
| Send | Queues the notification | Result appears after submit. |

Send Summary:

| Item | Meaning |
| --- | --- |
| Channel | Current selected channel. |
| Recipient | Destination entered by user. |
| Template | Selected template code or No Template. |
| Message Length | Current message character count. |
| Recipient Type | Guest/staff/customer category. |
| Scope | Global or hotel-specific. |

How to use:

1. Select channel tab.
2. Choose hotel and template if needed.
3. Enter recipient address and message.
4. Add variables if the template uses them.
5. Click **Send**.
6. Check Queue and Logs for delivery status.

## Provider Settings

Use Provider Settings to configure channel provider metadata.

Tabs:

| Tab | Purpose |
| --- | --- |
| Email Provider | SMTP, SendGrid, SES, etc. |
| SMS Provider | Twilio, MSG91, or local SMS provider. |
| WhatsApp Provider | WhatsApp Business provider. |
| Push Provider | FCM or APNs metadata for future push use. |

Provider fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Global or hotel-specific provider | Use Global as default provider. |
| Provider Name | Provider display/name key | Example: `SMTP`, `Twilio`, `Meta`, `FCM`. |
| Environment | Sandbox or Production | Use Sandbox for testing, Production for live. |
| API Base URL | Provider API URL | Optional for SMTP; useful for REST providers. |
| API Key Reference | Secret manager/key-vault reference | Do not enter raw API keys if using secret storage. |
| Secret Reference | Secret/password/token reference | Store only references, not plain secrets. |
| Sender Name | Sender display name | Example: hotel name. |
| Sender Email | Email sender address | Needed for email providers. |
| Sender Phone | SMS/WhatsApp sender phone | Needed for phone-based providers. |
| Status | Active or Inactive | Inactive providers should not be used. |
| Enabled | Enables provider | Turn off to temporarily disable sending. |
| Save Provider | Saves configuration | Creates or updates provider metadata. |
| New Provider | Clears form | Start entering a new provider. |

Saved provider table:

| Field | Meaning |
| --- | --- |
| Channel | Provider channel. |
| Provider | Provider name and API URL. |
| Environment | Sandbox or Production. |
| Sender | Sender name/email/phone. |
| Secret Reference | Saved secret reference. |
| Status | Active/Disabled state. |

How to use:

1. Select provider channel.
2. Enter provider name and environment.
3. Enter API URL and secret references.
4. Enter sender details.
5. Confirm Enabled and Status.
6. Save provider.

## Rules

Use Rules to control which events create notifications, which channels are used, and who receives them.

Tabs:

| Tab | Purpose |
| --- | --- |
| Event Rules | Decide which events trigger notifications. |
| Channel Rules | Decide which channel is used per event. |
| Recipient Rules | Decide who receives each notification. |
| Housekeeping Alert Rules | Rules for housekeeping task alerts. |
| Maintenance Alert Rules | Rules for maintenance issue alerts. |

Rule fields:

| Field | Meaning | Usage |
| --- | --- | --- |
| Hotel | Hotel that owns the rule | Required. |
| Event Code | Event that triggers rule | Example: `BOOKING_CONFIRMED`, `PAYMENT_RECEIVED`. |
| Channel | Delivery channel | Email, SMS, WhatsApp, Push, InApp. |
| Recipient | Recipient category | Guest, Staff, Manager, Department, User, etc. |
| Timing | Immediate or Delayed | Immediate sends as soon as event is queued. |
| Delay Minutes | Delay before sending | Used only when Timing is Delayed. |
| Template Id | Optional template id | Use when a specific template should be used. |
| Status | Active or Inactive | Inactive rules should not trigger sends. |
| Enabled | Turns rule on/off | Disable without deleting. |
| Save Rule | Saves rule | Creates or updates the rule. |
| New Rule | Clears form | Start a new rule. |

Rules table:

| Field | Meaning |
| --- | --- |
| Event | Event code and hotel id. |
| Channel | Delivery channel. |
| Recipient | Recipient category. |
| Timing | Immediate or delayed minutes. |
| Template | Linked template id, if configured. |
| Status | Active/Disabled state. |
| Edit | Loads rule into form. |

How to use:

1. Select the rule tab.
2. Select hotel.
3. Enter event code.
4. Select channel and recipient.
5. Choose timing and delay.
6. Optionally enter template id.
7. Save rule.
8. Confirm the rule appears in the table.

## Common Event Code Examples

| Event Code | Typical Use |
| --- | --- |
| `BOOKING_CONFIRMED` | Booking confirmation to guest. |
| `BOOKING_CANCELLED` | Cancellation confirmation. |
| `PAYMENT_RECEIVED` | Payment receipt message. |
| `CHECKIN_REMINDER` | Reminder before guest arrival. |
| `CHECKOUT_REMINDER` | Reminder before guest departure. |
| `PAYMENT_DUE_REMINDER` | Pending balance reminder. |
| `HOLD_EXPIRY_REMINDER` | Booking hold expiry alert. |
| `NO_SHOW_PENDING_REMINDER` | Staff alert for no-show processing. |
| `HOUSEKEEPING_TASK_OVERDUE` | Housekeeping overdue alert. |
| `MAINTENANCE_REQUEST_OVERDUE` | Maintenance overdue alert. |
| `DAILY_MANAGER_SUMMARY` | Daily summary notification. |

## Operational Tips

- Configure providers before enabling rules or reminders.
- Keep SMS short and avoid sensitive data.
- Use WhatsApp templates approved by the provider where required.
- Use In-app for staff/admin alerts that should remain visible in the portal.
- Use Queue for current processing state.
- Use Logs for historical delivery proof and resend actions.
- Prefer storing secret references instead of raw API secrets.
- Disable rules/providers instead of deleting when temporarily pausing notifications.
