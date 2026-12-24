# Kết quả train lại model đọc đồng hồ (23/12/2026)

## 48 ảnh đồng hồ Việt Nam (24 điện, 24 nước)

| Model | Cách đọc | Đúng cả dãy | Đúng phần nguyên |
| --- | --- | --- | --- |
| Cũ | Một bước (ứng dụng đang dùng) | 14/48 (29,2%; KTC 95% 18,2–43,2) | 32/48 (66,7%; 52,5–78,3) |
| Cũ | Hai bước | 24/48 (50,0%; 36,4–63,6) | 39/48 (81,2%; 68,1–89,8) |
| Nền (Roboflow) | Hai bước | 36/48 (75,0%; 61,2–85,1) | 42/48 (87,5%; 75,3–94,1) |
| Học thêm (kiểm tra chéo 4 phần) | Hai bước | 34/48 (70,8%; 56,8–81,8) | 43/48 (89,6%; 77,8–95,5) |

McNemar, đúng cả dãy: cũ một bước với nền hai bước 23 ảnh sai thành đúng, 1 ảnh đúng thành sai, p < 0,001. Nền với học thêm: 2 và 4 ảnh, p = 0,69, chưa thấy khác biệt.

## 144 ảnh kiểm tra Roboflow (44 điện, 100 nước, các model đều chưa học)

| Model | Cách đọc | Đúng cả dãy | Đúng phần nguyên |
| --- | --- | --- | --- |
| Cũ | Một bước | 68/144 (47,2%) | 111/144 (77,1%) |
| Nền | Hai bước | 97/144 (67,4%) | 122/144 (84,7%) |
| Học thêm | Hai bước | 96/144 (66,7%) | 122/144 (84,7%) |

## mAP trên 144 ảnh kiểm tra Roboflow

Tính trên Colab bằng Ultralytics 8.4.198, model ONNX, ảnh 640, đọc một bước (mAP không đo cách đọc hai bước).

| Model | Precision | Recall | mAP50 | mAP50-95 |
| --- | --- | --- | --- | --- |
| Cũ | 0,942 | 0,866 | 0,922 | 0,544 |
| Nền | 0,965 | 0,935 | 0,973 | 0,582 |
| Học thêm | 0,955 | 0,928 | 0,969 | 0,589 |

Vùng thập phân, cũ và nền: recall 0,731 và 0,935; mAP50 0,885 và 0,968. Từng lớp xem `map/map_theo_lop.csv`.

## Cách làm và hạn chế

- Bước 14, 15 chấm trên máy cá nhân bằng đúng mã của notebook; lề cắt 1,2/3,5 chọn trên tập valid Roboflow, không nhìn 48 ảnh.
- Model nền: YOLOv8s, 5.412 ảnh train (gồm ảnh cắt), dừng ở vòng 53, lấy vòng 38, 1,288 giờ trên Tesla T4.
- 48 ảnh là ít, khoảng tin cậy rộng. Ảnh điện Roboflow trong tập kiểm tra chỉ gồm ảnh đọc được số đỏ nên có thể dễ hơn thực tế.
- Nhãn số đỏ: 304 ảnh, 174 nhãn chỉ do AI đọc; kiểm mẫu 60 ảnh trùng 51/56 khi người đọc độc lập.
