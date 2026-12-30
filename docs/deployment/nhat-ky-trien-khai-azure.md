# Nhật ký triển khai TroSync lên Azure

Ghi lại các bước đã làm thật khi đưa TroSync lên Azure, theo thứ tự, kèm lựa chọn và sự cố gặp phải. Hướng dẫn chung (giải thích từng mục, bảng biến môi trường đầy đủ) ở [azure.md](azure.md); file này ghi **đã làm gì, chọn gì, ở đâu**.

Không ghi vào file này: mật khẩu, khóa API, secret, chuỗi kết nối có mật khẩu, publish profile, email hay họ tên. Repo đang công khai. Bí mật cất ở trình quản lý mật khẩu của bạn và trong App settings của Azure, GitHub Secrets.

## Tiến độ

| Bước | Việc | Trạng thái | Ngày |
| --- | --- | --- | --- |
| 0 | Chuẩn bị code, workflow GitHub Actions, CI chạy xanh | Xong | 16/11/2026 |
| 1 | Kiểm tài khoản Azure: credit, Free services, vùng được phép, Budget | Xong | 16/11/2026 |
| 2 | Tạo Resource group và PostgreSQL | Xong | 19/11/2026 |
| 3 | Tạo App Service plan và Web App | Xong | 22/11/2026 |
| 4 | Cấu hình Web App và biến môi trường | Xong | 22/11/2026 |
| 5 | Nối GitHub với Azure, deploy lần đầu, mở package GHCR | Xong | 22/11/2026 |
| 6 | Mở web, tạo admin, kiểm sau deploy | Xong | 24/11/2026 |
| 7 | Gmail, Telegram, trợ lý AI | Xong | 26/11/2026 |
| 8 | SePay Test mode, rồi chạy thật | 8.1 Xong; 8.2 tạm hoãn | 30/11/2026 |
| 9 | (Tùy chọn) Tên miền riêng từ GitHub Student Pack | Tạm hoãn | |

## Việc còn lại khi có chủ trọ dùng thật

Phần triển khai đã xong tới hết 8.1 (30/11/2026). Web chạy trên Azure, nhưng SePay vẫn ở **Test mode**, nên QR trên hóa đơn trỏ tới tài khoản giả `0000000001`. Chưa gửi hóa đơn cho người thuê thật tới khi làm xong danh sách dưới. Cách làm từng bước có trong bản Word, mục 8.2.

1. **SePay:** tắt Test mode, liên kết tài khoản ngân hàng thật của chủ trọ. Tạo webhook mới tới `/api/webhooks/payment/sepay` với cấu hình như 8.1 (Tiền vào, JSON, bật gửi lại, "Dùng để xác thực thanh toán", HMAC-SHA256), rồi chép secret mới. Xóa hoặc tắt webhook Test mode và webhook ngrok cũ.
2. **Azure → Environment variables**, đổi tất cả trong **một lần Apply**:
   - Xóa `SePay__ApiBaseUrl` (đang trỏ sandbox).
   - Đổi `SePay__WebhookSecret` sang secret mới.
   - Đổi `VietQRSettings__BankId`, `VietQRSettings__AccountNumber`, `VietQRSettings__AccountName` theo tài khoản thật.
   - Nếu dùng nút Đồng bộ thì thêm `SePay__ApiToken` thật.
3. **Thử bằng tiền thật:**
   - Chuyển 10.000đ, nội dung đúng `TTPTHD{mã hóa đơn}`: hóa đơn phải sang Đã thanh toán, có email biên lai và tin Telegram.
   - Chuyển 10.000đ, nội dung sai: Telegram phải báo "cần xử lý tay".
4. **Telegram (tùy chọn):** đổi `Telegram__DefaultChatId` từ chat riêng sang nhóm của chủ trọ (thêm bot vào nhóm; Chat ID của nhóm là số âm).
5. **Email:** kiểm `ContractAlertSettings__AdminEmail` là email của chủ trọ.
6. **Dữ liệu TEST:** xóa bằng script, xem mục "Xóa dữ liệu TEST" cuối file (xóa trên web chỉ ẩn dữ liệu và không xóa được hợp đồng gia hạn, hợp đồng đã có hóa đơn).
7. **Bước 9 (tùy chọn):** tên miền riêng. Đổi tên miền thì phải sửa `OnlinePayment__PublicBaseUrl` và URL webhook SePay.

## Giá trị cần nhớ (không bí mật)

| Mục | Giá trị |
| --- | --- |
| Subscription | Azure for Students |
| Vùng của PostgreSQL và Web App | **Japan East** (`japaneast`). Korea Central bị lỗi `SkuNotAvailable` với PostgreSQL B1ms |
| Resource group | `rg-trosync` (đã tạo 17/11/2026, Korea Central) |
| PostgreSQL server | đã tạo 19/11/2026, Japan East, Burstable B1ms, 32 GiB, PostgreSQL 16 (tên và Endpoint `<ten>.postgres.database.azure.com` ghi trong bản Word và trình quản lý mật khẩu) |
| Database | `trosync` (đã tạo 19/11/2026) |
| Tài khoản admin PostgreSQL | đã đặt (tên và mật khẩu chỉ lưu ở trình quản lý mật khẩu) |
| App Service plan | `plan-trosync` (đã tạo 22/11/2026, Linux, Basic B1, Japan East) |
| Web App | `trosync` (đã tạo 22/11/2026, Container, Linux, Japan East); địa chỉ dạng `https://trosync-<chuỗi>.japaneast-01.azurewebsites.net`, bản đầy đủ ở bản Word |
| Image | `ghcr.io/lhhdai06022003/quanlychothuephongtroweb` |
| Budget | `trosync-budget`, 35 USD/tháng, cảnh báo 50/80/100% |

---

## Bước 0. Chuẩn bị code và CI (xong 16/11/2026)

Đã làm trong repo:

- Bỏ đoạn SMTP chấp nhận mọi chứng chỉ; khóa đăng nhập (Data Protection) lưu ra thư mục bền khi có `DataProtection__KeysPath`.
- Thêm workflow `.github/workflows/ci-cd.yml`: mỗi lần push `master` chạy build và test 4 tầng trên máy Windows của GitHub (có PostgreSQL), sau đó build image Docker và deploy lên Azure. Phần deploy tự bỏ qua khi chưa có biến `AZURE_WEBAPP_NAME`.
- Commit `80aa2ad` (chuẩn bị triển khai), `a6a4567` (sửa một test).
- 20/11/2026, commit `d6ba867`: job nhắc hóa đơn và cảnh báo hợp đồng chạy mỗi ngày đúng 8:00 giờ VN (không chạy lúc khởi động), bỏ hai file trạng thái JSON và biến `BackgroundJobs__StatePath`. Bước 4 không cần biến này; vẫn cần `WEBSITES_ENABLE_APP_SERVICE_STORAGE=true` và `DataProtection__KeysPath` cho khóa đăng nhập. Always On phải bật, chỉ chạy một instance. Kiểm trên máy (DB test, Production, bật job): log báo hai job hẹn `01:00 UTC`, không gửi gì lúc khởi động, không tạo file JSON.

Chi phí GitHub Actions: miễn phí vì repo công khai và dùng runner tiêu chuẩn.

**Sự cố đã gặp:** lần chạy CI đầu FAIL 1/1063 test Web (`ContractPagePayloadTests`). Nguyên nhân: trên DB mới của GitHub, mã chi nhánh trùng mã người thuê nên test nhận nhầm; lỗi của test, không phải của web. Sửa test, CI lần hai xanh toàn bộ.

Xem log CI: repo công khai nhưng log chỉ xem được khi đăng nhập GitHub (tài khoản nào cũng được, không cần là chủ repo).

## Bước 1. Kiểm tài khoản Azure (xong 16/11/2026)

Làm trên portal.azure.com, đăng nhập bằng tài khoản Azure for Students.

### 1.1 Credit — xong

Ô tìm kiếm → **Education** → **Overview**.

- Credit: **100 USD**.
- Hết hạn sau **332 ngày** tính từ 16/11/2026, tức khoảng **14/10/2027**.
- Tài khoản Student không gắn thẻ: hết credit thì dịch vụ bị dừng, không trừ tiền.
- Kiểm lại 20/11/2026 (sau khi PostgreSQL chạy từ 19/11): vẫn 100/100 USD, còn 328 ngày (hết hạn 14/10/2027), chi phí tháng 11 là 0 USD.
- Khung Free Services trên trang này ghi Azure App Service "up to 10 apps": đó là gói F1 miễn phí, không phải B1 dự án dùng.

### 1.2 Free services — xong

**Education → Free services**: có **Azure Database for PostgreSQL**, 750 giờ/tháng, Burstable **B1MS**, 32 GB lưu trữ, 32 GB backup, áp dụng **12 tháng** đầu sau khi đăng ký (tiêu đề trang: "monthly free amounts for 12 months"); vượt mức tính giá thường.

Hệ quả chi phí: PostgreSQL miễn phí nếu tạo đúng B1ms + 32 GB; chỉ tốn App Service B1 khoảng 13 USD/tháng, nên 100 USD dùng được khoảng 7 tháng.

### 1.3 Vùng được phép — xong

**Subscriptions → Azure for Students → Policies → Compliance** → dòng **Allowed resource deployment regions** → **View assignment** → **Parameters** → `Allowed locations`.

- Vùng được phép: `malaysiawest`, `koreacentral`, `indiasouthcentral`, `indonesiacentral`, `japaneast` (vùng cuối bị cắt trên portal, xác nhận bằng Cloud Shell ngày 17/11/2026).
- **Southeast Asia (Singapore) không được phép.**
- Trạng thái "Not registered" màu đỏ của policy là bình thường với tài khoản mới.

Lúc đầu chọn Korea Central (vùng lâu năm). Khi tạo PostgreSQL B1ms thì bị lỗi `SkuNotAvailable` (Bước 2), nên **chuyển sang Japan East**. Vùng được phép không bảo đảm có máy B1ms cho tài khoản Student. Web App và PostgreSQL phải cùng vùng.

### 1.4 Budget (cảnh báo chi phí) — xong

Mục đích: Azure gửi email khi chi phí trong tháng chạm mức đặt trước. Bình thường khoảng 13 USD/tháng nên không có email; có email nghĩa là đã tạo nhầm gói tính phí.

1. Ô tìm kiếm → **Cost Management**.
2. Dòng **Scope** phía trên mặc định là tài khoản thanh toán (Billing account). Bấm **(change)** → chọn subscription **Azure for Students** → **Select**.
3. Menu trái **Monitoring → Budgets** → **+ Add**.
4. Tab **Create a budget**: Name `trosync-budget`, Reset period **Monthly**, Creation/Expiration date để mặc định, Amount **35** → **Next**.
5. Tab **Set alerts**: 3 dòng **Actual cost** 50, 80, 100 (Amount tự tính 17,5 / 28 / 35); Action group để None.
6. **Alert recipients (email)**: nhập email → **Create**.

Chữ đỏ "Action group or at least one email address is required" tự hết khi đã nhập email. Lỗi "Unique email address is required" / "value cannot be empty": mỗi email nhập một lần, xóa dòng trống thừa bằng biểu tượng thùng rác. Nên thêm `azure-noreply@microsoft.com` vào danh bạ để cảnh báo không vào Spam.

Nếu portal báo subscription không hỗ trợ Budget: bỏ qua, xem credit ở **Education → Overview** mỗi tuần.

Kết quả: đã tạo `trosync-budget`, Monthly, 35 USD, hiệu lực 01/11/2026 đến 31/10/2028, cảnh báo 50/80/100% qua email. Chi phí hiện tại 0 USD.

## Bước 2. Resource group và PostgreSQL (xong 19/11/2026)

### 2.1 Resource group — xong 17/11/2026

**Resource groups → + Create**: Subscription Azure for Students, tên `rg-trosync`, Region đổi từ (US) East US mặc định sang **(Asia Pacific) Korea Central** → Review + create → Create. Danh sách hiện `rg-trosync`, Korea Central.

### 2.2 PostgreSQL Flexible Server — xong 19/11/2026 (lần hai, Japan East)

Form **New Azure Database for PostgreSQL flexible server** mặc định: Region Canada Central, version 18, Workload Production, General Purpose D4ads_v5 (4 vCore, 128 GiB). Phải đổi hết:

- Basics: Resource group `rg-trosync`; Region (đổi trước, vì đổi vùng có thể đặt lại cấu hình máy): lần một Korea Central (lỗi, xem dưới), lần hai **Japan East**; version **16**; Workload **Dev/Test**; Availability zone No preference; High availability **Disabled**.
- Configure server: Compute tier **Burstable**, Compute size **Standard_B1ms**, Storage Premium SSD **32 GiB**, autogrow tắt, backup 7 ngày, không Geo-redundancy → Save.
- Authentication: PostgreSQL authentication only, admin username tự đặt.
- Networking: Public access, tick "Allow public access from any Azure service within Azure to this server".

**Sai đã phát hiện khi xem ảnh:** màn Compute + storage đang chọn **Standard_B2s** (ước tính 80,11 USD/tháng, không thuộc gói miễn phí). Đổi sang Standard_B1ms trước khi Save. Không chọn version 18: bản quá mới so với Npgsql 8 dự án dùng.

Đã sửa sang B1ms (17/11/2026). Ô Estimated costs hiện chữ xanh "Free upto 750 hours" và "Free upto 32 GB", tổng 23,17 USD/tháng là giá trước khi trừ phần miễn phí. Kiểm ở Cost analysis sau 2–3 ngày.

Các tab còn lại:

- Networking: Public access (allowed IP addresses) and private endpoints; tick "Allow public access to this resource through the internet" và "Allow public access from any Azure service within Azure to this server"; 0 firewall rule. Không bấm "+ Add 0.0.0.0 - 255.255.255.255" (mở DB cho cả Internet), chưa thêm IP máy cá nhân.
- Security: Service-managed key. Tags: trống.
- Review + create lần một đã kiểm: rg-trosync, Korea Central, version 16, Burstable B1ms 32 GiB P4, High availability / autogrow / Geo-redundancy Not enabled, backup 7 ngày. Tên server và tên đăng nhập quản trị đã đặt (không ghi ở đây; lưu cùng mật khẩu).

**Sự cố 17/11/2026, lần tạo đầu ở Korea Central:** deployment failed, Status Conflict, lỗi `SkuNotAvailable` ("Specified SKU is not supported in this region"). Tài khoản Student bị chặn B1ms ở vùng này dù form cho chọn. Không tốn tiền.

Kiểm bằng Cloud Shell (Bash, chọn "No storage account required"; lệnh chỉ đọc):

- `az policy assignment list --query "[].parameters.listOfAllowedLocations.value"`: đủ 5 vùng được phép là `malaysiawest`, `koreacentral`, `indiasouthcentral`, `indonesiacentral`, **`japaneast`** (danh sách ở Bước 1.3 bị cắt mất vùng cuối).
- `az postgres flexible-server list-skus -l <vung>`: cả 4 vùng đầu đều liệt kê Standard_B1ms, kể cả Korea Central vừa lỗi. Lệnh này **không** báo hạn chế riêng của tài khoản, chỉ dùng tham khảo.
- `az appservice list-locations --sku B1 --linux-workers-enabled`: cả 5 vùng đều có App Service B1 Linux.

Hướng xử lý: tạo lại ở vùng khác, thứ tự thử Japan East → Malaysia West → Indonesia Central → India South Central. Web App (Bước 3) phải đặt cùng vùng với PostgreSQL tạo được. Resource group `rg-trosync` giữ nguyên ở Korea Central (vùng của resource group không ràng buộc vùng tài nguyên bên trong).

**Lần hai, Japan East (19/11/2026):**

- Đặt tên server mới (không dùng lại tên lần một). Form ở Japan East đặt lại nhiều mục: Region về Canada Central, Compute về Standard_B2s, Authentication về "PostgreSQL and Microsoft Entra", ô "Allow public access from any Azure service" bị bỏ tick. Phải kiểm lại từng mục.
- Configure server: **Storage type mặc định Premium SSD v2**, làm ô Burstable bị mờ ("Burstable compute tier is not supported for server with Premium SSD v2"), ước tính 747,80 USD/tháng. Đổi Storage type sang **Premium SSD** trước, rồi mới chọn Burstable → Standard_B1ms. Sau đó portal hiện "Free upto 750 hours / 32 GB", tổng ước tính 23,40 USD/tháng (giá trước khi trừ miễn phí).
- Review + create: Japan East, Availability zone No preference, version 16, Burstable B1ms 32 GiB P4, High availability / autogrow / Geo-redundancy / Immutable Not enabled, backup 7 ngày, Public access + Allow Azure service Yes, 0 firewall rule, Service-managed key.
- Kết quả: deployment complete khoảng 5 phút. Overview: Status **Ready**, Japan East, Burstable B1ms 1 vCore 2 GiB RAM 32 GiB, PostgreSQL 16.15, Availability zone 1, High availability Not enabled.

Server lỗi ở Korea Central: dòng còn sót trong `rg-trosync`, Overview báo "Cannot read properties of undefined (reading 'createdAt')", `az postgres flexible-server show` báo `ResourceNotFound`, danh sách hiện Status **Dropping** rồi tự mất. `az postgres flexible-server list -o table` không còn server nào trước khi tạo lần hai. Không sửa được server lỗi (vùng không đổi được sau khi tạo). Phần miễn phí 750 giờ tính chung cả tài khoản, chỉ giữ một server chạy.

### 2.3 Database `trosync` — xong 19/11/2026

Server → **Settings → Databases** → **+ Add** → Name `trosync` (UTF8, en_US.utf8 mặc định) → Save. Danh sách: `azure_maintenance`, `azure_sys` (hệ thống), `postgres`, `trosync`. Endpoint của server ghi ở trình quản lý mật khẩu cùng tên đăng nhập quản trị (Bước 4 cần để tạo chuỗi kết nối).

## Bước 3. App Service plan và Web App (xong 22/11/2026)

### 3.1 App Service plan — xong 22/11/2026

**App Service plans → + Create**: Subscription Azure for Students, Resource Group `rg-trosync`, Name `plan-trosync`, Operating System **Linux**, Region **Japan East**, Pricing plan **Basic B1** (1,75 GB, 1 vCPU; form hiện sẵn B1, không cần Explore pricing plans). Zone redundancy bị mờ ở Disabled ("not available on the selected pricing tier"). Review + create ghi SKU **Basic**, Size **Small** (tức B1); trang này không hiện giá. Create → deployment complete dưới 1 phút. Từ đây credit bị trừ khoảng 13 USD/tháng.

### 3.2 Web App — xong 22/11/2026

**App Services → + Create → Web App** (không chọn Web App + Database).

- Basics: Resource Group `rg-trosync`; Name **`trosync`**; Publish **Container**; Linux; Japan East; Linux Plan `plan-trosync (B1)`; Zone redundancy Disabled; Managed Instance tắt.
- Form không cho tắt **Secure unique default hostname** (Review ghi Enabled): địa chỉ luôn có chuỗi ngẫu nhiên, dạng `trosync-<chuỗi>.japaneast-01.azurewebsites.net`. Ban đầu đặt Name `QuanLyChoThuePhongTroWeb`, đổi sang `trosync` cho địa chỉ gọn (tên không đổi được sau khi tạo).
- Database: không tick Create a Database.
- Container: **Sidecar support mặc định bật**, kèm ô Port 80 → **tắt**. Lý do: workflow dùng `azure/webapps-deploy@v3` với `images:` (chế độ một container); app nghe 8080 nên cổng do `WEBSITES_PORT=8080` quyết định. Sau khi tắt: Other container registries, Public, `https://mcr.microsoft.com`, `appsvc/staticsite:latest`, Startup Command trống. Review không còn dòng Site Container Name / Port.
- Networking mặc định (public On, VNet integration Off). Monitor + secure: Application Insights **No**, Defender không tick.
- Chọn Container thì **không có tab Deployment**; Review ghi Basic authentication **Disabled**, Continuous deployment Not enabled. Bật SCM Basic Auth ở Bước 4.
- Kết quả: deployment complete khoảng 1 phút. Overview: Status **Running**, Japan East, `plan-trosync (B1: 1)`, Container Image là image tạm; mở Default domain thấy trang "Hey, App Service developers!".

## Bước 4. Cấu hình Web App (xong 22/11/2026)

### 4.1 General settings — xong

**Settings → Configuration → General settings**: SCM Basic Auth Publishing Credentials **bật**; FTP Basic Auth tắt, FTP state Disabled; **Always on** bật; **HTTPS only** bật; Minimum Inbound TLS và SCM Minimum Inbound TLS **1.2**; Session affinity tắt; Client certificate mode Ignore. Apply → Continue.

- Trang này **không có ô Web sockets** (Web App Linux, portal mới). Kiểm chuông thông báo ở Bước 6.
- **Chưa bật Health check**: image tạm không có `/QuanLyNhaTro/DangNhap`. Bật sau lần deploy đầu.

### 4.2 Biến môi trường — xong

Azure tạo sẵn 4 biến: `DOCKER_REGISTRY_SERVER_PASSWORD` (trống), `DOCKER_REGISTRY_SERVER_URL` (`https://mcr.microsoft.com`), `DOCKER_REGISTRY_SERVER_USERNAME` (trống), `WEBSITES_ENABLE_APP_SERVICE_STORAGE` (`false`). Đã sửa URL thành `https://ghcr.io`, storage thành `true`, xóa hai biến trống.

Thêm: `WEBSITES_PORT=8080`, `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, `DataProtection__KeysPath=/home/DataProtection-Keys`, `OnlinePayment__PublicBaseUrl` (Default domain của Web App, không có `/` cuối), và các biến bí mật `ConnectionStrings__DefaultConnection`, `AdminSeed__Password`, `Cloudinary__CloudName`, `Cloudinary__ApiKey`, `Cloudinary__ApiSecret` (giá trị chỉ ở Azure và trình quản lý mật khẩu). Tổng 12 biến, Apply cuối trang → Confirm.

- Username/Password trong chuỗi kết nối là tài khoản quản trị PostgreSQL (Bước 2.2); xem tên ở server → Overview → Administrator login; quên mật khẩu thì Reset password.
- **Sự cố:** một ảnh chụp danh sách lúc đang Show values làm lộ giá trị `AdminSeed__Password` (mật khẩu yếu). Đã yêu cầu đổi sang mật khẩu mạnh, không lưu ảnh đó. Luôn Hide values trước khi chụp.
- Bấm Apply trong hộp thoại từng biến chưa lưu lên Azure: dòng có vạch tím bên trái là chưa lưu.
- Cân nhắc thay Cloudinary bằng Azure Blob Storage: không làm. Cloudinary Free không hết hạn, code đã có và đã test (tên Cloudinary nằm cả ở Application và cổng khách vãng lai); Blob chỉ miễn phí 5 GB trong 12 tháng và phải viết lại service.

## Bước 5. Deploy lần đầu (xong 22/11/2026)

- Overview → **Download publish profile** (`trosync.PublishSettings`, khoảng 2 KB). Trước deploy Overview ghi Runtime status "Issues Detected": image tạm nghe cổng 80 trong khi `WEBSITES_PORT=8080`, bình thường.
- GitHub → Settings → Secrets and variables → Actions: secret `AZURE_WEBAPP_PUBLISH_PROFILE`, variable `AZURE_WEBAPP_NAME=trosync`. Xóa file publish profile khỏi máy.
- Actions → CI/CD → **Run workflow** (master): lần chạy #5 xanh, 12 phút 37 giây (Build và test khoảng 7 phút; Build image và deploy Azure khoảng 5 phút).
- Package GHCR **đã công khai sẵn** (repo công khai), tải manifest không cần đăng nhập; không phải đổi visibility.
- Khoảng 3 phút sau deploy, `/QuanLyNhaTro/DangNhap` trả 200 "Đăng nhập | TroSync", server Kestrel.
- Log stream trống tới khi bật **App Service logs → Application logging: File System** (35 MB, 3 ngày). Log có `Request finished ... https://...` (forwarded headers đúng). Tìm `chạy lại` (Last 60 minutes): `ContractExpiryAlertJob` và `InvoiceReminderJob` hẹn **2026-11-23 01:00 UTC**.

## Bước 6. Kiểm sau deploy (xong 24/11/2026)

- Xong: trang đăng nhập có HTTPS; đăng nhập `admin` bằng mật khẩu `AdminSeed__Password` vào được Bảng điều khiển (dữ liệu trống); đã xóa biến `AdminSeed__Password` (còn 11 biến).
- 24/11/2026: đã đổi mật khẩu admin trong web (`/QuanLyNhaTro/DoiMatKhau`).
- 24/11/2026: bật Health check (Configuration → tab Health check, path `/QuanLyNhaTro/DangNhap`, threshold 10 phút). Một instance nên Azure không gỡ instance, chỉ thay instance nếu không khỏe liên tục 1 giờ. Metrics → Health check status (Avg) ở mức 100.
- 24/11/2026: tạo dữ liệu thử (chi nhánh `CNTEST`, phòng P.101, một người thuê, hợp đồng và một bản gia hạn); sơ đồ phòng đúng (đã thuê, còn 37 ngày). Tải ảnh phòng lên Cloudinary được (1/10 ảnh).
- Giữ dữ liệu TEST tới khi bàn giao cho chủ trọ thật (cùng lúc Bước 8.2) (cần hợp đồng, hóa đơn để thử email, QR, SePay); email người thuê TEST phải là email của người làm thử.
- 24/11/2026: chuông thông báo nhận thông báo gia hạn hợp đồng. Restart Web App xong, Overview ghi Health Check 100% (Healthy 1 / Degraded 0).
- Tải lại web sau Restart vẫn còn đăng nhập (khóa phiên trong `/home` được giữ).
- Phát hiện: mặc định `Gemini:Model` trong `GeminiChatModel.cs` là `gemini-1.5-flash` (model cũ); trên Azure phải đặt `Gemini__Model` cùng model đang chạy ở máy (Bước 7).

## Bước 7. Gmail, Telegram, trợ lý AI (xong 26/11/2026)

- 25/11/2026, 7.1: thêm `EmailSettings__SenderEmail`, `EmailSettings__Password` (App Password), `EmailSettings__SenderName`, `AutoReminderSettings__Enabled=true`, `ContractAlertSettings__Enabled=true`, `ContractAlertSettings__AdminEmail`; Apply → "Successfully updated app settings". Danh sách 18 biến: có thêm `WEBSITE_HEALTHCHECK_MAXPINGFAILURES` do Azure tự tạo khi bật Health check (giữ nguyên).
- 25/11/2026: phát hành hóa đơn T11 P.101 (TEST), email hóa đơn tới hộp thư người thử, người gửi "TroSync". 7.1 xong.
- Khung QR trong email trống (chưa có `VietQRSettings__*`, Bước 8). Số tiền trong email hiện `1,000,000`: `MailKitEmailService` dùng `string.Format("{0:#,##0}")` theo culture hiện tại, container không có culture vi-VN; tiêu đề cột ghi "Don giá" thiếu dấu. Lỗi hiển thị nhỏ, chưa sửa.
- Ghi chú: hợp đồng gia hạn sớm hiện "Đang hoạt động" trước ngày bắt đầu, hợp đồng cũ "Đã gia hạn". Đúng spec `docs/features/thanh-ly-gia-han-hop-dong/spec.md` mục 5.2, không phải lỗi deploy.
- 25/11/2026, 7.2: thêm `Telegram__Enabled=true`, `Telegram__BotToken`, `Telegram__DefaultChatId` (chat riêng, Chat ID số dương; sau này đổi sang nhóm thì sửa một biến). 21 biến; web vẫn trả 200 sau Apply. Telegram chỉ gửi khi có chuyển khoản online, thử ở Bước 8.
- 25/11/2026, 7.3: thêm `Gemini__ApiKey`, `Gemini__Model` (23 biến, "Successfully updated app settings"). Thử trợ lý: "Trợ lý AI tạm thời không phản hồi (HTTP 503)". AI Studio → Usage ghi 3 lỗi `503 ServiceUnavailable` hôm nay: yêu cầu tới Google, khóa và tên model đúng, model quá tải phía Google. Log stream giao diện preview không thấy dòng `Lỗi Gemini API`; thử lại bằng giao diện cũ. `GeminiChatModel` không tự thử lại khi 503.
- 26/11/2026: hỏi lại vẫn 503. Lỗi 503 "model is overloaded / high demand" là lỗi dung lượng phía Google, gặp nhiều ở gói miễn phí (diễn đàn Google AI Developers). Hướng xử lý: đọc nội dung lỗi trong Log stream giao diện cũ; thử model khác trong AI Studio Chat rồi đặt mã model vào `Gemini__Model`; lâu dài thêm thử lại có giãn cách khi 503 (cần sửa `GeminiChatModel`).
- 26/11/2026: đổi `Gemini__Model` từ bản 3.8 Flash sang **2.5 Flash** → trợ lý trả lời được. Bước 7 xong (Telegram thử cùng SePay ở Bước 8).

## Bước 8. VietQR và SePay (8.1 xong, 8.2 tạm hoãn)

- 26/11/2026, 8.1 Test mode: tạo tài khoản giả MBBank `0000000001`; webhook "Gửi tới URL của tôi", Tiền vào, JSON, bật gửi lại, bật "Dùng để xác thực thanh toán" (không bật "Chỉ gửi khi có mã thanh toán", không lọc tiền tố), HMAC-SHA256.
- Azure thêm `VietQRSettings__BankId`, `VietQRSettings__AccountNumber`, `VietQRSettings__AccountName`, `SePay__Enabled`, `SePay__WebhookSecret`, `SePay__ApiBaseUrl` (sandbox; xóa khi chạy thật). POST không chữ ký vào `/api/webhooks/payment/sepay`: 404 ngay sau Apply (web chưa khởi động lại), khoảng 1 phút sau 401 (đã bật, từ chối vì thiếu chữ ký).
- Gửi thử webhook từ SePay: "Gửi thử thành công! HTTP 200 (692ms)". Còn webhook cũ trỏ ngrok cùng tài khoản: khuyên tắt khi thử Azure.
- Người dùng gửi thử giao dịch tiền vào từ SePay: Telegram (chat riêng) nhận được tin. 7.2 Telegram xác nhận chạy trên Azure. Chờ mô phỏng `TTPTHD1` đủ 1.218.000 để kiểm hóa đơn Đã thanh toán và email biên lai.
- 30/11/2026: mô phỏng Tiền vào 1.218.000, nội dung `TTPTHD1`, tài khoản giả. Hóa đơn tháng 11 P.101 chuyển "Đã thanh toán"; Telegram "THU TIỀN TRỌ THÀNH CÔNG", trạng thái "ĐÃ THANH TOÁN ĐỦ", kèm mã giao dịch SePay; email biên lai "ĐÃ THU TIỀN", còn nợ 0đ; chuông "Đã nhận chuyển khoản 1.218.000đ – P.101". **8.1 xong.** Chưa chụp ảnh trường hợp sai nội dung (Telegram "cần xử lý tay").
- 30/11/2026: **tạm hoãn 8.2 và Bước 9**, vì chưa có chủ trọ dùng thật (chưa có tài khoản ngân hàng thật để liên kết SePay). Trong lúc còn Test mode, QR trên hóa đơn trỏ tài khoản giả `0000000001`, nên chỉ dùng để trình diễn. Dữ liệu TEST giữ lại để demo, xóa khi bàn giao.

## Deploy sổ chi phí và model đọc đồng hồ mới (24/12/2026)

- Push `master` `7c4d47c`: CI/CD đạt cả hai job (test; build image và deploy). Web phục vụ bản mới từ 00:10, migration `AddPhieuChi` chạy lúc khởi động.
- Thêm `AutoInvoiceOptions__NguongDoTinCay=0.75`, giữ `AutoInvoiceOptions__TuXacNhanAnhAi` tắt.
- Người dùng thử tay, đều đạt: ghi phiếu chi 10.000 đ kèm ảnh, báo cáo Lợi nhuận tăng đúng rồi trở về sau khi hủy; gửi một ảnh đồng hồ (chưa ghi lại số đọc và thời gian); hỏi trợ lý AI lợi nhuận tháng 12/2026 theo chi nhánh.

## Xóa dữ liệu TEST (28/12/2026)

- Đã kiểm: server `trosync-db-vn` có sao lưu tự động mỗi ngày, giữ 7 ngày; vào `psql` bằng Cloud Shell được. DB có hai chi nhánh: `CNTEST` (ID 3, test) và `GD` Giang Điền (ID 5, thật).
- Script [xoa-chi-nhanh-test.sql](xoa-chi-nhanh-test.sql) chỉ xóa `CNTEST`, không tự COMMIT, tự dừng nếu số liệu chi nhánh khác thay đổi. Đã chạy thử trên DB test rồi ROLLBACK.
- Cách chạy: Cloud Shell → Manage files → Upload file script; vào `psql`; gõ `\i xoa-chi-nhanh-test.sql`; đọc kết quả; `COMMIT;` hoặc `ROLLBACK;`.
- [x] Chạy trên Azure 28/12/2026: người dùng báo đã `COMMIT`. Trước khi lưu, script in ra: xóa 1 phòng, 2 hợp đồng (gốc và gia hạn), 1 hóa đơn, 2 bản ghi điện nước, 1 ảnh đồng hồ, 1 phiếu chi, 1 người thuê TEST cùng tài khoản và 4 thông báo, chi nhánh `CNTEST`.
- Giang Điền giữ nguyên trước và sau: 15 phòng, 1 hợp đồng, 1 hóa đơn 1.118.129 đ.
- [x] Kiểm lại trên web (sơ đồ phòng, báo cáo của Giang Điền): người dùng xác nhận 28/12/2026.
- [x] Hóa đơn 1.118.129 đ của Giang Điền, so tiền điện nước với số đồng hồ (bản trên Azure chưa có phần sửa tính đủ số đồng hồ): người dùng xác nhận 28/12/2026.
- [x] Quê quán của người thuê từng bị bấm Sửa: người dùng xác nhận 28/12/2026.
- [ ] Mã QR trên hóa đơn: SePay còn Test mode thì QR trỏ tài khoản giả `0000000001`, chưa cho khách quét để chuyển tiền thật (Bước 8.2).
- [ ] Tùy chọn: xóa hai ảnh test trên Cloudinary `room_listings/f8b48f30b10d847fdc45ab16c2efcf5b_jxertz` và `meter_readings/dien_001_gxwa8e`.
- [x] 19 người thuê (ID 3–21) chưa có hợp đồng trên hệ thống: ai đang ở thật thì cần lập hợp đồng để tính tiền. Người dùng xác nhận 28/12/2026.

## Sao lưu bằng pgAdmin (29/12/2026)

- Người dùng backup `trosync` từ pgAdmin trên máy (Format Custom, UTF8, không lưu Owner/Privileges). Đã đọc mục lục file: đủ 39 bảng, 73 khóa ngoại.
- [x] Khôi phục thử vào database trên máy `trosync_kiemtra`: người dùng báo số chi nhánh, phòng, người thuê, hợp đồng, hóa đơn và tổng tiền hóa đơn giống bản Azure.
- Lịch: mỗi tháng một lần sau khi chốt hóa đơn, và trước khi chạy SQL xóa hoặc deploy bản có migration. Bản tự động của Azure giữ 7 ngày.
- File backup có thông tin khách thật: để ngoài repo. Không chạy web với database khôi phục vì tác vụ nền có thể gửi email cho khách.
- [ ] Chưa thử: Restore từ bản tự động của Azure sang server mới.
