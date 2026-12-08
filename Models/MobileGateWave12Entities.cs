using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 12 FINAL ENTITIES (14 bảng mới — 100% cột vật lý từ V10)
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region 1. RptSvRptInvoiceSummary01Controller.cs — Tổng hợp sử dụng hóa đơn theo tháng (RptSv_Rpt_InvoiceSummary_01)

/// <summary>Tổng hợp tình hình sử dụng hóa đơn ReportServer theo tháng — port 1:1 RptSv_Rpt_InvoiceSummary_01.cs (18 cột nghiệp vụ).</summary>
public class RptSvRptInvoiceSummary01 : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Tháng báo cáo (yyyy-MM).</summary>
    public string Month { get; set; } = "";
    /// <summary>Mã số thuế đơn vị.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mẫu số hóa đơn.</summary>
    public string FormNo { get; set; } = "";
    /// <summary>Ký hiệu hóa đơn.</summary>
    public string Sign { get; set; } = "";
    /// <summary>Loại hóa đơn.</summary>
    public string InvoiceType { get; set; } = "";
    /// <summary>Tên người nộp thuế.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Địa chỉ người nộp thuế.</summary>
    public string NNTAddress { get; set; } = "";
    /// <summary>Số hóa đơn bắt đầu phát hành.</summary>
    public double StartInvoiceNo { get; set; }
    /// <summary>Số hóa đơn kết thúc phát hành.</summary>
    public double EndInvoiceNo { get; set; }
    /// <summary>Tổng số lượng phát hành.</summary>
    public double TotalIssued { get; set; }
    /// <summary>Từ số hóa đơn.</summary>
    public string InvoiceNoFrom { get; set; } = "";
    /// <summary>Đến số hóa đơn.</summary>
    public string InvoiceNoTo { get; set; } = "";
    /// <summary>Tổng số hóa đơn trong kỳ.</summary>
    public double InvoiceTotal { get; set; }
    /// <summary>Tổng số đã sử dụng.</summary>
    public double TotalUsed { get; set; }
    /// <summary>Tổng số đã xóa bỏ.</summary>
    public double TotalDel { get; set; }
    /// <summary>Danh sách số hóa đơn đã xóa bỏ.</summary>
    public string ListInvoiceNoDel { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region 2. RptSvInosLicOrderCommissionController.cs — Hoa hồng đơn hàng Inos License (RptSv_InosLicOrder_Commission)

/// <summary>Hoa hồng đơn hàng bản quyền Inos — port 1:1 RptSv_InosLicOrder_Commission.cs (40 cột vật lý).</summary>
public class RptSvInosLicOrderCommission : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã đơn hàng hoa hồng.</summary>
    public string OrderId { get; set; } = "";
    /// <summary>Mã đại lý.</summary>
    public string DLCode { get; set; } = "";
    /// <summary>Mã số thuế khách hàng.</summary>
    public string MST { get; set; } = "";
    /// <summary>ID đơn hàng Inos License.</summary>
    public string InosLicOrderId { get; set; } = "";
    /// <summary>ID tổ chức trên đơn hàng Inos.</summary>
    public string InosLicOrderOrgId { get; set; } = "";
    /// <summary>Tên tổ chức trên đơn hàng Inos.</summary>
    public string InosLicOrderOrgName { get; set; } = "";
    /// <summary>Mã giảm giá áp dụng.</summary>
    public string InosLicOrderDiscountCode { get; set; } = "";
    /// <summary>Giá trị giảm giá.</summary>
    public double InosLicOrderDiscountVal { get; set; }
    /// <summary>Tổng thanh toán đơn hàng Inos.</summary>
    public double InosLicOrderTotalCost { get; set; }
    /// <summary>Giá gốc đơn hàng Inos.</summary>
    public double InosLicOrderPrice { get; set; }
    /// <summary>Mã giao dịch thanh toán.</summary>
    public string InosLicOrderPaymentCode { get; set; } = "";
    /// <summary>Mô tả trạng thái thanh toán.</summary>
    public string InosLicOrderPaymentStatusDesc { get; set; } = "";
    /// <summary>Trạng thái đơn hàng Inos.</summary>
    public string InosLicOrderStatus { get; set; } = "";
    /// <summary>Trạng thái thanh toán Inos.</summary>
    public string InosLicPaymentStatuses { get; set; } = "";
    /// <summary>Thời gian tạo đơn hàng Inos.</summary>
    public string InosLicOrderCreateDTime { get; set; } = "";
    /// <summary>Thời gian duyệt đơn hàng Inos.</summary>
    public string InosLicOrderApproveDTime { get; set; } = "";
    /// <summary>ID người tạo đơn hàng Inos.</summary>
    public string InosLicOrderCreateUserId { get; set; } = "";
    /// <summary>Ghi chú đơn hàng Inos.</summary>
    public string InosLicOrderRemark { get; set; } = "";
    /// <summary>ID tổ chức Inos.</summary>
    public string InosOrgId { get; set; } = "";
    /// <summary>Mã Network Inos.</summary>
    public string InosNetworkId { get; set; } = "";
    /// <summary>Mã người giới thiệu 1.</summary>
    public string Presenter1 { get; set; } = "";
    /// <summary>Mã người giới thiệu 2.</summary>
    public string Presenter2 { get; set; } = "";
    /// <summary>Mã nhân viên Telesale.</summary>
    public string Telesale { get; set; } = "";
    /// <summary>Mã nhân viên tư vấn.</summary>
    public string Consultants { get; set; } = "";
    /// <summary>Mã nhân viên triển khai.</summary>
    public string Implementer { get; set; } = "";
    /// <summary>Hoa hồng người giới thiệu 1.</summary>
    public double CommissionPresenter1 { get; set; }
    /// <summary>Hoa hồng người giới thiệu 2.</summary>
    public double CommissionPresenter2 { get; set; }
    /// <summary>Hoa hồng Telesale.</summary>
    public double CommissionTelesale { get; set; }
    /// <summary>Hoa hồng tư vấn.</summary>
    public double CommissionConsultants { get; set; }
    /// <summary>Hoa hồng triển khai.</summary>
    public double CommissionImplementer { get; set; }
    /// <summary>Thời gian tạo bản ghi UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo bản ghi.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian duyệt hoa hồng UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt hoa hồng.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Trạng thái hoa hồng (PENDING/APPROVE).</summary>
    public string CommissionStatus { get; set; } = "";
    /// <summary>Ghi chú hoa hồng.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region 3. OSInosController.cs — Gói, Tổ chức, Bản quyền, Giải pháp, Đơn hàng, Xác thực Inos (9 bảng)

/// <summary>Gói dịch vụ Inos OutSide — port 1:1 OS_Inos_Package.cs (14 cột nghiệp vụ).</summary>
public class OSInosPackage : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Tên gói dịch vụ.</summary>
    public string Name { get; set; } = "";
    /// <summary>Loại bản quyền (LicenseType).</summary>
    public string LicenseType { get; set; } = "SUBSCRIPTION";
    /// <summary>Chu kỳ gói (YEARLY/MONTHLY).</summary>
    public string Subscription { get; set; } = "YEARLY";
    /// <summary>Đơn giá gói dịch vụ.</summary>
    public double Price { get; set; }
    /// <summary>Đường dẫn ảnh gói.</summary>
    public string ImageUrl { get; set; } = "";
    /// <summary>Đường dẫn giới thiệu.</summary>
    public string IntroUrl { get; set; } = "";
    /// <summary>Mô tả ngắn.</summary>
    public string Description { get; set; } = "";
    /// <summary>Chi tiết gói.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cho phép áp dụng mã giảm giá (1/0).</summary>
    public string IsDiscountable { get; set; } = "1";
}

/// <summary>Tổ chức Inos OutSide — port 1:1 OS_Inos_Org.cs (16 cột nghiệp vụ).</summary>
public class OSInosOrg : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID tổ chức cha.</summary>
    public string ParentId { get; set; } = "0";
    /// <summary>Tên tổ chức.</summary>
    public string Name { get; set; } = "";
    /// <summary>Mã loại hình doanh nghiệp.</summary>
    public string BizType { get; set; } = "";
    /// <summary>Mã lĩnh vực kinh doanh.</summary>
    public string BizField { get; set; } = "";
    /// <summary>Mã quy mô doanh nghiệp.</summary>
    public string OrgSize { get; set; } = "";
    /// <summary>Tên người liên hệ.</summary>
    public string ContactName { get; set; } = "";
    /// <summary>Email liên hệ.</summary>
    public string Email { get; set; } = "";
    /// <summary>Số điện thoại liên hệ.</summary>
    public string PhoneNo { get; set; } = "";
    /// <summary>Mô tả tổ chức.</summary>
    public string Description { get; set; } = "";
    /// <summary>Cờ bật sử dụng (1/0).</summary>
    public string Enable { get; set; } = "1";
    /// <summary>Vai trò người dùng hiện tại.</summary>
    public string CurrentUserRole { get; set; } = "OWNER";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ đã tồn tại Network (1/0).</summary>
    public string FlagNetworkExist { get; set; } = "0";
}

/// <summary>Bản quyền gói của tổ chức Inos — port 1:1 OS_Inos_OrgLicense.cs (8 cột nghiệp vụ).</summary>
public class OSInosOrgLicense : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã gói dịch vụ.</summary>
    public string PackageId { get; set; } = "";
    /// <summary>Ngày bắt đầu hiệu lực.</summary>
    public string StartDate { get; set; } = "";
    /// <summary>Ngày hết hiệu lực.</summary>
    public string EndDate { get; set; } = "";
    /// <summary>Trạng thái bản quyền.</summary>
    public string LicStatus { get; set; } = "ACTIVE";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Giải pháp của tổ chức Inos OutSide — port 1:1 OS_Inos_OrgSolution.cs &amp; OS.Inos.1.cs (13 cột nghiệp vụ).</summary>
public class OSInosOrgSolution : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID bản quyền.</summary>
    public string LicId { get; set; } = "";
    /// <summary>ID gói dịch vụ.</summary>
    public string PackageId { get; set; } = "";
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Tên giải pháp.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên miền giải pháp.</summary>
    public string Domain { get; set; } = "";
    /// <summary>Đơn giá giải pháp.</summary>
    public double Price { get; set; }
    /// <summary>Đường dẫn ảnh.</summary>
    public string ImageUrl { get; set; } = "";
    /// <summary>Đường dẫn giới thiệu.</summary>
    public string IntroUrl { get; set; } = "";
    /// <summary>Mô tả ngắn.</summary>
    public string Description { get; set; } = "";
    /// <summary>Chi tiết giải pháp.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Module giải pháp của tổ chức Inos OutSide — port 1:1 OS_Inos_Modules.cs &amp; OS.Inos.1.cs (13 cột nghiệp vụ).</summary>
public class OSInosModule : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID bản quyền.</summary>
    public string LicId { get; set; } = "";
    /// <summary>ID gói dịch vụ.</summary>
    public string PackageId { get; set; } = "";
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã module.</summary>
    public string ModulesCode { get; set; } = "";
    /// <summary>Số lượng cấp phép của module.</summary>
    public double ModulesCount { get; set; }
    /// <summary>Tên module.</summary>
    public string Name { get; set; } = "";
    /// <summary>Đơn giá module.</summary>
    public double Price { get; set; }
    /// <summary>Đường dẫn ảnh.</summary>
    public string ImageUrl { get; set; } = "";
    /// <summary>Đường dẫn giới thiệu.</summary>
    public string IntroUrl { get; set; } = "";
    /// <summary>Mô tả ngắn.</summary>
    public string Description { get; set; } = "";
    /// <summary>Chi tiết module.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Người dùng Inos OutSide — port 1:1 OS_Inos_User.cs (10 cột nghiệp vụ, Password/VerificationCode ẩn JSON).</summary>
public class OSInosUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Họ và tên người dùng.</summary>
    public string Name { get; set; } = "";
    /// <summary>Email đăng nhập.</summary>
    public string Email { get; set; } = "";
    /// <summary>Ngôn ngữ giao diện.</summary>
    public string Language { get; set; } = "vi";
    /// <summary>Múi giờ.</summary>
    public int TimeZone { get; set; } = 7;
    /// <summary>Ảnh đại diện.</summary>
    public string Avatar { get; set; } = "";
    /// <summary>Mật khẩu người dùng (ẩn khỏi JSON trả về).</summary>
    [JsonIgnore] public string Password { get; set; } = "";
    /// <summary>Mã xác thực email (ẩn khỏi JSON trả về).</summary>
    [JsonIgnore] public string VerificationCode { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Mã giảm giá dịch vụ Inos — port 1:1 Inos_DiscountCode.cs (8 cột nghiệp vụ).</summary>
public class OSInosDiscountCode : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã giảm giá.</summary>
    public string Code { get; set; } = "";
    /// <summary>Số lượt sử dụng còn lại.</summary>
    public int RemainQty { get; set; }
    /// <summary>Loại giảm giá (PERCENT/AMOUNT).</summary>
    public string DiscountType { get; set; } = "PERCENT";
    /// <summary>Giá trị giảm giá.</summary>
    public double DiscountAmount { get; set; }
    /// <summary>Mô tả mã giảm giá.</summary>
    public string Description { get; set; } = "";
    /// <summary>Cờ kích hoạt sử dụng.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Ngày bắt đầu hiệu lực UTC.</summary>
    public string EffectDateFrom { get; set; } = "";
    /// <summary>Ngày hết hạn hiệu lực UTC.</summary>
    public string EffectDateTo { get; set; } = "";
}

/// <summary>Đơn hàng bản quyền Inos — port 1:1 Inos_LicOrder.cs (11 cột nghiệp vụ).</summary>
public class OSInosLicOrder : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID tổ chức Inos đặt hàng.</summary>
    public string InosOrgId { get; set; } = "";
    /// <summary>Mã giảm giá đã áp dụng.</summary>
    public string DiscountCode { get; set; } = "";
    /// <summary>Tổng chi phí đơn hàng.</summary>
    public double TotalCost { get; set; }
    /// <summary>Mã giao dịch thanh toán.</summary>
    public string PaymentCode { get; set; } = "";
    /// <summary>Mô tả trạng thái thanh toán.</summary>
    public string PaymentStatusDesc { get; set; } = "";
    /// <summary>Trạng thái đơn hàng (PENDING/PAID/APPROVED/CANCELLED).</summary>
    public string Status { get; set; } = "PENDING";
    /// <summary>Thời gian tạo đơn hàng.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian duyệt đơn hàng.</summary>
    public string ApproveDTime { get; set; } = "";
    /// <summary>ID người tạo đơn hàng.</summary>
    public string CreateUserId { get; set; } = "";
    /// <summary>Ghi chú đơn hàng.</summary>
    public string Remark { get; set; } = "";
}

/// <summary>Chi tiết đơn hàng bản quyền Inos — port 1:1 Inos_LicOrderDetail.cs (4 cột nghiệp vụ).</summary>
public class OSInosLicOrderDetail : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID đơn hàng Inos.</summary>
    public int OrderId { get; set; }
    /// <summary>ID bản quyền tổ chức.</summary>
    public string LicId { get; set; } = "";
    /// <summary>ID gói dịch vụ.</summary>
    public string PackageId { get; set; } = "";
    /// <summary>Loại đơn hàng (NEW/RENEW/UPGRADE).</summary>
    public string OrderType { get; set; } = "NEW";
}

/// <summary>Lịch sử mã xác thực email Inos — port 1:1 VerificationEmail.cs (6 cột nghiệp vụ).</summary>
public class OSVerificationEmail : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Địa chỉ email xác thực.</summary>
    public string email { get; set; } = "";
    /// <summary>Tiêu đề email.</summary>
    public string emailSubject { get; set; } = "";
    /// <summary>Mẫu nội dung email.</summary>
    public string emailTemplate { get; set; } = "";
    /// <summary>Mã xác thực email (ẩn khỏi JSON công khai).</summary>
    [JsonIgnore] public string code { get; set; } = "";
    /// <summary>Cờ đã xác thực thành công.</summary>
    public bool IsVerified { get; set; }
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
}

#endregion

#region 4. OSInvoiceInvoiceTempController — Hóa đơn tạm từ hệ thống ngoài (OS_Invoice_InvoiceTemp & Dtl)

/// <summary>Hóa đơn tạm tích hợp hệ thống ngoài — port 1:1 OS_Invoice_InvoiceTemp.cs (93 cột nghiệp vụ).</summary>
public class OSInvoiceInvoiceTemp : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số tra cứu hóa đơn.</summary>
    public string InvoiceCode { get; set; } = "";
    /// <summary>Mã số thuế đơn vị phát hành.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tham chiếu hệ thống ngoài.</summary>
    public string RefNo { get; set; } = "";
    /// <summary>Mẫu số hóa đơn.</summary>
    public string FormNo { get; set; } = "";
    /// <summary>Ký hiệu hóa đơn.</summary>
    public string Sign { get; set; } = "";
    /// <summary>Mã hóa đơn nguồn (khi điều chỉnh/thay thế).</summary>
    public string SourceInvoiceCode { get; set; } = "";
    /// <summary>Loại điều chỉnh hóa đơn.</summary>
    public string InvoiceAdjType { get; set; } = "";
    /// <summary>Mã phương thức thanh toán.</summary>
    public string PaymentMethodCode { get; set; } = "";
    /// <summary>Loại hóa đơn tích hợp ngoài (DMS, 3A...).</summary>
    public string InvoiceType2 { get; set; } = "";
    /// <summary>Ngày hóa đơn UTC.</summary>
    public string InvoiceDateUTC { get; set; } = "";
    /// <summary>Mã khách hàng NNT.</summary>
    public string CustomerNNTCode { get; set; } = "";
    /// <summary>Tên khách hàng NNT.</summary>
    public string CustomerNNTName { get; set; } = "";
    /// <summary>Địa chỉ khách hàng.</summary>
    public string CustomerNNTAddress { get; set; } = "";
    /// <summary>Số điện thoại khách hàng.</summary>
    public string CustomerNNTPhone { get; set; } = "";
    /// <summary>Tên ngân hàng khách hàng.</summary>
    public string CustomerNNTBankName { get; set; } = "";
    /// <summary>Email khách hàng.</summary>
    public string CustomerNNTEmail { get; set; } = "";
    /// <summary>Số tài khoản khách hàng.</summary>
    public string CustomerNNTAccNo { get; set; } = "";
    /// <summary>Tên người mua hàng.</summary>
    public string CustomerNNTBuyerName { get; set; } = "";
    /// <summary>Mã số thuế khách hàng.</summary>
    public string CustomerMST { get; set; } = "";
    /// <summary>Mã mẫu hóa đơn.</summary>
    public string TInvoiceCode { get; set; } = "";
    /// <summary>Số hóa đơn.</summary>
    public string InvoiceNo { get; set; } = "";
    /// <summary>Email nhận hóa đơn.</summary>
    public string EmailSend { get; set; } = "";
    /// <summary>Nội dung XML/file hóa đơn.</summary>
    public string InvoiceFileSpec { get; set; } = "";
    /// <summary>Đường dẫn file hóa đơn.</summary>
    public string InvoiceFilePath { get; set; } = "";
    /// <summary>Đường dẫn file PDF hóa đơn.</summary>
    public string InvoicePDFFilePath { get; set; } = "";
    /// <summary>Tổng tiền hàng trước thuế.</summary>
    public double TotalValInvoice { get; set; }
    /// <summary>Tổng tiền thuế GTGT.</summary>
    public double TotalValVAT { get; set; }
    /// <summary>Tổng tiền thanh toán.</summary>
    public double TotalValPmt { get; set; }
    /// <summary>Ngày tạo hóa đơn UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo hóa đơn.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Ngày cấp số hóa đơn UTC.</summary>
    public string InvoiceNoDTimeUTC { get; set; } = "";
    /// <summary>Người cấp số hóa đơn.</summary>
    public string InvoiceNoBy { get; set; } = "";
    /// <summary>Thời gian ký hóa đơn UTC.</summary>
    public string SignDTimeUTC { get; set; } = "";
    /// <summary>Người ký hóa đơn.</summary>
    public string SignBy { get; set; } = "";
    /// <summary>Thời gian duyệt hóa đơn UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt hóa đơn.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian hủy hóa đơn UTC.</summary>
    public string CancelDTimeUTC { get; set; } = "";
    /// <summary>Người hủy hóa đơn.</summary>
    public string CancelBy { get; set; } = "";
    /// <summary>Thời gian gửi email UTC.</summary>
    public string SendEmailDTimeUTC { get; set; } = "";
    /// <summary>Người gửi email.</summary>
    public string SendEmailBy { get; set; } = "";
    /// <summary>Thời gian phát hành UTC.</summary>
    public string IssuedDTimeUTC { get; set; } = "";
    /// <summary>Người phát hành.</summary>
    public string IssuedBy { get; set; } = "";
    /// <summary>Đường dẫn file xóa đính kèm.</summary>
    public string AttachedDelFilePath { get; set; } = "";
    /// <summary>Lý do xóa bỏ hóa đơn.</summary>
    public string DeleteReason { get; set; } = "";
    /// <summary>Thời gian xóa hóa đơn UTC.</summary>
    public string DeleteDTimeUTC { get; set; } = "";
    /// <summary>Người xóa hóa đơn.</summary>
    public string DeleteBy { get; set; } = "";
    /// <summary>Thời gian in chuyển đổi UTC.</summary>
    public string ChangeDTimeUTC { get; set; } = "";
    /// <summary>Người in chuyển đổi.</summary>
    public string ChangeBy { get; set; } = "";
    /// <summary>Mã xác thực cơ quan thuế.</summary>
    public string InvoiceVerifyCQTCode { get; set; } = "";
    /// <summary>Mã tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "";
    /// <summary>Tỷ giá ngoại tệ.</summary>
    public double CurrencyRate { get; set; } = 1;
    /// <summary>Doanh thu không chịu thuế.</summary>
    public double ValGoodsNotTaxable { get; set; }
    /// <summary>Doanh thu không kê khai tính thuế.</summary>
    public double ValGoodsNotChargeTax { get; set; }
    /// <summary>Doanh thu thuế suất 5%.</summary>
    public double ValGoodsVAT5 { get; set; }
    /// <summary>Tiền thuế 5%.</summary>
    public double ValVAT5 { get; set; }
    /// <summary>Doanh thu thuế suất 10%.</summary>
    public double ValGoodsVAT10 { get; set; }
    /// <summary>Tiền thuế 10%.</summary>
    public double ValVAT10 { get; set; }
    /// <summary>Tên người nộp thuế.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Địa chỉ người nộp thuế.</summary>
    public string NNTFullAdress { get; set; } = "";
    /// <summary>Điện thoại NNT.</summary>
    public string NNTPhone { get; set; } = "";
    /// <summary>Fax NNT.</summary>
    public string NNTFax { get; set; } = "";
    /// <summary>Email NNT.</summary>
    public string NNTEmail { get; set; } = "";
    /// <summary>Website NNT.</summary>
    public string NNTWebsite { get; set; } = "";
    /// <summary>Số tài khoản ngân hàng NNT.</summary>
    public string NNTAccNo { get; set; } = "";
    /// <summary>Tên ngân hàng NNT.</summary>
    public string NNTBankName { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Diễn giải chung.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trường tùy biến 1.</summary>
    public string InvoiceCF1 { get; set; } = "";
    /// <summary>Trường tùy biến 2.</summary>
    public string InvoiceCF2 { get; set; } = "";
    /// <summary>Trường tùy biến 3.</summary>
    public string InvoiceCF3 { get; set; } = "";
    /// <summary>Trường tùy biến 4.</summary>
    public string InvoiceCF4 { get; set; } = "";
    /// <summary>Trường tùy biến 5.</summary>
    public string InvoiceCF5 { get; set; } = "";
    /// <summary>Trường tùy biến 6.</summary>
    public string InvoiceCF6 { get; set; } = "";
    /// <summary>Trường tùy biến 7.</summary>
    public string InvoiceCF7 { get; set; } = "";
    /// <summary>Trường tùy biến 8.</summary>
    public string InvoiceCF8 { get; set; } = "";
    /// <summary>Trường tùy biến 9.</summary>
    public string InvoiceCF9 { get; set; } = "";
    /// <summary>Trường tùy biến 10.</summary>
    public string InvoiceCF10 { get; set; } = "";
    /// <summary>Trạng thái hóa đơn (PENDING/ISSUED/DELETED).</summary>
    public string InvoiceStatus { get; set; } = "";
    /// <summary>Cờ in chuyển đổi.</summary>
    public string FlagChange { get; set; } = "";
    /// <summary>Cờ đẩy sang hệ thống ngoài.</summary>
    public string FlagPushOutSite { get; set; } = "";
    /// <summary>Cờ xóa trên hệ thống ngoài (3A).</summary>
    public string FlagDeleteOutSite { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Số tham chiếu DMS.</summary>
    public string OS_DMS_RefNo { get; set; } = "";
    /// <summary>ID tham chiếu DMS.</summary>
    public string OS_DMS_RefID { get; set; } = "";
    /// <summary>Trạng thái ký số (PENDING/SIGNED).</summary>
    public string SignStatus { get; set; } = "";
    /// <summary>Mã phương thức thanh toán tham chiếu.</summary>
    public string mpm_PaymentMethodCode { get; set; } = "";
    /// <summary>Tên phương thức thanh toán tham chiếu.</summary>
    public string mpm_PaymentMethodName { get; set; } = "";
    /// <summary>Tên người liên hệ NNT.</summary>
    public string NNTContactName { get; set; } = "";
    /// <summary>Mã tỉnh theo NNT.</summary>
    public string NNTProvinceCode { get; set; } = "";
    /// <summary>Tên tỉnh theo NNT.</summary>
    public string NNTProvinceName { get; set; } = "";
}

/// <summary>Chi tiết hóa đơn tạm tích hợp hệ thống ngoài — port 1:1 OS_Invoice_InvoiceTempDtl.cs (27 cột nghiệp vụ).</summary>
public class OSInvoiceInvoiceTempDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số tra cứu hóa đơn.</summary>
    public string InvoiceCode { get; set; } = "";
    /// <summary>Số thứ tự dòng hàng hóa.</summary>
    public int Idx { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã hàng hóa/dịch vụ.</summary>
    public string SpecCode { get; set; } = "";
    /// <summary>Tên hàng hóa/dịch vụ.</summary>
    public string SpecName { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductID { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Mã thuế suất.</summary>
    public string VATRateCode { get; set; } = "VAT10";
    /// <summary>Tỷ lệ thuế suất (%).</summary>
    public double VATRate { get; set; } = 10;
    /// <summary>Mã đơn vị tính.</summary>
    public string UnitCode { get; set; } = "";
    /// <summary>Tên đơn vị tính.</summary>
    public string UnitName { get; set; } = "";
    /// <summary>Đơn giá.</summary>
    public double UnitPrice { get; set; }
    /// <summary>Số lượng.</summary>
    public double Qty { get; set; }
    /// <summary>Thành tiền trước thuế.</summary>
    public double ValInvoice { get; set; }
    /// <summary>Tiền thuế.</summary>
    public double ValTax { get; set; }
    /// <summary>Mã kho.</summary>
    public string InventoryCode { get; set; } = "";
    /// <summary>Tỷ lệ chiết khấu (%).</summary>
    public double DiscountRate { get; set; }
    /// <summary>Tiền chiết khấu.</summary>
    public double ValDiscount { get; set; }
    /// <summary>Trạng thái dòng chi tiết.</summary>
    public string InvoiceDtlStatus { get; set; } = "ACTIVE";
    /// <summary>Ghi chú dòng hàng hóa.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trường tùy biến chi tiết 1.</summary>
    public string InvoiceDCF1 { get; set; } = "";
    /// <summary>Trường tùy biến chi tiết 2.</summary>
    public string InvoiceDCF2 { get; set; } = "";
    /// <summary>Trường tùy biến chi tiết 3.</summary>
    public string InvoiceDCF3 { get; set; } = "";
    /// <summary>Trường tùy biến chi tiết 4.</summary>
    public string InvoiceDCF4 { get; set; } = "";
    /// <summary>Trường tùy biến chi tiết 5.</summary>
    public string InvoiceDCF5 { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion
