using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Bai2_InventoryManager;

public class Product : INotifyPropertyChanged
{
    private string _id = "", _name = "", _category = "", _imagePath = "";
    private decimal _price;
    private int _quantity;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string Name { get => _name; set => Set(ref _name, value); }
    public string Category { get => _category; set => Set(ref _category, value); }
    public decimal Price { get => _price; set => Set(ref _price, value); }
    public int Quantity { get => _quantity; set => Set(ref _quantity, value); }

    /// <summary>Đường dẫn file ảnh (chỉ lưu đường dẫn, không nạp ảnh vào Grid).</summary>
    public string ImagePath
    {
        get => _imagePath;
        set
        {
            if (Set(ref _imagePath, value ?? ""))
                OnPropertyChanged(nameof(ImageFileName));
        }
    }

    /// <summary>Tên file ảnh, dùng để hiển thị trên Grid.</summary>
    [JsonIgnore]
    public string ImageFileName => string.IsNullOrEmpty(_imagePath) ? "" : Path.GetFileName(_imagePath);

    public event PropertyChangedEventHandler PropertyChanged;

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
