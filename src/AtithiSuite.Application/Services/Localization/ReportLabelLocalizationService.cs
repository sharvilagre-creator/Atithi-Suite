using System.Globalization;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services.Localization;

public interface IReportLabelLocalizationService
{
    string ResolveLanguageCode(string? languageCode = null);
    string Message(string key, string fallback, string? languageCode = null);
    string Label(string key, string fallback, string? languageCode = null);
    string StatusLabel(string statusDomain, string? status, string? languageCode = null);
    IReadOnlyDictionary<string, string> DocumentLabels(string documentType, string? languageCode = null);
    ReportResult LocalizeReport(ReportResult result, string? languageCode = null);
    IReadOnlyDictionary<string, string> ExportHeaders(ReportResult result, string? languageCode = null);
}

public sealed class ReportLabelLocalizationService : IReportLabelLocalizationService
{
    private static readonly IReadOnlyDictionary<string, string[]> DocumentLabelKeys = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["invoice"] =
        [
            "invoiceNumber", "invoiceDate", "invoiceType", "billingTo", "billingName", "guestName",
            "bookingNumber", "currency", "subTotalAmount", "discountAmount", "taxableAmount",
            "taxAmount", "roundOffAmount", "grandTotalAmount", "paidAmount", "balanceAmount",
            "invoiceStatus", "notes", "footerText", "lineDescription", "quantity", "unitAmount",
            "netAmount"
        ],
        ["receipt"] =
        [
            "receiptNumber", "receiptType", "bookingNumber", "guestName", "hotelName", "amount",
            "currency", "paymentType", "paymentDirection", "paymentMode", "paymentMethod",
            "transactionReference", "paidOnUtc", "remarks"
        ],
        ["notification"] =
        [
            "templateCode", "templateName", "templateType", "channel", "languageCode", "subject",
            "body", "recipient", "queueStatus", "deliveryStatus"
        ]
    };

    private static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["message.checkout.completed"] = "Checkout completed successfully.",
        ["message.payment.collected"] = "Payment collected successfully.",
        ["message.refund.processed"] = "Refund processed successfully.",
        ["message.receipt.sendAccepted"] = "Receipt send request accepted.",
        ["message.checkin.roomAssigned"] = "Room assigned successfully.",
        ["message.checkin.assignmentReleased"] = "Room assignment released successfully.",
        ["message.checkin.completed"] = "Guest checked in successfully.",
        ["message.folio.chargeTypeCreated"] = "Charge type created.",
        ["message.folio.chargeTypeUpdated"] = "Charge type updated.",
        ["message.folio.chargeTypeDeactivated"] = "Charge type deactivated.",
        ["message.folio.chargePosted"] = "Charge posted to folio.",
        ["message.folio.chargeVoided"] = "Folio charge voided.",
        ["message.housekeeping.taskCreated"] = "Housekeeping task created.",
        ["message.housekeeping.assigned"] = "Housekeeping task assigned.",
        ["message.housekeeping.started"] = "Housekeeping task started.",
        ["message.housekeeping.completed"] = "Housekeeping task completed.",
        ["message.housekeeping.inspected"] = "Housekeeping task inspected.",
        ["message.housekeeping.failed"] = "Housekeeping inspection failed.",
        ["message.housekeeping.cancelled"] = "Housekeeping task cancelled.",
        ["message.maintenance.created"] = "Maintenance request created.",
        ["message.maintenance.assigned"] = "Maintenance request assigned.",
        ["message.maintenance.started"] = "Maintenance work started.",
        ["message.maintenance.completed"] = "Maintenance request completed.",
        ["message.maintenance.reopened"] = "Maintenance request reopened.",
        ["message.maintenance.cancelled"] = "Maintenance request cancelled.",

        ["label.invoice.invoiceNumber"] = "Invoice number",
        ["label.invoice.invoiceDate"] = "Invoice date",
        ["label.invoice.invoiceType"] = "Invoice type",
        ["label.invoice.billingTo"] = "Billing to",
        ["label.invoice.billingName"] = "Billing name",
        ["label.invoice.guestName"] = "Guest name",
        ["label.invoice.bookingNumber"] = "Booking number",
        ["label.invoice.currency"] = "Currency",
        ["label.invoice.subTotalAmount"] = "Subtotal",
        ["label.invoice.discountAmount"] = "Discount",
        ["label.invoice.taxableAmount"] = "Taxable amount",
        ["label.invoice.taxAmount"] = "Tax",
        ["label.invoice.roundOffAmount"] = "Round off",
        ["label.invoice.grandTotalAmount"] = "Grand total",
        ["label.invoice.paidAmount"] = "Paid",
        ["label.invoice.balanceAmount"] = "Balance",
        ["label.invoice.invoiceStatus"] = "Invoice status",
        ["label.invoice.notes"] = "Notes",
        ["label.invoice.footerText"] = "Footer",
        ["label.invoice.lineDescription"] = "Description",
        ["label.invoice.quantity"] = "Quantity",
        ["label.invoice.unitAmount"] = "Unit amount",
        ["label.invoice.netAmount"] = "Net amount",

        ["label.receipt.receiptNumber"] = "Receipt number",
        ["label.receipt.receiptType"] = "Receipt type",
        ["label.receipt.bookingNumber"] = "Booking number",
        ["label.receipt.guestName"] = "Guest name",
        ["label.receipt.hotelName"] = "Hotel name",
        ["label.receipt.amount"] = "Amount",
        ["label.receipt.currency"] = "Currency",
        ["label.receipt.paymentType"] = "Payment type",
        ["label.receipt.paymentDirection"] = "Payment direction",
        ["label.receipt.paymentMode"] = "Payment mode",
        ["label.receipt.paymentMethod"] = "Payment method",
        ["label.receipt.transactionReference"] = "Transaction reference",
        ["label.receipt.paidOnUtc"] = "Paid on",
        ["label.receipt.remarks"] = "Remarks",

        ["label.notification.templateCode"] = "Template code",
        ["label.notification.templateName"] = "Template name",
        ["label.notification.templateType"] = "Template type",
        ["label.notification.channel"] = "Channel",
        ["label.notification.languageCode"] = "Language",
        ["label.notification.subject"] = "Subject",
        ["label.notification.body"] = "Body",
        ["label.notification.recipient"] = "Recipient",
        ["label.notification.queueStatus"] = "Queue status",
        ["label.notification.deliveryStatus"] = "Delivery status",

        ["label.report.category.Reservation"] = "Reservation",
        ["label.report.category.Occupancy"] = "Occupancy",
        ["label.report.category.Revenue"] = "Revenue",
        ["label.report.category.Payment"] = "Payment",
        ["label.report.category.Invoice"] = "Invoice",
        ["label.report.category.Tax"] = "Tax",
        ["label.report.category.Guest"] = "Guest",
        ["label.report.category.Housekeeping"] = "Housekeeping",
        ["label.report.category.Maintenance"] = "Maintenance",
        ["label.report.column.bookingNumber"] = "Booking number",
        ["label.report.column.guestName"] = "Guest name",
        ["label.report.column.bookingStatus"] = "Booking status",
        ["label.report.column.paymentStatus"] = "Payment status",
        ["label.report.column.invoiceStatus"] = "Invoice status",
        ["label.report.column.folioStatus"] = "Folio status",
        ["label.report.column.taskStatus"] = "Task status",
        ["label.report.column.requestStatus"] = "Request status",
        ["label.report.column.priority"] = "Priority",
        ["label.report.column.paymentDirection"] = "Payment direction",
        ["label.report.column.paymentType"] = "Payment type",
        ["label.report.column.amount"] = "Amount",
        ["label.report.column.totalAmount"] = "Total amount",
        ["label.report.column.paidAmount"] = "Paid amount",
        ["label.report.column.balanceAmount"] = "Balance amount",

        ["status.booking.Confirmed"] = "Confirmed",
        ["status.booking.PendingPayment"] = "Pending payment",
        ["status.booking.Hold"] = "Hold",
        ["status.booking.CheckedIn"] = "Checked in",
        ["status.booking.CheckedOut"] = "Checked out",
        ["status.booking.Cancelled"] = "Cancelled",
        ["status.booking.NoShow"] = "No show",
        ["status.payment.Unpaid"] = "Unpaid",
        ["status.payment.PartiallyPaid"] = "Partially paid",
        ["status.payment.Paid"] = "Paid",
        ["status.payment.RefundDue"] = "Refund due",
        ["status.payment.Refunded"] = "Refunded",
        ["status.payment.Failed"] = "Failed",
        ["status.invoice.Preview"] = "Preview",
        ["status.invoice.Draft"] = "Draft",
        ["status.invoice.Issued"] = "Issued",
        ["status.invoice.Paid"] = "Paid",
        ["status.invoice.PartiallyPaid"] = "Partially paid",
        ["status.invoice.Cancelled"] = "Cancelled",
        ["status.invoice.Voided"] = "Voided",
        ["status.folio.Open"] = "Open",
        ["status.folio.Closed"] = "Closed",
        ["status.folio.Voided"] = "Voided",
        ["status.housekeeping.Pending"] = "Pending",
        ["status.housekeeping.Assigned"] = "Assigned",
        ["status.housekeeping.InProgress"] = "In progress",
        ["status.housekeeping.Completed"] = "Completed",
        ["status.housekeeping.Inspected"] = "Inspected",
        ["status.housekeeping.Failed"] = "Failed",
        ["status.housekeeping.Cancelled"] = "Cancelled",
        ["status.maintenance.Open"] = "Open",
        ["status.maintenance.Assigned"] = "Assigned",
        ["status.maintenance.InProgress"] = "In progress",
        ["status.maintenance.Completed"] = "Completed",
        ["status.maintenance.Cancelled"] = "Cancelled",
        ["status.priority.Low"] = "Low",
        ["status.priority.Normal"] = "Normal",
        ["status.priority.High"] = "High",
        ["status.priority.Urgent"] = "Urgent",
        ["status.paymentDirection.In"] = "In",
        ["status.paymentDirection.Out"] = "Out",
        ["status.paymentType.Advance"] = "Advance",
        ["status.paymentType.BookingPayment"] = "Booking payment",
        ["status.paymentType.BalancePayment"] = "Balance payment",
        ["status.paymentType.Refund"] = "Refund"
    };

    private static readonly IReadOnlyDictionary<string, string> Marathi = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["message.checkout.completed"] = "चेकआउट यशस्वीरीत्या पूर्ण झाले.",
        ["message.payment.collected"] = "पेमेंट यशस्वीरीत्या स्वीकारले.",
        ["message.refund.processed"] = "परतावा यशस्वीरीत्या प्रक्रिया झाला.",
        ["message.receipt.sendAccepted"] = "पावती पाठवण्याची विनंती स्वीकारली.",
        ["message.checkin.roomAssigned"] = "खोली यशस्वीरीत्या नियुक्त केली.",
        ["message.checkin.assignmentReleased"] = "खोली नियुक्ती मुक्त केली.",
        ["message.checkin.completed"] = "अतिथीचे चेक-इन यशस्वी झाले.",
        ["message.folio.chargeTypeCreated"] = "शुल्क प्रकार तयार झाला.",
        ["message.folio.chargeTypeUpdated"] = "शुल्क प्रकार अद्ययावत झाला.",
        ["message.folio.chargeTypeDeactivated"] = "शुल्क प्रकार निष्क्रिय झाला.",
        ["message.folio.chargePosted"] = "शुल्क फोलिओवर नोंदवले.",
        ["message.folio.chargeVoided"] = "फोलिओ शुल्क रद्द केले.",
        ["message.housekeeping.taskCreated"] = "हाउसकीपिंग काम तयार झाले.",
        ["message.housekeeping.assigned"] = "हाउसकीपिंग काम नियुक्त झाले.",
        ["message.housekeeping.started"] = "हाउसकीपिंग काम सुरू झाले.",
        ["message.housekeeping.completed"] = "हाउसकीपिंग काम पूर्ण झाले.",
        ["message.housekeeping.inspected"] = "हाउसकीपिंग तपासणी पूर्ण झाली.",
        ["message.housekeeping.failed"] = "हाउसकीपिंग तपासणी अपयशी ठरली.",
        ["message.housekeeping.cancelled"] = "हाउसकीपिंग काम रद्द झाले.",
        ["message.maintenance.created"] = "देखभाल विनंती तयार झाली.",
        ["message.maintenance.assigned"] = "देखभाल विनंती नियुक्त झाली.",
        ["message.maintenance.started"] = "देखभाल काम सुरू झाले.",
        ["message.maintenance.completed"] = "देखभाल विनंती पूर्ण झाली.",
        ["message.maintenance.reopened"] = "देखभाल विनंती पुन्हा उघडली.",
        ["message.maintenance.cancelled"] = "देखभाल विनंती रद्द झाली.",

        ["label.invoice.invoiceNumber"] = "चलन क्रमांक",
        ["label.invoice.invoiceDate"] = "चलन दिनांक",
        ["label.invoice.invoiceType"] = "चलन प्रकार",
        ["label.invoice.billingTo"] = "बिल कोणाला",
        ["label.invoice.billingName"] = "बिलिंग नाव",
        ["label.invoice.guestName"] = "अतिथी नाव",
        ["label.invoice.bookingNumber"] = "बुकिंग क्रमांक",
        ["label.invoice.currency"] = "चलन",
        ["label.invoice.subTotalAmount"] = "उपएकूण",
        ["label.invoice.discountAmount"] = "सवलत",
        ["label.invoice.taxableAmount"] = "करपात्र रक्कम",
        ["label.invoice.taxAmount"] = "कर",
        ["label.invoice.roundOffAmount"] = "राउंड ऑफ",
        ["label.invoice.grandTotalAmount"] = "एकूण रक्कम",
        ["label.invoice.paidAmount"] = "भरलेली रक्कम",
        ["label.invoice.balanceAmount"] = "शिल्लक",
        ["label.invoice.invoiceStatus"] = "चलन स्थिती",
        ["label.invoice.notes"] = "टीप",
        ["label.invoice.footerText"] = "तळटीप",
        ["label.invoice.lineDescription"] = "वर्णन",
        ["label.invoice.quantity"] = "प्रमाण",
        ["label.invoice.unitAmount"] = "युनिट रक्कम",
        ["label.invoice.netAmount"] = "निव्वळ रक्कम",

        ["label.receipt.receiptNumber"] = "पावती क्रमांक",
        ["label.receipt.receiptType"] = "पावती प्रकार",
        ["label.receipt.bookingNumber"] = "बुकिंग क्रमांक",
        ["label.receipt.guestName"] = "अतिथी नाव",
        ["label.receipt.hotelName"] = "हॉटेल नाव",
        ["label.receipt.amount"] = "रक्कम",
        ["label.receipt.currency"] = "चलन",
        ["label.receipt.paymentType"] = "पेमेंट प्रकार",
        ["label.receipt.paymentDirection"] = "पेमेंट दिशा",
        ["label.receipt.paymentMode"] = "पेमेंट मोड",
        ["label.receipt.paymentMethod"] = "पेमेंट पद्धत",
        ["label.receipt.transactionReference"] = "व्यवहार संदर्भ",
        ["label.receipt.paidOnUtc"] = "पेमेंट दिनांक",
        ["label.receipt.remarks"] = "टीप",

        ["label.notification.templateCode"] = "साचा कोड",
        ["label.notification.templateName"] = "साचा नाव",
        ["label.notification.templateType"] = "साचा प्रकार",
        ["label.notification.channel"] = "चॅनेल",
        ["label.notification.languageCode"] = "भाषा",
        ["label.notification.subject"] = "विषय",
        ["label.notification.body"] = "मजकूर",
        ["label.notification.recipient"] = "प्राप्तकर्ता",
        ["label.notification.queueStatus"] = "रांग स्थिती",
        ["label.notification.deliveryStatus"] = "वितरण स्थिती",

        ["label.report.category.Reservation"] = "आरक्षण",
        ["label.report.category.Occupancy"] = "व्याप्ती",
        ["label.report.category.Revenue"] = "महसूल",
        ["label.report.category.Payment"] = "पेमेंट",
        ["label.report.category.Invoice"] = "चलन",
        ["label.report.category.Tax"] = "कर",
        ["label.report.category.Guest"] = "अतिथी",
        ["label.report.category.Housekeeping"] = "हाउसकीपिंग",
        ["label.report.category.Maintenance"] = "देखभाल",
        ["label.report.column.bookingNumber"] = "बुकिंग क्रमांक",
        ["label.report.column.guestName"] = "अतिथी नाव",
        ["label.report.column.bookingStatus"] = "बुकिंग स्थिती",
        ["label.report.column.paymentStatus"] = "पेमेंट स्थिती",
        ["label.report.column.invoiceStatus"] = "चलन स्थिती",
        ["label.report.column.folioStatus"] = "फोलिओ स्थिती",
        ["label.report.column.taskStatus"] = "कामाची स्थिती",
        ["label.report.column.requestStatus"] = "विनंती स्थिती",
        ["label.report.column.priority"] = "प्राधान्य",
        ["label.report.column.paymentDirection"] = "पेमेंट दिशा",
        ["label.report.column.paymentType"] = "पेमेंट प्रकार",
        ["label.report.column.amount"] = "रक्कम",
        ["label.report.column.totalAmount"] = "एकूण रक्कम",
        ["label.report.column.paidAmount"] = "भरलेली रक्कम",
        ["label.report.column.balanceAmount"] = "शिल्लक रक्कम",

        ["status.booking.Confirmed"] = "निश्चित",
        ["status.booking.PendingPayment"] = "पेमेंट प्रलंबित",
        ["status.booking.Hold"] = "होल्ड",
        ["status.booking.CheckedIn"] = "चेक-इन",
        ["status.booking.CheckedOut"] = "चेक-आउट",
        ["status.booking.Cancelled"] = "रद्द",
        ["status.booking.NoShow"] = "न आलेले",
        ["status.payment.Unpaid"] = "न भरलेले",
        ["status.payment.PartiallyPaid"] = "अंशतः भरलेले",
        ["status.payment.Paid"] = "भरलेले",
        ["status.payment.RefundDue"] = "परतावा बाकी",
        ["status.payment.Refunded"] = "परतावा दिला",
        ["status.payment.Failed"] = "अपयशी",
        ["status.invoice.Preview"] = "पूर्वावलोकन",
        ["status.invoice.Draft"] = "मसुदा",
        ["status.invoice.Issued"] = "जारी",
        ["status.invoice.Paid"] = "भरलेले",
        ["status.invoice.PartiallyPaid"] = "अंशतः भरलेले",
        ["status.invoice.Cancelled"] = "रद्द",
        ["status.invoice.Voided"] = "अवैध",
        ["status.folio.Open"] = "उघडे",
        ["status.folio.Closed"] = "बंद",
        ["status.folio.Voided"] = "अवैध",
        ["status.housekeeping.Pending"] = "प्रलंबित",
        ["status.housekeeping.Assigned"] = "नियुक्त",
        ["status.housekeeping.InProgress"] = "प्रगतीत",
        ["status.housekeeping.Completed"] = "पूर्ण",
        ["status.housekeeping.Inspected"] = "तपासलेले",
        ["status.housekeeping.Failed"] = "अपयशी",
        ["status.housekeeping.Cancelled"] = "रद्द",
        ["status.maintenance.Open"] = "उघडे",
        ["status.maintenance.Assigned"] = "नियुक्त",
        ["status.maintenance.InProgress"] = "प्रगतीत",
        ["status.maintenance.Completed"] = "पूर्ण",
        ["status.maintenance.Cancelled"] = "रद्द",
        ["status.priority.Low"] = "कमी",
        ["status.priority.Normal"] = "सामान्य",
        ["status.priority.High"] = "उच्च",
        ["status.priority.Urgent"] = "तातडीचे",
        ["status.paymentDirection.In"] = "जमा",
        ["status.paymentDirection.Out"] = "डेबिट",
        ["status.paymentType.Advance"] = "अग्रिम",
        ["status.paymentType.BookingPayment"] = "बुकिंग पेमेंट",
        ["status.paymentType.BalancePayment"] = "शिल्लक पेमेंट",
        ["status.paymentType.Refund"] = "परतावा"
    };

    public string ResolveLanguageCode(string? languageCode = null) =>
        LocalizationService.NormalizeLanguageCode(string.IsNullOrWhiteSpace(languageCode) ? CultureInfo.CurrentUICulture.Name : languageCode);

    public string Message(string key, string fallback, string? languageCode = null) =>
        Lookup($"message.{key}", fallback, languageCode);

    public string Label(string key, string fallback, string? languageCode = null) =>
        Lookup($"label.{key}", fallback, languageCode);

    public string StatusLabel(string statusDomain, string? status, string? languageCode = null)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return string.Empty;
        }

        return Lookup($"status.{statusDomain}.{status.Trim()}", status.Trim(), languageCode);
    }

    public IReadOnlyDictionary<string, string> DocumentLabels(string documentType, string? languageCode = null)
    {
        var key = string.IsNullOrWhiteSpace(documentType) ? "invoice" : documentType.Trim();
        if (!DocumentLabelKeys.TryGetValue(key, out var labels))
        {
            labels = DocumentLabelKeys["invoice"];
        }

        return labels.ToDictionary(label => label, label => Label($"{key}.{label}", Humanize(label), languageCode), StringComparer.OrdinalIgnoreCase);
    }

    public ReportResult LocalizeReport(ReportResult result, string? languageCode = null)
    {
        var language = ResolveLanguageCode(languageCode);
        var columns = result.Columns.Select(column => new ReportColumnResult
        {
            Key = column.Key,
            Label = Label($"report.column.{column.Key}", column.Label, language),
            DataType = column.DataType,
            Align = column.Align
        }).ToList();

        var rows = result.Rows.Select(row =>
        {
            var localized = new Dictionary<string, object?>(row, StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in row)
            {
                var domain = ResolveStatusDomain(key, result.ReportCode);
                if (domain is null || value is null)
                {
                    continue;
                }

                localized[$"{key}Label"] = StatusLabel(domain, value.ToString(), language);
            }

            return localized;
        }).ToList();

        return new ReportResult
        {
            ReportCode = result.ReportCode,
            ReportName = Label($"report.{result.ReportCode}.name", result.ReportName, language),
            ReportCategory = Label($"report.category.{result.ReportCategory}", result.ReportCategory, language),
            Summary = result.Summary,
            Columns = columns,
            Rows = rows,
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            SortBy = result.SortBy,
            SortDirection = result.SortDirection
        };
    }

    public IReadOnlyDictionary<string, string> ExportHeaders(ReportResult result, string? languageCode = null) =>
        LocalizeReport(result, languageCode).Columns.ToDictionary(column => column.Key, column => column.Label, StringComparer.OrdinalIgnoreCase);

    private static string? ResolveStatusDomain(string columnKey, string reportCode)
    {
        if (columnKey.Equals("bookingStatus", StringComparison.OrdinalIgnoreCase)) return "booking";
        if (columnKey.Equals("paymentStatus", StringComparison.OrdinalIgnoreCase)) return "payment";
        if (columnKey.Equals("invoiceStatus", StringComparison.OrdinalIgnoreCase)) return "invoice";
        if (columnKey.Equals("folioStatus", StringComparison.OrdinalIgnoreCase)) return "folio";
        if (columnKey.Equals("taskStatus", StringComparison.OrdinalIgnoreCase)) return "housekeeping";
        if (columnKey.Equals("requestStatus", StringComparison.OrdinalIgnoreCase)) return "maintenance";
        if (columnKey.Equals("priority", StringComparison.OrdinalIgnoreCase)) return "priority";
        if (columnKey.Equals("paymentDirection", StringComparison.OrdinalIgnoreCase)) return "paymentDirection";
        if (columnKey.Equals("paymentType", StringComparison.OrdinalIgnoreCase)) return "paymentType";
        if (columnKey.Equals("status", StringComparison.OrdinalIgnoreCase) && reportCode.Contains("reservation", StringComparison.OrdinalIgnoreCase)) return "booking";
        return null;
    }

    private string Lookup(string key, string fallback, string? languageCode)
    {
        var dictionary = ResolveLanguageCode(languageCode).Equals(LocalizationService.MarathiLanguageCode, StringComparison.OrdinalIgnoreCase)
            ? Marathi
            : English;
        if (dictionary.TryGetValue(key, out var localized))
        {
            return localized;
        }

        return English.TryGetValue(key, out var english) ? english : fallback;
    }

    private static string Humanize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var chars = value.Trim().SelectMany((character, index) =>
            index > 0 && char.IsUpper(character)
                ? new[] { ' ', char.ToLowerInvariant(character) }
                : new[] { char.ToLowerInvariant(character) }).ToArray();
        chars[0] = char.ToUpperInvariant(chars[0]);
        return new string(chars);
    }
}
