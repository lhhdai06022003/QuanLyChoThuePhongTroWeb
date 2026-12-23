# Độ chính xác đọc chỉ số đồng hồ (23/12/2026)

## Cách đọc

1. Đọc cả ảnh: xác định đồng hồ điện hay nước, tìm dãy số. Không thấy khung đồng hồ hoặc chụp nhầm loại thì từ chối như trước.
2. Cắt quanh dãy số, chừa mỗi phía 1,2 lần chiều rộng và 3,5 lần chiều cao của dãy, rồi đọc lại. Không đọc được thì giữ kết quả bước 1.

Ở mỗi bước, độ tin cậy dưới 0,80 thì tăng tương phản, làm nét và quét thêm một lần. Lề cắt chọn trên tập kiểm định Roboflow, không nhìn vào 48 ảnh thật.

## Kết quả trên 48 ảnh thật (24 điện, 24 nước)

Đo bằng `OnnxMeterAccuracyEvaluationTests`; model chưa từng học các ảnh này.

| Bản | Đúng cả dãy | Đúng phần nguyên |
| --- | --- | --- |
| Trước (model 02/11/2026, một bước) | 14/48 (29,2%) | 32/48 (66,7%) |
| Hiện tại | 36/48 (75,0%), điện 18/24, nước 18/24 | 42/48 (87,5%), điện 24/24, nước 18/24 |

- Điện: 6 ảnh sai đều chỉ sai số đỏ.
- Nước: 3 ảnh sai vị trí dấu thập phân (một ảnh sai cả chữ số), 2 ảnh chụp xoay, 1 ảnh lóa.
- `nuoc_005` (904,0) bị đọc thành 9,04 với độ tin cậy 0,87: nhân viên vẫn phải xác nhận.

Trên 144 ảnh Roboflow mà cả hai model chưa học (đo bằng bản Python cùng thuật toán): đúng cả dãy từ 47,2% lên 67,4%; mAP50 từ 0,922 lên 0,973.

## Ngưỡng tin cậy

Cả model trước và model hiện tại đều không có ảnh nào trong 48 ảnh đạt 0,90, là mặc định của `AutoInvoiceOptions:NguongDoTinCay`. Để 0,90 thì ảnh nào cũng bị báo "độ tin cậy thấp". Với bản hiện tại:

| Ngưỡng | Số ảnh đạt | Đúng cả dãy | Đúng phần nguyên |
| --- | --- | --- | --- |
| 0,75 | 41/48 | 35 | 40 |
| 0,80 | 40/48 | 34 | 39 |

Chưa mức nào đạt 99% để bật `TuXacNhanAnhAi`.

## Đo lại

Ảnh và `labels.csv` (`tep,loai,gia_tri`) để ngoài repo.

```powershell
$env:QLCTPT_METER_EVAL_DIR = "<thư mục ảnh>"
dotnet test tests/QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests --filter "FullyQualifiedName~OnnxMeterAccuracyEvaluationTests" --logger "console;verbosity=detailed"
```
