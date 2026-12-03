using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace SupermarketApp
{
    /// <summary>Model sản phẩm (kế thừa từ Bài 1 &amp; 2). Chỉ lưu đường dẫn ảnh.</summary>
    public class Product : INotifyPropertyChanged
    {
        private string _id = "";
        private string _name = "";
        private string _category = "";
        private decimal _price;
        private int _quantity;
        private string _imagePath = "";

        public string Id { get => _id; set { _id = value; OnPropertyChanged(); } }
        public string Name { get => _name; set { _name = value; OnPropertyChanged(); } }
        public string Category { get => _category; set { _category = value; OnPropertyChanged(); } }

        public decimal Price
        {
            get => _price;
            set { _price = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalValue)); }
        }

        public int Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalValue)); }
        }

        public string ImagePath
        {
            get => _imagePath;
            set { _imagePath = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(ImageFileName)); }
        }

        public string ImageFileName =>
            string.IsNullOrEmpty(_imagePath) ? "(chưa có ảnh)" : Path.GetFileName(_imagePath);

        public decimal TotalValue => _price * _quantity;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
