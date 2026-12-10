using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DoAnLapTrinhWeb.Models
{
    public class GioHangItem
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string AnhBia { get; set; }
        public string KichCo { get; set; }
        public decimal GiaThue { get; set; }
        public decimal TienCoc { get; set; }
        public int SoLuong { get; set; }

        // Thành tiền thuê theo 1 ngày * số lượng (khi đặt hàng sẽ nhân thêm số ngày thuê)
        public decimal ThanhTienThue1Ngay
        {
            get { return GiaThue * SoLuong; }
        }

        public decimal ThanhTienCoc
        {
            get { return TienCoc * SoLuong; }
        }
    }

    public class GioHang
    {
        public List<GioHangItem> lst { get; set; }

        public GioHang()
        {
            lst = new List<GioHangItem>();
        }

        public int TongSLHang()
        {
            return lst.Sum(x => x.SoLuong);
        }

        public decimal TongTienThue1Ngay()
        {
            return lst.Sum(x => x.ThanhTienThue1Ngay);
        }

        public decimal TongCoc()
        {
            return lst.Sum(x => x.ThanhTienCoc);
        }

        public static string ChuanHoaSize(string size)
        {
            return string.IsNullOrWhiteSpace(size) ? "Free size" : size.Trim();
        }

        public static List<string> DanhSachSize(SanPham sp)
        {
            var sizes = (sp.KichCo ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
            if (sizes.Count == 0) sizes.Add("Free size");
            return sizes;
        }

        public void Them(SanPham sp, int soLuong = 1, string kichCo = null)
        {
            if (sp == null || soLuong < 1) return;

            string sz = ChuanHoaSize(kichCo);
            var item = lst.FirstOrDefault(x => x.MaSP == sp.Id && ChuanHoaSize(x.KichCo) == sz);
            if (item == null)
            {
                lst.Add(new GioHangItem
                {
                    MaSP = sp.Id,
                    TenSP = sp.TenSanPham,
                    AnhBia = sp.HinhAnh,
                    KichCo = sz,
                    GiaThue = sp.GiaThue,
                    TienCoc = sp.TienCoc,
                    SoLuong = soLuong
                });
            }
            else
            {
                item.SoLuong += soLuong;
            }
        }

        public void CapNhat(int maSP, string kichCo, int soLuong)
        {
            var item = lst.FirstOrDefault(x => x.MaSP == maSP && ChuanHoaSize(x.KichCo) == ChuanHoaSize(kichCo));
            if (item != null)
            {
                if (soLuong <= 0)
                    lst.Remove(item);
                else
                    item.SoLuong = soLuong;
            }
        }

        public void Xoa(int maSP, string kichCo)
        {
            lst.RemoveAll(x => x.MaSP == maSP && ChuanHoaSize(x.KichCo) == ChuanHoaSize(kichCo));
        }
    }
}