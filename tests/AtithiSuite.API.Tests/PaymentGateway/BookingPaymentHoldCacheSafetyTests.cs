using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class BookingPaymentHoldCacheSafetyTests
{
    [Fact]
    public void Payment_mutations_keep_rowversion_repository_path_authoritative()
    {
        var source = ReadSource("src/AtithiSuite.Application/Services/BookingPaymentService.cs");

        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"BookingPayment.CollectPaymentAsync\")", source);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"BookingPayment.ProcessRefundAsync\")", source);
        Assert.Contains("DecodeRowVersion", source);
        Assert.Contains("_repository.CollectPaymentAsync", source);
        Assert.Contains("_repository.ProcessRefundAsync", source);
        Assert.DoesNotContain("IAppCache", source);
    }

    private static string ReadSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
    }
}
