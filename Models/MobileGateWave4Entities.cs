using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 4 ENTITIES: Qinvoice, Approvals, SysUser, SysModules, RptSvSysUser, Seq
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 7: QinvoiceController.cs — Hóa đơn đầu vào, Loại hóa đơn, Bản quyền, Tài khoản MasterServer

/// <summary>Hóa đơn điện tử đầu vào — port 1:1 Qinvoice/Invoice_InvoiceInput.cs (đủ cột canonical).</summary>
public class InvoiceInvoiceInput : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tra cứu hóa đơn đầu vào.</summary>
    public string InvoiceCode { get; set; } = "";
    /// <summary>Mã số thuế đơn vị mua/nhận.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số tham chiếu.</summary>
    public string RefNo { get; set; } = "";
    /// <summary>Mẫu số hóa đơn.</summary>
    public string FormNo { get; set; } = "";
    /// <summary>Ký hiệu hóa đơn.</summary>
    public string Sign { get; set; } = "";
    /// <summary>Nguồn hóa đơn.</summary>
    public string SourceInvoiceCode { get; set; } = "";
    /// <summary>Loại điều chỉnh.</summary>
    public string InvoiceAdjType { get; set; } = "";
    /// <summary>Mã phương thức thanh toán.</summary>
    public string PaymentMethodCode { get; set; } = "TM/CK";
    /// <summary>Loại hóa đơn bổ sung (DMS...).</summary>
    public string InvoiceType2 { get; set; } = "";
    /// <summary>Ngày hóa đơn UTC.</summary>
    public string InvoiceDateUTC { get; set; } = "";
    /// <summary>Mã khách hàng NNT.</summary>
    public string CustomerNNTCode { get; set; } = "";
    /// <summary>Tên khách hàng/nhà cung cấp.</summary>
    public string CustomerNNTName { get; set; } = "";
    /// <summary>Địa chỉ khách hàng.</summary>
    public string CustomerNNTAddress { get; set; } = "";
    /// <summary>Số điện thoại khách hàng.</summary>
    public string CustomerNNTPhone { get; set; } = "";
    /// <summary>Tên ngân hàng khách hàng.</summary>
    public string CustomerNNTBankName { get; set; } = "";
    /// <summary>Email khách hàng.</summary>
    public string CustomerNNTEmail { get; set; } = "";
    /// <summary>Số tài khoản ngân hàng khách hàng.</summary>
    public string CustomerNNTAccNo { get; set; } = "";
    /// <summary>Tên người mua.</summary>
    public string CustomerNNTBuyerName { get; set; } = "";
    /// <summary>Mã số thuế bên bán/khách hàng.</summary>
    public string CustomerMST { get; set; } = "";
    /// <summary>Mã mẫu hóa đơn.</summary>
    public string TInvoiceCode { get; set; } = "";
    /// <summary>Số hóa đơn.</summary>
    public string InvoiceNo { get; set; } = "";
    /// <summary>Email gửi hóa đơn.</summary>
    public string EmailSend { get; set; } = "";
    /// <summary>Nội dung XML/Spec hóa đơn.</summary>
    public string InvoiceFileSpec { get; set; } = "";
    /// <summary>Đường dẫn tệp hóa đơn.</summary>
    public string InvoiceFilePath { get; set; } = "";
    /// <summary>Đường dẫn tệp PDF hóa đơn.</summary>
    public string InvoicePDFFilePath { get; set; } = "";
    /// <summary>Tổng tiền hàng trước thuế.</summary>
    public double TotalValInvoice { get; set; }
    /// <summary>Tổng tiền thuế GTGT.</summary>
    public double TotalValVAT { get; set; }
    /// <summary>Tổng tiền thanh toán.</summary>
    public double TotalValPmt { get; set; }
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cấp số hóa đơn UTC.</summary>
    public string InvoiceNoDTimeUTC { get; set; } = "";
    /// <summary>Người cấp số hóa đơn.</summary>
    public string InvoiceNoBy { get; set; } = "";
    /// <summary>Thời gian ký hóa đơn UTC.</summary>
    public string SignDTimeUTC { get; set; } = "";
    /// <summary>Người ký hóa đơn.</summary>
    public string SignBy { get; set; } = "";
    /// <summary>Thời gian duyệt UTC.</summary>
    public string ApprDTimeUTC { get; set; } = "";
    /// <summary>Người duyệt.</summary>
    public string ApprBy { get; set; } = "";
    /// <summary>Thời gian hủy UTC.</summary>
    public string CancelDTimeUTC { get; set; } = "";
    /// <summary>Người hủy.</summary>
    public string CancelBy { get; set; } = "";
    /// <summary>Thời gian gửi email UTC.</summary>
    public string SendEmailDTimeUTC { get; set; } = "";
    /// <summary>Người gửi email.</summary>
    public string SendEmailBy { get; set; } = "";
    /// <summary>Thời gian phát hành/chấp thuận UTC.</summary>
    public string IssuedDTimeUTC { get; set; } = "";
    /// <summary>Người phát hành/chấp thuận.</summary>
    public string IssuedBy { get; set; } = "";
    /// <summary>Đường dẫn file đính kèm xóa.</summary>
    public string AttachedDelFilePath { get; set; } = "";
    /// <summary>Lý do xóa.</summary>
    public string DeleteReason { get; set; } = "";
    /// <summary>Thời gian xóa UTC.</summary>
    public string DeleteDTimeUTC { get; set; } = "";
    /// <summary>Người xóa.</summary>
    public string DeleteBy { get; set; } = "";
    /// <summary>Thời gian in chuyển đổi UTC.</summary>
    public string ChangeDTimeUTC { get; set; } = "";
    /// <summary>Người in chuyển đổi.</summary>
    public string ChangeBy { get; set; } = "";
    /// <summary>Mã xác thực CQT.</summary>
    public string InvoiceVerifyCQTCode { get; set; } = "";
    /// <summary>Mã loại tiền.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá ngoại tệ.</summary>
    public double CurrencyRate { get; set; } = 1;
    /// <summary>Giá trị hàng hóa không chịu thuế.</summary>
    public double ValGoodsNotTaxable { get; set; }
    /// <summary>Giá trị hàng hóa không kê khai nộp thuế.</summary>
    public double ValGoodsNotChargeTax { get; set; }
    /// <summary>Giá trị hàng hóa chịu thuế 5%.</summary>
    public double ValGoodsVAT5 { get; set; }
    /// <summary>Tiền thuế 5%.</summary>
    public double ValVAT5 { get; set; }
    /// <summary>Giá trị hàng hóa chịu thuế 10%.</summary>
    public double ValGoodsVAT10 { get; set; }
    /// <summary>Tiền thuế 10%.</summary>
    public double ValVAT10 { get; set; }
    /// <summary>Tên đầy đủ NNT.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Địa chỉ đầy đủ NNT.</summary>
    public string NNTFullAdress { get; set; } = "";
    /// <summary>Số điện thoại NNT.</summary>
    public string NNTPhone { get; set; } = "";
    /// <summary>Số Fax NNT.</summary>
    public string NNTFax { get; set; } = "";
    /// <summary>Email NNT.</summary>
    public string NNTEmail { get; set; } = "";
    /// <summary>Website NNT.</summary>
    public string NNTWebsite { get; set; } = "";
    /// <summary>Số tài khoản NNT.</summary>
    public string NNTAccNo { get; set; } = "";
    /// <summary>Tên ngân hàng NNT.</summary>
    public string NNTBankName { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    public string InvoiceCF1 { get; set; } = "";
    public string InvoiceCF2 { get; set; } = "";
    public string InvoiceCF3 { get; set; } = "";
    public string InvoiceCF4 { get; set; } = "";
    public string InvoiceCF5 { get; set; } = "";
    public string InvoiceCF6 { get; set; } = "";
    public string InvoiceCF7 { get; set; } = "";
    public string InvoiceCF8 { get; set; } = "";
    public string InvoiceCF9 { get; set; } = "";
    public string InvoiceCF10 { get; set; } = "";
    /// <summary>Trạng thái hóa đơn đầu vào.</summary>
    public string InvoiceStatus { get; set; } = "PENDING";
    /// <summary>Cờ thay đổi.</summary>
    public string FlagChange { get; set; } = "0";
    /// <summary>Cờ đẩy sang hệ thống ngoài.</summary>
    public string FlagPushOutSite { get; set; } = "0";
    /// <summary>Cờ đẩy xóa sang hệ thống ngoài.</summary>
    public string FlagDeleteOutSite { get; set; } = "0";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã phương thức thanh toán tham chiếu.</summary>
    public string mpm_PaymentMethodCode { get; set; } = "";
    /// <summary>Tên phương thức thanh toán tham chiếu.</summary>
    public string mpm_PaymentMethodName { get; set; } = "";
}

/// <summary>Chi tiết hóa đơn đầu vào — port 1:1 Qinvoice/Invoice_InvoiceInputDtl.cs (27 cột).</summary>
public class InvoiceInvoiceInputDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tra cứu hóa đơn.</summary>
    public string InvoiceCode { get; set; } = "";
    /// <summary>Số thứ tự dòng.</summary>
    public int Idx { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã hàng hóa quy chuẩn.</summary>
    public string SpecCode { get; set; } = "";
    /// <summary>Tên hàng hóa quy chuẩn.</summary>
    public string SpecName { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductID { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Mã thuế suất.</summary>
    public string VATRateCode { get; set; } = "VAT10";
    /// <summary>Tỷ lệ thuế GTGT.</summary>
    public double VATRate { get; set; } = 10;
    /// <summary>Mã đơn vị tính.</summary>
    public string UnitCode { get; set; } = "CAI";
    /// <summary>Tên đơn vị tính.</summary>
    public string UnitName { get; set; } = "Cái";
    /// <summary>Đơn giá.</summary>
    public double UnitPrice { get; set; }
    /// <summary>Số lượng.</summary>
    public double Qty { get; set; }
    /// <summary>Thành tiền trước thuế.</summary>
    public double ValInvoice { get; set; }
    /// <summary>Tiền thuế GTGT.</summary>
    public double ValTax { get; set; }
    /// <summary>Mã kho.</summary>
    public string InventoryCode { get; set; } = "";
    /// <summary>Tỷ lệ chiết khấu.</summary>
    public double DiscountRate { get; set; }
    /// <summary>Tiền chiết khấu.</summary>
    public double ValDiscount { get; set; }
    /// <summary>Trạng thái dòng chi tiết.</summary>
    public string InvoiceDtlStatus { get; set; } = "ACTIVE";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    public string InvoiceDCF1 { get; set; } = "";
    public string InvoiceDCF2 { get; set; } = "";
    public string InvoiceDCF3 { get; set; } = "";
    public string InvoiceDCF4 { get; set; } = "";
    public string InvoiceDCF5 { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục loại hóa đơn — port 1:1 Qinvoice/Mst_InvoiceType.cs (8 cột).</summary>
public class MstInvoiceType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại hóa đơn (GTGT, BH, XK...).</summary>
    public string InvoiceType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại hóa đơn.</summary>
    public string InvoiceTypeName { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Loại thông tư (TT78, TT32...).</summary>
    public string TTType { get; set; } = "";
}

/// <summary>Bản quyền số lượng hóa đơn — port 1:1 Qinvoice/Invoice_license.cs (10 cột).</summary>
public class InvoiceLicense : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã số thuế.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tổng số hóa đơn đã mua.</summary>
    public double TotalQty { get; set; }
    /// <summary>Tổng số hóa đơn đã phát hành.</summary>
    public double TotalQtyIssued { get; set; }
    /// <summary>Tổng số hóa đơn đã sử dụng.</summary>
    public double TotalQtyUsed { get; set; }
    /// <summary>Tổng số hóa đơn đã hủy.</summary>
    public double TotalQtyCancel { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Số lượng còn lại.</summary>
    public double Qty { get; set; }
}

/// <summary>Tài khoản MasterServer — port 1:1 MstSv_Sys_User.cs (9 cột).</summary>
public class MstSvSysUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tài khoản MasterServer.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Tên hiển thị.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Mật khẩu.</summary>
    public string UserPassword { get; set; } = "";
    /// <summary>Email tài khoản.</summary>
    public string UserEmail { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Thời gian hiệu lực UTC.</summary>
    public string EffDTimeUTC { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 8: ApprovalsController.cs — Quy trình Phê duyệt, Mẫu trình ký & Danh mục duyệt

/// <summary>Danh mục nhóm mẫu trình ký — port 1:1 Approvals/Mst_CategoryTemplateType.cs (7 cột).</summary>
public class MstCategoryTemplateType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã nhóm mẫu.</summary>
    public string CatTplType { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên nhóm mẫu.</summary>
    public string CatTplTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Mẫu hồ sơ trình ký — port 1:1 Approvals/Mst_Template.cs (18 cột).</summary>
public class MstTemplate : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống mẫu trình ký.</summary>
    public string TplCodeSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    /// <summary>Loại nhóm mẫu.</summary>
    public string CatTplType { get; set; } = "";
    /// <summary>Thời gian sử dụng gần nhất.</summary>
    public string UsedDTime { get; set; } = "";
    /// <summary>Mã mẫu hiển thị.</summary>
    public string TplCode { get; set; } = "";
    /// <summary>Tên mẫu trình ký.</summary>
    public string TplName { get; set; } = "";
    /// <summary>Mô tả mẫu.</summary>
    public string TplDesc { get; set; } = "";
    /// <summary>Ảnh đại diện mẫu.</summary>
    public string TplAvatar { get; set; } = "";
    /// <summary>Cờ bắt buộc ký số.</summary>
    public string FlagESign { get; set; } = "0";
    /// <summary>Cờ đính kèm tệp.</summary>
    public string FlagAttachFile { get; set; } = "1";
    /// <summary>Cờ ký theo thứ tự bước.</summary>
    public string FlagSignFlowIdx { get; set; } = "1";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string FileType { get; set; } = "";
    public string FileSpec { get; set; } = "";
}

/// <summary>Trường động của mẫu trình ký — port 1:1 Approvals/Tpl_DynamicField.cs (12 cột).</summary>
public class TplDynamicField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string DynamicFieldCodeSys { get; set; } = "";
    public string DynamicFieldCode { get; set; } = "";
    public string DynamicFieldName { get; set; } = "";
    public string DataType { get; set; } = "TEXT";
    public string RefNoList { get; set; } = "";
    public string ControlType { get; set; } = "TEXTBOX";
    public string FlagNotNull { get; set; } = "0";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Luồng duyệt mẫu — port 1:1 Approvals/Tpl_SignFlow.cs (10 cột).</summary>
public class TplSignFlow : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string OrgID { get; set; } = "";
    public string ApprovalType { get; set; } = "";
    public string ApproveType { get; set; } = "";
    public string WorkFlowDesc { get; set; } = "";
    public string mat_ApprovalTypeName { get; set; } = "";
    public string ValidDate { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Người duyệt mặc định trên luồng mẫu — port 1:1 Approvals/Tpl_SignFlowUser.cs (5 cột).</summary>
public class TplSignFlowUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string UserCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục kiểu dữ liệu trường động — port 1:1 Approvals/Mst_DataType.cs (6 cột).</summary>
public class MstDataType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string DataType { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string DataTypeDesc { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    [NotMapped] public string LogLUDTime { get => LogLUDTimeUTC; set => LogLUDTimeUTC = value; }
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục loại hình phê duyệt — port 1:1 Approvals/Mst_ApprovalType.cs (7 cột).</summary>
public class MstApprovalType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprovalType { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ApprovalTypeName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiếu yêu cầu phê duyệt — port 1:1 Approvals/Apprv_Approval.cs (33 cột).</summary>
public class ApprvApproval : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống hồ sơ phê duyệt.</summary>
    public string ApprvCodeSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    /// <summary>Mã hồ sơ hiển thị.</summary>
    public string ApprvCode { get; set; } = "";
    /// <summary>Mã mẫu trình ký.</summary>
    public string TplCodeSys { get; set; } = "";
    /// <summary>Tên hồ sơ phê duyệt.</summary>
    public string ApprvName { get; set; } = "";
    /// <summary>Mô tả hồ sơ.</summary>
    public string ApprvDesc { get; set; } = "";
    public string ApprvFileVersion { get; set; } = "1";
    public string ApprvFilePath { get; set; } = "";
    public string ApprvFileName { get; set; } = "";
    public string ApprvFileType { get; set; } = "";
    public string ApprvFileSpec { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string RejectDTimeUTC { get; set; } = "";
    public string RejectBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    /// <summary>Trạng thái hồ sơ (PENDING, APPROVE, REJECT, CANCEL).</summary>
    public string ApprvStatus { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string FlagIsUpdateFilePath { get; set; } = "0";
    public int Idx { get; set; }
    public string mtpl_TplName { get; set; } = "";
    public string mtpl_TplAvatar { get; set; } = "";
    public string mtpl_FlagESign { get; set; } = "0";
    public string mtpl_FlagAttachFile { get; set; } = "1";
    public string mtpl_FlagSignFlowIdx { get; set; } = "1";
    public string mtpl_CatTplType { get; set; } = "";
    public string mtpl_TplDesc { get; set; } = "";
}

/// <summary>Giá trị trường động hồ sơ phê duyệt — port 1:1 Approvals/Apprv_ApprovalDynamicField.cs (14 cột).</summary>
public class ApprvApprovalDynamicField : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprvCodeSys { get; set; } = "";
    public string TplCodeSys { get; set; } = "";
    public string DynamicFieldCodeSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string DynamicFieldValue { get; set; } = "";
    public string ApprvStatusDF { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string tdf_DynamicFieldCode { get; set; } = "";
    public string tdf_DynamicFieldName { get; set; } = "";
    public string tdf_DataType { get; set; } = "";
    public string tdf_RefNoList { get; set; } = "";
    public string tdf_ControlType { get; set; } = "";
}

/// <summary>Bước luồng duyệt của hồ sơ — port 1:1 Approvals/Apprv_ApprovalWorkFlow.cs (11 cột).</summary>
public class ApprvApprovalWorkFlow : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprvCodeSys { get; set; } = "";
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ApprovalType { get; set; } = "";
    public string ApprvStatusWF { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string twf_ApproveType { get; set; } = "";
    public string twf_WorkFlowDesc { get; set; } = "";
}

/// <summary>Người thực hiện duyệt trong từng bước — port 1:1 Approvals/Apprv_ApprovalWorkFlowUser.cs (22 cột).</summary>
public class ApprvApprovalWorkFlowUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprvCodeSys { get; set; } = "";
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string UserCodeInit { get; set; } = "";
    public string UserCodeActual { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string RejectDTimeUTC { get; set; } = "";
    public string RejectBy { get; set; } = "";
    public string ApprvStatusWFUser { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ApprvFileVersion { get; set; } = "";
    public string ApprvFilePath { get; set; } = "";
    public string ApprvFileName { get; set; } = "";
    public string ApprvFileType { get; set; } = "";
    public string ApprvFileSpec { get; set; } = "";
    public string twf_ApprovalType { get; set; } = "";
    public string twf_ApproveType { get; set; } = "";
}

/// <summary>Tệp đính kèm hồ sơ phê duyệt — port 1:1 Approvals/Apprv_ApprovalAttachFile.cs (13 cột).</summary>
public class ApprvApprovalAttachFile : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprvCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string FileType { get; set; } = "";
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string FileSpec { get; set; } = "";
    public string ApprvStatusAT { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string FlagIsUpdateFilePath { get; set; } = "0";
}

/// <summary>Tệp đính kèm của người duyệt — port 1:1 Approvals/Apprv_ApprovalWorkFlowUserFileAttach.cs (10 cột).</summary>
public class ApprvApprovalWorkFlowUserFileAttach : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ApprvCodeSys { get; set; } = "";
    public string TplCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string UserCodeInit { get; set; } = "";
    public string UserCodeActual { get; set; } = "";
    public string FileType { get; set; } = "";
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string FileSpec { get; set; } = "";
    public string FlagIsUpdateFilePath { get; set; } = "0";
}

#endregion

#region CỤM 9-11: SysUserController, SysModulesController, RptSvSysUserController — Quản trị Hệ thống & ReportServer

/// <summary>Thành viên trong nhóm người dùng — port 1:1 Sys_UserInGroup.cs (7 cột).</summary>
public class SysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string MST { get; set; } = "";
    public string su_UserCode { get; set; } = "";
    public string su_UserName { get; set; } = "";
}

/// <summary>Đối tượng phân quyền hệ thống — port 1:1 Sys_Object.cs (8 cột).</summary>
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ObjectCode { get; set; } = "";
    public string ObjectName { get; set; } = "";
    public string ServiceCode { get; set; } = "";
    public string ObjectType { get; set; } = "";
    public string FlagExecModal { get; set; } = "0";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Ánh xạ đối tượng trong module — port 1:1 Sys_ObjectInModules.cs (4 cột).</summary>
public class SysObjectInModules : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ModuleCode { get; set; } = "";
    public string ObjectCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Giải pháp hệ thống — port 1:1 Sys_Solution.cs (5 cột).</summary>
public class SysSolution : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string SolutionCode { get; set; } = "";
    public string SolutionName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Module chức năng hệ thống — port 1:1 Sys_Modules.cs (12 cột).</summary>
public class SysModules : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã module.</summary>
    public string ModuleCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã giải pháp.</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Tên module.</summary>
    public string ModuleName { get; set; } = "";
    /// <summary>Mô tả module.</summary>
    public string Description { get; set; } = "";
    /// <summary>Số lượng hóa đơn cấp theo module.</summary>
    public double QtyInvoice { get; set; }
    /// <summary>Dung lượng lưu trữ (MB/GB).</summary>
    public double ValCapacity { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Cờ phân biệt module ReportServer hay Core.</summary>
    public string FlagRptSv { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ss_SolutionCode { get; set; } = "";
    public string ss_SolutionName { get; set; } = "";
}

/// <summary>Tài khoản người dùng ReportServer — port 1:1 RptSv_Sys_User.cs (14 cột).</summary>
public class RptSvSysUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string DLCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string UserPassword { get; set; } = "";
    public string PhoneNo { get; set; } = "";
    public string UserID { get; set; } = "";
    public string md_DLBUCode { get; set; } = "";
    public string md_DLBUPattern { get; set; } = "";
    public string FlagSysAdmin { get; set; } = "0";
    public string FlagRanking { get; set; } = "0";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Thành viên nhóm ReportServer — port 1:1 RptSv_Sys_UserInGroup.cs (6 cột).</summary>
public class RptSvSysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string su_UserCode { get; set; } = "";
    public string su_UserName { get; set; } = "";
}

/// <summary>Nhóm quyền ReportServer — port 1:1 RptSv_Sys_Group.cs (5 cột).</summary>
public class RptSvSysGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string GroupName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Quyền truy cập ReportServer — port 1:1 RptSv_Sys_Access.cs (10 cột).</summary>
public class RptSvSysAccess : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string ObjectCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string so_ObjectCode { get; set; } = "";
    public string so_ObjectName { get; set; } = "";
    public string so_ServiceCode { get; set; } = "";
    public string so_ObjectType { get; set; } = "";
    public string so_FlagExecModal { get; set; } = "0";
    public string so_FlagActive { get; set; } = "1";
}

#endregion
