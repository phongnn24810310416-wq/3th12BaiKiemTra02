# Bài tập WinForms (C#, .NET 8)

Mở `WinForms_BaiTap.sln` bằng **Visual Studio 2022** (đã cài workload ".NET desktop development").
Chuột phải project muốn chạy -> *Set as Startup Project* -> F5.
Hoặc dùng dòng lệnh (Windows): `dotnet run --project Bai1_DeviceManager`

Giao diện được dựng hoàn toàn bằng code (không có file Designer), nên không cần kéo thả trong Visual Studio.

## Bài 1 - Bai1_DeviceManager (frmDeviceManager)
- Tên control đúng đề: txtDeviceId, txtDeviceName, cboCategory, txtPrice, numQuantity, btnAdd, btnUpdate, btnDelete, btnClear, dgvDevices.
- DataGridView: AutoGenerateColumns = false, cột tạo bằng code, FullRowSelect, ReadOnly, FillWeight chia tỷ lệ cột, cột Đơn giá định dạng N0.
- Data Binding: BindingList<Device> -> BindingSource -> DataGridView. Click dòng thì các ô nhập tự đổ dữ liệu (Binding).
- Validation bằng ErrorProvider: tên trống, chưa chọn loại, đơn giá không phải số hoặc < 0.
- Thêm / Cập nhật / Xóa (MessageBox Yes/No), Grid tự cập nhật nhờ INotifyPropertyChanged.

## Bài 2 - Bai2_InventoryManager (frmInventoryManager)
- MenuStrip: System (Open File, Save Report, Exit), Tools (Import CSV, Export CSV).
- ToolStrip có icon, StatusStrip hiển thị số sản phẩm, tổng SL tồn, tổng giá trị kho, đồng hồ thời gian thực (Timer).
- PictureBox picProductImage + nút [Chọn ảnh] (OpenFileDialog lọc *.jpg, *.png, *.bmp); Grid chỉ hiển thị tên file ảnh.
- Export CSV (SaveFileDialog), Import CSV (OpenFileDialog, tự nhận dấu , hoặc ;). Open File mở được .csv và .json. Save Report xuất báo cáo .txt.
- StatusStrip cập nhật mỗi khi danh sách thay đổi (ListChanged). Thoát/đóng Form hiện MessageBox Yes/No.

## Bài 3 - Bai3_SupermarketMDI
- Tài khoản đăng nhập demo: **admin / 123**.
- frmMain (IsMdiContainer = true): MenuStrip Hệ thống / Danh mục / Báo cáo / Cửa sổ (Cascade, Tile Horizontal, Tile Vertical); StatusStrip có tên người dùng và ProgressBar dùng chung.
- Scenario A: OpenChild<T>() - đã mở thì Activate(), chưa thì tạo mới + MdiParent = this + Show().
- Scenario B (frmAsyncReport): nút [Tải Báo Cáo Doanh Thu] dùng async/await + Task.Run (~4 giây), IProgress<int> báo % lên ProgressBar của Form cha. UI vẫn kéo thả/mở form khác được trong lúc tải.
- Scenario C: nút [Bắt đầu đồng bộ] chạy Task.Run lặp mỗi 2 giây (tỷ giá, đơn hàng mới); cập nhật Label, StatusStrip, DataGridView an toàn qua this.Invoke() + InvokeRequired. Thread phụ không truy cập Control trực tiếp.
- frmProductCatalog: kế thừa Bài 1 + 2 (CRUD, ảnh, Import/Export CSV). frmStockMovement: form phụ cho menu "Quản lý Nhập xuất".
