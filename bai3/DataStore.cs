using System;
using System.ComponentModel;

namespace SupermarketApp
{
    /// <summary>
    /// Kho dữ liệu DÙNG CHUNG cho mọi Form con (thay cho CSDL).
    /// Nhờ vậy đóng/mở lại frmProductCatalog dữ liệu vẫn còn, và
    /// frmStockMovement sửa tồn kho thì Grid ở frmProductCatalog cập nhật theo.
    /// </summary>
    public static class DataStore
    {
        public static BindingList<Product> Products { get; } = new BindingList<Product>();

        private static int _idCounter = 0;

        static DataStore()
        {
            Products.Add(new Product { Id = NextId(), Name = "Sữa tươi Vinamilk 1L", Category = "Thực phẩm", Price = 32000, Quantity = 120 });
            Products.Add(new Product { Id = NextId(), Name = "Mì Hảo Hảo (thùng 30 gói)", Category = "Thực phẩm", Price = 118000, Quantity = 60 });
            Products.Add(new Product { Id = NextId(), Name = "Nước suối Aquafina 500ml", Category = "Đồ uống", Price = 6000, Quantity = 300 });
            Products.Add(new Product { Id = NextId(), Name = "Coca-Cola lon 330ml", Category = "Đồ uống", Price = 10000, Quantity = 240 });
            Products.Add(new Product { Id = NextId(), Name = "Nước giặt OMO 3.5kg", Category = "Gia dụng", Price = 185000, Quantity = 40 });
            Products.Add(new Product { Id = NextId(), Name = "Dầu gội Clear 650g", Category = "Chăm sóc cá nhân", Price = 145000, Quantity = 35 });
            Products.Add(new Product { Id = NextId(), Name = "Kem đánh răng P/S", Category = "Chăm sóc cá nhân", Price = 28000, Quantity = 90 });
        }

        public static string NextId()
        {
            _idCounter++;
            return "SP" + _idCounter.ToString("D3");
        }

        public static string PeekNextId()
        {
            return "SP" + (_idCounter + 1).ToString("D3");
        }

        /// <summary>Đặt lại bộ đếm = số lớn nhất trong các mã dạng SPxxx (dùng sau khi import).</summary>
        public static void SyncIdCounter()
        {
            int max = 0;
            foreach (var p in Products)
            {
                if (p.Id != null && p.Id.StartsWith("SP", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(p.Id.Substring(2), out int n) && n > max)
                    max = n;
            }
            _idCounter = max;
        }

        public static void ResetIdCounter()
        {
            _idCounter = 0;
        }
    }
}
