using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class CommunicationTestData
{
    public static readonly Guid NotificationTemplateId = Guid.Parse("34343434-3434-3434-3434-343434343434");

    public static void SeedNotificationTemplates(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        if (!context.NotificationTemplates.Any(x => x.Id == NotificationTemplateId))
        {
            context.NotificationTemplates.Add(new NotificationTemplate
            {
                Id = NotificationTemplateId,
                HotelId = AmenityTestData.HotelId,
                TemplateCode = "BOOKING_CONFIRMATION",
                TemplateName = "Booking Confirmation",
                TemplateType = "BookingConfirmation",
                Channel = "Email",
                Subject = "Your booking is confirmed",
                Body = "Dear {{GuestName}}, your booking {{BookingNumber}} is confirmed.",
                VariablesJson = """["{{GuestName}}","{{BookingNumber}}"]""",
                LanguageCode = "en-IN",
                IsDefault = true,
                Status = "Active",
                CreatedOnUtc = now
            });
        }
    }
}
