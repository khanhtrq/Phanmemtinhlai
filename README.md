# Máy Tính Lãi Suất Vay — Bản Chuyên Viên Ngân Hàng (Windows Portable)

> **© Bản quyền thuộc về Khánh Trịnh - 0919616090**

Phần mềm tính lãi suất vay vốn, thẩm định tín dụng và trình bày phương án vay cho khách hàng với giao diện tối giản giống **Máy tính cơ bản Windows 11**. Đóng gói gọn trong **1 file `TinhLaiSuatVay.exe` (~177 KB)**, chạy ngay trên Windows 10/11 mà **không cần cài đặt**.

## Tải & Chạy ngay
1. Tải file [`TinhLaiSuatVay.exe`](./TinhLaiSuatVay.exe) về máy Windows 10/11.
2. Nhấp đúp để chạy ngay (không cần cài thêm phần mềm).
3. Đăng nhập lần đầu bằng tài khoản quản trị mặc định: **`admin` / `123456`** (nên đổi mật khẩu ngay trong mục **Quản lý TK**).

## Tính năng chính
1. **Giao diện Máy tính cơ bản dễ thao tác:**
   - Bàn phím số `0–9`, phím `000`, `AC`, `CE`, `⌫`, hỗ trợ nhập bằng bàn phím thật (`0–9`, `.`, `↑`/`↓`, `Tab`, `Enter`, `Esc`, `Ctrl+C`).
   - Chuyển nhanh đơn vị 1 chạm: `VNĐ ⇄ Triệu`, `%/năm ⇄ %/tháng`, `Tháng ⇄ Năm`.
2. **Nghiệp vụ tính lãi ngân hàng chuẩn:**
   - **3 phương thức:** Dư nợ giảm dần (Gốc đều), Trả góp đều (EMI / Niên kim), Lãi phẳng.
   - **Lãi suất 2 giai đoạn (Ưu đãi + Thả nổi)** & **Ân hạn nợ gốc**.
   - **Quy ước ngày tính lãi:** Chuẩn tháng (`/12`) hoặc **Ngày thực tế / 365** (Thông tư 14/2017/TT-NHNN) theo **Ngày giải ngân** cụ thể.
3. **Bộ công cụ Tín dụng Ngân hàng:**
   - **Thẩm định DTI & LTV** có cảnh báo 3 mức an toàn và hạn mức tối đa 70% / 80% TSĐB.
   - **Tính ngược Hạn mức vay tối đa** từ số tiền khách có thể trả mỗi tháng (1 chạm áp dụng vào Máy tính chính).
   - **So sánh song song 2 phương án A & B** kèm kết luận phương án tiết kiệm hơn và sao chép gửi Zalo.
4. **Quản lý Khách hàng & Màn hình Trình bày chuyên nghiệp:**
   - Lưu danh sách khách hàng tư vấn (`customers_data.xml` lưu cục bộ trên máy, tự đồng bộ sang DTI/LTV, Lịch trả nợ, Zalo, PDF).
   - **Chế độ Trình bày (`Trình bày`)**: Giao diện trình chiếu riêng khi xoay màn hình cho khách xem, biểu đồ tỷ trọng **Tiền gốc vs Tiền lãi** và lịch trả tiêu biểu.
5. **Lịch trả nợ, Tất toán trước hạn & Xuất hồ sơ:**
   - Mô phỏng tất toán sớm ngay tại bất kỳ kỳ nào (tính dư nợ gốc còn lại, phí phạt, tổng nộp tất toán, lãi tiết kiệm ròng).
   - **In Phiếu Tư Vấn / Lưu PDF**, **Xuất Excel (.csv)** chuẩn UTF-8 và **Chép mẫu Zalo**.
6. **Đăng nhập & Phân quyền bảo mật:**
   - Mật khẩu mã hóa chuẩn **PBKDF2 (50.000 vòng) + Salt ngẫu nhiên**.
   - Phân quyền **Quản trị viên (`Admin`)** (tạo/sửa/khóa/xóa tài khoản, đặt lại mật khẩu) và **Chuyên viên (`Staff`)** (tách riêng tệp khách hàng theo tài khoản).

## Biên dịch lại từ mã nguồn
Chạy `build.ps1` bằng PowerShell trên Windows (sử dụng sẵn trình biên dịch `.NET Framework 4.x`, không cần cài Visual Studio):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Liên hệ & Bản quyền
- **Bản quyền & Tác giả:** Khánh Trịnh
- **Điện thoại / Zalo:** `0919616090`
