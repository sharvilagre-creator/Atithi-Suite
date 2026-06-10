using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class PushNotificationSenderTests
{
    [Fact]
    public async Task SendAsync_ReturnsSafeFailuresWithoutCallingFcm_WhenDisabledOrMissingToken()
    {
        var handler = new RecordingHttpMessageHandler();
        var disabled = CreateSender(handler, new NotificationPushOptions { PushEnabled = false });

        var disabledResult = await disabled.SendAsync(new PushNotificationSendCommand { DeviceToken = "token" });
        var missingTokenResult = await CreateSender(handler, new NotificationPushOptions { PushEnabled = true })
            .SendAsync(new PushNotificationSendCommand());

        Assert.False(disabledResult.Success);
        Assert.Contains("disabled", disabledResult.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(missingTokenResult.Success);
        Assert.True(missingTokenResult.InvalidToken);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_UsesSecretReferenceCredentialAndShapesPayloadSafely()
    {
        var envName = $"ATITHI_FIREBASE_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(envName, FirebaseCredentialJson("demo-project"));
        var handler = new RecordingHttpMessageHandler(
            JsonResponse(HttpStatusCode.OK, """{"access_token":"token-1","expires_in":3600}"""),
            JsonResponse(HttpStatusCode.OK, """{"name":"projects/demo-project/messages/message-1"}"""));
        var sender = CreateSender(handler, new NotificationPushOptions
        {
            PushEnabled = true,
            FirebaseCredentialSecretReference = $"env:{envName}"
        });
        var notificationId = Guid.NewGuid();

        try
        {
            var result = await sender.SendAsync(new PushNotificationSendCommand
            {
                NotificationId = notificationId,
                DeviceToken = "raw-device-token",
                Title = new string('T', 130) + "\r\n",
                Body = new string('B', 230) + "\n",
                EventCode = "PAYMENT_FAILED",
                DeepLink = "/admin/bookings/1/payments",
                Data = new Dictionary<string, string> { ["queueId"] = "queue-1" }
            });

            Assert.True(result.Success);
            Assert.Equal("projects/demo-project/messages/message-1", result.ProviderMessageId);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Contains("grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer", handler.Requests[0].Body);
            Assert.Equal("Bearer token-1", handler.Requests[1].Authorization);
            Assert.EndsWith("/v1/projects/demo-project/messages:send", handler.Requests[1].Uri.ToString(), StringComparison.OrdinalIgnoreCase);

            using var document = JsonDocument.Parse(handler.Requests[1].Body);
            var message = document.RootElement.GetProperty("message");
            var notification = message.GetProperty("notification");
            var data = message.GetProperty("data");
            var dataValues = data.EnumerateObject().Select(property => property.Value.GetString()).ToArray();
            var title = notification.GetProperty("title").GetString() ?? string.Empty;
            var body = notification.GetProperty("body").GetString() ?? string.Empty;

            Assert.Equal("raw-device-token", message.GetProperty("token").GetString());
            Assert.DoesNotContain('\r', title);
            Assert.DoesNotContain('\n', body);
            Assert.True(title.Length <= 120);
            Assert.True(body.Length <= 220);
            Assert.Equal("PAYMENT_FAILED", data.GetProperty("eventCode").GetString());
            Assert.Equal(notificationId.ToString("D"), data.GetProperty("notificationId").GetString());
            Assert.Equal("/admin/bookings/1/payments", data.GetProperty("deepLink").GetString());
            Assert.DoesNotContain("raw-device-token", dataValues);
        }
        finally
        {
            Environment.SetEnvironmentVariable(envName, null);
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, """{"error":"provider down"}""", false)]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"status":"INVALID_ARGUMENT","message":"UNREGISTERED"}}""", true)]
    public async Task SendAsync_MapsProviderFailureAndInvalidTokenResponses(HttpStatusCode statusCode, string responseBody, bool invalidToken)
    {
        var handler = new RecordingHttpMessageHandler(
            JsonResponse(HttpStatusCode.OK, """{"access_token":"token-1","expires_in":3600}"""),
            JsonResponse(statusCode, responseBody));
        var sender = CreateSender(handler, new NotificationPushOptions
        {
            PushEnabled = true,
            FirebaseProjectId = "demo-project",
            FirebaseServiceAccountJson = FirebaseCredentialJson()
        });

        var result = await sender.SendAsync(new PushNotificationSendCommand
        {
            DeviceToken = "raw-device-token",
            Title = "Test",
            Body = "Test body",
            EventCode = "PUSH_TEST"
        });

        Assert.False(result.Success);
        Assert.Equal(invalidToken, result.InvalidToken);
        Assert.Equal(invalidToken ? "InvalidToken" : "Failed", result.DeliveryStatus);
        Assert.Contains(((int)statusCode).ToString(), result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SendAsync_DoesNotDeactivateTokenForPayloadInvalidArgument()
    {
        var handler = new RecordingHttpMessageHandler(
            JsonResponse(HttpStatusCode.OK, """{"access_token":"token-1","expires_in":3600}"""),
            JsonResponse(HttpStatusCode.BadRequest, """
            {
              "error": {
                "status": "INVALID_ARGUMENT",
                "message": "Invalid value at 'message.data'",
                "details": [
                  {
                    "@type": "type.googleapis.com/google.rpc.BadRequest",
                    "fieldViolations": [
                      { "field": "message.data", "description": "Data values must be strings." }
                    ]
                  }
                ]
              }
            }
            """));
        var sender = CreateSender(handler, new NotificationPushOptions
        {
            PushEnabled = true,
            FirebaseProjectId = "demo-project",
            FirebaseServiceAccountJson = FirebaseCredentialJson()
        });

        var result = await sender.SendAsync(new PushNotificationSendCommand
        {
            DeviceToken = "raw-device-token",
            Title = "Test",
            Body = "Test body",
            EventCode = "PUSH_TEST"
        });

        Assert.False(result.Success);
        Assert.False(result.InvalidToken);
        Assert.Equal("Failed", result.DeliveryStatus);
    }

    [Fact]
    public async Task SendAsync_DoesNotResolveOpaqueSecretReferenceLocally()
    {
        var handler = new RecordingHttpMessageHandler();
        var sender = CreateSender(handler, new NotificationPushOptions
        {
            PushEnabled = true,
            FirebaseProjectId = "demo-project",
            FirebaseCredentialSecretReference = "secret://firebase/service-account"
        });

        var result = await sender.SendAsync(new PushNotificationSendCommand
        {
            DeviceToken = "raw-device-token",
            Title = "Test",
            Body = "Test body"
        });

        Assert.False(result.Success);
        Assert.Contains("credential is not configured", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(handler.Requests);
    }

    private static FcmPushNotificationSender CreateSender(RecordingHttpMessageHandler handler, NotificationPushOptions options) =>
        new(new HttpClient(handler), Options.Create(options), TimeProvider.System, NullLogger<FcmPushNotificationSender>.Instance);

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string FirebaseCredentialJson(string? projectId = null)
    {
        using var rsa = RSA.Create(2048);
        return JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            ["client_email"] = "firebase-adminsdk@example.iam.gserviceaccount.com",
            ["private_key"] = rsa.ExportPkcs8PrivateKeyPem(),
            ["project_id"] = projectId,
            ["token_uri"] = "https://oauth2.googleapis.com/token"
        });
    }

    private sealed class RecordingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses;

        public RecordingHttpMessageHandler(params HttpResponseMessage[] responses) => _responses = new Queue<HttpResponseMessage>(responses);

        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri!,
                request.Headers.Authorization is null ? null : $"{request.Headers.Authorization.Scheme} {request.Headers.Authorization.Parameter}",
                request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));

            return _responses.Count > 0
                ? _responses.Dequeue()
                : new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("""{"error":"unexpected request"}""", Encoding.UTF8, "application/json")
                };
        }
    }

    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? Authorization, string Body);
}
