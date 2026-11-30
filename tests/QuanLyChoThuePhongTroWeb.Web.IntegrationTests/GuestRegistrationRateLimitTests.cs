using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using QuanLyChoThuePhongTroWeb.Web.Helpers;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests;

// Giới hạn gửi form đăng ký khách theo IP (Helpers/GuestAssistantRateLimiting.cs, lớp 3).
[Collection(WebTestCollection.Name)]
public sealed class GuestRegistrationRateLimitTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task SixthPostWithinWindow_Is429_OpeningFormStillWorks()
    {
        // Host riêng để bộ đếm không dính lượt của test khác.
        using var app = factory.WithWebHostBuilder(_ => { });
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var token = Token(await client.GetStringAsync("/dang-ky-khach"));
        for (var n = 0; n < GuestAssistantRateLimiting.RegistrationsPerIp; n++)
        {
            // Form rỗng: action trả lại trang có lỗi kiểm dữ liệu, nhưng lượt gửi vẫn bị đếm.
            var allowed = await PostEmptyAsync(client, token);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        var rejected = await PostEmptyAsync(client, token);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Contains("thử lại", await rejected.Content.ReadAsStringAsync());
        Assert.True(rejected.Headers.RetryAfter is not null);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/dang-ky-khach")).StatusCode);
    }

    private static Task<HttpResponseMessage> PostEmptyAsync(HttpClient client, string token) =>
        client.PostAsync("/dang-ky-khach", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

    private static string Token(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
}
