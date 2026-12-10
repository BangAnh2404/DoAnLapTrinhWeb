BRIDAL STUDIO – BẢN SỬA NHANH MỤC 5

CÁCH CHẠY
1. Sao lưu project và database gốc. Giải nén vào thư mục riêng.
2. Mở DoAnLapTrinhWeb.sln bằng Visual Studio (workload ASP.NET and web development, .NET Framework 4.7.2 Developer Pack).
3. Restore NuGet Packages (chuột phải Solution). Clean Solution, Rebuild Solution, sau đó chạy IIS Express.
4. Kiểm tra connectionStrings trong DoAnLapTrinhWeb/Web.config, giữ/cập nhật server SQL và database của nhóm. Không cần thay đổi bảng hoặc xóa database.
5. Trang mặc định là khách hàng. Đăng nhập tài khoản Admin cũ để quản trị.

CÁC THAY ĐỔI
- Giỏ thuê: phân biệt sản phẩm + size; thêm/sửa/xóa đúng dòng; chặn vượt tồn kho tổng theo sản phẩm và size không hợp lệ.
- Đặt thuê: kiểm tra tồn kho gộp tất cả size, ngày thuê, thông tin nhận đồ; lấy giá và cọc hiện hành từ DB. TransactionScope Serializable tương thích EF5 để lưu đơn, chi tiết, tồn kho và lượt khuyến mãi cùng giao dịch.
- Loại sản phẩm: form sửa ngay trong bảng, mô tả, hiển thị; chặn cha không hợp lệ, vòng lặp, cấp thứ ba.
- Khuyến mãi: form sửa, kiểm tra mã trùng, phần trăm, thời hạn, lượt còn lại, giá trị tối thiểu/tối đa; trừ lượt khi đặt thành công. Quy ước SoLuot = số lượt còn lại; 0 = hết lượt. Không hoàn lượt khi hủy đơn (quy ước tạm thời).
- Đơn thuê: chỉ chuyển trạng thái theo luồng hợp lệ; không mở lại đơn kết thúc, hoàn kho một lần; cập nhật trong giao dịch.
- Thống kê: chỉ tính đơn Đã trả, tiền thuê trừ giảm giá, không tính tiền cọc; bảng và tổng cùng bộ lọc. Chưa có chứng từ thanh toán nên không khẳng định tiền thực thu. Ngày thống kê vẫn là NgayDat vì chưa có ngày hoàn tất.
- Bảo mật: PBKDF2-SHA256 (600.000 vòng, salt 16 byte) cho tài khoản mới; tài khoản plaintext cũ tự nâng cấp sau đăng nhập đúng. Tài khoản chưa đăng nhập vẫn chứa mật khẩu cũ. Form POST có AntiForgeryToken; thao tác xóa, thêm nhanh, đăng xuất dùng POST. Kiểm tra ảnh thật JPG/JPEG/PNG/GIF tối đa 5 MB và đặt tên riêng.
- Bootstrap 5, jQuery 3.7.0, menu mobile, checkbox hiển thị sản phẩm, trang mặc định khách hàng.

KIỂM THỬ TRÊN MÁY CỦA NHÓM
[ ] Rebuild Solution không lỗi; kiểm tra giao diện Desktop/mobile.
[ ] Tạo/đăng nhập tài khoản, kiểm tra MatKhau mới có tiền tố P2$ (không chia sẻ mật khẩu).
[ ] Đăng nhập tài khoản cũ plaintext, xác minh hoạt động và tự chuyển hash.
[ ] Thêm cùng mẫu size S và M, sửa/xóa từng dòng; thử số lượng vượt kho hoặc hết hàng.
[ ] Dùng hai trình duyệt đặt số lượng vượt tồn kho; không có đơn dở dang và tồn kho không âm.
[ ] Tạo/sửa loại, thử chọn chính nó làm cha, tạo cấp thứ ba, bỏ tick hiển thị.
[ ] Tạo/sửa mã có 1 lượt, đặt thành công, thử áp dụng lại; thử mã hết hạn hoặc giảm >100%.
[ ] Chuyển đơn qua từng trạng thái, thử mở lại đơn đã trả/hủy; kho chỉ hoàn một lần.
[ ] Lọc doanh thu theo tháng/năm; đơn chờ xác nhận và đơn hủy không được tính.
[ ] Upload ảnh hợp lệ và file không phải ảnh; kiểm tra bỏ tick Hiển thị khi thêm SP.

GIỚI HẠN
- ZIP gốc không có .sql/.bak/.mdf. Bản này không tạo database giả, không sửa lược đồ hay dữ liệu hiện tại.
- Chưa chạy build/IIS/SQL Server thực tế trong môi trường Windows; đã đối chiếu tĩnh các action, form, cấu hình và nội dung ZIP. Cần chạy checklist trên máy nhóm.
- Không sửa tự động tồn kho hoặc lượt khuyến mãi đã sai từ trước. Không hỗ trợ lịch trống theo ngày, tồn kho từng size, thanh toán/hoàn cọc thực tế (ngoài mục 5).
- Nếu DB cũ có mật khẩu theo định dạng hash khác (không phải plaintext) thì cần đặt lại mật khẩu hoặc viết bước chuyển đổi riêng. Không giảm bảo mật bằng cách tự chấp nhận hash cũ làm mật khẩu.
- Bản ZIP bỏ bin/obj và csproj.user để tránh chạy DLL cũ; cần Rebuild.
