using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 6 ENTITIES: Invoicelicense, InvoiceCustomField, InvoiceDtlCustomField,
// InvoiceTempCustomField, MapDealerDiscount, MasterServer, MGProductCenter, LQDMS
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

#region CỤM 18: InvoicelicenseController.cs — Lịch sử cấp bản quyền hóa đơn

/// <summary>Lịch sử cấp/gia hạn bản quyền hóa đơn — port 1:1 Qinvoice/Invoice_licenseCreHist.cs (10 cột nghiệp vụ).</summary>
public class InvoiceLicenseCreHist : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức Inos.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã gói bản quyền.</summary>
    public string PackageId { get; set; } = "";
    /// <summary>Trạng thái bản quyền.</summary>
    public string LicStatus { get; set; } = "ACTIVE";
    /// <summary>Ngày bắt đầu hiệu lực.</summary>
    public string StartDate { get; set; } = "";
    /// <summary>Ngày hết hiệu lực.</summary>
    public string EndDate { get; set; } = "";
    /// <summary>Mã gói OS Inos Package.</summary>
    public string osip_PackageId { get; set; } = "";
    /// <summary>Tên gói dịch vụ.</summary>
    public string osip_PackageName { get; set; } = "";
    /// <summary>Đơn giá gói dịch vụ.</summary>
    public double osip_Price { get; set; }
    /// <summary>Chu kỳ thanh toán (Subscription).</summary>
    public string osip_Subscription { get; set; } = "";
    /// <summary>Số lượng hóa đơn cấp theo gói.</summary>
    public double ModuleQtyInvoice { get; set; }
}

#endregion

#region CỤM 19–21: InvoiceCustomField / InvoiceDtlCustomField

/// <summary>Trường tùy biến phần đầu hóa đơn — port 1:1 Qinvoice/Invoice_CustomField.cs (8 cột nghiệp vụ).</summary>
public class InvoiceCustomField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã trường tùy biến hóa đơn.</summary>
    public string InvoiceCustomFieldCode { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên hiển thị trường tùy biến.</summary>
    public string InvoiceCustomFieldName { get; set; } = "";
    /// <summary>Kiểu dữ liệu vật lý trong DB (NVARCHAR, DECIMAL, DATETIME...).</summary>
    public string DBPhysicalType { get; set; } = "NVARCHAR";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Trường tùy biến phần chi tiết hóa đơn — port 1:1 Qinvoice/Invoice_DtlCustomField.cs (8 cột nghiệp vụ).</summary>
public class InvoiceDtlCustomField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã trường tùy biến chi tiết hóa đơn.</summary>
    public string InvoiceDtlCustomFieldCode { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên hiển thị trường tùy biến chi tiết.</summary>
    public string InvoiceDtlCustomFieldName { get; set; } = "";
    /// <summary>Kiểu dữ liệu vật lý trong DB.</summary>
    public string DBPhysicalType { get; set; } = "NVARCHAR";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 22: MapDealerDiscountController.cs — Ánh xạ mã giảm giá đại lý

/// <summary>Ánh xạ đại lý và mã giảm giá — port 1:1 Map_DealerDiscount.cs (5 cột nghiệp vụ).</summary>
public class MapDealerDiscount : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã đại lý.</summary>
    public string DLCode { get; set; } = "";
    /// <summary>Mã chiết khấu/giảm giá.</summary>
    public string DiscountCode { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 23: MasterServerController.cs — Tài khoản & Tổ chức Inos, Network, Hệ thống ngoài

/// <summary>Người dùng Inos trên MasterServer — port 1:1 MstSv_Inos_User.cs (14 cột nghiệp vụ).</summary>
public class MstSvInosUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã số thuế doanh nghiệp.</summary>
    public string MST { get; set; } = "";
    /// <summary>Email đăng nhập Inos.</summary>
    public string Email { get; set; } = "";
    /// <summary>Họ và tên người dùng.</summary>
    public string Name { get; set; } = "";
    /// <summary>Mật khẩu (được che khi trả JSON).</summary>
    [JsonIgnore] public string Password { get; set; } = "";
    /// <summary>Ngôn ngữ giao diện.</summary>
    public string Language { get; set; } = "vi";
    /// <summary>Múi giờ.</summary>
    public string TimeZone { get; set; } = "7";
    /// <summary>Mã định danh duy nhất UUID Inos.</summary>
    public string UUID { get; set; } = "";
    /// <summary>ID người dùng trên Inos (tránh trùng khóa chính Id).</summary>
    public string InosUserId { get; set; } = "";
    /// <summary>Cờ đã kích hoạt email (1/0).</summary>
    public string FlagEmailActivate { get; set; } = "0";
    /// <summary>Cờ quản trị viên (1/0).</summary>
    public string FlagAdmin { get; set; } = "0";
    /// <summary>Cờ đã gửi email kích hoạt (1/0).</summary>
    public string FlagEmailSend { get; set; } = "0";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tổ chức Inos trên MasterServer — port 1:1 MstSv_Inos_Org.cs (23 cột nghiệp vụ).</summary>
public class MstSvInosOrg : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã số thuế tổ chức.</summary>
    public string MST { get; set; } = "";
    /// <summary>ID tổ chức Inos.</summary>
    public string InosOrgId { get; set; } = "";
    /// <summary>ID tổ chức cha.</summary>
    public string ParentId { get; set; } = "";
    /// <summary>Tên tổ chức.</summary>
    public string Name { get; set; } = "";
    /// <summary>Loại hình doanh nghiệp.</summary>
    public string BizType { get; set; } = "";
    /// <summary>Lĩnh vực kinh doanh.</summary>
    public string BizField { get; set; } = "";
    /// <summary>Quy mô tổ chức.</summary>
    public string OrgSize { get; set; } = "";
    /// <summary>Tên người liên hệ.</summary>
    public string ContactName { get; set; } = "";
    /// <summary>Email liên hệ.</summary>
    public string Email { get; set; } = "";
    /// <summary>Số điện thoại liên hệ.</summary>
    public string PhoneNo { get; set; } = "";
    /// <summary>Mô tả tổ chức.</summary>
    public string Description { get; set; } = "";
    /// <summary>Cờ bật hoạt động.</summary>
    public string Enable { get; set; } = "1";
    /// <summary>Vai trò người dùng hiện tại.</summary>
    public string CurrentUserRole { get; set; } = "OWNER";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã đơn hàng đăng ký.</summary>
    public string OrderId { get; set; } = "";
    /// <summary>Mã loại hình kinh doanh tham chiếu.</summary>
    public string imbt_BizType { get; set; } = "";
    /// <summary>Tên loại hình kinh doanh tham chiếu.</summary>
    public string imbt_BizTypeName { get; set; } = "";
    /// <summary>Mã lĩnh vực kinh doanh tham chiếu.</summary>
    public string imbf_BizFieldCode { get; set; } = "";
    /// <summary>Tên lĩnh vực kinh doanh tham chiếu.</summary>
    public string imbf_BizFieldName { get; set; } = "";
    /// <summary>Mã quy mô doanh nghiệp tham chiếu.</summary>
    public string imbs_BizSizeCode { get; set; } = "";
    /// <summary>Tên quy mô doanh nghiệp tham chiếu.</summary>
    public string imbs_BizSizeName { get; set; } = "";
}

/// <summary>Ánh xạ tổ chức trong mạng Network — port 1:1 MstSv_OrgInNetwork.cs + MasterServer.cs (8 cột nghiệp vụ).</summary>
public class MstSvOrgInNetwork : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức nội bộ.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã số thuế.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã OrgID theo giải pháp (Solution).</summary>
    public string OrgIDSln { get; set; } = "";
    /// <summary>Mã tổ chức cha.</summary>
    public string OrgParent { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Ánh xạ Network và Hệ thống ngoài — port 1:1 Map_Network_SysOutSide.cs (2 cột nghiệp vụ).</summary>
public class MapNetworkSysOutSide : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã hệ thống ngoài (SysOSCode).</summary>
    public string SysOSCode { get; set; } = "";
}

#endregion

#region CỤM 24: MGProductCenterController.cs — Thành phần sản phẩm (BOM / Thuộc tính / Hình ảnh / Tài liệu)

/// <summary>Định mức thành phần sản phẩm (Combo/BOM) — port 1:1 Prd_BOM.cs (17 cột nghiệp vụ).</summary>
public class PrdBOM : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm thành phần.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức cha.</summary>
    public string OrgIDParent { get; set; } = "";
    /// <summary>Mã sản phẩm cha (Combo).</summary>
    public string ProductCodeParent { get; set; } = "";
    /// <summary>Số lượng định mức.</summary>
    public double Qty { get; set; } = 1;
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã sản phẩm tham chiếu.</summary>
    public string mp_ProductCode { get; set; } = "";
    /// <summary>Tên sản phẩm tham chiếu.</summary>
    public string mp_ProductName { get; set; } = "";
    /// <summary>Đơn giá mua tham chiếu.</summary>
    public double mp_UPBuy { get; set; }
    /// <summary>Đơn giá bán tham chiếu.</summary>
    public double mp_UPSell { get; set; }
    /// <summary>Đơn vị tính tham chiếu.</summary>
    public string mp_UnitCode { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng tham chiếu.</summary>
    public string mp_ProductCodeUser { get; set; } = "";
    /// <summary>Mã sản phẩm gốc tham chiếu.</summary>
    public string mp_ProductCodeBase { get; set; } = "";
    /// <summary>Hệ số quy đổi tham chiếu.</summary>
    public double mp_ValConvert { get; set; } = 1;
}

/// <summary>Thuộc tính sản phẩm — port 1:1 Prd_Attribute.cs (8 cột nghiệp vụ).</summary>
public class PrdAttribute : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã thuộc tính.</summary>
    public string AttributeCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Giá trị thuộc tính.</summary>
    public string AttributeValue { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Hình ảnh sản phẩm — port 1:1 Mst_ProductImages.cs (13 cột nghiệp vụ).</summary>
public class MstProductImage : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID tự tăng nguồn.</summary>
    public long AutoID { get; set; }
    /// <summary>Thứ tự ảnh.</summary>
    public int Idx { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Đường dẫn ảnh.</summary>
    public string ProductImagePath { get; set; } = "";
    /// <summary>Đặc tả/Base64 ảnh.</summary>
    public string ProductImageSpec { get; set; } = "";
    /// <summary>Tên tệp ảnh.</summary>
    public string ProductImageName { get; set; } = "";
    /// <summary>Mô tả ảnh.</summary>
    public string ProductImageDesc { get; set; } = "";
    /// <summary>Cờ ảnh đại diện chính (1/0).</summary>
    public string FlagPrimaryImage { get; set; } = "0";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tài liệu đính kèm sản phẩm — port 1:1 Mst_ProductFiles.cs (12 cột nghiệp vụ).</summary>
public class MstProductFile : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID tự tăng nguồn.</summary>
    public long AutoID { get; set; }
    /// <summary>Thứ tự tệp.</summary>
    public int Idx { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Đặc tả/Base64 tệp.</summary>
    public string ProductFileSpec { get; set; } = "";
    /// <summary>Đường dẫn tệp.</summary>
    public string ProductFilePath { get; set; } = "";
    /// <summary>Tên tệp tài liệu.</summary>
    public string ProductFileName { get; set; } = "";
    /// <summary>Mô tả tệp tài liệu.</summary>
    public string ProductFileDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 25: LQDMSController.cs — Danh mục địa bàn, khách hàng, đối tác, hoa hồng, công nợ, đặt in, khách hàng tiềm năng

/// <summary>Danh mục vùng thị trường — port 1:1 Mst_Area.cs (12 cột nghiệp vụ).</summary>
public class MstArea : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã vùng thị trường.</summary>
    public string AreaCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã vùng cha.</summary>
    public string AreaCodeParent { get; set; } = "";
    /// <summary>Mã đơn vị kinh doanh vùng.</summary>
    public string AreaBUCode { get; set; } = "";
    /// <summary>Mẫu cấu trúc cây vùng.</summary>
    public string AreaBUPattern { get; set; } = "";
    /// <summary>Cấp độ vùng.</summary>
    public string AreaLevel { get; set; } = "1";
    /// <summary>Tên vùng thị trường.</summary>
    public string AreaName { get; set; } = "";
    /// <summary>Mô tả vùng thị trường.</summary>
    public string AreaDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục tỉnh/thành phố — port 1:1 Mst_Province.cs (5 cột nghiệp vụ).</summary>
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Tên tỉnh/thành phố.</summary>
    public string ProvinceName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục quận/huyện — port 1:1 Mst_District.cs (6 cột nghiệp vụ).</summary>
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã quận/huyện.</summary>
    public string DistrictCode { get; set; } = "";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Tên quận/huyện.</summary>
    public string DistrictName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục phường/xã — port 1:1 Mst_Ward.cs (8 cột nghiệp vụ).</summary>
public class MstWard : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phường/xã.</summary>
    public string WardCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Mã quận/huyện.</summary>
    public string DistrictCode { get; set; } = "";
    /// <summary>Tên phường/xã.</summary>
    public string WardName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục loại khách hàng — port 1:1 Mst_CustomerType.cs (9 cột nghiệp vụ).</summary>
public class MstCustomerType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại khách hàng.</summary>
    public string CustomerType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại khách hàng.</summary>
    public string CustomerTypeName { get; set; } = "";
    /// <summary>Mô tả loại khách hàng.</summary>
    public string CustomerTypeDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Loại thao tác chức năng.</summary>
    public string FunctionActionType { get; set; } = "";
}

/// <summary>Danh mục nhóm khách hàng — port 1:1 Mst_CustomerGroup.cs (14 cột nghiệp vụ).</summary>
public class MstCustomerGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã nhóm khách hàng.</summary>
    public string CustomerGrpCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã nhóm khách hàng cha.</summary>
    public string CustomerGrpCodeParent { get; set; } = "";
    /// <summary>Mã đơn vị nhóm khách hàng.</summary>
    public string CustomerGrpBUCode { get; set; } = "";
    /// <summary>Mẫu phân cấp nhóm khách hàng.</summary>
    public string CustomerGrpBUPattern { get; set; } = "";
    /// <summary>Cấp độ nhóm khách hàng.</summary>
    public string CustomerGrpLevel { get; set; } = "1";
    /// <summary>Tên nhóm khách hàng.</summary>
    public string CustomerGrpName { get; set; } = "";
    /// <summary>Mô tả nhóm khách hàng.</summary>
    public string CustomerGrpDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Loại thao tác chức năng.</summary>
    public string FunctionActionType { get; set; } = "";
}

/// <summary>Danh mục nguồn khách hàng — port 1:1 Mst_CustomerSource.cs (14 cột nghiệp vụ).</summary>
public class MstCustomerSource : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã nguồn khách hàng.</summary>
    public string CustomerSourceCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã nguồn cha.</summary>
    public string CustomerSourceCodeParent { get; set; } = "";
    /// <summary>Mã đơn vị nguồn khách hàng.</summary>
    public string CustomerSourceBUCode { get; set; } = "";
    /// <summary>Mẫu phân cấp nguồn khách hàng.</summary>
    public string CustomerSourceBUPattern { get; set; } = "";
    /// <summary>Cấp độ nguồn khách hàng.</summary>
    public string CustomerSourceLevel { get; set; } = "1";
    /// <summary>Tên nguồn khách hàng.</summary>
    public string CustomerSourceName { get; set; } = "";
    /// <summary>Mô tả nguồn khách hàng.</summary>
    public string CustomerSourceDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Loại thao tác chức năng.</summary>
    public string FunctionActionType { get; set; } = "";
}

/// <summary>Danh mục loại giấy tờ tùy thân — port 1:1 Mst_GovIDType.cs (7 cột nghiệp vụ).</summary>
public class MstGovIDType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại giấy tờ (CCCD, CMND, HC...).</summary>
    public string GovIDType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại giấy tờ.</summary>
    public string GovIDTypeName { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục đối tác phân phối LQDMS — port 1:1 LQ_DMS/Mst_Partner.cs (kế thừa trường Mst_Customer + 7 cột riêng).</summary>
public class MstPartner : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã hệ thống đối tác.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã đối tác hiển thị.</summary>
    public string CustomerCode { get; set; } = "";
    /// <summary>Tên đối tác.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Mã vùng thị trường.</summary>
    public string AreaCode { get; set; } = "";
    /// <summary>Số điện thoại di động.</summary>
    public string CustomerMobilePhone { get; set; } = "";
    /// <summary>Email liên hệ.</summary>
    public string ContactEmail { get; set; } = "";
    /// <summary>Địa chỉ đối tác.</summary>
    public string CustomerAddress { get; set; } = "";
    /// <summary>Mã số thuế đối tác.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã tổ chức cha.</summary>
    public string OrgIDParent { get; set; } = "";
    /// <summary>Mã hệ thống đối tác cha.</summary>
    public string CustomerCodeSysParent { get; set; } = "";
    /// <summary>Mô tả đối tác.</summary>
    public string CustomerDesc { get; set; } = "";
    /// <summary>Số nhóm khách hàng thuộc phạm vi.</summary>
    public int CountScopeCustomerGroup { get; set; }
    /// <summary>Mã đơn vị đối tác.</summary>
    public string PartnerBUCode { get; set; } = "";
    /// <summary>Mẫu phân cấp đơn vị đối tác.</summary>
    public string PartnerBUPattern { get; set; } = "";
    /// <summary>Cấp độ đối tác.</summary>
    public string PartnerLevel { get; set; } = "1";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chính sách hoa hồng — port 1:1 LQ_DMS/Mst_CommissionPolicy.cs (25 cột nghiệp vụ).</summary>
public class MstCommissionPolicy : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống chính sách hoa hồng.</summary>
    public string CmsPolicyCodeSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã người tạo chính sách theo khách hàng.</summary>
    public string CustomerCodeSysUser { get; set; } = "";
    /// <summary>Mã hệ thống đối tác hưởng hoa hồng.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Loại chính sách hoa hồng.</summary>
    public string CmsPolicyType { get; set; } = "";
    /// <summary>Tên chính sách hoa hồng.</summary>
    public string CmsPolicyName { get; set; } = "";
    /// <summary>Thời gian bắt đầu hiệu lực.</summary>
    public string EffDTimeStart { get; set; } = "";
    /// <summary>Thời gian kết thúc hiệu lực.</summary>
    public string EffDTimeEnd { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian duyệt UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian dừng chính sách UTC.</summary>
    public string StopDTimeUTC { get; set; } = "";
    /// <summary>Người dừng chính sách.</summary>
    public string StopBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Trạng thái chính sách (PENDING/APPROVE/STOP).</summary>
    public string CmsPolicyStatus { get; set; } = "APPROVE";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Loại đơn hàng kiểm tra áp dụng hoa hồng.</summary>
    public string cpot_OrderType { get; set; } = "";
    /// <summary>Tên loại chính sách hoa hồng tham chiếu.</summary>
    public string cpt_CmsPolicyTypeName { get; set; } = "";
    /// <summary>Mã đối tác hiển thị tham chiếu.</summary>
    public string ct_CustomerCode { get; set; } = "";
    /// <summary>Tên đối tác tham chiếu.</summary>
    public string ct_CustomerName { get; set; } = "";
}

/// <summary>Chi tiết chính sách hoa hồng theo sản phẩm — port 1:1 LQ_DMS/Mst_CommissionPolicyDtl.cs (12 cột nghiệp vụ).</summary>
public class MstCommissionPolicyDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống chính sách hoa hồng.</summary>
    public string CmsPolicyCodeSys { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm áp dụng.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Tỷ lệ hoa hồng (%).</summary>
    public double CommissionRate { get; set; }
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng tham chiếu.</summary>
    public string prd_ProductCodeUser { get; set; } = "";
    /// <summary>Tên sản phẩm tham chiếu.</summary>
    public string prd_ProductName { get; set; } = "";
    /// <summary>Loại đơn hàng áp dụng.</summary>
    public string cmot_OrderType { get; set; } = "";
    /// <summary>Tên loại đơn hàng tham chiếu.</summary>
    public string mot_OrderTypeName { get; set; } = "";
}

/// <summary>Đơn đặt in phôi tem/hóa đơn — port 1:1 LQ_DMS/Ord_OrderPD.cs (22 cột nghiệp vụ).</summary>
public class OrdOrderPD : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số đơn đặt in hệ thống.</summary>
    public string OrderPDNoSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Loại đơn hàng.</summary>
    public string OrderType { get; set; } = "";
    /// <summary>Số đơn đặt in người dùng nhập.</summary>
    public string OrderPDNo { get; set; } = "";
    /// <summary>Mã hệ thống nhà cung cấp.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã nhà cung cấp hiển thị.</summary>
    public string CustomerCode { get; set; } = "";
    /// <summary>Tên nhà cung cấp.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Ngày dự kiến giao hàng.</summary>
    public string EstimatedDeliverDate { get; set; } = "";
    /// <summary>Địa chỉ giao nhận hàng.</summary>
    public string ShipperAddress { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian duyệt UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian hủy UTC.</summary>
    public string CancelDTimeUTC { get; set; } = "";
    /// <summary>Người hủy.</summary>
    public string CancelBy { get; set; } = "";
    /// <summary>Trạng thái đơn đặt in.</summary>
    public string OrderStatus { get; set; } = "PENDING";
    /// <summary>Dữ liệu JSON bổ sung.</summary>
    public string Json { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Địa chỉ nhà cung cấp tham chiếu.</summary>
    public string ct_CustomerAddress { get; set; } = "";
}

/// <summary>Chi tiết đơn đặt in — port 1:1 LQ_DMS/Ord_OrderPDDtl.cs (24 cột nghiệp vụ).</summary>
public class OrdOrderPDDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số đơn đặt in hệ thống.</summary>
    public string OrderPDNoSys { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã hệ thống khách hàng.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Network khách hàng.</summary>
    public string NetworkIDKH { get; set; } = "";
    /// <summary>OrgID khách hàng.</summary>
    public string OrgIDKH { get; set; } = "";
    /// <summary>Số đơn bán lẻ liên kết.</summary>
    public string OrderSRNoSys { get; set; } = "";
    /// <summary>Số lượng in kế hoạch.</summary>
    public double PlanQty { get; set; }
    /// <summary>Số lượng đã in.</summary>
    public double PrintedQty { get; set; }
    /// <summary>Số lượng chưa in còn lại.</summary>
    public double PlanRemainQty { get; set; }
    /// <summary>Số lượng cấp bù lỗi.</summary>
    public double OffSetQty { get; set; }
    /// <summary>Số lượng hàng cấp bù bị lỗi.</summary>
    public double OffSetErrQty { get; set; }
    /// <summary>Số lượng đã nhập kho.</summary>
    public double PGInvInQty { get; set; }
    /// <summary>Số lượng chưa nhập kho.</summary>
    public double PGInvInRemainQty { get; set; }
    /// <summary>Dữ liệu JSON bổ sung.</summary>
    public string Json { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Tên sản phẩm tham chiếu.</summary>
    public string pd_ProductName { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng tham chiếu.</summary>
    public string pd_ProductCodeUser { get; set; } = "";
    /// <summary>Mã khách hàng hiển thị tham chiếu.</summary>
    public string mc_CustomerCode { get; set; } = "";
    /// <summary>Tên khách hàng tham chiếu.</summary>
    public string mc_CustomerName { get; set; } = "";
}

/// <summary>Đợt chi trả hoa hồng đối tác — port 1:1 LQ_DMS/Cms_CommissionPmt.cs (25 cột nghiệp vụ).</summary>
public class CmsCommissionPmt : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đợt chi trả hoa hồng.</summary>
    public string CmsPmtNoSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Số chứng từ chi trả hoa hồng.</summary>
    public string CmsPmtNo { get; set; } = "";
    /// <summary>Mã người dùng khách hàng.</summary>
    public string CustomerCodeSysUser { get; set; } = "";
    /// <summary>Tên đợt chi trả hoa hồng.</summary>
    public string CmsPmtName { get; set; } = "";
    /// <summary>Loại chính sách hoa hồng.</summary>
    public string CmsPolicyType { get; set; } = "";
    /// <summary>Tổng giá trị chi trả.</summary>
    public double TotalValPmt { get; set; }
    /// <summary>Mã loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá quy đổi.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Thời gian chi trả UTC.</summary>
    public string PaidDTimeUTC { get; set; } = "";
    /// <summary>Người chi trả.</summary>
    public string PaidBy { get; set; } = "";
    /// <summary>Thời gian duyệt UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian hủy UTC.</summary>
    public string CancelDTimeUTC { get; set; } = "";
    /// <summary>Người hủy.</summary>
    public string CancelBy { get; set; } = "";
    /// <summary>Trạng thái đợt chi trả.</summary>
    public string CmsPmtStatus { get; set; } = "PENDING";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Tên loại chính sách hoa hồng tham chiếu.</summary>
    public string cmspt_CmsPolicyTypeName { get; set; } = "";
}

/// <summary>Chi tiết chi trả hoa hồng theo đối tác — port 1:1 LQ_DMS/Cms_CommissionPmtDtl.cs (10 cột nghiệp vụ).</summary>
public class CmsCommissionPmtDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đợt chi trả hoa hồng.</summary>
    public string CmsPmtNoSys { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã hệ thống đối tác.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Giá trị chi trả.</summary>
    public double ValPmt { get; set; }
    /// <summary>Mã loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá quy đổi.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Đợt thanh toán công nợ đối tác — port 1:1 LQ_DMS/Cms_DebtPmt.cs (25 cột nghiệp vụ).</summary>
public class CmsDebtPmt : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đợt thanh toán công nợ.</summary>
    public string DebtPmtNoSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Số chứng từ thanh toán công nợ.</summary>
    public string DebtPmtNo { get; set; } = "";
    /// <summary>Mã người dùng khách hàng.</summary>
    public string CustomerCodeSysUser { get; set; } = "";
    /// <summary>Tên đợt thanh toán công nợ.</summary>
    public string DebtPmtName { get; set; } = "";
    /// <summary>Loại chính sách hoa hồng.</summary>
    public string CmsPolicyType { get; set; } = "";
    /// <summary>Tổng giá trị thanh toán.</summary>
    public double TotalValPmt { get; set; }
    /// <summary>Mã loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá quy đổi.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Thời gian duyệt UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian thanh toán UTC.</summary>
    public string PaidDTimeUTC { get; set; } = "";
    /// <summary>Người thanh toán.</summary>
    public string PaidBy { get; set; } = "";
    /// <summary>Thời gian hủy UTC.</summary>
    public string CancelDTimeUTC { get; set; } = "";
    /// <summary>Người hủy.</summary>
    public string CancelBy { get; set; } = "";
    /// <summary>Trạng thái đợt thanh toán.</summary>
    public string DebtPmtStatus { get; set; } = "PENDING";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Tên loại chính sách hoa hồng tham chiếu.</summary>
    public string cmspt_CmsPolicyTypeName { get; set; } = "";
}

/// <summary>Chi tiết thanh toán công nợ theo đối tác — port 1:1 LQ_DMS/Cms_DebtPmtDtl.cs (10 cột nghiệp vụ).</summary>
public class CmsDebtPmtDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đợt thanh toán công nợ.</summary>
    public string DebtPmtNoSys { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã hệ thống đối tác.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Giá trị thanh toán.</summary>
    public double ValPmt { get; set; }
    /// <summary>Mã loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá quy đổi.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Báo cáo tổng hợp công nợ của Đối tác — port 1:1 LQ_DMS/Rpt_DebtSum_OfPartner.cs (8 cột nghiệp vụ).</summary>
public class RptDebtSumOfPartner : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đối tác.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã đối tác hiển thị.</summary>
    public string CustomerCode { get; set; } = "";
    /// <summary>Tên đối tác.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Dư nợ đầu kỳ.</summary>
    public double ValOpeningStock { get; set; }
    /// <summary>Phát sinh trong kỳ.</summary>
    public double ValIncurred { get; set; }
    /// <summary>Đã thanh toán trong kỳ.</summary>
    public double Paymented { get; set; }
    /// <summary>Dư nợ cuối kỳ.</summary>
    public double ValClosingStock { get; set; }
}

/// <summary>Báo cáo tổng hợp công nợ của LQ — port 1:1 LQ_DMS/Rpt_DebtSum_OfLQ.cs (8 cột nghiệp vụ).</summary>
public class RptDebtSumOfLQ : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống đối tác.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã đối tác hiển thị.</summary>
    public string CustomerCode { get; set; } = "";
    /// <summary>Tên đối tác.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Dư nợ đầu kỳ.</summary>
    public double ValOpeningStock { get; set; }
    /// <summary>Phát sinh trong kỳ.</summary>
    public double ValIncurred { get; set; }
    /// <summary>Đã thanh toán trong kỳ.</summary>
    public double Paymented { get; set; }
    /// <summary>Dư nợ cuối kỳ.</summary>
    public double ValClosingStock { get; set; }
}

/// <summary>Danh mục cơ quan thuế — port 1:1 LQ_DMS/Mst_GovTaxID.cs (16 cột nghiệp vụ).</summary>
public class MstGovTaxID : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã cơ quan thuế.</summary>
    public string GovTaxID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã cơ quan thuế cấp trên.</summary>
    public string GovTaxIDParent { get; set; } = "";
    /// <summary>Mã đơn vị cơ quan thuế.</summary>
    public string GovTaxIDBUCode { get; set; } = "";
    /// <summary>Mẫu phân cấp cơ quan thuế.</summary>
    public string GovTaxIDBUPattern { get; set; } = "";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Mã quận/huyện.</summary>
    public string DistrictCode { get; set; } = "";
    /// <summary>Cấp độ đơn vị thuế.</summary>
    public string GovTaxIDLevel { get; set; } = "1";
    /// <summary>Tên cơ quan thuế.</summary>
    public string GovTaxName { get; set; } = "";
    /// <summary>Cấp bậc hiển thị.</summary>
    public string Level { get; set; } = "1";
    /// <summary>Địa chỉ cơ quan thuế.</summary>
    public string Address { get; set; } = "";
    /// <summary>Email liên hệ.</summary>
    public string ContactEmail { get; set; } = "";
    /// <summary>Số điện thoại liên hệ.</summary>
    public string ContactPhone { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục lĩnh vực kinh doanh iNOS — port 1:1 iNOS_Mst_BizField.cs (6 cột nghiệp vụ).</summary>
public class InosMstBizField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã lĩnh vực kinh doanh.</summary>
    public string BizFieldCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên lĩnh vực kinh doanh.</summary>
    public string BizFieldName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Cơ hội / Khách hàng tiềm năng (Deal) — port 1:1 LQ_DMS/Mst_Customer_Potential.cs (24 cột nghiệp vụ).</summary>
public class MstCustomerPotential : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã cơ hội/Deal.</summary>
    public string DealCode { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Tài khoản phụ trách cơ hội.</summary>
    public string UserCodeOwner { get; set; } = "";
    /// <summary>Mã hệ thống khách hàng.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Giá trị hợp đồng dự kiến.</summary>
    public double ValContractExpect { get; set; }
    /// <summary>Trạng thái cơ hội (PENDING/CONFIRMED/REJECTED/CLOSED).</summary>
    public string DealStatus { get; set; } = "PENDING";
    /// <summary>Ghi chú cơ hội.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian duyệt xác nhận UTC.</summary>
    public string ConfirmedDtimeUTC { get; set; } = "";
    /// <summary>Người duyệt xác nhận.</summary>
    public string ConfirmedBy { get; set; } = "";
    /// <summary>Thời gian từ chối UTC.</summary>
    public string RejectedDTimeUTC { get; set; } = "";
    /// <summary>Người từ chối.</summary>
    public string RejectedBy { get; set; } = "";
    /// <summary>Thời gian đóng cơ hội UTC.</summary>
    public string ClosedDTimeUTC { get; set; } = "";
    /// <summary>Người đóng cơ hội.</summary>
    public string ClosedBy { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Tên khách hàng tham chiếu.</summary>
    public string mc_CustomerName { get; set; } = "";
    /// <summary>Mã khách hàng hiển thị tham chiếu.</summary>
    public string mc_CustomerCode { get; set; } = "";
    /// <summary>Tên tài khoản phụ trách tham chiếu.</summary>
    public string su_UserName { get; set; } = "";
    /// <summary>Tên đối tác phụ trách.</summary>
    public string PartnerName { get; set; } = "";
    /// <summary>Mã hệ thống đối tác phụ trách.</summary>
    public string su_CustomerCodeSys { get; set; } = "";
    /// <summary>OrgID đối tác phụ trách.</summary>
    public string su_OrgID { get; set; } = "";
    /// <summary>Mã số thuế khách hàng tham chiếu.</summary>
    public string mc_MST { get; set; } = "";
}

/// <summary>Chi tiết sản phẩm quan tâm của khách hàng tiềm năng — port 1:1 LQ_DMS/Mst_Customer_PotentialDtl.cs (7 cột nghiệp vụ).</summary>
public class MstCustomerPotentialDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã cơ hội/Deal.</summary>
    public string DealCode { get; set; } = "";
    /// <summary>Số thứ tự dòng.</summary>
    public int Idx { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm quan tâm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Tên sản phẩm quan tâm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion
