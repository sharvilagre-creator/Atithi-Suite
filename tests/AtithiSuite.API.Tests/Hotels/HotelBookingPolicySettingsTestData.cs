using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.Hotels;

public static class HotelBookingPolicySettingsTestData
{
    public static readonly Guid SettingId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    public const int CancellationPolicyId = 101;
    public const int NoShowPolicyId = 102;

    public static void SeedPolicies(AppDbContext context)
    {
        context.CancellationPolicies.AddRange(
            new CancellationPolicy
            {
                Id = CancellationPolicyId,
                PolicyCode = "FLEX_24H",
                PolicyName = "Flexible 24 Hours",
                FreeCancellationBeforeHours = 24,
                CancellationChargeType = "None",
                NoShowChargeType = "None",
                RefundAllowed = true,
                Status = "Active"
            },
            new CancellationPolicy
            {
                Id = NoShowPolicyId,
                PolicyCode = "NOSHOW_1N",
                PolicyName = "One Night No-show",
                FreeCancellationBeforeHours = 0,
                CancellationChargeType = "Fixed",
                CancellationChargeValue = 1000,
                NoShowChargeType = "Night",
                NoShowChargeValue = 1,
                RefundAllowed = false,
                Status = "Active"
            });
    }

    public static void SeedSetting(AppDbContext context)
    {
        SeedPolicies(context);
        context.HotelBookingPolicySettings.Add(new HotelBookingPolicySettings
        {
            Id = SettingId,
            HotelId = AmenityTestData.HotelId,
            IdProofRequired = true,
            IdProofRequiredAt = "Both",
            MinimumGuestAge = 18,
            ChildrenAllowed = true,
            ChildAgeLimit = 12,
            PetsAllowed = false,
            SmokingAllowed = false,
            UnmarriedCouplesAllowed = true,
            LocalIdAllowed = true,
            DefaultCancellationPolicyId = CancellationPolicyId,
            DefaultNoShowPolicyId = NoShowPolicyId,
            TermsAndConditions = "Standard hotel booking terms apply.",
            PrivacyPolicyText = "Guest identity data is handled per policy.",
            Status = "Active",
            CreatedBy = AmenityTestData.OwnerId,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
