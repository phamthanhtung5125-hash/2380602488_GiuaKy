# TOEIC Reading - Giữa kỳ (MSSV 2380602488)
- `backend/`: ASP.NET Boilerplate (website giảng viên + API cổng 5100), SQL Server `localhost\SQLEXPRESS`, DB `TOEICDb`.
- `frontend/toeic_student_app/`: Flutter app sinh viên (Android Emulator, API `http://10.0.2.2:5100`).
- `docs/`: ERD, SQL, đề Word có tag, báo cáo, kịch bản demo.
Tài khoản: `giangvien` / `sv01` … mật khẩu `123qwe`.
Chạy: `dotnet run` (TOEIC.Web.Host, TOEIC.Web.Mvc) rồi `flutter run`.

Lần đầu chạy web: trong TOEIC.Web.Mvc chạy 'npm install --ignore-scripts' rồi 'npx gulp buildDev' để sinh CSS/JS (node_modules và bundle không đưa lên git).
