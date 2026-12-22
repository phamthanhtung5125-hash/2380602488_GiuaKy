# Kịch bản quay Demo Full-Screen — Ứng dụng thi TOEIC Reading (MSSV: 2380602488)

1. **Chuẩn bị**:
   - Mở SQL Server (`localhost\SQLEXPRESS`, DB `TOEICDb`), mở `TOEIC.Web.Mvc` (Web Giảng viên), `TOEIC.Web.Host` (API cổng `5100`), và Android Emulator (`Medium_Phone_API_37.0`) chạy Flutter App.
2. **Phần 1 — Giảng viên (Website MVC)**:
   - Đăng nhập bằng `admin` / `123qwe`.
   - Vào menu **Quản lý đề thi** → bấm **Import đề từ Word (.docx)**.
   - Demo trường hợp lỗi: upload file `.docx` sai định dạng → hệ thống hiển thị bảng lỗi (vị trí, loại lỗi, gợi ý sửa) và **không lưu gì vào CSDL**.
   - Demo trường hợp chuẩn: upload `docs/TOEIC_Reading_v03_Tagged.docx` → import thành công 100 câu → chuyển sang trang **Xem trước đề thi**.
   - Rà soát Part 5, Part 6, Part 7 (có ảnh nhúng), sửa thử 1 câu hỏi khi đề ở trạng thái `Draft` và lưu lại.
   - Bấm **Cho phép thi (Xuất bản)** → hệ thống trộn câu Part 5 & trộn đáp án A–D, chuyển sang `Published` và khóa chỉnh sửa.
3. **Phần 2 — Sinh viên (Mobile App trên Android Emulator)**:
   - Mở app Flutter → đăng nhập `sv01` / `123qwe`.
   - Xem **Danh sách đề thi** (chỉ hiển thị đề đã `Published`: tên đề, 75 phút, 100 câu).
   - Bấm **Bắt đầu làm bài**:
     - Quan sát đồng hồ đếm ngược 75 phút.
     - Chọn đáp án ở Part 5, thử **Hủy chọn** / đổi đáp án.
     - Dùng **Bảng điều hướng câu hỏi** nhảy sang Part 6/7 (hiển thị bài đọc + ảnh + câu hỏi phụ thuộc).
     - Bấm **Nộp bài** khi chưa làm hết → hiển thị cảnh báo số câu chưa làm → xác nhận nộp sớm.
   - Xem màn hình **Kết quả**: điểm số, số câu đúng / sai / bỏ qua, lọc câu sai và xem gợi ý giải thích.
4. **Phần 3 — Thống kê & Phân tích (Website Giảng viên)**:
   - Quay lại Web Giảng viên → vào menu **Thống kê & Phân tích**.
   - Xem KPI (lượt làm bài, điểm trung bình), biểu đồ Chart.js (phổ điểm, lượt thi theo đề) và bảng **Top 10 câu hỏi nhiều sinh viên làm sai nhất**.
