# Database Analysis

## 1. Tổng quan

Cơ sở dữ liệu được thiết kế cho một hệ thống mini ERP quản lý các nghiệp vụ cơ bản:

- Quản lý người dùng và phân quyền.
- Quản lý khách hàng, nhà cung cấp.
- Quản lý danh mục sản phẩm, đơn vị tính và tồn kho.
- Quản lý đơn mua hàng từ nhà cung cấp.
- Quản lý đơn bán hàng cho khách hàng.
- Ghi nhận thanh toán.
- Ghi nhận lịch sử nhập/xuất kho.

Schema được triển khai bằng Entity Framework Core migration và PostgreSQL. Các bảng sử dụng `Guid` làm khóa chính để đảm bảo định danh duy nhất, khó đoán và phù hợp khi mở rộng hệ thống.

## 2. Danh sách bảng

| Bảng | Mục đích |
|---|---|
| `Users` | Lưu tài khoản người dùng hệ thống. |
| `Roles` | Lưu vai trò như Admin, Sales Staff, Inventory Staff. |
| `UserRoles` | Bảng trung gian thể hiện quan hệ nhiều-nhiều giữa users và roles. |
| `Customers` | Lưu thông tin khách hàng. |
| `Suppliers` | Lưu thông tin nhà cung cấp. |
| `Categories` | Lưu nhóm sản phẩm. |
| `Units` | Lưu đơn vị tính của sản phẩm. |
| `Products` | Lưu thông tin sản phẩm/hàng hóa. |
| `Inventory` | Lưu số lượng tồn kho hiện tại của từng sản phẩm. |
| `PurchaseOrders` | Lưu đơn mua hàng từ nhà cung cấp. |
| `PurchaseOrderItems` | Lưu chi tiết từng sản phẩm trong đơn mua hàng. |
| `SalesOrders` | Lưu đơn bán hàng cho khách hàng. |
| `SalesOrderItems` | Lưu chi tiết từng sản phẩm trong đơn bán hàng. |
| `Payments` | Lưu giao dịch thanh toán cho đơn bán hoặc đơn mua. |
| `StockTransactions` | Lưu lịch sử nhập/xuất kho. |

## 3. Mô tả chi tiết các bảng

### 3.1. Users

Bảng `Users` lưu thông tin tài khoản đăng nhập và người thao tác trong hệ thống.

Các trường chính:

- `Id`: khóa chính.
- `Email`: email đăng nhập, có unique constraint.
- `PasswordHash`: mật khẩu đã hash.
- `FullName`: họ tên người dùng.
- `Phone`: số điện thoại.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một user có thể có nhiều role thông qua `UserRoles`.
- Một user có thể tạo nhiều `PurchaseOrders`.
- Một user có thể tạo nhiều `SalesOrders`.
- Một user có thể ghi nhận nhiều `Payments`.
- Một user có thể ghi nhận nhiều `StockTransactions`.

### 3.2. Roles

Bảng `Roles` lưu danh sách vai trò trong hệ thống.

Các trường chính:

- `Id`: khóa chính.
- `Name`: tên role, có unique constraint.
- `Description`: mô tả role.
- `CreatedAt`: thời gian tạo.

Quan hệ:

- Một role có thể được gán cho nhiều user thông qua `UserRoles`.

### 3.3. UserRoles

Bảng `UserRoles` là bảng trung gian giữa `Users` và `Roles`.

Các trường chính:

- `UserId`: khóa ngoại đến `Users`.
- `RoleId`: khóa ngoại đến `Roles`.
- `AssignedAt`: thời điểm gán role.

Khóa chính:

- Composite primary key: `(UserId, RoleId)`.

Ý nghĩa:

- Một user có thể có nhiều role.
- Một role có thể thuộc về nhiều user.
- Composite key giúp tránh việc một user bị gán trùng cùng một role.

### 3.4. Customers

Bảng `Customers` lưu thông tin khách hàng.

Các trường chính:

- `Id`: khóa chính.
- `Code`: mã khách hàng, có unique constraint.
- `Name`: tên khách hàng.
- `Email`, `Phone`, `Address`: thông tin liên hệ.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một customer có thể có nhiều `SalesOrders`.

### 3.5. Suppliers

Bảng `Suppliers` lưu thông tin nhà cung cấp.

Các trường chính:

- `Id`: khóa chính.
- `Code`: mã nhà cung cấp, có unique constraint.
- `Name`: tên nhà cung cấp.
- `Email`, `Phone`, `Address`: thông tin liên hệ.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một supplier có thể có nhiều `PurchaseOrders`.

### 3.6. Categories

Bảng `Categories` lưu nhóm sản phẩm.

Các trường chính:

- `Id`: khóa chính.
- `Name`: tên danh mục, có unique constraint.
- `Description`: mô tả.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một category có thể có nhiều `Products`.

### 3.7. Units

Bảng `Units` lưu đơn vị tính.

Các trường chính:

- `Id`: khóa chính.
- `Name`: tên đơn vị, có unique constraint.
- `Symbol`: ký hiệu đơn vị.
- `Description`: mô tả.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một unit có thể được dùng bởi nhiều `Products`.

### 3.8. Products

Bảng `Products` lưu thông tin sản phẩm.

Các trường chính:

- `Id`: khóa chính.
- `Sku`: mã sản phẩm, có unique constraint.
- `Name`: tên sản phẩm.
- `Description`: mô tả sản phẩm.
- `CategoryId`: khóa ngoại đến `Categories`.
- `UnitId`: khóa ngoại đến `Units`.
- `CostPrice`: giá vốn.
- `SellingPrice`: giá bán.
- `MinimumStock`: ngưỡng tồn kho tối thiểu.
- `IsActive`: trạng thái hoạt động.
- `CreatedAt`, `UpdatedAt`: thời gian tạo/cập nhật.

Quan hệ:

- Một product thuộc một category.
- Một product dùng một unit.
- Một product có một dòng `Inventory`.
- Một product có thể xuất hiện trong nhiều `PurchaseOrderItems`.
- Một product có thể xuất hiện trong nhiều `SalesOrderItems`.
- Một product có thể có nhiều `StockTransactions`.

### 3.9. Inventory

Bảng `Inventory` lưu tồn kho hiện tại của từng sản phẩm.

Các trường chính:

- `ProductId`: khóa chính đồng thời là khóa ngoại đến `Products`.
- `Quantity`: số lượng tồn hiện tại.
- `UpdatedAt`: thời điểm cập nhật tồn kho.

Quan hệ:

- Quan hệ một-một với `Products`.
- Mỗi sản phẩm chỉ có một bản ghi tồn kho.

### 3.10. PurchaseOrders

Bảng `PurchaseOrders` lưu đơn mua hàng từ nhà cung cấp.

Các trường chính:

- `Id`: khóa chính.
- `OrderNumber`: mã đơn mua, có unique constraint.
- `SupplierId`: khóa ngoại đến `Suppliers`.
- `CreatedBy`: khóa ngoại đến `Users`.
- `Status`: trạng thái đơn mua, ví dụ `DRAFT`, `CONFIRMED`, `CANCELLED`.
- `OrderDate`: ngày tạo đơn.
- `TotalAmount`: tổng tiền đơn mua.
- `Note`: ghi chú.
- `ConfirmedAt`, `CancelledAt`: thời điểm xác nhận/hủy.
- `CreatedAt`, `CreatedBy`: thời gian và người tạo.
- `UpdatedAt`, `UpdatedBy`: thời gian và người cập nhật.
- `DeletedAt`, `DeletedBy`: thời gian và người xóa mềm.

Quan hệ:

- Một purchase order thuộc một supplier.
- Một purchase order được tạo bởi một user.
- Một purchase order có nhiều `PurchaseOrderItems`.
- Một purchase order có thể có nhiều `Payments`.

### 3.11. PurchaseOrderItems

Bảng `PurchaseOrderItems` lưu chi tiết sản phẩm trong đơn mua.

Các trường chính:

- `Id`: khóa chính.
- `PurchaseOrderId`: khóa ngoại đến `PurchaseOrders`.
- `ProductId`: khóa ngoại đến `Products`.
- `Quantity`: số lượng mua.
- `UnitPrice`: đơn giá mua.
- `LineTotal`: thành tiền dòng hàng.

Quan hệ:

- Một item thuộc một purchase order.
- Một item tham chiếu đến một product.

### 3.12. SalesOrders

Bảng `SalesOrders` lưu đơn bán hàng cho khách hàng.

Các trường chính:

- `Id`: khóa chính.
- `OrderNumber`: mã đơn bán, có unique constraint.
- `CustomerId`: khóa ngoại đến `Customers`.
- `CreatedBy`: khóa ngoại đến `Users`.
- `Status`: trạng thái đơn bán, ví dụ `DRAFT`, `CONFIRMED`, `CANCELLED`.
- `PaymentStatus`: trạng thái thanh toán, ví dụ `UNPAID`, `PARTIAL`, `PAID`.
- `OrderDate`: ngày tạo đơn.
- `TotalAmount`: tổng tiền đơn bán.
- `Note`: ghi chú.
- `ConfirmedAt`, `CancelledAt`: thời điểm xác nhận/hủy.
- `CreatedAt`, `CreatedBy`: thời gian và người tạo.
- `UpdatedAt`, `UpdatedBy`: thời gian và người cập nhật.
- `DeletedAt`, `DeletedBy`: thời gian và người xóa mềm.

Quan hệ:

- Một sales order thuộc một customer.
- Một sales order được tạo bởi một user.
- Một sales order có nhiều `SalesOrderItems`.
- Một sales order có thể có nhiều `Payments`.

### 3.13. SalesOrderItems

Bảng `SalesOrderItems` lưu chi tiết sản phẩm trong đơn bán.

Các trường chính:

- `Id`: khóa chính.
- `SalesOrderId`: khóa ngoại đến `SalesOrders`.
- `ProductId`: khóa ngoại đến `Products`.
- `Quantity`: số lượng bán.
- `UnitPrice`: đơn giá bán.
- `LineTotal`: thành tiền dòng hàng.

Quan hệ:

- Một item thuộc một sales order.
- Một item tham chiếu đến một product.

### 3.14. Payments

Bảng `Payments` lưu giao dịch thanh toán.

Các trường chính:

- `Id`: khóa chính.
- `SalesOrderId`: khóa ngoại nullable đến `SalesOrders`.
- `PurchaseOrderId`: khóa ngoại nullable đến `PurchaseOrders`.
- `CreatedBy`: khóa ngoại đến `Users`.
- `Amount`: số tiền thanh toán.
- `PaymentMethod`: phương thức thanh toán, ví dụ `CASH`, `BANK_TRANSFER`, `CARD`.
- `ReferenceNumber`: mã tham chiếu giao dịch.
- `Note`: ghi chú.
- `PaidAt`: thời điểm thanh toán.
- `CreatedAt`, `CreatedBy`: thời gian và người tạo.
- `UpdatedBy`: người cập nhật.
- `DeletedAt`, `DeletedBy`: thời gian và người xóa mềm.

Quan hệ:

- Một payment có thể thuộc một sales order.
- Một payment có thể thuộc một purchase order.
- Một payment được ghi nhận bởi một user.

Lưu ý thiết kế:

- `SalesOrderId` và `PurchaseOrderId` đều nullable để hỗ trợ cả thanh toán đầu vào và đầu ra.
- Về mặt nghiệp vụ, mỗi payment nên gắn với đúng một loại chứng từ: hoặc sales order, hoặc purchase order.

### 3.15. StockTransactions

Bảng `StockTransactions` lưu lịch sử nhập/xuất kho.

Các trường chính:

- `Id`: khóa chính.
- `ProductId`: khóa ngoại đến `Products`.
- `CreatedBy`: khóa ngoại đến `Users`.
- `TransactionType`: loại giao dịch kho, ví dụ `IMPORT`, `EXPORT`, `ADJUSTMENT`.
- `Quantity`: số lượng thay đổi.
- `QuantityBefore`: tồn kho trước giao dịch.
- `QuantityAfter`: tồn kho sau giao dịch.
- `ReferenceType`: loại chứng từ tham chiếu, ví dụ `PURCHASE_ORDER`, `SALES_ORDER`.
- `ReferenceId`: id chứng từ tham chiếu.
- `Reason`: lý do phát sinh giao dịch.
- `CreatedAt`: thời điểm ghi nhận.

Quan hệ:

- Một stock transaction thuộc một product.
- Một stock transaction được tạo bởi một user.

## 4. Quan hệ giữa các bảng

### 4.1. Users - Roles

Quan hệ giữa `Users` và `Roles` là nhiều-nhiều thông qua `UserRoles`.

- Một user có thể có nhiều role.
- Một role có thể được gán cho nhiều user.
- `UserRoles` dùng composite key `(UserId, RoleId)` để tránh trùng role cho cùng user.

### 4.2. Categories - Products

Quan hệ một-nhiều.

- Một category có nhiều products.
- Một product thuộc một category.

### 4.3. Units - Products

Quan hệ một-nhiều.

- Một unit có thể dùng cho nhiều products.
- Một product sử dụng một unit.

### 4.4. Products - Inventory

Quan hệ một-một.

- Một product có đúng một dòng inventory.
- `Inventory.ProductId` vừa là primary key vừa là foreign key đến `Products.Id`.

### 4.5. Suppliers - PurchaseOrders

Quan hệ một-nhiều.

- Một supplier có nhiều purchase orders.
- Một purchase order thuộc một supplier.

### 4.6. PurchaseOrders - PurchaseOrderItems

Quan hệ một-nhiều.

- Một purchase order có nhiều purchase order items.
- Một purchase order item thuộc một purchase order.

### 4.7. Customers - SalesOrders

Quan hệ một-nhiều.

- Một customer có nhiều sales orders.
- Một sales order thuộc một customer.

### 4.8. SalesOrders - SalesOrderItems

Quan hệ một-nhiều.

- Một sales order có nhiều sales order items.
- Một sales order item thuộc một sales order.

### 4.9. Products - Order Items

Quan hệ một-nhiều.

- Một product có thể nằm trong nhiều purchase order items.
- Một product có thể nằm trong nhiều sales order items.

### 4.10. Orders - Payments

Quan hệ một-nhiều tùy chọn.

- Một sales order có thể có nhiều payments.
- Một purchase order có thể có nhiều payments.
- Mỗi payment nên tham chiếu đến một trong hai loại đơn: sales order hoặc purchase order.

### 4.11. Products - StockTransactions

Quan hệ một-nhiều.

- Một product có nhiều stock transactions.
- Một stock transaction thuộc một product.

## 5. Khóa chính, khóa ngoại, unique constraint và index

### 5.1. Khóa chính

| Bảng | Khóa chính |
|---|---|
| `Users` | `Id` |
| `Roles` | `Id` |
| `UserRoles` | `(UserId, RoleId)` |
| `Customers` | `Id` |
| `Suppliers` | `Id` |
| `Categories` | `Id` |
| `Units` | `Id` |
| `Products` | `Id` |
| `Inventory` | `ProductId` |
| `PurchaseOrders` | `Id` |
| `PurchaseOrderItems` | `Id` |
| `SalesOrders` | `Id` |
| `SalesOrderItems` | `Id` |
| `Payments` | `Id` |
| `StockTransactions` | `Id` |

### 5.2. Unique constraint

| Bảng | Cột unique |
|---|---|
| `Users` | `Email` |
| `Roles` | `Name` |
| `Customers` | `Code` |
| `Suppliers` | `Code` |
| `Categories` | `Name` |
| `Units` | `Name` |
| `Products` | `Sku` |
| `PurchaseOrders` | `OrderNumber` |
| `SalesOrders` | `OrderNumber` |
| `UserRoles` | `(UserId, RoleId)` thông qua composite primary key |

### 5.3. Index cơ bản

Các index cơ bản được tạo trên các cột thường dùng để join hoặc truy vấn:

- `Products.CategoryId`
- `Products.UnitId`
- `PurchaseOrders.SupplierId`
- `PurchaseOrders.CreatedBy`
- `PurchaseOrderItems.PurchaseOrderId`
- `PurchaseOrderItems.ProductId`
- `SalesOrders.CustomerId`
- `SalesOrders.CreatedBy`
- `SalesOrderItems.SalesOrderId`
- `SalesOrderItems.ProductId`
- `Payments.SalesOrderId`
- `Payments.PurchaseOrderId`
- `Payments.CreatedBy`
- `StockTransactions.ProductId`
- `StockTransactions.CreatedBy`

## 6. Luồng nghiệp vụ chính

### 6.1. Luồng mua hàng

1. Nhân viên kho tạo `PurchaseOrders` cho một `Supplier`.
2. Các sản phẩm cần mua được lưu trong `PurchaseOrderItems`.
3. Khi hàng về kho, hệ thống cập nhật `Inventory`.
4. Mỗi lần nhập kho được ghi lại trong `StockTransactions` với `TransactionType = IMPORT`.
5. Khi công ty thanh toán cho nhà cung cấp, giao dịch được lưu trong `Payments` với `PurchaseOrderId`.

### 6.2. Luồng bán hàng

1. Nhân viên bán hàng tạo `SalesOrders` cho một `Customer`.
2. Các sản phẩm bán ra được lưu trong `SalesOrderItems`.
3. Khi xuất hàng, hệ thống cập nhật `Inventory`.
4. Mỗi lần xuất kho được ghi lại trong `StockTransactions` với `TransactionType = EXPORT`.
5. Khi khách hàng thanh toán, giao dịch được lưu trong `Payments` với `SalesOrderId`.

### 6.3. Luồng tồn kho

`Inventory` chỉ lưu trạng thái tồn kho hiện tại. Toàn bộ lịch sử thay đổi tồn kho được lưu trong `StockTransactions` để phục vụ audit và truy vết.

## 7. Ghi chú thiết kế

- Sử dụng `Guid` cho khóa chính để định danh dữ liệu ổn định và khó đoán.
- Các trường tiền và số lượng dùng kiểu `decimal(18,2)` để tránh sai số khi tính toán tài chính và tồn kho.
- Các quan hệ quan trọng dùng `DeleteBehavior.Restrict` để tránh xóa dữ liệu master làm mất lịch sử đơn hàng.
- Các bảng chi tiết đơn hàng dùng cascade delete theo header để đơn giản hóa quản lý dữ liệu trong phạm vi challenge.
- Bảng `Inventory` dùng `ProductId` làm khóa chính để đảm bảo mỗi sản phẩm chỉ có một dòng tồn kho.
- Bảng `Payments` hỗ trợ cả thanh toán của khách hàng cho sales order và thanh toán cho nhà cung cấp theo purchase order.
- Các bảng `Customers`, `Suppliers`, `Products`, `Units`, `Categories` ưu tiên soft delete/inactive để giữ lịch sử tham chiếu thay vì xóa cứng.
- Các API danh sách quan trọng dùng phân trang, trim từ khóa tìm kiếm và `AsNoTracking()` cho query đọc để giảm overhead tracking.
- Các unique filtered index kết hợp catch `DbUpdateException` giúp hạn chế race condition khi tạo/cập nhật trùng `Code`, `Email`, `Phone`.

## 8. Dữ liệu mẫu

Dữ liệu mẫu được đặt tại `database/sample_data.sql`.

Dataset mẫu bao gồm:

- 3 roles: Admin, Sales Staff, Inventory Staff.
- 3 users tương ứng với các vai trò chính.
- 2 customers.
- 2 suppliers.
- 3 categories.
- 3 units.
- 5 products.
- Inventory snapshot cho 5 products.
- 1 purchase order và 3 purchase order items.
- 1 sales order và 2 sales order items.
- 2 payments: một payment cho sales order và một payment cho purchase order.
- 5 stock transactions mô tả nhập/xuất kho.

## 9. Kết luận

Thiết kế database đáp ứng các yêu cầu chính của challenge:

- Có đầy đủ entity bắt buộc.
- Có primary key, foreign key, unique constraint và index cơ bản.
- Có audit fields, soft delete/inactive cho các bảng chính và unique filtered index cho customer/supplier.
- Có constants chuẩn hóa status/type cho order, payment và stock transaction.
- Có dữ liệu mẫu.
- Có mô tả quan hệ giữa các bảng.
- Có thể tạo schema bằng EF Core migrations.
