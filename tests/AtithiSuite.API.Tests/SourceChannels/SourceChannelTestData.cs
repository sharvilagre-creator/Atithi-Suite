using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.API.Tests.TestSupport;

namespace AtithiSuite.API.Tests.SourceChannels;

public static class SourceChannelTestData
{
    public static readonly Guid TravelAgentId = Guid.Parse("12121212-1212-1212-1212-121212121212");

    public static void SeedSourceChannels(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        if (!context.BookingSources.Any(x => x.BookingSourceCode == "WEBSITE"))
        {
            context.BookingSources.Add(new BookingSource
            {
                BookingSourceCode = "WEBSITE",
                BookingSourceName = "Website",
                SourceType = "Website",
                CommissionApplicable = false,
                DefaultCommissionType = "None",
                DefaultCommissionValue = 0,
                ExternalSourceCode = "WEB",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        if (!context.TravelAgents.Any(x => x.Id == TravelAgentId))
        {
            context.TravelAgents.Add(new TravelAgent
            {
                Id = TravelAgentId,
                HotelId = AmenityTestData.HotelId,
                AgentCode = "OTA-BOOKING",
                AgentName = "Booking.com",
                AgentType = "OTA",
                ContactPersonName = "OTA Connectivity Desk",
                Email = "support@booking.example",
                Phone = "+91-80000-20000",
                CommissionType = "Percentage",
                CommissionValue = 15,
                PaymentTermsDays = 15,
                ExternalAgentCode = "BOOKING-TEST",
                Status = "Active",
                Remarks = "Preferred OTA",
                CreatedOnUtc = now
            });
        }
    }
}
