using DoAnLapTrinhWeb.Models;
using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Transactions;


namespace DoAnLapTrinhWeb.Controllers
{
    public class AdminController : Controller
    {
        private ThueDoCuoiDBEntities data = new ThueDoCuoiDBEntities();

        private bool KiemTraAdmin()
        {
            var kh = Session["kh"] as NguoiDung;
            return kh != null && string.Equals(kh.VaiTro, "Admin", StringComparison.OrdinalIgnoreCase);
        }

        private bool AnhHopLe(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return true;
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (file.ContentLength > 5 * 1024 * 1024 || !new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(ext)) return false;
            try
            {
                using (var img = System.Drawing.Image.FromStream(file.InputStream, true, true))
                {
                    var format = img.RawFormat.Guid;
                    if ((long)img.Width * img.Height > 25000000) return false;
                    return (format == System.Drawing.Imaging.ImageFormat.Jpeg.Guid && (ext == ".jpg" || ext == ".jpeg")) ||
                        (format == System.Drawing.Imaging.ImageFormat.Png.Guid && ext == ".png") ||
                        (format == System.Drawing.Imaging.ImageFormat.Gif.Guid && ext == ".gif");
                }
            }
            catch (ArgumentException) { return false; }
            catch (System.Runtime.InteropServices.ExternalException) { return false; }
            catch (OutOfMemoryException) { return false; }
            finally { if (file.InputStream.CanSeek) file.InputStream.Position = 0; }
        }

        private bool SanPhamHopLe(SanPham sp)
        {
            return ModelState.IsValid && !string.IsNullOrWhiteSpace(sp.TenSanPham) && sp.TenSanPham.Length <= 200 &&
                (sp.MoTaNgan ?? "").Length <= 300 && (sp.ChatLieu ?? "").Length <= 100 && (sp.MauSac ?? "").Length <= 50 &&
                (sp.KichCo ?? "").Length <= 100 && (sp.KichCo ?? "").Split(',').All(x => x.Trim().Length <= 20) &&
                new[] { "Nam", "Nữ", "Unisex" }.Contains(sp.DoiTuong) &&
                sp.GiaThue >= 0 && sp.TienCoc >= 0 && sp.SoLuongTon >= 0 && data.LoaiSanPhams.Any(l => l.Id == sp.LoaiId);
        }

        // Trang tổng quan Admin
        public ActionResult Index()
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            ViewBag.TongSanPham = data.SanPhams.Count();
            ViewBag.TongLoai = data.LoaiSanPhams.Count();
            ViewBag.TongDonHang = data.DonHangs.Count();
            ViewBag.TongKhuyenMai = data.KhuyenMais.Count();

            var doanhThuThucTe = data.DonHangs
                .Where(d => d.TrangThai == "Đã trả")
                .Select(d => (decimal?)(d.TienThue - d.TienGiam))
                .Sum() ?? 0m;

            ViewBag.TongDoanhThu = doanhThuThucTe;
            return View();
        }

        // ================= QUẢN LÝ SẢN PHẨM =================
        public ActionResult QuanLySanPham()
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var dsSP = data.SanPhams.OrderByDescending(s => s.Id).ToList();
            ViewBag.DanhSachLoai = data.LoaiSanPhams.ToList();
            return View(dsSP);
        }

        public ActionResult ThemSanPham()
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            ViewBag.LoaiId = new SelectList(data.LoaiSanPhams.ToList(), "Id", "TenLoai");
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThemSanPham(SanPham sp, HttpPostedFileBase fileHinh, bool chkNoiBat = false, bool chkHienThi = false)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            if (!SanPhamHopLe(sp) || !AnhHopLe(fileHinh))
            {
                TempData["LoiSP"] = "Thông tin sản phẩm hoặc ảnh không hợp lệ (JPG, PNG, GIF; tối đa 5 MB).";
                return RedirectToAction("ThemSanPham");
            }
            sp.HinhAnh = "h1.jpg";
            if (fileHinh != null && fileHinh.ContentLength > 0)
            {
                string tenFile = Guid.NewGuid().ToString("N") + Path.GetExtension(fileHinh.FileName).ToLowerInvariant();
                string thuMuc = Server.MapPath("~/Content/Hinhanh");
                if (!Directory.Exists(thuMuc))
                    Directory.CreateDirectory(thuMuc);

                fileHinh.SaveAs(Path.Combine(thuMuc, tenFile));
                sp.HinhAnh = tenFile;
            }
            else if (string.IsNullOrWhiteSpace(sp.HinhAnh))
            {
                sp.HinhAnh = "h1.jpg";
            }

            sp.NoiBat = chkNoiBat;
            sp.HienThi = chkHienThi;
            sp.NgayTao = DateTime.Now;
            sp.LuotXem = 0;

            data.SanPhams.Add(sp);
            data.SaveChanges();

            return RedirectToAction("QuanLySanPham");
        }

        public ActionResult SuaSanPham(int id)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var sp = data.SanPhams.FirstOrDefault(s => s.Id == id);
            if (sp == null)
                return RedirectToAction("QuanLySanPham");

            ViewBag.LoaiId = new SelectList(data.LoaiSanPhams.ToList(), "Id", "TenLoai", sp.LoaiId);
            return View(sp);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SuaSanPham(SanPham model, HttpPostedFileBase fileHinh, bool chkNoiBat = false, bool chkHienThi = false)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var spDb = data.SanPhams.FirstOrDefault(s => s.Id == model.Id);
            if (spDb == null)
                return RedirectToAction("QuanLySanPham");

            if (!SanPhamHopLe(model) || !AnhHopLe(fileHinh))
            {
                TempData["LoiSP"] = "Thông tin sản phẩm hoặc ảnh không hợp lệ (JPG, PNG, GIF; tối đa 5 MB).";
                return RedirectToAction("SuaSanPham", new { id = model.Id });
            }
            spDb.TenSanPham = model.TenSanPham;
            spDb.LoaiId = model.LoaiId;
            spDb.MoTaNgan = model.MoTaNgan;
            spDb.MoTaChiTiet = model.MoTaChiTiet;
            spDb.ThongTinBoSung = model.ThongTinBoSung;
            spDb.ChatLieu = model.ChatLieu;
            spDb.MauSac = model.MauSac;
            spDb.KichCo = model.KichCo;
            spDb.DoiTuong = model.DoiTuong; // Phù hợp điều khiển radio (Nữ / Nam / Unisex)
            spDb.GiaThue = model.GiaThue;
            spDb.TienCoc = model.TienCoc;
            spDb.SoLuongTon = model.SoLuongTon;
            spDb.NoiBat = chkNoiBat;
            spDb.HienThi = chkHienThi;

            if (fileHinh != null && fileHinh.ContentLength > 0)
            {
                string tenFile = Guid.NewGuid().ToString("N") + Path.GetExtension(fileHinh.FileName).ToLowerInvariant();
                string thuMuc = Server.MapPath("~/Content/Hinhanh");
                if (!Directory.Exists(thuMuc))
                    Directory.CreateDirectory(thuMuc);

                fileHinh.SaveAs(Path.Combine(thuMuc, tenFile));
                spDb.HinhAnh = tenFile;
            }

            data.SaveChanges();
            return RedirectToAction("QuanLySanPham");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaSanPham(int id)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var sp = data.SanPhams.FirstOrDefault(s => s.Id == id);
            if (sp != null)
            {
                bool coDonHang = data.ChiTietDonHangs.Any(ct => ct.SanPhamId == id);
                if (coDonHang)
                {
                    // Ẩn sản phẩm nếu đã phát sinh đơn thuê để giữ lịch sử đơn hàng
                    sp.HienThi = false;
                }
                else
                {
                    data.SanPhams.Remove(sp);
                }
                data.SaveChanges();
            }

            return RedirectToAction("QuanLySanPham");
        }

        // ================= QUẢN LÝ LOẠI SẢN PHẨM =================
        public ActionResult QuanLyLoai()
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var dsLoai = data.LoaiSanPhams.OrderBy(l => l.LoaiChaId).ThenBy(l => l.ThuTu).ToList();
            ViewBag.LoaiChaList = new SelectList(
                data.LoaiSanPhams.Where(l => l.LoaiChaId == null).ToList(),
                "Id",
                "TenLoai");

            return View(dsLoai);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThemLoai(LoaiSanPham loai)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            if (ModelState.IsValid && LoaiHopLe(loai.Id, loai.TenLoai, loai.LoaiChaId, loai.MoTa, loai.ThuTu))
            {
                loai.Id = 0;
                loai.TenLoai = loai.TenLoai.Trim();
                data.LoaiSanPhams.Add(loai);
                data.SaveChanges();
            }
            else TempData["LoiLoai"] = "Thông tin loại sản phẩm không hợp lệ.";
            return RedirectToAction("QuanLyLoai");
        }

        private bool LoaiHopLe(int id, string ten, int? cha, string moTa, int thuTu)
        {
            return !string.IsNullOrWhiteSpace(ten) && ten.Length <= 100 && (moTa ?? "").Length <= 500 && thuTu >= 0 &&
                (!cha.HasValue || (cha.Value != id && data.LoaiSanPhams.Any(l => l.Id == cha.Value && l.LoaiChaId == null) &&
                !data.LoaiSanPhams.Any(l => l.LoaiChaId == id)));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SuaLoai(int Id, string TenLoai, int? LoaiChaId, string MoTa, int ThuTu = 0, bool HienThi = false)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var loaiDb = data.LoaiSanPhams.FirstOrDefault(l => l.Id == Id);
            if (loaiDb != null && ModelState.IsValid && LoaiHopLe(Id, TenLoai, LoaiChaId, MoTa, ThuTu))
            {
                loaiDb.TenLoai = TenLoai.Trim();
                loaiDb.LoaiChaId = LoaiChaId;
                loaiDb.MoTa = MoTa;
                loaiDb.ThuTu = ThuTu;
                loaiDb.HienThi = HienThi;
                data.SaveChanges();
            }
            else TempData["LoiLoai"] = "Thông tin loại không hợp lệ; chỉ hỗ trợ hai cấp.";

            return RedirectToAction("QuanLyLoai");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaLoai(int id)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var loai = data.LoaiSanPhams.FirstOrDefault(l => l.Id == id);
            if (loai != null)
            {
                bool coSP = data.SanPhams.Any(s => s.LoaiId == id);
                bool coLoaiCon = data.LoaiSanPhams.Any(l => l.LoaiChaId == id);
                if (!coSP && !coLoaiCon)
                {
                    data.LoaiSanPhams.Remove(loai);
                    data.SaveChanges();
                }
                else
                {
                    TempData["LoiLoai"] = "Không thể xóa loại đang có sản phẩm hoặc loại con.";
                }
            }

            return RedirectToAction("QuanLyLoai");
        }

        // ================= QUẢN LÝ ĐƠN HÀNG =================
        public ActionResult QuanLyDonHang(string trangThai = null)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var query = data.DonHangs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "Tất cả")
            {
                query = query.Where(d => d.TrangThai == trangThai);
            }

            ViewBag.TrangThaiHienTai = trangThai ?? "Tất cả";
            return View(query.OrderByDescending(d => d.NgayDat).ToList());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThaiDonHang(int donHangId, string trangThaiMoi)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            try
            {
                using (var tx = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                {
                    data.Database.Connection.Open();
                    var dh = data.DonHangs.FirstOrDefault(d => d.Id == donHangId);
                    if (dh == null || !TrangThaiTiepTheo(dh.TrangThai).Contains(trangThaiMoi))
                    {
                        TempData["LoiDon"] = "Không thể chuyển sang trạng thái này.";
                        return RedirectToAction("QuanLyDonHang");
                    }
                    if (dh.TrangThai != trangThaiMoi)
                    {
                        dh.TrangThai = trangThaiMoi;
                        if (trangThaiMoi == "Đã hủy" || trangThaiMoi == "Đã trả")
                        {
                            foreach (var ct in data.ChiTietDonHangs.Where(x => x.DonHangId == donHangId).ToList())
                            {
                                var sp = data.SanPhams.Find(ct.SanPhamId);
                                if (sp != null) sp.SoLuongTon += ct.SoLuong;
                            }
                        }
                        data.SaveChanges();
                    }
                    tx.Complete();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["LoiDon"] = "Không thể cập nhật đơn thuê. Vui lòng thử lại.";
            }
            finally
            {
                if (data.Database.Connection.State != System.Data.ConnectionState.Closed) data.Database.Connection.Close();
            }

            return RedirectToAction("QuanLyDonHang");
        }

        public static string[] TrangThaiTiepTheo(string hienTai)
        {
            switch (hienTai)
            {
                case "Chờ xác nhận": return new[] { hienTai, "Đã xác nhận", "Đã hủy" };
                case "Đã xác nhận": return new[] { hienTai, "Đang cho thuê", "Đã hủy" };
                case "Đang cho thuê": return new[] { hienTai, "Đã trả" };
                default: return new[] { hienTai };
            }
        }

        private bool KhuyenMaiHopLe(KhuyenMai km)
        {
            return ModelState.IsValid && !string.IsNullOrWhiteSpace(km.MaKhuyenMai) && km.MaKhuyenMai.Length <= 30 &&
                !string.IsNullOrWhiteSpace(km.TenChuongTrinh) && km.TenChuongTrinh.Length <= 150 &&
                km.PhanTramGiam > 0 && km.PhanTramGiam <= 100 && km.GiamToiDa >= 0 && km.DonToiThieu >= 0 &&
                km.SoLuot >= 0 && km.NgayBatDau.Year >= 1753 && km.NgayKetThuc >= km.NgayBatDau;
        }

        // ================= QUẢN LÝ KHUYẾN MÃI =================
        public ActionResult QuanLyKhuyenMai()
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            return View(data.KhuyenMais.OrderByDescending(k => k.Id).ToList());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThemKhuyenMai(KhuyenMai km)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            if (KhuyenMaiHopLe(km) && !data.KhuyenMais.Any(k => k.MaKhuyenMai == km.MaKhuyenMai.Trim().ToUpper()))
            {
                km.MaKhuyenMai = km.MaKhuyenMai.Trim().ToUpper();
                km.Id = 0;
                data.KhuyenMais.Add(km);
                data.SaveChanges();
            }

            else TempData["LoiKM"] = "Mã trùng hoặc thông tin khuyến mãi không hợp lệ.";
            return RedirectToAction("QuanLyKhuyenMai");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SuaKhuyenMai(KhuyenMai model)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var kmDb = data.KhuyenMais.FirstOrDefault(k => k.Id == model.Id);
            if (kmDb != null && KhuyenMaiHopLe(model) && !data.KhuyenMais.Any(k => k.Id != model.Id && k.MaKhuyenMai == model.MaKhuyenMai.Trim().ToUpper()))
            {
                kmDb.MaKhuyenMai = model.MaKhuyenMai.Trim().ToUpper();
                kmDb.TenChuongTrinh = model.TenChuongTrinh;
                kmDb.PhanTramGiam = model.PhanTramGiam;
                kmDb.GiamToiDa = model.GiamToiDa;
                kmDb.DonToiThieu = model.DonToiThieu;
                kmDb.NgayBatDau = model.NgayBatDau;
                kmDb.NgayKetThuc = model.NgayKetThuc;
                kmDb.SoLuot = model.SoLuot;
                kmDb.HoatDong = model.HoatDong;
                data.SaveChanges();
            }
            else TempData["LoiKM"] = "Mã trùng hoặc thông tin khuyến mãi không hợp lệ.";

            return RedirectToAction("QuanLyKhuyenMai");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaKhuyenMai(int id)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            var km = data.KhuyenMais.FirstOrDefault(k => k.Id == id);
            if (km != null)
            {
                bool dangSuDung = data.DonHangs.Any(d => d.KhuyenMaiId == id);
                if (!dangSuDung)
                {
                    data.KhuyenMais.Remove(km);
                }
                else
                {
                    km.HoatDong = false;
                }
                data.SaveChanges();
            }

            return RedirectToAction("QuanLyKhuyenMai");
        }

        // ================= THỐNG KÊ DOANH THU =================
        public ActionResult ThongKeDoanhThu(int? thang, int? nam)
        {
            if (!KiemTraAdmin())
                return RedirectToAction("DangNhap", "KhachHang");

            int namChon = nam ?? DateTime.Now.Year;
            var donHopLe = data.DonHangs.Where(d => d.TrangThai == "Đã trả" && d.NgayDat.Year == namChon);

            if (thang.HasValue && thang.Value >= 1 && thang.Value <= 12)
            {
                donHopLe = donHopLe.Where(d => d.NgayDat.Month == thang.Value);
            }

            var thongKeTheoThang = donHopLe
                .GroupBy(d => d.NgayDat.Month)
                .Select(g => new DoanhThuThangVM
                {
                    Thang = g.Key,
                    SoDon = g.Count(),
                    TongTienThue = g.Sum(x => x.TienThue),
                    TongTienGiam = g.Sum(x => x.TienGiam),
                    DoanhThuThuc = g.Sum(x => x.TienThue - x.TienGiam)
                })
                .OrderBy(x => x.Thang)
                .ToList();

            ViewBag.NamChon = namChon;
            ViewBag.ThangChon = thang;
            ViewBag.TongDoanhThuKy = donHopLe.Select(d => (decimal?)(d.TienThue - d.TienGiam)).Sum() ?? 0m;
            ViewBag.TongSoDonKy = donHopLe.Count();

            return View(thongKeTheoThang);
        }
    }

    public class DoanhThuThangVM
    {
        public int Thang { get; set; }
        public int SoDon { get; set; }
        public decimal TongTienThue { get; set; }
        public decimal TongTienGiam { get; set; }
        public decimal DoanhThuThuc { get; set; }
    }
}