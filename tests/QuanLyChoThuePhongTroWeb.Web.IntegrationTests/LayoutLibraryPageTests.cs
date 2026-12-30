using System.Net;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;
using static QuanLyChoThuePhongTroWeb.Web.IntegrationTests.BranchScopeKit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // Chart.js, Select2 chỉ nạp ở trang dùng, flatpickr nạp ở layout: kiểm HTML thật có thư viện, đúng thứ tự
    // (thư viện -> cấu hình tiếng Việt của Select2 ở layout -> script của trang), và trang khác không còn nạp.
    [Collection(WebTestCollection.Name)]
    public class LayoutLibraryPageTests
    {
        private readonly CustomWebApplicationFactory _factory;

        public LayoutLibraryPageTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private static async Task<string> HtmlAsync(HttpClient client, string url)
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        private static void InOrder(string html, params string[] parts)
        {
            var last = -1;
            foreach (var part in parts)
            {
                var index = html.IndexOf(part, StringComparison.Ordinal);
                Assert.True(index >= 0, $"Thiếu \"{part}\"");
                Assert.True(index > last, $"\"{part}\" phải đứng sau phần trước");
                last = index;
            }
        }

        [Fact]
        public async Task ContractPage_LoadsFlatpickrAndSelect2_BeforeLayoutConfigAndPageScript()
        {
            var w = await SeedAsync(_factory);
            var (admin, _) = await LoginAsync(_factory, w.Admin);

            var html = await HtmlAsync(admin, "/QuanLyNhaTro/QuanLyHopDong");

            InOrder(html, "flatpickr/4.6.13/flatpickr.min.css", "select2/4.0.13/css/select2.min.css");
            InOrder(html, "flatpickr/4.6.13/flatpickr.min.js", "flatpickr/4.6.13/l10n/vn.min.js", "/js/date-picker.js", "select2/4.0.13/js/select2.full.min.js",
                "$.fn.select2.defaults.set('language'", "/js/quan-ly-hop-dong.js");
            // Mã của màn (gọi flatpickr, Select2) nằm ở file tĩnh nạp sau cùng.
            Assert.Contains("flatpickr(\"#filterDateRange\"", ViewSource.Read("wwwroot", "js", "quan-ly-hop-dong.js"));
            Assert.DoesNotContain("chart.js", html);
        }

        [Fact]
        public async Task Dashboard_LoadsPinnedChartJs_BeforeDashboardScript_AndNoSelect2()
        {
            var w = await SeedAsync(_factory);
            var (admin, _) = await LoginAsync(_factory, w.Admin);

            var html = await HtmlAsync(admin, "/QuanLyNhaTro/Dashboard");

            InOrder(html, "/lib/chart.js/4.6.1/chart.umd.min.js", "/js/dashboard.js");
            Assert.DoesNotContain("select2.full.min.js", html);
        }

        // Widget trợ lý AI: CSS/JS là file tĩnh (trình duyệt cache được), HTML chỉ còn khung và data-* cấu hình.
        [Fact]
        public async Task ManagerPage_LoadsAiWidgetAsStaticFiles_NotInline()
        {
            var w = await SeedAsync(_factory);
            var (admin, _) = await LoginAsync(_factory, w.Admin);

            var html = await HtmlAsync(admin, "/QuanLyNhaTro/QuanLyHoaDon");

            InOrder(html, "</head>", "id=\"aiChatWidget\"", "/js/ai-chat-widget.js");
            Assert.True(html.IndexOf("/css/ai-chat-widget.css", StringComparison.Ordinal) < html.IndexOf("</head>", StringComparison.Ordinal));
            Assert.Contains("data-endpoint=\"/QuanLyNhaTro/AiAssistant/Chat\"", html);
            Assert.Matches("data-storage-key=\"ai_chat_history_\\d+\"", html);
            Assert.DoesNotContain("@keyframes ai-pulse", html);
            Assert.DoesNotContain("loadChatHistory", html);
        }

        [Fact]
        public async Task TenantPage_LoadsAiWidgetAsStaticFiles_WithTenantEndpoint()
        {
            var w = await SeedAsync(_factory);
            string tenantUser;
            using (var scope = _factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<Application.Features.NguoiDungs.Services.INguoiDungService>();
                tenantUser = "kw_" + Guid.NewGuid().ToString("N")[..8];
                Assert.True((await users.AddAsync(new Application.Features.NguoiDungs.DTOs.CreateNguoiDungReq
                {
                    TenDangNhap = tenantUser, MatKhau = Password, Role = Application.Common.Enums.AppRole.KhachThue, NguoiThueId = w.TenantA
                })).Success);
            }
            var (tenant, _) = await LoginAsync(_factory, tenantUser, "/KhachThue/HoaDon");

            var html = await HtmlAsync(tenant, "/KhachThue/HoaDon");

            Assert.Contains("/css/ai-chat-widget.css", html);
            Assert.Contains("/js/ai-chat-widget.js", html);
            Assert.Contains("data-endpoint=\"/KhachThue/AiAssistant/Chat\"", html);
            Assert.DoesNotContain("@keyframes ai-pulse", html);
        }

        [Fact]
        public async Task AiWidgetStaticFiles_AreServed()
        {
            var client = NewClient(_factory);

            var css = await client.GetAsync("/css/ai-chat-widget.css");
            var js = await client.GetAsync("/js/ai-chat-widget.js");

            Assert.Equal(HttpStatusCode.OK, css.StatusCode);
            Assert.Equal(HttpStatusCode.OK, js.StatusCode);
            Assert.Contains("@keyframes ai-pulse", await css.Content.ReadAsStringAsync());
            var script = await js.Content.ReadAsStringAsync();
            Assert.Contains("widget.dataset.endpoint", script);
            Assert.DoesNotContain("@Json", script);
        }

        [Fact]
        public async Task InvoicePage_LoadsDatePickerOnce_AndNoPageOnlyLibraries()
        {
            var w = await SeedAsync(_factory);
            var (admin, _) = await LoginAsync(_factory, w.Admin);

            var html = await HtmlAsync(admin, "/QuanLyNhaTro/QuanLyHoaDon");

            Assert.DoesNotContain("chart.js", html);
            InOrder(html, "flatpickr/4.6.13/flatpickr.min.js", "/js/date-picker.js", "/js/hoadon-danh-sach.js");
            Assert.Equal(2, html.Split("flatpickr.min.js").Length);
            Assert.DoesNotContain("select2.full.min.js", html);
        }
    }
}
