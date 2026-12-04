using System.Text.Json.Serialization;
namespace MiniGate.Models;

// ============================================================================
// Port 1:1 Entities cho InventoryController.cs & InBrandController.cs
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

/// <summary>Mạng/Tenant MobileGate — port 1:1 bảng MstSv_Mst_Network.</summary>
public class MstSvNetwork : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string NetworkID { get; set; } = "";
    public string NetworkName { get; set; } = "";
    public string GroupNetworkID { get; set; } = "";
    public string CoreAddr { get; set; } = "";
    public string PingAddr { get; set; } = "";
    public string XSysAddr { get; set; } = "";
    public string DBUrlAddr { get; set; } = "";
    public string WSUrlAddr { get; set; } = "";
    public string WSUrlAddrNew { get; set; } = "";
    public string DefaultVersion { get; set; } = "1.0.0";
    public string MinVersion { get; set; } = "1.0.0";
    public string FlagActive { get; set; } = "1";
    public string MST { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Bộ đếm sinh mã chứng từ tự động (WA_InventoryInNo_GetSeq, WA_InventoryOutNo_GetSeq, WA_InvF_MoveOrd_GetSeq, WA_Seq_Common_Get).</summary>
public class SeqCounter : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string SequenceType { get; set; } = "";
    public string Prefix { get; set; } = "";
    public long CurrentVal { get; set; }
    public string LogLUDTimeUTC { get; set; } = "";
}

/// <summary>Danh mục kho — port 1:1 Mst_Inventory.cs (17 cột).</summary>
public class MstInventory : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string InvCode { get; set; } = "";
    public string InvCodeParent { get; set; } = "";
    public string InvBUCode { get; set; } = "";
    public string InvBUPattern { get; set; } = "";
    public string InvLevel { get; set; } = "1";
    public string InvLevelType { get; set; } = "";
    public string InvType { get; set; } = "";
    public string InvName { get; set; } = "";
    public string InvAddress { get; set; } = "";
    public string InvContactName { get; set; } = "";
    public string InvContactPhone { get; set; } = "";
    public string InvContactEmail { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string FlagIn_Out { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Loại xuất kho — port 1:1 Mst_InvOutType.cs (8 cột).</summary>
public class MstInvOutType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string InvOutType { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string InvOutTypeName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string FlagStatistic { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Nhóm hàng hóa — port 1:1 Mst_ProductGroup.cs (11 cột).</summary>
public class MstProductGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string ProductGrpCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductGrpCodeParent { get; set; } = "";
    public string ProductGrpBUCode { get; set; } = "";
    public string ProductGrpBUPattern { get; set; } = "";
    public string ProductGrpName { get; set; } = "";
    public string ProductGrpLevel { get; set; } = "1";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục hàng hóa — port 1:1 Mst_Product.cs (48 cột nghiệp vụ).</summary>
public class MstProduct : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductLevelSys { get; set; } = "ROOTPRD";
    public string ProductCodeUser { get; set; } = "";
    public string BrandCode { get; set; } = "";
    public string ProductType { get; set; } = "PRODUCT";
    public string ProductGrpCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string ProductNameEN { get; set; } = "";
    public string ProductBarCode { get; set; } = "";
    public string ProductCodeNetwork { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductImagePathList { get; set; } = "";
    public string ProductFilePathList { get; set; } = "";
    public string FlagSerial { get; set; } = "0";
    public string FlagLot { get; set; } = "0";
    public double ValConvert { get; set; } = 1;
    public string UnitCode { get; set; } = "CAI";
    public string FlagSell { get; set; } = "1";
    public string FlagBuy { get; set; } = "1";
    public double UPBuy { get; set; }
    public double UPSell { get; set; }
    public double QtyMaxSt { get; set; }
    public double QtyMinSt { get; set; }
    public double QtyEffSt { get; set; }
    public string ListOfPrdDynamicFieldValue { get; set; } = "";
    public string ProductStd { get; set; } = "";
    public string ProductExpiry { get; set; } = "";
    public string ProductQuyCach { get; set; } = "";
    public string ProductMnfUrl { get; set; } = "";
    public string ProductIntro { get; set; } = "";
    public string ProductUserGuide { get; set; } = "";
    public string ProductDrawing { get; set; } = "";
    public string ProductOrigin { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string VATRateCode { get; set; } = "VAT10";
    public double mvat_VATRate { get; set; } = 10;
    public string ProductDelType { get; set; } = "";
    public string CustomField1 { get; set; } = "";
    public string Thumbnail { get; set; } = "";
    public string ProductThumbnail { get; set; } = "";
}

/// <summary>Danh mục khách hàng/NCC — port 1:1 Mst_Customer.cs (cột nghiệp vụ lõi).</summary>
public class MstCustomer : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerType { get; set; } = "";
    public string CustomerGrpCode { get; set; } = "";
    public string CustomerSourceCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerNameEN { get; set; } = "";
    public string CustomerGender { get; set; } = "";
    public string CustomerPhoneNo { get; set; } = "";
    public string CustomerMobilePhone { get; set; } = "";
    public string ProvinceCode { get; set; } = "";
    public string DistrictCode { get; set; } = "";
    public string WardCode { get; set; } = "";
    public string AreaCode { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerDateOfBirth { get; set; } = "";
    public string GovIDType { get; set; } = "";
    public string GovIDCardNo { get; set; } = "";
    public string TaxCode { get; set; } = "";
    public string BankCode { get; set; } = "";
    public string BankName { get; set; } = "";
    public string BankAccountNo { get; set; } = "";
    public string RepresentName { get; set; } = "";
    public string RepresentPosition { get; set; } = "";
    public string UserCodeOwner { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string Fax { get; set; } = "";
    public string InvoiceCustomerName { get; set; } = "";
    public string InvoiceCustomerAddress { get; set; } = "";
    public string InvoiceOrgName { get; set; } = "";
    public string InvoiceEmailSend { get; set; } = "";
    public string MST { get; set; } = "";
    public string FlagDealer { get; set; } = "0";
    public string FlagSupplier { get; set; } = "0";
    public string FlagEndUser { get; set; } = "1";
    public string FlagBank { get; set; } = "0";
    public string FlagInsurrance { get; set; } = "0";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Thiết bị mobile đăng ký InBrand — port 1:1 Mst_Device.cs.</summary>
public class MstDevice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string DeviceID { get; set; } = "";
    public string DeviceCode { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string OSVersion { get; set; } = "";
    public string AppVersion { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

// ============================================================================
// CỤM 1: InventoryController.cs — Phiếu Nhập / Xuất / Kiểm kho / Điều chuyển / Tồn kho
// ============================================================================

/// <summary>Phiếu nhập kho — port 1:1 InvF_InventoryIn.cs (47 cột).</summary>
public class InvFInventoryIn : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvInNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string InvInType { get; set; } = "IN";
    public string InvCodeIn { get; set; } = "";
    public string IF_InvAudNo { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string OrderNoSys { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string RefNoSys { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string RefType { get; set; } = "";
    public string UserDeliver { get; set; } = "";
    public double TotalValIn { get; set; }
    public double TotalValInDesc { get; set; }
    public double TotalValInAfterDesc { get; set; }
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string FlagQR { get; set; } = "0";
    public string IF_InvInStatus { get; set; } = "PENDING"; // PENDING | APPROVE | CANCEL
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mct_CustomerCode { get; set; } = "";
    public string mct_CustomerName { get; set; } = "";
    public string miit_InvInType { get; set; } = "";
    public string miit_InvInTypeName { get; set; } = "";
    public string mii_InvCode { get; set; } = "";
    public string mii_InvName { get; set; } = "";
    public string su_UserCode_Create { get; set; } = "";
    public string su_UserName_Create { get; set; } = "";
    public string InvFCFInCode01 { get; set; } = "";
    public string InvFCFInCode02 { get; set; } = "";
    public string InvFCFInCode03 { get; set; } = "";
    public string InvFCFInCode04 { get; set; } = "";
    public string InvFCFInCode05 { get; set; } = "";
    public string InvFCFInCode06 { get; set; } = "";
    public string InvFCFInCode07 { get; set; } = "";
    public string InvFCFInCode08 { get; set; } = "";
    public string InvFCFInCode09 { get; set; } = "";
    public string InvFCFInCode10 { get; set; } = "";
}

/// <summary>Chi tiết phiếu nhập kho — port 1:1 InvF_InventoryInDtl.cs (22 cột).</summary>
public class InvFInventoryInDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvInNo { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public double UPIn { get; set; }
    public double UPInDesc { get; set; }
    public double ValInvIn { get; set; }
    public double ValInDesc { get; set; }
    public double ValInAfterDesc { get; set; }
    public string UnitCode { get; set; } = "";
    public string IF_InvInStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductCodeBase { get; set; } = "";
    public string mp_FlagLot { get; set; } = "0";
    public string mp_FlagSerial { get; set; } = "0";
    public string mii_InvCode { get; set; } = "";
    public string mii_InvName { get; set; } = "";
}

/// <summary>Chi tiết lô phiếu nhập kho — port 1:1 InvF_InventoryInInstLot.cs (13 cột).</summary>
public class InvFInventoryInInstLot : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvInNo { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public string ProductionDate { get; set; } = "";
    public string ValDateExpired { get; set; } = "";
    public string IF_InvInILStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ExpiredDate { get; set; } = "";
    public string Remark { get; set; } = "";
}

/// <summary>Chi tiết serial phiếu nhập kho — port 1:1 InvF_InventoryInInstSerial.cs (8 cột).</summary>
public class InvFInventoryInInstSerial : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvInNo { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string IF_InvInISStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết QR phiếu nhập kho — port 1:1 InvF_InventoryInQR.cs (11 cột).</summary>
public class InvFInventoryInQR : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string BoxNo { get; set; } = "";
    public string CanNo { get; set; } = "";
    public string IF_InvInNo { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string QRCode { get; set; } = "";
    public string ShiftInCode { get; set; } = "";
    public string UserKCS { get; set; } = "";
}

/// <summary>Phiếu xuất kho — port 1:1 InvF_InventoryOut.cs (47 cột).</summary>
public class InvFInventoryOut : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvOutNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string InvOutType { get; set; } = "OUT";
    public string InvCodeOut { get; set; } = "";
    public string IF_InvAudNo { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string RefNoSys { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string RefType { get; set; } = "";
    public string UseReceive { get; set; } = "";
    public double TotalValOut { get; set; }
    public double TotalValOutDesc { get; set; }
    public double TotalValOutAfterDesc { get; set; }
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ProfileStatus { get; set; } = "";
    public string IF_InvOutStatus { get; set; } = "PENDING"; // PENDING | APPROVE | CANCEL
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string InvFCFOutCode01 { get; set; } = "";
    public string InvFCFOutCode02 { get; set; } = "";
    public string InvFCFOutCode03 { get; set; } = "";
    public string InvFCFOutCode04 { get; set; } = "";
    public string InvFCFOutCode05 { get; set; } = "";
    public string InvFCFOutCode06 { get; set; } = "";
    public string InvFCFOutCode07 { get; set; } = "";
    public string InvFCFOutCode08 { get; set; } = "";
    public string InvFCFOutCode09 { get; set; } = "";
    public string InvFCFOutCode10 { get; set; } = "";
    public string mct_CustomerCode { get; set; } = "";
    public string mct_CustomerCodeSys { get; set; } = "";
    public string mct_CustomerName { get; set; } = "";
    public string miot_InvOutType { get; set; } = "";
    public string miot_InvOutTypeName { get; set; } = "";
    public string mii_InvCode { get; set; } = "";
    public string mii_InvName { get; set; } = "";
    public string IF_InvOutNo_Root { get; set; } = "";
    public string ShippingCustomerCode { get; set; } = "";
    public string ShippingAreaCode { get; set; } = "";
    public string AreaCode { get; set; } = "";
    public string ShippingCustomerName { get; set; } = "";
}

/// <summary>Chi tiết phiếu xuất kho — port 1:1 InvF_InventoryOutDtl.cs (26 cột).</summary>
public class InvFInventoryOutDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvOutNo { get; set; } = "";
    public string InvCodeOutActual { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public double UPOut { get; set; }
    public double UPOutDesc { get; set; }
    public double ValOut { get; set; }
    public double ValOutDesc { get; set; }
    public double ValOutAfterDesc { get; set; }
    public string UnitCode { get; set; } = "";
    public string IF_InvOutStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public double ValConvert { get; set; } = 1;
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductCodeBase { get; set; } = "";
    public string mp_FlagLot { get; set; } = "0";
    public string mp_FlagSerial { get; set; } = "0";
    public string ProductType { get; set; } = "";
    public double QtyInv { get; set; }
    public string mii_InvCode { get; set; } = "";
    public string mii_InvName { get; set; } = "";
}

/// <summary>Chi tiết lô phiếu xuất kho — port 1:1 InvF_InventoryOutInstLot.cs (11 cột).</summary>
public class InvFInventoryOutInstLot : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvOutNo { get; set; } = "";
    public string InvCodeOutActual { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public string IF_InvOutILStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public double QtyInv { get; set; }
}

/// <summary>Chi tiết serial phiếu xuất kho — port 1:1 InvF_InventoryOutInstSerial.cs (10 cột).</summary>
public class InvFInventoryOutInstSerial : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvOutNo { get; set; } = "";
    public string InvCodeOutActual { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string IF_InvOutISStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết QR phiếu xuất kho — port 1:1 InvF_InventoryOutQR.cs (11 cột).</summary>
public class InvFInventoryOutQR : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvOutNo { get; set; } = "";
    public string IF_InvInNo { get; set; } = ""; // giữ cột tên nguồn InvF_InventoryOutQR.cs
    public string QRCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string BoxNo { get; set; } = "";
    public string CanNo { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string QRType { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
}

/// <summary>Phiếu kiểm kho — port 1:1 Skycic_Inventory/InvF_InvAudit.cs (18 cột scalar).</summary>
public class InvFInvAudit : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvAudNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string InvCodeAudit { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string FinishDTimeUTC { get; set; } = "";
    public string FinishBy { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string Remark { get; set; } = "";
    public string IF_InvAuditStatus { get; set; } = "PENDING"; // PENDING | FINISH | APPROVE | CANCEL
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết kiểm kho — port 1:1 Skycic_Inventory/InvF_InvAuditDtl.cs (21 cột).</summary>
public class InvFInvAuditDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvAudNo { get; set; } = "";
    public string InvCodeInit { get; set; } = "";
    public string InvCodeActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public double QtyInit { get; set; }
    public double QtyActual { get; set; }
    public string UnitCode { get; set; } = "";
    public string InventoryAction { get; set; } = "";
    public string FlagExist { get; set; } = "1";
    public string FlagAudit { get; set; } = "0";
    public string IF_InvAuditStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCode { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductCodeBase { get; set; } = "";
    public string mp_FlagLot { get; set; } = "0";
    public string mp_FlagSerial { get; set; } = "0";
    public string mp_ProductType { get; set; } = "";
}

/// <summary>Chi tiết lô kiểm kho — port 1:1 Skycic_Inventory/InvF_InvAuditInstLot.cs (15 cột).</summary>
public class InvFInvAuditInstLot : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvAudNo { get; set; } = "";
    public string InvCodeInit { get; set; } = "";
    public string InvCodeActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public double QtyInit { get; set; }
    public double QtyActual { get; set; }
    public string ProductionDate { get; set; } = "";
    public string ExpiredDate { get; set; } = "";
    public string ValDateExpired { get; set; } = "";
    public string FlagExist { get; set; } = "1";
    public string InventoryAction { get; set; } = "";
    public string IF_InvAuditILStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết serial kiểm kho — port 1:1 Skycic_Inventory/InvF_InvAuditInstSerial.cs (11 cột).</summary>
public class InvFInvAuditInstSerial : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_InvAudNo { get; set; } = "";
    public string InvCodeInit { get; set; } = "";
    public string InvCodeActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string FlagExist { get; set; } = "1";
    public string InventoryAction { get; set; } = "";
    public string IF_InvAuditISStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiếu điều chuyển kho — port 1:1 Skycic_Inventory/InvF_MoveOrd.cs (19 cột scalar).</summary>
public class InvFMoveOrd : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_MONo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string MoveOrdType { get; set; } = "MOVE";
    public string InvCodeOut { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public string IF_InvAudNo { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string IF_MOStatus { get; set; } = "PENDING"; // PENDING | APPROVE | CANCEL
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết điều chuyển kho — port 1:1 Skycic_Inventory/InvF_MoveOrdDtl.cs (20 cột).</summary>
public class InvFMoveOrdDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_MONo { get; set; } = "";
    public string InvCodeOut { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public double Qty { get; set; }
    public string UnitCode { get; set; } = "";
    public string IF_MOStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCode { get; set; } = "";
    public string mp_ProductCodeBase { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductNameEN { get; set; } = "";
    public string mp_FlagLot { get; set; } = "0";
    public string mp_FlagSerial { get; set; } = "0";
    public double mp_ValConvert { get; set; } = 1;
}

/// <summary>Chi tiết lô điều chuyển kho — port 1:1 Skycic_Inventory/InvF_MoveOrdInstLot.cs (19 cột).</summary>
public class InvFMoveOrdInstLot : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_MONo { get; set; } = "";
    public string InvCodeOut { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public string IF_MOILStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCode { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductNameEN { get; set; } = "";
    public string mp_FlagLot { get; set; } = "1";
    public string mp_FlagSerial { get; set; } = "0";
    public string UnitCode { get; set; } = "";
    public double QtyTotalOK { get; set; }
    public double ValConvert { get; set; } = 1;
}

/// <summary>Chi tiết serial điều chuyển kho — port 1:1 Skycic_Inventory/InvF_MoveOrdInstSerial.cs (18 cột).</summary>
public class InvFMoveOrdInstSerial : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_MONo { get; set; } = "";
    public string InvCodeOut { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string IF_MOISStatus { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCode { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductNameEN { get; set; } = "";
    public string mp_FlagLot { get; set; } = "0";
    public string mp_FlagSerial { get; set; } = "1";
    public string UnitCode { get; set; } = "";
    public double prd_QtyTotalOK { get; set; }
}

/// <summary>Tồn kho tổng hợp — port 1:1 Inv_InventoryBalance.cs.cs (12 cột).</summary>
public class InvInventoryBalance : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double QtyTotalOK { get; set; }
    public double QtyBlockOK { get; set; }
    public double QtyAvailOK { get; set; }
    public double QtyTotalNG { get; set; }
    public double QtyBlockNG { get; set; }
    public double QtyAvailNG { get; set; }
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tồn kho theo lô — port 1:1 Inv_InventoryBalanceLot.cs (16 cột).</summary>
public class InvInventoryBalanceLot : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public double QtyTotalOK { get; set; }
    public double QtyBlockOK { get; set; }
    public double QtyAvailOK { get; set; }
    public double QtyTotalNG { get; set; }
    public double QtyBlockNG { get; set; }
    public double QtyAvailNG { get; set; }
    public string ProductionDate { get; set; } = "";
    public string ExpiredDate { get; set; } = "";
    public string ValDateExpired { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tồn kho theo serial — port 1:1 Inv_InventoryBalanceSerial.cs (12 cột).</summary>
public class InvInventoryBalanceSerial : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string RefNo_Type { get; set; } = "";
    public string RefNo_PK { get; set; } = "";
    public string BlockStatus { get; set; } = "0";
    public string FlagNG { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Lệnh sửa chữa Veloca — port 1:1 Veloca/Ser_RO (WA_Ser_RO_Get).</summary>
public class SerRODoc : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string RONoSys { get; set; } = "";
    public string RONo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string PlateNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ROStatus { get; set; } = "OPEN";
    public string FlagRORepair { get; set; } = "1";
    public string CheckInDTimeUTC { get; set; } = "";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Đơn hàng DMS (DL/SR/SO) — port 1:1 WA_Ord_OrderDL_Get / SR / SO & WA_Rpt_OrderSummary_TotalProductForInv.</summary>
public class DmsOrderDoc : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderCategory { get; set; } = "DL"; // DL | SR | SO
    public string OrderNoSys { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public double QtyAppr { get; set; }
    public double QtyInvOutAvail { get; set; }
    public string OrderStatus { get; set; } = "APPROVE";
    public string CreateDTimeUTC { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

// ============================================================================
// CỤM 2: InBrandController.cs — Lô sinh tem, Tem xác thực, Ghép hộp/Block/Pair/RFID
// ============================================================================

/// <summary>Lô sinh tem — port 1:1 Inv_GenTimes.cs (18 cột).</summary>
public class InvGenTimes : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GenTimesNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string PrintTempCode { get; set; } = "";
    public string ConfigDomain { get; set; } = "";
    public string QRType { get; set; } = "QR";
    public string FlagMap { get; set; } = "0";
    public double Qty { get; set; }
    public string Remark { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductionLotNo { get; set; } = "";
    public string ProductionDate { get; set; } = "";
    public string ShiftInCode { get; set; } = "";
    public string UserKCS { get; set; } = "";
}

/// <summary>Tem xác thực InBrand — port 1:1 Inv_InventoryVerifiedID.cs (46 cột + thông tin kích hoạt bảo hành).</summary>
public class InvInventoryVerifiedID : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IDNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductionLotNo { get; set; } = "";
    public string ProductionDate { get; set; } = "";
    public string ShiftInCode { get; set; } = "";
    public string UserKCS { get; set; } = "";
    public string BoxNo { get; set; } = "";
    public string CanNo { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string MapIDDTimeUTC { get; set; } = "";
    public string MapIDBy { get; set; } = "";
    public string MapBoxDTimeUTC { get; set; } = "";
    public string MapBoxBy { get; set; } = "";
    public string MapCanDTimeUTC { get; set; } = "";
    public string MapCanBy { get; set; } = "";
    public string InvInDTime { get; set; } = "";
    public string InvBy { get; set; } = "";
    public string IF_InvOutNo { get; set; } = "";
    public string InvOutDTime { get; set; } = "";
    public string InvOutBy { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerCodeCurr { get; set; } = "";
    public string SecretNo { get; set; } = "";
    public string WarrantyDateStart { get; set; } = "";
    public string PackageDate { get; set; } = "";
    public string PrintDate { get; set; } = "";
    public string FlagNG { get; set; } = "0";
    public string FlagMap { get; set; } = "0";
    public string FlagUI { get; set; } = "0";
    public string FlagSales { get; set; } = "0";
    public string FlagBox { get; set; } = "0";
    public string FlagCan { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string IVerifiedIDInOutNo { get; set; } = "";
    public string IDType { get; set; } = "ID";
    public string mp_ProductName { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string StampCode { get; set; } = "";
    public string StampType { get; set; } = "";
    // Thông tin kích hoạt bảo hành từ PIN (WA_RptSv_InvID_UpdWarrantyDateStartFromPIN / UpdDealerNameUserFromPIN)
    public string DealerNameUser { get; set; } = "";
    public string PhoneNoUser { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string MapLongitude { get; set; } = "";
    public string MapLatitude { get; set; } = "";
}

/// <summary>Phiếu xuất/nhập/kích hoạt bán hàng tem xác thực — port 1:1 Inv_VerifiedIDInOut.cs (31 cột).</summary>
public class InvVerifiedIDInOut : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IVerifiedIDInOutNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public double QtyInit { get; set; }
    public double QtyVerified { get; set; }
    public double QtyPlan { get; set; }
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string RefNoSys { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string RefType { get; set; } = ""; // OUTGENINOUT | ACTIVATESALES | OUTGENOUT | OUTINV
    public string UserMoveOrder { get; set; } = "";
    public string TransportType { get; set; } = "";
    public string ReceivePlace { get; set; } = "";
    public string InvOutType { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public double ValConvert { get; set; } = 1;
    public string UnitCode { get; set; } = "";
    public string DVT { get; set; } = "";
    public string SL { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string PlateNo { get; set; } = "";
    public string FlagIsAddBlock { get; set; } = "0";
    public string SalesDTime { get; set; } = "";
    public string PackageDate { get; set; } = "";
    public string FlagProduct { get; set; } = "1";
    public double QtyMaxByProduct { get; set; }
    public string ProductType { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string Status { get; set; } = "APPROVE"; // APPROVE | CANCEL
    public string Remark { get; set; } = "";
}

/// <summary>Ghép tem vào thùng/hộp — port 1:1 InBrand/Map_IDInBox.cs (17 cột).</summary>
public class MapIDInBox : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string BoxNo { get; set; } = "";
    public string IDNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string RefBoxNo { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string CreateTmpDTime { get; set; } = "";
    public string CreateTmpBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string FlagDuplicate { get; set; } = "0";
    public string FlagReplace { get; set; } = "0";
    public string MobileScanDTime { get; set; } = "";
    public string FlagMerge { get; set; } = "0";
}

/// <summary>Ghép block/thùng sản phẩm — port 1:1 InBrand/Map_Block.cs (21 cột).</summary>
public class MapBlock : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string BoxNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ShiftCode { get; set; } = "";
    public string LotCode { get; set; } = "";
    public string BlockType { get; set; } = "";
    public string BlockLocalID { get; set; } = "";
    public double Qty { get; set; }
    public double QtyVerified { get; set; }
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
    public string mp_ProductName { get; set; } = "";
}

/// <summary>Lịch sử ghép cặp tem (QR_ID ↔ QR_BoxNo) — port 1:1 InBrand/Map_StampPairHist.cs (23 cột).</summary>
public class MapStampPairHist : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string AutoID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string QR_ID { get; set; } = "";
    public string QR_BoxNo { get; set; } = "";
    public string Infor_RollID { get; set; } = "";
    public string Infor_RollBox { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string CreateTmpDTime { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string FunctionName { get; set; } = "";
    public string RefType { get; set; } = "";
    public string RefCode00 { get; set; } = "";
    public string RefCode01 { get; set; } = "";
    public string RefCode02 { get; set; } = "";
    public string RefCode03 { get; set; } = "";
    public string RefCode04 { get; set; } = "";
    public string TimeStamp { get; set; } = "";
    public string StampPairHstNo { get; set; } = "";
}

/// <summary>Ghép tem ID với thẻ RFID — port 1:1 InBrand/Map_ID_RFId.cs (11 cột).</summary>
public class MapIDRFId : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IDNo { get; set; } = "";
    public string RFId { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ShiftCode { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string FlagSuccess { get; set; } = "1";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiếu ghi nhận tem hỏng — port 1:1 InvF_BrokenStamp.cs (WA_InvF_BrokenStamp_Get/Save).</summary>
public class InvFBrokenStamp : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string IF_BrokenStampNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string InvCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public double QtyBroken { get; set; }
    public string Status { get; set; } = "APPROVE";
    public string Remark { get; set; } = "";
    public string IDNoListJson { get; set; } = "[]";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}
