# Máy Tính Lãi Suất Vay — Bản Chuyên Viên Ngân Hàng (Windows Portable v2.1)

> **© Bản quyền & Thiết kế: Trịnh Khánh — ĐT/Zalo: 0919616090**

Phần mềm tính lãi suất vay vốn, thẩm định tín dụng, mô phỏng trả nợ trước hạn, báo động đầu tháng Âm lịch và trình bày phương án vay cho khách hàng với giao diện tối giản giống **Máy tính cơ bản Windows 11**. Đóng gói gọn trong **1 file `TinhLaiSuatVay.exe` (~240 KB)**, chạy ngay trên Windows 10/11 mà **không cần cài đặt**.

## Tải & Chạy ngay
1. Tải file [`TinhLaiSuatVay.exe`](./TinhLaiSuatVay.exe) về máy Windows 10/11.
2. Nhấp đúp để chạy ngay (không cần cài thêm phần mềm).
3. Đăng nhập lần đầu bằng tài khoản quản trị mặc định: **`admin` / `123456`** (nên đổi mật khẩu ngay trong mục **Quản lý TK**).
4. Xem tài liệu giới thiệu chi tiết có hình ảnh giao diện tại [`GioiThieu_PhanMem_TinhLaiSuatVay_TrinhKhanh.docx`](./GioiThieu_PhanMem_TinhLaiSuatVay_TrinhKhanh.docx).

## Tính năng nổi bật (v2.1)
1. **Giao diện Máy tính cơ bản dễ thao tác:**
   - Bàn phím số `0–9`, phím `000`, `AC`, `CE`, `⌫`, hỗ trợ nhập bằng bàn phím thật (`0–9`, `.`, `↑`/`↓`, `Tab`, `Enter`, `Esc`, `Ctrl+C`).
   - Chuyển nhanh đơn vị 1 chạm: `VNĐ ⇄ Triệu`, `%/năm ⇄ %/tháng`, `Tháng ⇄ Năm`.
2. **Nghiệp vụ tính lãi ngân hàng chuẩn:**
   - **3 phương thức:** Dư nợ giảm dần (Gốc đều), Trả góp đều (EMI / Niên kim), Lãi phẳng.
   - **Lãi suất 2 giai đoạn (Ưu đãi + Thả nổi)** & **Ân hạn nợ gốc**.
   - **Quy ước ngày tính lãi:** Chuẩn tháng (`/12`) hoặc **Ngày thực tế / 365** (Thông tư 14/2017/TT-NHNN) theo **Ngày giải ngân** cụ thể.
3. **Bộ công cụ Tín dụng Ngân hàng (4 Tab chuyên sâu):**
   - **Thẩm định DTI & LTV** có cảnh báo 3 mức an toàn và hạn mức tối đa 70% / 80% TSĐB.
   - **Tính ngược Hạn mức vay tối đa** từ số tiền khách có thể trả mỗi tháng (1 chạm áp dụng vào Máy tính chính).
   - **So sánh song song 2 phương án A & B** kèm kết luận phương án tiết kiệm hơn và sao chép gửi Zalo.
   - **Trả nợ trước hạn & Biểu phí phạt theo từng năm:** Tùy chỉnh mức phạt Năm 1–5+ và phí tối thiểu (kèm 3 mẫu ngân hàng phổ biến), bảng tổng hợp tất toán theo từng năm, mô phỏng **Trả trước một phần gốc** (*Giảm tiền trả hàng tháng* hoặc *Rút ngắn thời gian vay*) và chép Zalo / in kèm Phiếu PDF.
4. **Báo động Trả nợ Đầu tháng Âm lịch (Chuẩn Âm lịch Việt Nam GMT+7):**
   - Hiển thị ngày Âm lịch hôm nay và đếm ngược tới **Mùng 1 Âm lịch** ngay trên Máy tính chính.
   - Cài đặt báo động tự động (Popup + Chuông kêu) vào **Mùng 1 / Mùng 2 / Mùng 3 ÂL** và nhắc trước 0–3 ngày; quản lý danh sách khoản vay cần nhắc nợ; xem **Lịch 12 kỳ Mùng 1 ÂL sắp tới**; chép tin nhắn nhắc nợ đầu tháng ÂL gửi Zalo và **xuất file lịch `.ics`** nạp vào Outlook / Google Calendar / Điện thoại.
5. **Quản lý Khách hàng & Màn hình Trình bày chuyên nghiệp:**
   - Lưu danh sách khách hàng tư vấn (`customers_data.xml` cục bộ, tự đồng bộ DTI/LTV, Lịch trả nợ, Zalo, PDF).
   - **Chế độ Trình bày (`Trình bày`)**: Giao diện trình chiếu riêng khi xoay màn hình cho khách xem, biểu đồ tỷ trọng **Tiền gốc vs Tiền lãi** và lịch trả tiêu biểu.
6. **Lịch trả nợ & Xuất hồ sơ:**
   - **In Phiếu Tư Vấn / Lưu PDF** (kèm bảng phạt trả trước theo từng năm), **Xuất Excel (.csv)** chuẩn UTF-8 và **Chép mẫu Zalo**.
7. **Đăng nhập & Phân quyền bảo mật:**
   - Mật khẩu mã hóa chuẩn **PBKDF2 (50.000 vòng) + Salt ngẫu nhiên** (`accounts_data.xml`).
   - Phân quyền **Quản trị viên (`Admin`)** và **Chuyên viên (`Staff`)**, tách riêng tệp khách hàng theo từng tài khoản.

## Biên dịch lại từ mã nguồn
Chạy `build.ps1` bằng PowerShell trên Windows (sử dụng sẵn `.NET Framework 4.x`, không cần cài Visual Studio):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Liên hệ & Bản quyền
- **Người thiết kế & Bản quyền:** Trịnh Khánh
- **Điện thoại / Zalo:** `0919616090`
