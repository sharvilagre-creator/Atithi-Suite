using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewaySettingsTests
{
    [Fact]
    public void SaveSettingEndpoint_RequiresSettingsManagePermission()
    {
        var method = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.SaveSetting))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.SaveSetting));

        Assert.Equal(
            $"Permission:{ProductionPermissions.PaymentGatewaySettingsManage}",
            method.GetCustomAttribute<RequirePermissionAttribute>()?.Policy);
    }

    [Fact]
    public async Task SaveSettingAsync_RequiresSecretReferencesAndPersistsReferencesOnly()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        await Assert.ThrowsAsync<PaymentGatewayValidationException>(() =>
            service.SaveSettingAsync(new SavePaymentGatewaySettingRequest
            {
                HotelId = RecordingPaymentGatewayRepository.HotelId,
                ProviderCode = "RAZORPAY",
                ApiKeyReference = "KeyVault:RazorpayKeyId",
                SecretReference = "KeyVault:RazorpayKeySecret"
            }, Guid.NewGuid()));

        var saved = await service.SaveSettingAsync(new SavePaymentGatewaySettingRequest
        {
            HotelId = RecordingPaymentGatewayRepository.HotelId,
            ProviderCode = " razorpay ",
            Environment = "Sandbox",
            MerchantId = "merchant-1",
            ApiKeyReference = " KeyVault:RazorpayKeyId ",
            SecretReference = " KeyVault:RazorpayKeySecret ",
            WebhookSecretReference = " KeyVault:RazorpayWebhookSecret ",
            IsDefault = true
        }, Guid.NewGuid());

        Assert.Equal("RAZORPAY", repo.SavedSetting?.ProviderCode);
        Assert.Equal("KeyVault:RazorpayKeyId", saved.ApiKeyReference);
        Assert.Equal("KeyVault:RazorpayKeySecret", saved.SecretReference);
        Assert.Equal("KeyVault:RazorpayWebhookSecret", saved.WebhookSecretReference);
        Assert.DoesNotContain("rzp_live_", saved.SecretReference, StringComparison.OrdinalIgnoreCase);
    }
}
