using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Transactions;
using System.Web.Mvc;


namespace DoAnLapTrinhWeb.Controllers
{
    public class KhachHangController : Controller
    {
        private ThueDoCuoiDBEntities data = new ThueDoCuoiDBEntities();

        // PBKDF2-SHA256, salt riêng; chuỗi 72 ký tự, vừa cột MatKhau nvarchar(100).
        private const string PasswordPrefix = "P2$";
        private const int PasswordIterations = 600000;
        private static string BamMatKhau(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var kdf = new Rfc2898DeriveBytes(password, salt, PasswordIterations, HashAlgorithmName.SHA256))
                return PasswordPrefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(kdf.GetBytes(32));
        }

        private static bool KiemTraMatKhau(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored)) return false;
            if (!stored.StartsWith(PasswordPrefix, StringComparison.Ordinal))
                return string.Equals(password, stored, StringComparison.Ordinal); // tài khoản cũ dạng plaintext
            try
            {
                var parts = stored.Split('$');
                if (parts.Length != 3) return false;
                var salt = Convert.FromBase64String(parts[1]);
                var expected = Convert.FromBase64String(parts[2]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                using (var kdf = new Rfc2898DeriveBytes(password, salt, PasswordIterations, HashAlgorithmName.SHA256))
                {
                    var actual = kdf.GetBytes(32);
                    int diff = 0;
                    for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                    return diff == 0;
                }
            }
            catch (FormatException) { return false; }
        }

        private GioHang LayGioHang()
        {
            GioHang gh = Session["gh"] as GioHang;
            if (gh == null)
            {
                gh = new GioHang();
                Session["gh"] = gh;
            }
            return gh;
        }

        // 1. Hiển thị danh sách sản phẩm
        public ActionResult Index()
        {
            var dsSP = data.SanPhams
                .Where(s => s.HienThi == true)
                .OrderByDescending(s => s.NoiBat)
                .ThenByDescending(s => s.Id)
                .ToList();
            ViewBag.TieuDeDS = "Danh sách trang phục cưới";
            return View(dsSP);
        }

        // PartialView Menu 2 cấp (Cha -> Con qua LoaiChaId)
        [ChildActionOnly]
        public ActionResult MenuLoaiSanPham()
        {
            var dsLoai = data.LoaiSanPhams
                .Where(l => l.HienThi == true)
                .OrderBy(l => l.ThuTu)
                .ToList();
            return PartialView(dsLoai);
        }

        // PartialView Sidebar danh mục bên trái
        [ChildActionOnly]
        public ActionResult SidebarLoaiSanPham()
        {
            var dsLoai = data.LoaiSanPhams
                .Where(l => l.HienThi == true)
                .OrderBy(l => l.ThuTu)
                .ToList();
            return PartialView(dsLoai);
        }

        // 2. Lọc dữ liệu theo loại (nếu chọn loại cha thì lấy luôn các loại con)
        public ActionResult LocTheoLoai(int id)
        {
            var loai = data.LoaiSanPhams.FirstOrDefault(l => l.Id == id);
            if (loai == null)
                return RedirectToAction("Index");

            var dsLoaiConIds = data.LoaiSanPhams
                .Where(l => l.LoaiChaId == id && l.HienThi == true)
                .Select(l => l.Id)
                .ToList();

            dsLoaiConIds.Add(id);

            var dsSP = data.SanPhams
                .Where(s => s.HienThi == true && dsLoaiConIds.Contains(s.LoaiId))
                .ToList();

            ViewBag.TieuDeDS = "Loại: " + loai.TenLoai;
            return View("Index", dsSP);
        }

        // 3. Tìm kiếm sản phẩm
        public ActionResult TimKiem(string tuKhoa)
        {
            string key = (tuKhoa ?? "").Trim();
            var dsSP = data.SanPhams.Where(s => s.HienThi == true);

            if (!string.IsNullOrEmpty(key))
            {
                dsSP = dsSP.Where(s =>
                    s.TenSanPham.Contains(key) ||
                    (s.MoTaNgan != null && s.MoTaNgan.Contains(key)) ||
                    (s.MauSac != null && s.MauSac.Contains(key)) ||
                    (s.ChatLieu != null && s.ChatLieu.Contains(key)));
            }

            ViewBag.TuKhoa = key;
            ViewBag.TieuDeDS = string.IsNullOrEmpty(key)
                ? "Tất cả sản phẩm"
                : "Kết quả tìm kiếm cho \"" + key + "\"";

            return View("Index", dsSP.ToList());
        }

        // 4. Chi tiết sản phẩm + thông tin bổ sung + sản phẩm liên quan
        public ActionResult Details(int id)
        {
            var sp = data.SanPhams.FirstOrDefault(s => s.Id == id && s.HienThi == true);
            if (sp == null)
                return RedirectToAction("Index");

            sp.LuotXem = sp.LuotXem + 1;
            data.SaveChanges();

            var spLienQuan = data.SanPhams
                .Where(s => s.HienThi == true && s.Id != id && (s.LoaiId == sp.LoaiId || s.DoiTuong == sp.DoiTuong))
                .Take(4)
                .ToList();

            ViewBag.SPLienQuan = spLienQuan;
            return View(sp);
        }

        // 5. Đăng ký tài khoản khách hàng
        public ActionResult DangKy()
        {
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangKy(string txtHoTen, string txtEmail, string txtSDT, string txtDiaChi, string txtMatKhau)
        {
            if (string.IsNullOrWhiteSpace(txtHoTen) || txtHoTen.Length > 100 || string.IsNullOrWhiteSpace(txtEmail) || txtEmail.Length > 150 || string.IsNullOrWhiteSpace(txtMatKhau) || txtMatKhau.Length > 128 || (txtSDT ?? "").Length > 20 || (txtDiaChi ?? "").Length > 250)
            {
                ViewBag.Loi = "Thông tin đăng ký chưa đầy đủ hoặc vượt quá độ dài cho phép.";
                return View();
            }

            string emailChuan = txtEmail.Trim();
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(emailChuan))
            {
                ViewBag.Loi = "Email không hợp lệ.";
                return View();
            }
            if (data.NguoiDungs.Any(u => u.Email == emailChuan))
            {
                ViewBag.Loi = "Email này đã được đăng ký.";
                return View();
            }

            NguoiDung nd = new NguoiDung
            {
                HoTen = txtHoTen.Trim(),
                Email = emailChuan,
                SoDienThoai = (txtSDT ?? "").Trim(),
                DiaChi = (txtDiaChi ?? "").Trim(),
                MatKhau = BamMatKhau(txtMatKhau),
                VaiTro = "KhachHang",
                HoatDong = true,
                NgayTao = DateTime.Now
            };

            data.NguoiDungs.Add(nd);
            data.SaveChanges();

            Session["kh"] = nd;
            return RedirectToAction("Index");
        }

        // 6. Đăng nhập & Đăng xuất
        public ActionResult DangNhap()
        {
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangNhap(string txtEmail, string txtMatKhau)
        {
            string emailChuan = (txtEmail ?? "").Trim();

            var kh = data.NguoiDungs.FirstOrDefault(u =>
                u.Email == emailChuan &&
                u.HoatDong == true);

            if (kh == null || !KiemTraMatKhau(txtMatKhau, kh.MatKhau))
            {
                Session["kh"] = null;
                ViewBag.tb = "Email hoặc mật khẩu chưa chính xác.";
                return View();
            }

            if (!kh.MatKhau.StartsWith(PasswordPrefix, StringComparison.Ordinal))
            {
                kh.MatKhau = BamMatKhau(txtMatKhau);
                data.SaveChanges();
            }
            Session["kh"] = kh;

            if (string.Equals(kh.VaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangXuat()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index");
        }

        // 7. Giỏ hàng: Thêm, Cập nhật, Xóa, Xem giỏ, Partial tóm tắt
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThemVaoGioHang(int ms, int txtSL = 1, string kichCo = null)
        {
            var sp = data.SanPhams.FirstOrDefault(x => x.Id == ms && x.HienThi);
            var gh = LayGioHang();
            if (!ModelState.IsValid || sp == null || txtSL < 1)
                TempData["LoiGio"] = "Sản phẩm hoặc số lượng không hợp lệ.";
            else
            {
                var sizes = GioHang.DanhSachSize(sp);
                string size = string.IsNullOrWhiteSpace(kichCo) ? sizes[0] : GioHang.ChuanHoaSize(kichCo);
                if (!sizes.Contains(size) || size.Length > 20)
                    TempData["LoiGio"] = "Kích cỡ không hợp lệ.";
                else if ((long)gh.lst.Where(x => x.MaSP == ms).Sum(x => x.SoLuong) + txtSL > sp.SoLuongTon)
                    TempData["LoiGio"] = "Không đủ số lượng tồn kho.";
                else gh.Them(sp, txtSL, size);
            }
            return RedirectToAction("XemGioHang");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThemNhanh(int ms)
        {
            return ThemVaoGioHang(ms, 1, null);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhatGioHang(int maSP, string kichCo, int soLuong)
        {
            var gh = LayGioHang();
            string size = GioHang.ChuanHoaSize(kichCo);
            if (!ModelState.IsValid)
                TempData["LoiGio"] = "Số lượng không hợp lệ.";
            else if (soLuong == 0) gh.Xoa(maSP, size);
            else
            {
                var sp = data.SanPhams.FirstOrDefault(x => x.Id == maSP && x.HienThi);
                int slKhac = gh.lst.Where(x => x.MaSP == maSP && GioHang.ChuanHoaSize(x.KichCo) != size).Sum(x => x.SoLuong);
                if (sp == null || soLuong < 0 || (long)slKhac + soLuong > sp.SoLuongTon || !GioHang.DanhSachSize(sp).Contains(size))
                    TempData["LoiGio"] = "Số lượng hoặc kích cỡ không hợp lệ, vui lòng kiểm tra tồn kho.";
                else gh.CapNhat(maSP, size, soLuong);
            }
            return RedirectToAction("XemGioHang");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaKhoiGioHang(int maSP, string kichCo)
        {
            LayGioHang().Xoa(maSP, kichCo);
            return RedirectToAction("XemGioHang");
        }

        public ActionResult XemGioHang()
        {
            return View(LayGioHang());
        }

        [ChildActionOnly]
        public ActionResult GioHangPartial()
        {
            return PartialView(LayGioHang());
        }

        // 8. Đặt hàng & Lưu đơn thuê hàng
        public ActionResult DatHang()
        {
            var kh = Session["kh"] as NguoiDung;
            if (kh == null)
                return RedirectToAction("DangNhap");

            GioHang gh = LayGioHang();
            if (gh.lst.Count == 0)
                return RedirectToAction("XemGioHang");

            ViewBag.KhachHang = kh;
            ViewBag.Loi = TempData["LoiDatHang"];
            ViewBag.DanhSachKhuyenMai = data.KhuyenMais
                .Where(km => km.HoatDong == true && km.SoLuot > 0 && km.NgayBatDau <= DateTime.Today && km.NgayKetThuc >= DateTime.Today)
                .ToList();

            return View(gh);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DongY(
            string txtTenNguoiNhan,
            string txtSoDienThoai,
            string txtDiaChi,
            string txtGhiChu,
            DateTime txtNgayNhan,
            DateTime txtNgayTra,
            string txtHinhThucThanhToan,
            int? ddlKhuyenMaiId)
        {
            var kh = Session["kh"] as NguoiDung;
            if (kh == null)
                return RedirectToAction("DangNhap");

            GioHang gh = LayGioHang();
            if (gh.lst.Count == 0)
                return RedirectToAction("Index");

            if (!ModelState.IsValid || txtNgayNhan.Date < DateTime.Today || txtNgayTra.Date < txtNgayNhan.Date ||
                string.IsNullOrWhiteSpace(txtTenNguoiNhan) || txtTenNguoiNhan.Length > 100 ||
                string.IsNullOrWhiteSpace(txtSoDienThoai) || txtSoDienThoai.Length > 20 ||
                string.IsNullOrWhiteSpace(txtDiaChi) || txtDiaChi.Length > 250 || (txtGhiChu ?? "").Length > 500)
            {
                TempData["LoiDatHang"] = "Thông tin nhận đồ hoặc ngày thuê không hợp lệ.";
                return RedirectToAction("DatHang");
            }
            if (!new[] { "Chuyển khoản ngân hàng", "Thanh toán khi nhận đồ", "Thanh toán tại cửa hàng" }.Contains(txtHinhThucThanhToan))
            {
                TempData["LoiDatHang"] = "Hình thức thanh toán không hợp lệ.";
                return RedirectToAction("DatHang");
            }
            try
            {
                using (var tx = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                {
                    data.Database.Connection.Open();
                    foreach (var group in gh.lst.GroupBy(x => x.MaSP).OrderBy(x => x.Key))
                    {
                        var sp = data.SanPhams.FirstOrDefault(x => x.Id == group.Key && x.HienThi);
                        if (sp == null || group.Any(x => x.SoLuong < 1 || GioHang.ChuanHoaSize(x.KichCo).Length > 20 || !GioHang.DanhSachSize(sp).Contains(GioHang.ChuanHoaSize(x.KichCo))) || group.Sum(x => (long)x.SoLuong) > sp.SoLuongTon)
                        {
                            TempData["LoiDatHang"] = "Sản phẩm đã thay đổi hoặc không đủ tồn kho. Vui lòng cập nhật giỏ thuê.";
                            return RedirectToAction("DatHang");
                        }
                        foreach (var item in group)
                        {
                            item.GiaThue = sp.GiaThue;
                            item.TienCoc = sp.TienCoc;
                            item.TenSP = sp.TenSanPham;
                            item.AnhBia = sp.HinhAnh;
                        }
                        sp.SoLuongTon -= group.Sum(x => x.SoLuong);
                    }
                    int soNgayThue = (txtNgayTra.Date - txtNgayNhan.Date).Days + 1;
                    if (soNgayThue < 1) soNgayThue = 1;

                    decimal tienThue = gh.lst.Sum(item => item.GiaThue * item.SoLuong * soNgayThue);
                    decimal tongCoc = gh.lst.Sum(item => item.TienCoc * item.SoLuong);
                    decimal tienGiam = 0;
                    int? kmIdHopLe = null;

                    if (ddlKhuyenMaiId.HasValue)
                    {
                        var km = data.KhuyenMais.FirstOrDefault(k =>
                            k.Id == ddlKhuyenMaiId.Value &&
                            k.HoatDong == true && k.SoLuot > 0 && k.PhanTramGiam > 0 && k.PhanTramGiam <= 100 &&
                            k.NgayBatDau <= DateTime.Today &&
                            k.NgayKetThuc >= DateTime.Today &&
                            tienThue >= k.DonToiThieu);

                        if (km != null && km.GiamToiDa >= 0 && km.DonToiThieu >= 0)
                        {
                            kmIdHopLe = km.Id;
                            km.SoLuot--;
                            tienGiam = Math.Round(tienThue * km.PhanTramGiam / 100m, 0);
                            if (km.GiamToiDa > 0 && tienGiam > km.GiamToiDa)
                                tienGiam = km.GiamToiDa;
                        }
                        else
                        {
                            TempData["LoiDatHang"] = "Mã khuyến mãi không còn hiệu lực hoặc đơn chưa đủ điều kiện.";
                            return RedirectToAction("DatHang");
                        }
                    }

                    decimal tongThanhToan = tienThue - tienGiam + tongCoc;
                    if (tongThanhToan < 0) tongThanhToan = 0;

                    DonHang dh = new DonHang
                    {
                        NguoiDungId = kh.Id,
                        NgayDat = DateTime.Now,
                        TenNguoiNhan = string.IsNullOrWhiteSpace(txtTenNguoiNhan) ? kh.HoTen : txtTenNguoiNhan.Trim(),
                        SoDienThoai = string.IsNullOrWhiteSpace(txtSoDienThoai) ? (kh.SoDienThoai ?? "") : txtSoDienThoai.Trim(),
                        DiaChi = string.IsNullOrWhiteSpace(txtDiaChi) ? (kh.DiaChi ?? "") : txtDiaChi.Trim(),
                        GhiChu = txtGhiChu,
                        NgayNhan = txtNgayNhan.Date,
                        NgayTra = txtNgayTra.Date,
                        SoNgayThue = soNgayThue,
                        HinhThucThanhToan = txtHinhThucThanhToan ?? "Thanh toán khi nhận đồ",
                        KhuyenMaiId = kmIdHopLe,
                        TienThue = tienThue,
                        TienGiam = tienGiam,
                        TongCoc = tongCoc,
                        TongThanhToan = tongThanhToan,
                        TrangThai = "Chờ xác nhận"
                    };

                    data.DonHangs.Add(dh);
                    data.SaveChanges();

                    foreach (var item in gh.lst)
                    {
                        decimal thanhTienDong = item.GiaThue * item.SoLuong * soNgayThue;
                        ChiTietDonHang ct = new ChiTietDonHang
                        {
                            DonHangId = dh.Id,
                            SanPhamId = item.MaSP,
                            TenSanPham = item.TenSP,
                            HinhAnh = item.AnhBia,
                            KichCo = item.KichCo,
                            SoLuong = item.SoLuong,
                            GiaThue = item.GiaThue,
                            TienCoc = item.TienCoc,
                            ThanhTien = thanhTienDong
                        };
                        data.ChiTietDonHangs.Add(ct);

                    }
                    data.SaveChanges();
                    tx.Complete();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["LoiDatHang"] = "Không thể lưu đơn thuê. Vui lòng thử lại.";
                return RedirectToAction("DatHang");
            }
            finally
            {
                if (data.Database.Connection.State != System.Data.ConnectionState.Closed)
                    data.Database.Connection.Close();
            }

            // Xóa đúng Session["gh"]
            Session["gh"] = null;

            return RedirectToAction("LichSuDonHang");
        }

        public ActionResult LichSuDonHang()
        {
            var kh = Session["kh"] as NguoiDung;
            if (kh == null)
                return RedirectToAction("DangNhap");

            var dsDon = data.DonHangs
                .Where(d => d.NguoiDungId == kh.Id)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            return View(dsDon);
        }
    }
}