using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 5 ENTITIES: ETemNN, GatewayCore, InBrandApp, InternalNews, InvoiceTempGroup, InvoiceTempInvoice
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 12: ETemNNController.cs — Truy xuất nguồn gốc & Sự kiện chuỗi cung ứng

/// <summary>Sự kiện truy xuất nguồn gốc — port 1:1 ETemNN/Event_Event.cs (27 cột nghiệp vụ).</summary>
public class EventEvent : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số hiệu sự kiện.</summary>
    public string EventNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sự kiện CTE.</summary>
    public string CTECode { get; set; } = "";
    /// <summary>Mã template giao diện xem sự kiện.</summary>
    public string TplVECode { get; set; } = "";
    /// <summary>Chi tiết template giao diện xem sự kiện.</summary>
    public string TplVEDetail { get; set; } = "";
    /// <summary>Mã kiểu hiển thị UI.</summary>
    public string UIStyleCode { get; set; } = "";
    /// <summary>Mã địa điểm toàn cầu GLN của tổ chức.</summary>
    public string GLNOrgCode { get; set; } = "";
    /// <summary>Tên địa điểm GLN của tổ chức.</summary>
    public string GLNOrgName { get; set; } = "";
    /// <summary>Vĩ độ GPS.</summary>
    public string GPSLat { get; set; } = "";
    /// <summary>Kinh độ GPS.</summary>
    public string GPSLong { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo sự kiện.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Trạng thái sự kiện.</summary>
    public string EventStatus { get; set; } = "ACTIVE";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>ID sự kiện trên ElasticSearch.</summary>
    public string ELTSEventId { get; set; } = "";
    /// <summary>ID phần tử trên ElasticSearch.</summary>
    public string ELTSElementId { get; set; } = "";
    /// <summary>Tên bảng ElasticSearch.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Mô tả KDE tổng hợp.</summary>
    public string KDEDesc { get; set; } = "";
    /// <summary>Mô tả CTE.</summary>
    public string CTEDesc { get; set; } = "";
    /// <summary>Tên tổ chức.</summary>
    public string OrgName { get; set; } = "";
    /// <summary>Tên Network.</summary>
    public string NetworkName { get; set; } = "";
    /// <summary>Loại thao tác chức năng.</summary>
    public string FunctionActionType { get; set; } = "";
    /// <summary>Khóa sự kiện Blockchain hiện tại.</summary>
    public string BlockChainKeyEventIdCurr { get; set; } = "";
}

/// <summary>Thông số KDE của sự kiện — port 1:1 ETemNN/Event_EventSpec.cs (20 cột nghiệp vụ).</summary>
public class EventEventSpec : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số hiệu sự kiện.</summary>
    public string EventNo { get; set; } = "";
    /// <summary>Mã sự kiện CTE.</summary>
    public string CTECode { get; set; } = "";
    /// <summary>Mã thành phần dữ liệu KDE.</summary>
    public string KDECode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Giá trị KDE.</summary>
    public string KDEValue { get; set; } = "";
    /// <summary>Danh sách khóa giá trị KDE.</summary>
    public string KDEValueKeys { get; set; } = "";
    /// <summary>Trạng thái thông số sự kiện.</summary>
    public string EventStatusSpec { get; set; } = "ACTIVE";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Tên bảng ElasticSearch.</summary>
    public string TableName { get; set; } = "";
    /// <summary>ID sự kiện trên ElasticSearch.</summary>
    public string ELTSEventId { get; set; } = "";
    /// <summary>ID thông số sự kiện trên ElasticSearch.</summary>
    public string ELTSEventSpecId { get; set; } = "";
    /// <summary>Mô tả KDE.</summary>
    public string KDEDesc { get; set; } = "";
    /// <summary>Cờ cho phép tổ chức ngoài xem.</summary>
    public string FlagOSOrgView { get; set; } = "1";
    /// <summary>Cờ cho phép truy vấn.</summary>
    public string FlagQuery { get; set; } = "1";
    /// <summary>Kiểu dữ liệu từ Mst_KDE.</summary>
    public string mkde_DataType { get; set; } = "";
    /// <summary>Danh sách tham chiếu từ Mst_KDE.</summary>
    public string mkde_RefNoList { get; set; } = "";
    /// <summary>Cờ danh sách từ Mst_KDE.</summary>
    public string mkde_FlagList { get; set; } = "0";
    /// <summary>Cờ khóa chính từ CTE_KDE.</summary>
    public string ctekde_FlagKey { get; set; } = "0";
    /// <summary>Khóa sự kiện Blockchain hiện tại.</summary>
    public string BlockChainKeyEventIdCurr { get; set; } = "";
}

/// <summary>Danh mục sự kiện CTE — port 1:1 ETemNN/Mst_CTE.cs (10 cột nghiệp vụ).</summary>
public class MstCTE : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã CTE (sự kiện).</summary>
    public string CTECode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mô tả sự kiện.</summary>
    public string CTEDesc { get; set; } = "";
    /// <summary>Loại tổ chức.</summary>
    public string TplNWType { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>ID CTE trên ElasticSearch.</summary>
    public string ELTSCTEId { get; set; } = "";
    /// <summary>Tên bảng ElasticSearch.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Liên kết API.</summary>
    public string APIsLink { get; set; } = "";
}

/// <summary>Danh mục thành phần dữ liệu KDE — port 1:1 ETemNN/Mst_KDE.cs (16 cột nghiệp vụ).</summary>
public class MstKDE : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã KDE (thành phần).</summary>
    public string KDECode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mô tả thành phần.</summary>
    public string KDEDesc { get; set; } = "";
    /// <summary>Kiểu dữ liệu.</summary>
    public string DataType { get; set; } = "TEXT";
    /// <summary>Danh sách đưa vào để chọn khi tạo sự kiện.</summary>
    public string RefNoList { get; set; } = "";
    /// <summary>Loại tổ chức.</summary>
    public string TplNWType { get; set; } = "";
    /// <summary>Cờ danh sách.</summary>
    public string FlagList { get; set; } = "0";
    /// <summary>Cờ truy vấn.</summary>
    public string FlagQuery { get; set; } = "1";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>ID KDE trên ElasticSearch.</summary>
    public string ELTSKDEId { get; set; } = "";
    /// <summary>Tên bảng ElasticSearch.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Liên kết API (map CTE_KDE).</summary>
    public string APIsLink { get; set; } = "";
    /// <summary>Cờ tổ chức ngoài xem (map CTE_KDE).</summary>
    public string FlagOSOrgView { get; set; } = "1";
    /// <summary>Cờ khóa (map CTE_KDE).</summary>
    public string FlagKey { get; set; } = "0";
}

/// <summary>Ánh xạ CTE - KDE — port 1:1 ETemNN/CTE_KDE.cs (16 cột nghiệp vụ).</summary>
public class CteKde : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã CTE.</summary>
    public string CTECode { get; set; } = "";
    /// <summary>Mã KDE.</summary>
    public string KDECode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Liên kết API.</summary>
    public string APIsLink { get; set; } = "";
    /// <summary>Loại tổ chức.</summary>
    public string TplNWType { get; set; } = "";
    /// <summary>Cờ cho phép tổ chức ngoài xem.</summary>
    public string FlagOSOrgView { get; set; } = "1";
    /// <summary>Cờ khóa chính.</summary>
    public string FlagKey { get; set; } = "0";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>ID CTE_KDE trên ElasticSearch.</summary>
    public string ELTSCTEKDEId { get; set; } = "";
    /// <summary>Tên bảng ElasticSearch.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Mô tả KDE.</summary>
    public string KDEDesc { get; set; } = "";
    /// <summary>Kiểu dữ liệu KDE.</summary>
    public string mkde_DataType { get; set; } = "";
    /// <summary>Danh sách tham chiếu KDE.</summary>
    public string mkde_RefNoList { get; set; } = "";
    /// <summary>Cờ danh sách KDE.</summary>
    public string mkde_FlagList { get; set; } = "0";
}

/// <summary>Danh mục nông trại/vùng trồng — port 1:1 ETemNN/Mst_Farm.cs (6 cột nghiệp vụ).</summary>
public class MstFarm : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã nông trại.</summary>
    public string FarmCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên nông trại.</summary>
    public string FarmName { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục dữ liệu chủ MasterData — port 1:1 ETemNN/Mst_MasterData.cs (6 cột nghiệp vụ).</summary>
public class MstMasterData : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã dữ liệu chủ.</summary>
    public string MDCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên bảng tham chiếu.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục mã địa điểm toàn cầu GLN — port 1:1 ETemNN/Mst_GLN.cs (9 cột nghiệp vụ).</summary>
public class MstGLN : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã địa điểm GLN.</summary>
    public string GLNCode { get; set; } = "";
    /// <summary>Tên địa điểm GLN.</summary>
    public string GLNName { get; set; } = "";
    /// <summary>Vĩ độ GPS.</summary>
    public string GPSLat { get; set; } = "";
    /// <summary>Kinh độ GPS.</summary>
    public string GPSLong { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>ID GLN trên ElasticSearch.</summary>
    public string ELTSGLNId { get; set; } = "";
}

/// <summary>Ánh xạ OrgID và mã địa điểm GLN — port 1:1 ETemNN/Mst_OrgIDMapGLN.cs (9 cột nghiệp vụ).</summary>
public class MstOrgIDMapGLN : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã GLN.</summary>
    public string GLNCode { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã GLN tham chiếu từ Mst_GLN.</summary>
    public string mg_GLNCode { get; set; } = "";
    /// <summary>Tên GLN tham chiếu từ Mst_GLN.</summary>
    public string mg_GLNName { get; set; } = "";
    /// <summary>Vĩ độ GPS từ Mst_GLN.</summary>
    public string mg_GPSLat { get; set; } = "";
    /// <summary>Kinh độ GPS từ Mst_GLN.</summary>
    public string mg_GPSLong { get; set; } = "";
}

/// <summary>Nhật ký Blockchain sự kiện eTemNN — port 1:1 ETemNN/BLEventLog.cs.</summary>
public class BlEventLog : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Khóa nhật ký Blockchain.</summary>
    public string key { get; set; } = "";
    /// <summary>Giá trị nhật ký JSON.</summary>
    public string value { get; set; } = "";
    /// <summary>Số hiệu sự kiện liên quan.</summary>
    public string EventNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Thời gian ghi log UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
}

#endregion

#region CỤM 13: GatewayCoreController.cs — Tài khoản Inos, Firebase & Danh sách đen

/// <summary>Hồ sơ tài khoản Inos lưu cục bộ cho GatewayCoreController — không trả mật khẩu/mã xác thực ra ngoài.</summary>
public class InosUserProfile : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID người dùng Inos.</summary>
    public string InosUserId { get; set; } = "";
    /// <summary>Mã đăng nhập người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Email đăng ký.</summary>
    public string Email { get; set; } = "";
    /// <summary>Họ và tên hiển thị.</summary>
    public string Name { get; set; } = "";
    /// <summary>Số điện thoại.</summary>
    public string Phone { get; set; } = "";
    /// <summary>Đường dẫn ảnh đại diện.</summary>
    public string Avatar { get; set; } = "";
    /// <summary>Ngôn ngữ giao diện.</summary>
    public string Language { get; set; } = "vi";
    /// <summary>Múi giờ (phút/giờ).</summary>
    public int TimeZone { get; set; } = 7;
    /// <summary>Mật khẩu người dùng (lưu nội bộ, không trả ra API).</summary>
    [JsonIgnore] public string Password { get; set; } = "";
    /// <summary>Mã kích hoạt / đặt lại mật khẩu (lưu nội bộ, không trả ra API).</summary>
    [JsonIgnore] public string VerificationCode { get; set; } = "";
    /// <summary>Refresh token hiện hành (lưu nội bộ).</summary>
    [JsonIgnore] public string RefreshToken { get; set; } = "";
    /// <summary>Access token hiện hành (lưu nội bộ).</summary>
    [JsonIgnore] public string AccessToken { get; set; } = "";
    /// <summary>Nhà cung cấp đăng nhập ngoài (Google/Facebook/Apple...).</summary>
    public string Provider { get; set; } = "";
    /// <summary>Mã tổ chức Inos.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Trạng thái đã kích hoạt.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Cờ đã xóa mềm.</summary>
    public string FlagDeleted { get; set; } = "0";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
}

/// <summary>Đăng ký thiết bị nhận thông báo Firebase Inos.</summary>
public class InosFirebaseAccount : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Token thiết bị Firebase.</summary>
    public string FbKey { get; set; } = "";
    /// <summary>Trạng thái đăng ký (1=Active, 0=Removed).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
}

/// <summary>Danh sách tài khoản bị chặn — port 1:1 Mst_UserBlackList.cs (11 cột nghiệp vụ).</summary>
public class MstUserBlackList : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã nhà cung cấp đăng nhập.</summary>
    public string ProviderCode { get; set; } = "";
    /// <summary>Tên người dùng.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Mật khẩu người dùng (redact khi trả ra ngoài).</summary>
    public string UserPassword { get; set; } = "";
    /// <summary>Số điện thoại.</summary>
    public string PhoneNo { get; set; } = "";
    /// <summary>Email.</summary>
    public string EMail { get; set; } = "";
    /// <summary>Mã định danh thiết bị UUID.</summary>
    public string UUID { get; set; } = "";
    /// <summary>Trạng thái chặn hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 14: InBrandAppController.cs — Đơn hàng người tiêu dùng cuối EndUser

/// <summary>Đơn hàng người tiêu dùng cuối InBrandApp — port 1:1 InBrandApp/Ord_OrderSOEndUser.cs (10 cột nghiệp vụ).</summary>
public class OrdOrderSOEndUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số đơn hàng EndUser hệ thống sinh.</summary>
    public string OrderSOEUNoSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã người dùng sở hữu đơn hàng.</summary>
    public string UserCodeOwner { get; set; } = "";
    /// <summary>Trạng thái đơn hàng.</summary>
    public string OrderStatus { get; set; } = "PENDING";
    /// <summary>Trạng thái giao hàng.</summary>
    public string DeliverStatus { get; set; } = "PENDING";
    /// <summary>Trạng thái hóa đơn.</summary>
    public string InvoiceStatus { get; set; } = "NONE";
    /// <summary>Ghi chú đơn hàng.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 15: InternalNewsController.cs — Danh mục & Tin tức nội bộ

/// <summary>Danh mục tin tức nội bộ — port 1:1 InternalNews/Mst_CategoryNews.cs (13 cột nghiệp vụ).</summary>
public class MstCategoryNews : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã danh mục tin.</summary>
    public string CategoryCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Tên danh mục tin.</summary>
    public string CategoryName { get; set; } = "";
    /// <summary>Mô tả danh mục tin.</summary>
    public string CategoryDesc { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Bài viết tin tức nội bộ — port 1:1 InternalNews/Mst_InternalNews.cs (25 cột nghiệp vụ).</summary>
public class MstInternalNews : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã bài viết hệ thống sinh.</summary>
    public string InternalNewsCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã danh mục tin.</summary>
    public string CategoryCode { get; set; } = "";
    /// <summary>Tiêu đề bài viết.</summary>
    public string NewsTitle { get; set; } = "";
    /// <summary>Thời gian xuất bản.</summary>
    public string PublishDTime { get; set; } = "";
    /// <summary>Mô tả sơ bộ bài viết.</summary>
    public string NewsDesc { get; set; } = "";
    /// <summary>Nội dung chi tiết bài viết.</summary>
    public string NewsContent { get; set; } = "";
    /// <summary>Loại đối tượng nhận tin.</summary>
    public string NewsRecipientType { get; set; } = "ALL";
    /// <summary>Đường dẫn ảnh đại diện.</summary>
    public string ThumbnailFilePath { get; set; } = "";
    /// <summary>Tên tệp ảnh đại diện.</summary>
    public string ThumbnailFileName { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trạng thái bài viết.</summary>
    public string NewsStatus { get; set; } = "PUBLISHED";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ tải lên ảnh thumbnail.</summary>
    public string FlagIsUploadThumbnailFilePath { get; set; } = "0";
    /// <summary>Cờ tải lên tệp đính kèm.</summary>
    public string FlagIsUploadAttachFilePath { get; set; } = "0";
    /// <summary>Trạng thái hiển thị.</summary>
    public string ViewStatus { get; set; } = "PUBLIC";
    /// <summary>Tên người đăng.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Tên danh mục tham chiếu.</summary>
    public string mcn_CategoryName { get; set; } = "";
    /// <summary>Đường dẫn tuyệt đối ảnh thumbnail.</summary>
    public string ThumbnailFilePathFull { get; set; } = "";
}

/// <summary>Danh sách người nhận tin nội bộ — port 1:1 InternalNews/Map_UserInNews.cs (7 cột nghiệp vụ).</summary>
public class MapUserInNews : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã bài viết.</summary>
    public string InternalNewsCode { get; set; } = "";
    /// <summary>Mã người dùng.</summary>
    public string UserID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tệp đính kèm tin nội bộ — port 1:1 InternalNews/News_AttachFile.cs (15 cột nghiệp vụ).</summary>
public class NewsAttachFile : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tệp đính kèm.</summary>
    public string AttachFileCode { get; set; } = "";
    /// <summary>Thứ tự hiển thị.</summary>
    public int Idx { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tổ chức.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã bài viết.</summary>
    public string InternalNewsCode { get; set; } = "";
    /// <summary>Đường dẫn tệp đính kèm.</summary>
    public string AttachFilePath { get; set; } = "";
    /// <summary>Tên tệp đính kèm.</summary>
    public string AttachFileName { get; set; } = "";
    /// <summary>Mô tả tệp đính kèm.</summary>
    public string AttachFileDesc { get; set; } = "";
    /// <summary>Loại tệp đính kèm.</summary>
    public string AttachFileType { get; set; } = "";
    /// <summary>Nội dung base64 tệp đính kèm.</summary>
    public string AttachFileSpec { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ tải lên tệp đính kèm.</summary>
    public string FlagIsUploadAttachFilePath { get; set; } = "0";
    /// <summary>Đường dẫn tuyệt đối tệp đính kèm.</summary>
    public string AttachFilePathFull { get; set; } = "";
}

#endregion

#region CỤM 16: InvoiceTempGroupController & InvoiceTempInvoiceController — Nhóm mẫu & Mẫu hóa đơn

/// <summary>Nhóm mẫu hóa đơn — port 1:1 Invoice_TempGroup.cs (9 cột nghiệp vụ).</summary>
public class InvoiceTempGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã nhóm mẫu hóa đơn.</summary>
    public string InvoiceTGroupCode { get; set; } = "";
    /// <summary>Mã số thuế.</summary>
    public string MST { get; set; } = "";
    /// <summary>Loại thuế suất GTGT.</summary>
    public string VATType { get; set; } = "MULTI";
    /// <summary>Tên nhóm mẫu hóa đơn.</summary>
    public string InvoiceTGroupName { get; set; } = "";
    /// <summary>Nội dung HTML/XML mẫu hóa đơn.</summary>
    public string InvoiceTGroupBody { get; set; } = "";
    /// <summary>Đường dẫn ảnh xem trước.</summary>
    public string FilePathThumbnail { get; set; } = "";
    /// <summary>Loại hàng hóa dịch vụ áp dụng.</summary>
    public string Spec_Prd_Type { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Loại thông tư áp dụng (TT78/TT32).</summary>
    public string TTType { get; set; } = "TT78";
}

/// <summary>Trường động thuộc nhóm mẫu hóa đơn — port 1:1 Invoice_TempGroupField.cs (12 cột nghiệp vụ).</summary>
public class InvoiceTempGroupField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã nhóm mẫu hóa đơn.</summary>
    public string InvoiceTGroupCode { get; set; } = "";
    /// <summary>Tên trường trong CSDL.</summary>
    public string DBFieldName { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Loại trường tùy biến (INVOICE/DTL).</summary>
    public string TCFType { get; set; } = "INVOICE";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Kiểu dữ liệu vật lý trong DB.</summary>
    public string DBPhysicalType { get; set; } = "NVARCHAR";
    /// <summary>Mã trường tùy biến hóa đơn.</summary>
    public string icf_InvoiceCustomFieldCode { get; set; } = "";
    /// <summary>Tên trường tùy biến hóa đơn.</summary>
    public string icf_InvoiceCustomFieldName { get; set; } = "";
    /// <summary>Mã trường tùy biến chi tiết hóa đơn.</summary>
    public string idcf_InvoiceDtlCustomFieldCode { get; set; } = "";
    /// <summary>Tên trường tùy biến chi tiết hóa đơn.</summary>
    public string idcf_InvoiceDtlCustomFieldName { get; set; } = "";
}

/// <summary>Mẫu hóa đơn điện tử — port 1:1 Invoice_TempInvoice.cs (55 cột nghiệp vụ).</summary>
public class InvoiceTempInvoice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã mẫu hóa đơn.</summary>
    public string TInvoiceCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã số thuế doanh nghiệp.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã phương thức thanh toán.</summary>
    public string PaymentMethodCode { get; set; } = "TM/CK";
    /// <summary>Mã loại hóa đơn.</summary>
    public string InvoiceType { get; set; } = "01GTKT";
    /// <summary>Tên mẫu hóa đơn.</summary>
    public string TInvoiceName { get; set; } = "";
    /// <summary>Mẫu số hóa đơn.</summary>
    public string FormNo { get; set; } = "";
    /// <summary>Ký hiệu hóa đơn.</summary>
    public string Sign { get; set; } = "";
    /// <summary>Ngày hiệu lực bắt đầu.</summary>
    public string EffDateStart { get; set; } = "";
    /// <summary>Ngày hiệu lực kết thúc.</summary>
    public string EffDateEnd { get; set; } = "";
    /// <summary>Mã tra cứu hóa đơn gắn mẫu.</summary>
    public string InvoiceCode { get; set; } = "";
    /// <summary>Tên NNT hiển thị trên mẫu.</summary>
    public string NNTName { get; set; } = "";
    /// <summary>Địa chỉ NNT.</summary>
    public string NNTAddress { get; set; } = "";
    /// <summary>Điện thoại NNT.</summary>
    public string NNTPhone { get; set; } = "";
    /// <summary>Fax NNT.</summary>
    public string NNTFax { get; set; } = "";
    /// <summary>Email NNT.</summary>
    public string NNTEmail { get; set; } = "";
    /// <summary>Website NNT.</summary>
    public string NNTWebsite { get; set; } = "";
    /// <summary>Số tài khoản NNT.</summary>
    public string NNTAccNo { get; set; } = "";
    /// <summary>Ngân hàng NNT.</summary>
    public string NNTBankName { get; set; } = "";
    /// <summary>Đường dẫn logo.</summary>
    public string LogoFilePath { get; set; } = "";
    /// <summary>Nội dung HTML/XSLT mẫu hóa đơn.</summary>
    public string TInvoiceBody { get; set; } = "";
    /// <summary>Đường dẫn hình nền watermark.</summary>
    public string WatermarkFilePath { get; set; } = "";
    /// <summary>Mã nhóm mẫu hóa đơn.</summary>
    public string InvoiceTGroupCode { get; set; } = "";
    /// <summary>Số hóa đơn bắt đầu dải.</summary>
    public long StartInvoiceNo { get; set; }
    /// <summary>Số hóa đơn kết thúc dải.</summary>
    public long EndInvoiceNo { get; set; }
    /// <summary>Số lượng đã sử dụng.</summary>
    public long QtyUsed { get; set; }
    /// <summary>Số lượng đã hủy.</summary>
    public long QtyCancel { get; set; }
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trạng thái mẫu (PENDING/ISSUED/INACTIVE/CANCEL).</summary>
    public string TInvoiceStatus { get; set; } = "PENDING";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật số lượng dải hóa đơn UTC.</summary>
    public string UpdQtyInvoiceNoDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật số lượng dải hóa đơn.</summary>
    public string UpdQtyInvoiceBy { get; set; } = "";
    /// <summary>Thời gian phát hành mẫu UTC.</summary>
    public string IssuedDTimeUTC { get; set; } = "";
    /// <summary>Người phát hành mẫu.</summary>
    public string Issuedby { get; set; } = "";
    /// <summary>Thời gian ngưng sử dụng UTC.</summary>
    public string InActiveDTimeUTC { get; set; } = "";
    /// <summary>Người ngưng sử dụng.</summary>
    public string InActiveBy { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Đường dẫn tệp XML mẫu.</summary>
    public string TInvoiceFilePathXML { get; set; } = "";
    /// <summary>Nội dung XML mẫu.</summary>
    public string TInvoiceFileSpecXML { get; set; } = "";
    /// <summary>Base64 logo.</summary>
    public string LogoFileSpec { get; set; } = "";
    /// <summary>Base64 watermark.</summary>
    public string WatermarkFileSpec { get; set; } = "";
    /// <summary>Tên tệp logo.</summary>
    public string LogoFileName { get; set; } = "";
    /// <summary>Tên tệp watermark.</summary>
    public string WatermarkFileName { get; set; } = "";
    /// <summary>Mã cơ quan thuế quản lý.</summary>
    public string mgtid_GovTaxID { get; set; } = "";
    /// <summary>Tên cơ quan thuế quản lý.</summary>
    public string mgtid_GovTaxName { get; set; } = "";
    /// <summary>Mã loại hóa đơn tham chiếu.</summary>
    public string mit_InvoiceType { get; set; } = "";
    /// <summary>Tên loại hóa đơn tham chiếu.</summary>
    public string mit_InvoiceTypeName { get; set; } = "";
    /// <summary>Mã nhóm mẫu tham chiếu.</summary>
    public string itg_InvoiceTGroupCode { get; set; } = "";
    /// <summary>Loại hàng hóa nhóm mẫu.</summary>
    public string itg_Spec_Prd_Type { get; set; } = "";
    /// <summary>Tên nhóm mẫu tham chiếu.</summary>
    public string itg_InvoiceTGroupName { get; set; } = "";
    /// <summary>Loại thuế nhóm mẫu.</summary>
    public string itg_VATType { get; set; } = "";
    /// <summary>Loại thông tư nhóm mẫu.</summary>
    public string itg_TTType { get; set; } = "";
}

/// <summary>Trường tùy biến của mẫu hóa đơn — port 1:1 Invoice_TempCustomField.cs (9 cột nghiệp vụ).</summary>
public class InvoiceTempCustomField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã mẫu hóa đơn.</summary>
    public string TInvoiceCode { get; set; } = "";
    /// <summary>Tên cột dữ liệu trong DB.</summary>
    public string DBFieldName { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Loại trường tùy biến.</summary>
    public string TCFType { get; set; } = "INVOICE";
    /// <summary>Tên hiển thị trên hóa đơn.</summary>
    public string DisplayName { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Kiểu dữ liệu vật lý trong DB.</summary>
    public string DBPhysicalType { get; set; } = "NVARCHAR";
}

#endregion
