using System.Text.Json.Serialization;
namespace MiniGate.Models;

// ============================================================================
// Port 1:1 Entities cho InventoryController.cs & InBrandController.cs
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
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
    public string CustomerAvatarName { get; set; } = "";
    public string CustomerAvatarSpec { get; set; } = "";
    public string FlagCustomerAvatarPath { get; set; } = "0";
    public string CustomerAvatarPath { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerDateOfBirth { get; set; } = "";
    public string GovIDType { get; set; } = "";
    public string GovIDCardNo { get; set; } = "";
    public string GovIDCardDate { get; set; } = "";
    public string GovIDCardPlace { get; set; } = "";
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
    public string Facebook { get; set; } = "";
    public string InvoiceCustomerName { get; set; } = "";
    public string InvoiceCustomerAddress { get; set; } = "";
    public string InvoiceOrgName { get; set; } = "";
    public string InvoiceEmailSend { get; set; } = "";
    public string MST { get; set; } = "";
    public string FlagDealer { get; set; } = "0";
    public string FlagSupplier { get; set; } = "0";
    public string FlagEndUser { get; set; } = "1";
    public string FlagShipper { get; set; } = "0";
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
    /// <summary>Mô tả thiết bị (port 1:1 Mst_Device.DeviceDescription).</summary>
    public string DeviceDescription { get; set; } = "";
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
    /// <summary>Mô tả phiếu nhập kho.</summary>
    public string InvInDesc { get; set; } = "";
    /// <summary>Mã khu vực.</summary>
    public string AreaCode { get; set; } = "";
    /// <summary>Cờ nhập xuất (1=Nhập, 0=Xuất).</summary>
    public string FlagIn_Out { get; set; } = "1";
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
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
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
    /// <summary>Trạng thái đợt sinh tem (ACTIVE | CLOSED | CANCEL).</summary>
    public string Status { get; set; } = "ACTIVE";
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
    /// <summary>Tên khách hàng xuất kho.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Số đơn hàng hệ thống.</summary>
    public string OrderNoSys { get; set; } = "";
    /// <summary>Số đơn hàng.</summary>
    public string OrderNo { get; set; } = "";
    /// <summary>Loại đơn hàng.</summary>
    public string OrderType { get; set; } = "";
    /// <summary>Mô tả phiếu xuất kho.</summary>
    public string InvOutDesc { get; set; } = "";
    /// <summary>Cờ dùng tem QR.</summary>
    public string FlagQR { get; set; } = "0";
    /// <summary>Biển số xe giao hàng.</summary>
    public string PlateNo { get; set; } = "";
    /// <summary>Tên tài xế.</summary>
    public string DriverName { get; set; } = "";
    /// <summary>SĐT tài xế.</summary>
    public string DriverPhoneNo { get; set; } = "";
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
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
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
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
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
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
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
    /// <summary>Trạng thái đợt sinh tem (ACTIVE | CLOSED | CANCEL).</summary>
    public string Status { get; set; } = "ACTIVE";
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
    // Bổ sung cột Wave 2 (EQRController & QRBrandController)
    /// <summary>Mã đợt sinh tem liên kết.</summary>
    public string GenTimesNo { get; set; } = "";
    /// <summary>Mã Pallet chứa thùng/tem.</summary>
    public string PalletNo { get; set; } = "";
    /// <summary>Mã Block chứa tem.</summary>
    public string BlockNo { get; set; } = "";
    /// <summary>Thời gian sản xuất UTC (WA_Inv_InventoryVerifiedID_UpdPrdDTime).</summary>
    public string ProductionDTimeUTC { get; set; } = "";
    /// <summary>Mã tem hiển thị cho người dùng.</summary>
    public string IDNo_User { get; set; } = "";
    /// <summary>Mã tem Combo.</summary>
    public string IDNo_Combo { get; set; } = "";
    /// <summary>Cờ tem Combo (1/0).</summary>
    public string FlagStampCombo { get; set; } = "0";
    /// <summary>Mã vị trí kho.</summary>
    public string InvLocalCode { get; set; } = "";
    /// <summary>Mã kiện hàng.</summary>
    public string PackNo { get; set; } = "";
    /// <summary>Mã container.</summary>
    public string ContNo { get; set; } = "";
    /// <summary>Trạng thái tem (IN | OUT | CANCEL | NG).</summary>
    public string Status { get; set; } = "IN";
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
    // Bổ sung cột Wave 2 (EQR StampGeneral & OutByBlock)
    /// <summary>Số lô sản xuất.</summary>
    public string LotNo { get; set; } = "";
    /// <summary>Số lượng thực tế.</summary>
    public double Qty { get; set; }
    /// <summary>Số lượng người dùng nhập.</summary>
    public double UserQty { get; set; }
    /// <summary>Đơn giá.</summary>
    public double Price { get; set; }
    /// <summary>Đơn giá người dùng nhập.</summary>
    public double UserPrice { get; set; }
    /// <summary>Đơn vị tính người dùng.</summary>
    public string UserUnitCode { get; set; } = "";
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

/// <summary>Phiếu ghi nhận tem rách/hỏng — port 1:1 InvF_BrokenStamp.cs (11 cột canonical).</summary>
public class InvFBrokenStamp : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số phiếu ghi nhận tem rách vỡ.</summary>
    public string IF_BSNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã xưởng / kho.</summary>
    public string WorkShopCode { get; set; } = "";
    /// <summary>Số lượng tem nhập.</summary>
    public double Qty { get; set; }
    /// <summary>Số lượng ghi nhận rách vỡ.</summary>
    public double QtyVerify { get; set; }
    /// <summary>Trạng thái phiếu tem hỏng (APPROVE | PENDING | CANCEL).</summary>
    public string IF_BSStatus { get; set; } = "APPROVE";
    /// <summary>Thời điểm tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời điểm cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết tem rách/hỏng — port 1:1 InvF_BrokenStampDtl.cs (6 cột canonical).</summary>
public class InvFBrokenStampDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiếu tem rách vỡ.</summary>
    public string IF_BSNo { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã tem IDNo.</summary>
    public string IDNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}
// Đóng Block DVP, Phiên SX, Lệnh xuất FrmOut, Điểm tích lũy, Đổi quà, Đánh giá, eTEM
// ============================================================================

/// <summary>Người nộp thuế / Doanh nghiệp — port 1:1 Mst_NNT.cs (42 cột nghiệp vụ).</summary>
public class MstNNT : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã template hóa đơn.</summary>
    public string TempCode { get; set; } = "";
    /// <summary>Mã số thuế doanh nghiệp.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Tên đầy đủ doanh nghiệp / người nộp thuế.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã số thuế đơn vị trực thuộc.</summary>
    public string MSTParent { get; set; } = "";
    /// <summary>Mã đơn vị kinh doanh.</summary>
    public string MSTBUCode { get; set; } = "";
    /// <summary>Cây phân cấp đơn vị.</summary>
    public string MSTBUPattern { get; set; } = "";
    /// <summary>Cấp đơn vị.</summary>
    public string MSTLevel { get; set; } = "1";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Mã quận/huyện.</summary>
    public string DistrictCode { get; set; } = "";
    /// <summary>Mã đại lý.</summary>
    public string DLCode { get; set; } = "";
    /// <summary>Địa chỉ doanh nghiệp.</summary>
    public string NNTAddress { get; set; } = "";
    /// <summary>Điện thoại di động.</summary>
    public string NNTMobile { get; set; } = "";
    /// <summary>Điện thoại cố định.</summary>
    public string NNTPhone { get; set; } = "";
    /// <summary>Số Fax.</summary>
    public string NNTFax { get; set; } = "";
    /// <summary>Người đại diện pháp luật.</summary>
    public string PresentBy { get; set; } = "";
    /// <summary>Số giấy phép kinh doanh.</summary>
    public string BusinessRegNo { get; set; } = "";
    /// <summary>Chức vụ người đại diện.</summary>
    public string NNTPosition { get; set; } = "";
    /// <summary>Số CMND/CCCD.</summary>
    public string PresentIDNo { get; set; } = "";
    /// <summary>Loại giấy tờ tùy thân.</summary>
    public string PresentIDType { get; set; } = "";
    /// <summary>Mã cơ quan thuế quản lý.</summary>
    public string GovTaxID { get; set; } = "";
    /// <summary>Tên người liên hệ.</summary>
    public string ContactName { get; set; } = "";
    /// <summary>Điện thoại người liên hệ.</summary>
    public string ContactPhone { get; set; } = "";
    /// <summary>Email người liên hệ.</summary>
    public string ContactEmail { get; set; } = "";
    /// <summary>Website doanh nghiệp.</summary>
    public string Website { get; set; } = "";
    /// <summary>Số chứng thư số CA.</summary>
    public string CANumber { get; set; } = "";
    /// <summary>Tổ chức cấp chứng thư số.</summary>
    public string CAOrg { get; set; } = "";
    /// <summary>Thời gian bắt đầu hiệu lực CTS.</summary>
    public string CAEffDTimeUTCStart { get; set; } = "";
    /// <summary>Thời gian hết hiệu lực CTS.</summary>
    public string CAEffDTimeUTCEnd { get; set; } = "";
    /// <summary>Mã gói dịch vụ.</summary>
    public string PackageCode { get; set; } = "";
    /// <summary>Ngày tạo.</summary>
    public string CreatedDate { get; set; } = "";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Số tài khoản ngân hàng.</summary>
    public string AccNo { get; set; } = "";
    /// <summary>Chủ tài khoản.</summary>
    public string AccHolder { get; set; } = "";
    /// <summary>Tên ngân hàng.</summary>
    public string BankName { get; set; } = "";
    /// <summary>Loại hình tổ chức.</summary>
    public string BizType { get; set; } = "";
    /// <summary>Lĩnh vực hoạt động.</summary>
    public string BizFieldCode { get; set; } = "";
    /// <summary>Quy mô tổ chức.</summary>
    public string BizSizeCode { get; set; } = "";
    /// <summary>Trạng thái đăng ký.</summary>
    public string RegisterStatus { get; set; } = "APPROVED";
    /// <summary>Trạng thái TCT.</summary>
    public string TCTStatus { get; set; } = "ACTIVE";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Đường dẫn tuyệt đối logo doanh nghiệp.</summary>
    public string LogoFilePathFull { get; set; } = "";
    /// <summary>Mã cơ quan thuế tham chiếu.</summary>
    public string mgt_GovTaxID { get; set; } = "";
    /// <summary>Tên cơ quan thuế tham chiếu.</summary>
    public string mgt_GovTaxName { get; set; } = "";
    /// <summary>Mã bộ phận.</summary>
    public string DepartmentCode { get; set; } = "";
    /// <summary>Tên bộ phận.</summary>
    public string DepartmentName { get; set; } = "";
    /// <summary>Tên tài khoản.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Mã tỉnh/thành tham chiếu.</summary>
    public string mp_ProvinceCode { get; set; } = "";
    /// <summary>Tên tỉnh/thành tham chiếu.</summary>
    public string mp_ProvinceName { get; set; } = "";
    /// <summary>Mã quận/huyện tham chiếu.</summary>
    public string md_DistrictCode { get; set; } = "";
    /// <summary>Tên quận/huyện tham chiếu.</summary>
    public string md_DistrictName { get; set; } = "";
    /// <summary>Số lượng bản quyền.</summary>
    public int QtyLicense { get; set; }
    /// <summary>Đường dẫn chứng thư số.</summary>
    public string CTSPath { get; set; } = "";
    /// <summary>Mật khẩu chứng thư số.</summary>
    public string CTSPwd { get; set; } = "";
    /// <summary>Mã đơn hàng iNOS.</summary>
    public string ipmio_OrderId { get; set; } = "";
    /// <summary>Tổng giá trị đơn hàng iNOS.</summary>
    public double ipmio_TotalCost { get; set; }
    /// <summary>Trạng thái đơn hàng iNOS.</summary>
    public string ipmio_Status { get; set; } = "";
    /// <summary>Mã giảm giá.</summary>
    public string ipmio_DiscountCode { get; set; } = "";
    /// <summary>Số tiền chiết khấu.</summary>
    public double ipmio_DiscountAmount { get; set; }
    /// <summary>Loại chiết khấu.</summary>
    public string ipmio_DiscountType { get; set; } = "";
    /// <summary>Tiền hoa hồng.</summary>
    public double ipmio_Commission { get; set; }
    /// <summary>NetworkID đơn hàng iNOS.</summary>
    public string mio_NetworkID { get; set; } = "";
    /// <summary>OrgID đơn hàng iNOS.</summary>
    public string mio_OrgID { get; set; } = "";
    /// <summary>MST trên đơn iNOS.</summary>
    public string msio_MST { get; set; } = "";
    /// <summary>OrderId trên đơn iNOS.</summary>
    public string msio_OrderId { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Loại người nộp thuế.</summary>
    public string NNTType { get; set; } = "";
    /// <summary>Mật khẩu tài khoản NNT (Qinvoice).</summary>
    public string UserPassword { get; set; } = "";
    /// <summary>Nhập lại mật khẩu (Qinvoice).</summary>
    public string UserPasswordRepeat { get; set; } = "";
}

/// <summary>Hóa đơn điện tử liên kết EQR/eTEM — port 1:1 Invoice_Invoice.cs (đủ cột canonical).</summary>
public class InvoiceInvoice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string InvoiceCode { get; set; } = "";
    public string MST { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Sign { get; set; } = "";
    public string SourceInvoiceCode { get; set; } = "";
    public string InvoiceAdjType { get; set; } = "";
    public string PaymentMethodCode { get; set; } = "TM/CK";
    public string InvoiceType2 { get; set; } = "";
    public string InvoiceDateUTC { get; set; } = "";
    public string CustomerNNTCode { get; set; } = "";
    public string CustomerNNTName { get; set; } = "";
    public string CustomerNNTAddress { get; set; } = "";
    public string CustomerNNTPhone { get; set; } = "";
    public string CustomerNNTBankName { get; set; } = "";
    public string CustomerNNTEmail { get; set; } = "";
    public string CustomerNNTAccNo { get; set; } = "";
    public string CustomerNNTBuyerName { get; set; } = "";
    public string CustomerMST { get; set; } = "";
    public string TInvoiceCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string EmailSend { get; set; } = "";
    public string InvoiceFileSpec { get; set; } = "";
    public string InvoiceFilePath { get; set; } = "";
    public string InvoicePDFFilePath { get; set; } = "";
    public string InvoiceFilePathFull { get; set; } = "";
    public double TotalValInvoice { get; set; }
    public double TotalValVAT { get; set; }
    public double TotalValPmt { get; set; }
    public string InvoiceNoDTimeUTC { get; set; } = "";
    public string InvoiceNoBy { get; set; } = "";
    public string SignDTimeUTC { get; set; } = "";
    public string SignBy { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string SendEmailDTimeUTC { get; set; } = "";
    public string SendEmailBy { get; set; } = "";
    public string IssuedDTimeUTC { get; set; } = "";
    public string IssuedBy { get; set; } = "";
    public string DeleteDTimeUTC { get; set; } = "";
    public string DeleteBy { get; set; } = "";
    public string AttachedDelFileSpec { get; set; } = "";
    public string AttachedDelFilePath { get; set; } = "";
    public string AttachedDelFileName { get; set; } = "";
    public string DeleteReason { get; set; } = "";
    public string ChangeDTimeUTC { get; set; } = "";
    public string ChangeBy { get; set; } = "";
    public string InvoiceVerifyCQTCode { get; set; } = "";
    public string CurrencyCode { get; set; } = "VND";
    public double CurrencyRate { get; set; } = 1;
    public double ValGoodsNotTaxable { get; set; }
    public double ValGoodsNotChargeTax { get; set; }
    public double ValGoodsVAT5 { get; set; }
    public double ValVAT5 { get; set; }
    public double ValGoodsVAT10 { get; set; }
    public double ValVAT10 { get; set; }
    public string NNTFullName { get; set; } = "";
    public string NNTFullAdress { get; set; } = "";
    public string NNTPhone { get; set; } = "";
    public string NNTFax { get; set; } = "";
    public string NNTEmail { get; set; } = "";
    public string NNTWebsite { get; set; } = "";
    public string NNTAccNo { get; set; } = "";
    public string NNTBankName { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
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
    public string InvoiceStatus { get; set; } = "";
    public string FlagChange { get; set; } = "1";
    public string FlagConfirm { get; set; } = "0";
    public string FlagCheckCustomer { get; set; } = "0";
    public string FlagPushOutSite { get; set; } = "0";
    public string FlagDeleteOutSite { get; set; } = "0";
    public string SignedDate { get; set; } = "";
    public string DeleteDTimeActual { get; set; } = "";
    public string mcnnt_CustomerNNTName { get; set; } = "";
    public string mpm_PaymentMethodName { get; set; } = "";
    public string iti_LogoFilePath { get; set; } = "";
    public string iti_WatermarkFilePath { get; set; } = "";
    public string iti_InvoiceTGroupCode { get; set; } = "";
    public string iti_InvoiceType { get; set; } = "";
    public string itg_InvoiceTGroupCode { get; set; } = "";
    public string itg_Spec_Prd_Type { get; set; } = "";
    public string itg_VATType { get; set; } = "";
    public double ValInvoice { get; set; }
    public string InvoiceFileEncodeBase64 { get; set; } = "";
    public string MailSentDTimeUTC { get; set; } = "";
    public int Invoice_Idx { get; set; }
    public string MailSentDateTime { get; set; } = "";
    public string FlagResult { get; set; } = "";
    public string FlagIsCheckInvoiceTotal { get; set; } = "0";
    public string InvoiceNoSysOutSide { get; set; } = "";
    public string itg_TTType { get; set; } = "";
    public string mnnt_ContactName { get; set; } = "";
    public string mnnt_NNTPosition { get; set; } = "";
    public string Remark { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    // Cột bổ sung từ Qinvoice/Invoice_Invoice.cs
    /// <summary>Tổng phí khác.</summary>
    public double TotalValFees { get; set; }
    /// <summary>Tổng chiết khấu.</summary>
    public double TotalValDiscount { get; set; }
    /// <summary>Số đơn hàng liên kết.</summary>
    public string OrderNo { get; set; } = "";
    /// <summary>Loại đơn hàng liên kết.</summary>
    public string OrderType { get; set; } = "";
    public string mcnnt_CustomerNNTCode { get; set; } = "";
    public string mcnnt_CustomerNNTAddress { get; set; } = "";
    public string mcnnt_CustomerMST { get; set; } = "";
    public string mcnnt_CustomerNNTEmail { get; set; } = "";
    public string mcnnt_ContactEmail { get; set; } = "";
    public string mpm_PaymentMethodCode { get; set; } = "";
    public string iti_TInvoiceCode { get; set; } = "";
    public string iti_TInvoiceName { get; set; } = "";
    public string iti_FlagStyleComma { get; set; } = "";
    public string iti_Sign { get; set; } = "";
    public string iti_FormNo { get; set; } = "";
    public string mnnt_OrgID { get; set; } = "";
}

/// <summary>Chi tiết hóa đơn điện tử — port 1:1 Invoice_InvoiceDtl.cs.</summary>
public class InvoiceInvoiceDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string InvoiceCode { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public string SpecCode { get; set; } = "";
    public string SpecName { get; set; } = "";
    public string ProductID { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string VATRateCode { get; set; } = "VAT10";
    public double VATRate { get; set; } = 10;
    public string VATDesc { get; set; } = "";
    public string UnitCode { get; set; } = "CAI";
    public string UnitName { get; set; } = "Cái";
    public double UnitPrice { get; set; }
    public double Qty { get; set; }
    public double ValInvoice { get; set; }
    public double ValTax { get; set; }
    public string InventoryCode { get; set; } = "";
    public double DiscountRate { get; set; }
    public double ValDiscount { get; set; }
    public string InvoiceDtlStatus { get; set; } = "ACTIVE";
    public string Remark { get; set; } = "";
    public string InvoiceDCF1 { get; set; } = "";
    public string InvoiceDCF2 { get; set; } = "";
    public string InvoiceDCF3 { get; set; } = "";
    public string InvoiceDCF4 { get; set; } = "";
    public string InvoiceDCF5 { get; set; } = "";
    public int Invoice_Idx { get; set; }
    public string InvoiceNoSysOutSide { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    // Cột bổ sung từ Qinvoice/Invoice_InvoiceDtl.cs
    /// <summary>Loại chi tiết hóa đơn.</summary>
    public string InvoiceDtlType { get; set; } = "";
    /// <summary>Số thứ tự dòng hàng hóa.</summary>
    public string STT { get; set; } = "";
    /// <summary>Mẫu số hóa đơn tham chiếu.</summary>
    public string ii_FormNo { get; set; } = "";
    /// <summary>Ký hiệu hóa đơn tham chiếu.</summary>
    public string ii_Sign { get; set; } = "";
    /// <summary>Số hóa đơn tham chiếu.</summary>
    public string ii_InvoiceNo { get; set; } = "";
    /// <summary>Ngày hóa đơn tham chiếu UTC.</summary>
    public string ii_InvoiceDateUTC { get; set; } = "";
}

/// <summary>Đóng Block cùng loại sản phẩm DVP — port 1:1 DVP_Pack_Block_SamePrd.cs (28 cột).</summary>
public class DvpPackBlockSamePrd : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã block cùng loại sản phẩm.</summary>
    public string BlockNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Loại Block.</summary>
    public string BlockType { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Số lượng quy chuẩn.</summary>
    public double Qty { get; set; }
    /// <summary>Số lượng tem đã quét.</summary>
    public double QtySerial { get; set; }
    /// <summary>Mã phiếu nhập kho.</summary>
    public string IF_InvInNo { get; set; } = "";
    /// <summary>Mã phiếu xuất kho.</summary>
    public string IF_InvOutNo { get; set; } = "";
    /// <summary>Mã kho.</summary>
    public string InvCode { get; set; } = "";
    /// <summary>Mã vị trí trong kho.</summary>
    public string InvLocalCode { get; set; } = "";
    /// <summary>Số lô sản xuất.</summary>
    public string LotNo { get; set; } = "";
    /// <summary>Tọa độ / mã Block cha X1.</summary>
    public string BlockPX1 { get; set; } = "";
    /// <summary>Tọa độ / mã Block cha X2.</summary>
    public string BlockPX2 { get; set; } = "";
    /// <summary>Tọa độ / mã Block cha Y1.</summary>
    public string BlockPY1 { get; set; } = "";
    /// <summary>Tọa độ / mã Block cha Y2.</summary>
    public string BlockPY2 { get; set; } = "";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string LUDTime { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật log.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã loại sản phẩm (join Mst_Product).</summary>
    public string mp_ProductCode { get; set; } = "";
    /// <summary>Tên loại sản phẩm.</summary>
    public string mp_ProductName { get; set; } = "";
    /// <summary>Mã sản phẩm gốc.</summary>
    public string mp_ProductCodeBase { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string mp_ProductCodeUser { get; set; } = "";
}

/// <summary>Đóng Block hỗn hợp nhiều sản phẩm DVP — port 1:1 DVP_Pack_Block_MixPrd.cs (21 cột).</summary>
public class DvpPackBlockMixPrd : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Block hỗn hợp nhiều loại sản phẩm.</summary>
    public string BlockMixNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Loại Block.</summary>
    public string BlockType { get; set; } = "";
    /// <summary>Số phiếu nhập kho.</summary>
    public string IF_InvInNo { get; set; } = "";
    /// <summary>Số phiếu xuất kho.</summary>
    public string IF_InvOutNo { get; set; } = "";
    /// <summary>Mã kho.</summary>
    public string InvCode { get; set; } = "";
    /// <summary>Mã vị trí kho.</summary>
    public string InvLocalCode { get; set; } = "";
    /// <summary>Số lô sản xuất.</summary>
    public string LotNo { get; set; } = "";
    /// <summary>Mã Block cha 1.</summary>
    public string BlockPX1 { get; set; } = "";
    /// <summary>Mã Block cha 2.</summary>
    public string BlockPX2 { get; set; } = "";
    /// <summary>Mã Block cha Y1.</summary>
    public string BlockPY1 { get; set; } = "";
    /// <summary>Mã Block cha Y2.</summary>
    public string BlockPY2 { get; set; } = "";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string LUDTime { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật log.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh sách tem trong Block DVP (cùng loại &amp; hỗn hợp) — port 1:1 DVP_Pack_IDInBox.cs &amp; DVP_Pack_IDInBlockMixPrd.cs.</summary>
public class DvpPackIdInBox : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tem IDNo.</summary>
    public string IDNo { get; set; } = "";
    /// <summary>Mã tem người dùng.</summary>
    public string IDNo_User { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã kho.</summary>
    public string InvCode { get; set; } = "";
    /// <summary>Mã Block cùng loại SP.</summary>
    public string BlockNo { get; set; } = "";
    /// <summary>Mã Block hỗn hợp nhiều SP.</summary>
    public string BlockMixNo { get; set; } = "";
    /// <summary>Loại Block.</summary>
    public string BlockType { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string ProductCodeUser { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian tạo tạm.</summary>
    public string CreateTmpDTime { get; set; } = "";
    /// <summary>Người tạo tạm.</summary>
    public string CreateTmpBy { get; set; } = "";
    /// <summary>Thời gian cập nhật log.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiên sản xuất — port 1:1 InvF_ProductionSession.cs (13 cột).</summary>
public class InvFProductionSession : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiên / ca sản xuất.</summary>
    public string IF_PSNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã ca làm việc.</summary>
    public string ShiftCode { get; set; } = "";
    /// <summary>Mã lô sản xuất.</summary>
    public string LotCode { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Số lượng đầu vào.</summary>
    public double QtyInput { get; set; }
    /// <summary>Số lượng tem đã xác thực.</summary>
    public double QtyVerified { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian thực hiện cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người thực hiện cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết tem thuộc phiên sản xuất — port 1:1 InvF_ProductionSessionDtl.cs.</summary>
public class InvFProductionSessionDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiên sản xuất.</summary>
    public string IF_PSNo { get; set; } = "";
    /// <summary>Mã tem IDNo.</summary>
    public string IDNo { get; set; } = "";
    /// <summary>Mã thẻ RFID (nếu có).</summary>
    public string RFId { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Thời gian thực hiện.</summary>
    public string LogLUDTime { get; set; } = "";
    /// <summary>Người thực hiện.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Ghép Block theo phiên sản xuất — port 1:1 Map_BlockBySession.cs (12 cột).</summary>
public class MapBlockBySession : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Block.</summary>
    public string BlockNo { get; set; } = "";
    /// <summary>Mã lần tạo block theo phiên.</summary>
    public string MMSTBSNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã phiên sản xuất.</summary>
    public string IF_PSNo { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Mã kho.</summary>
    public string InvCode { get; set; } = "";
    /// <summary>Loại Block.</summary>
    public string BlockType { get; set; } = "";
    /// <summary>Kích thước Block.</summary>
    public double BlockSize { get; set; }
    /// <summary>Mã vị trí pallet/block.</summary>
    public string BlockLocalID { get; set; } = "";
    /// <summary>Số lượng nhập.</summary>
    public double QtyInput { get; set; }
    /// <summary>Số lượng tem đã ghép.</summary>
    public double QtyVerified { get; set; }
    /// <summary>Cờ cho phép thiếu tem (AddForgive = 1).</summary>
    public string FlagForgive { get; set; } = "0";
    /// <summary>Thời gian thực hiện UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người thực hiện.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tem trong Block theo phiên — port 1:1 Map_IDInBlockBySession.cs.</summary>
public class MapIdInBlockBySession : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Block.</summary>
    public string BlockNo { get; set; } = "";
    /// <summary>Mã tem IDNo.</summary>
    public string IDNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Trạng thái hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiếu lệnh xuất kho EQR — port 1:1 InvF_FrmOut.cs (24 cột).</summary>
public class InvFFrmOut : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã lệnh xuất kho.</summary>
    public string IF_FONo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Phiên bản QRCode của lệnh xuất.</summary>
    public string QRCodeVersion { get; set; } = "1.0";
    /// <summary>Mã phiếu xuất kho người dùng.</summary>
    public string IF_InvOutNoUser { get; set; } = "";
    /// <summary>Ngày xuất kho người dùng.</summary>
    public string InvOutDateUser { get; set; } = "";
    /// <summary>Mã đơn vị tiêu thụ / khách hàng.</summary>
    public string CustomerCode { get; set; } = "";
    /// <summary>Mã khách hàng hệ thống.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Tên khách hàng.</summary>
    public string CustomerName { get; set; } = "";
    /// <summary>Mã vùng tiêu thụ.</summary>
    public string MarketAreaCode { get; set; } = "";
    /// <summary>Tên vùng tiêu thụ.</summary>
    public string MarketAreaName { get; set; } = "";
    /// <summary>Mã kho xuất hàng.</summary>
    public string InvCode { get; set; } = "";
    /// <summary>Tên kho.</summary>
    public string InvName { get; set; } = "";
    /// <summary>Loại xuất kho.</summary>
    public string InvOutType { get; set; } = "";
    /// <summary>Hình thức vận chuyển.</summary>
    public string TransportType { get; set; } = "";
    /// <summary>Biển số phương tiện.</summary>
    public string LicensePlates { get; set; } = "";
    /// <summary>Thông tin bổ sung.</summary>
    public string ExInfo { get; set; } = "";
    /// <summary>Dữ liệu QRCode lệnh xuất.</summary>
    public string QRCode { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Trạng thái lệnh xuất (PENDING | APPROVE | DONE | CANCEL).</summary>
    public string FOutStatus { get; set; } = "PENDING";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết lệnh xuất kho EQR — port 1:1 InvF_FrmOutDtl.cs (12 cột).</summary>
public class InvFFrmOutDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã lệnh xuất kho.</summary>
    public string IF_FONo { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string ProductCodeUser { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Đơn vị tính.</summary>
    public string UnitCode { get; set; } = "";
    /// <summary>Số lượng.</summary>
    public double Qty { get; set; }
    /// <summary>Giá trị quy đổi.</summary>
    public double ValConvert { get; set; } = 1;
    /// <summary>Loại SP: 0=Khuyến mại, 1=Sản xuất.</summary>
    public string FlagProduct { get; set; } = "1";
    /// <summary>Trạng thái dòng chi tiết.</summary>
    public string FOutStatusDtl { get; set; } = "PENDING";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Cấu hình chế độ kỹ thuật viên hỗ trợ — port 1:1 ModeSupporter.cs.</summary>
public class ModeSupporterConfig : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tham số.</summary>
    public string ParamCode { get; set; } = "";
    /// <summary>Mô tả tham số.</summary>
    public string ParamDesc { get; set; } = "";
    /// <summary>Giá trị tham số.</summary>
    public string ParamValue { get; set; } = "";
    /// <summary>Mật khẩu xác thực Mode Supporter.</summary>
    public string SupporterPassword { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
}

/// <summary>Tổng hợp điểm tích lũy StorePoint — port 1:1 RptSvND_StorePoint.cs (24 cột).</summary>
public class RptSvNDStorePoint : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số điện thoại người dùng.</summary>
    public string PhoneNumber { get; set; } = "";
    /// <summary>Mã chương trình hệ thống sinh.</summary>
    public string ProgramNoSys { get; set; } = "";
    /// <summary>OrgID của chương trình.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã chương trình tích điểm.</summary>
    public string ProgramNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>ID người dùng.</summary>
    public string UserID { get; set; } = "";
    /// <summary>Tổng số điểm đã tích.</summary>
    public double TotalValPoint { get; set; }
    /// <summary>Tổng số điểm đã sử dụng.</summary>
    public double TotalValPointUsed { get; set; }
    /// <summary>Tổng số điểm hết hạn.</summary>
    public double TotalValPointExpired { get; set; }
    /// <summary>Tổng số điểm khả dụng.</summary>
    public double TotalValPointAvail { get; set; }
    /// <summary>Hạn sử dụng điểm.</summary>
    public string ExpiryDTime { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Cờ quà tặng (1=có chương trình đổi quà, 0=không).</summary>
    public string FlagGift { get; set; } = "1";
    /// <summary>Mã số thuế doanh nghiệp.</summary>
    public string MST { get; set; } = "";
    /// <summary>Tên doanh nghiệp.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Đường dẫn logo doanh nghiệp.</summary>
    public string NNTLogoFilePath { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductID { get; set; } = "";
    /// <summary>Mã ProductCode.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>OrgID sản phẩm.</summary>
    public string OrgID_PD { get; set; } = "";
    /// <summary>Số bảo hành.</summary>
    public string WarrantyNo { get; set; } = "";
    /// <summary>Thời điểm kích hoạt bảo hành.</summary>
    public string WarrantyDTimeUTC { get; set; } = "";
    /// <summary>Người kích hoạt.</summary>
    public string WarrantyBy { get; set; } = "";
    /// <summary>Vĩ độ GPS kích hoạt bảo hành.</summary>
    public string WarrantyGPSLat { get; set; } = "";
    /// <summary>Kinh độ GPS kích hoạt bảo hành.</summary>
    public string WarrantyGPSLong { get; set; } = "";
    /// <summary>Địa chỉ IP kích hoạt bảo hành.</summary>
    public string WarrantyIPAddress { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết giao dịch tích điểm — port 1:1 RptSvND_StorePointDtl.cs (18 cột).</summary>
public class RptSvNDStorePointDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số điện thoại người dùng.</summary>
    public string PhoneNumber { get; set; } = "";
    /// <summary>Mã chương trình hệ thống sinh.</summary>
    public string ProgramNoSys { get; set; } = "";
    /// <summary>OrgID của chương trình.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>ID sản phẩm.</summary>
    public string ProductID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số thứ tự kích hoạt bảo hành.</summary>
    public string WarrantyNo { get; set; } = "";
    /// <summary>Thời điểm kích hoạt.</summary>
    public string WarrantyDTimeUTC { get; set; } = "";
    /// <summary>Người kích hoạt.</summary>
    public string WarrantyBy { get; set; } = "";
    /// <summary>Tọa độ vĩ độ GPS.</summary>
    public string WarrantyGPSLat { get; set; } = "";
    /// <summary>Tọa độ kinh độ GPS.</summary>
    public string WarrantyGPSLong { get; set; } = "";
    /// <summary>Số điểm tích được.</summary>
    public double ValPoint { get; set; }
    /// <summary>Nội dung giao dịch.</summary>
    public string ContentType { get; set; } = "";
    /// <summary>Mã chương trình tích điểm người dùng.</summary>
    public string mlp_ProgramNo { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string mlpdl_ProductCodeUser { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string mlpdl_ProductName { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phiếu đổi điểm quà tặng — port 1:1 RptSvND_ExchangePoint.cs (17 cột).</summary>
public class RptSvNDExchangePoint : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiếu đổi điểm.</summary>
    public string ExchangeNo { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số điện thoại người đổi điểm.</summary>
    public string PhoneNumber { get; set; } = "";
    /// <summary>ID người dùng.</summary>
    public string UserID { get; set; } = "";
    /// <summary>Tổng số điểm đã quy đổi.</summary>
    public double ValUsedPoint { get; set; }
    /// <summary>Mã số thuế doanh nghiệp.</summary>
    public string MST { get; set; } = "";
    /// <summary>Tên doanh nghiệp.</summary>
    public string NNTFullName { get; set; } = "";
    /// <summary>Nội dung đổi điểm.</summary>
    public string ContentType { get; set; } = "Sử dụng điểm để đổi quà tặng";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian cập nhật log UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Sản phẩm quà tặng quy đổi điểm — port 1:1 RptSvND_ExchangePointInstProduct.cs.</summary>
public class RptSvNDExchangePointInstProduct : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiếu đổi điểm.</summary>
    public string ExchangeNo { get; set; } = "";
    /// <summary>Mã sản phẩm quà tặng.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>OrgID sản phẩm.</summary>
    public string OrgID_PD { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số lượng quà quy đổi.</summary>
    public double Qty { get; set; }
    /// <summary>Số điểm quy đổi.</summary>
    public double ValPoint { get; set; }
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string peppdt_ProductCodeUser { get; set; } = "";
    /// <summary>Tên sản phẩm quà tặng.</summary>
    public string peppdt_ProductName { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chương trình trừ điểm khi đổi quà — port 1:1 RptSvND_ExchangePointInstProgram.cs.</summary>
public class RptSvNDExchangePointInstProgram : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phiếu đổi điểm.</summary>
    public string ExchangeNo { get; set; } = "";
    /// <summary>Mã chương trình hệ thống.</summary>
    public string ProgramNoSys { get; set; } = "";
    /// <summary>OrgID chương trình.</summary>
    public string OrgID_PG { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số điểm sử dụng từ chương trình.</summary>
    public double ValPoint { get; set; }
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tiêu chuẩn đánh giá sản phẩm — port 1:1 Mst_RatingStandard.cs (11 cột).</summary>
public class MstRatingStandard : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tiêu chuẩn đánh giá.</summary>
    public string RateStandardNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên tiêu chuẩn đánh giá.</summary>
    public string RateStandardName { get; set; } = "";
    /// <summary>Mô tả tiêu chuẩn.</summary>
    public string RateStandardDesc { get; set; } = "";
    /// <summary>Mã sản phẩm gắn tiêu chuẩn.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>OrgID sản phẩm.</summary>
    public string OrgID_PD { get; set; } = "";
    /// <summary>Trọng số điểm của tiêu chuẩn.</summary>
    public double PointValue { get; set; } = 1;
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tổng hợp đánh giá sản phẩm — port 1:1 RptSvND_ProductRating.cs (16 cột).</summary>
public class RptSvNDProductRating : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>OrgID sản phẩm.</summary>
    public string OrgID_PD { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string ProductCodeUser { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Ảnh sản phẩm.</summary>
    public string ProductImagePath { get; set; } = "";
    /// <summary>Tổng số lượt đánh giá.</summary>
    public int RatingQty { get; set; }
    /// <summary>Điểm đánh giá trung bình.</summary>
    public double RatingTotalValue { get; set; }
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
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật log UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Lịch sử lần đánh giá sản phẩm — port 1:1 RptSvND_RatingTimes.cs (24 cột).</summary>
public class RptSvNDRatingTimes : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã lần đánh giá.</summary>
    public string RatingNo { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>OrgID sản phẩm.</summary>
    public string OrgID_PD { get; set; } = "";
    /// <summary>Mã sản phẩm người dùng.</summary>
    public string ProductCodeUser { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = "";
    /// <summary>Ảnh sản phẩm.</summary>
    public string ProductImagePath { get; set; } = "";
    /// <summary>ID người dùng đánh giá.</summary>
    public string UserID { get; set; } = "";
    /// <summary>ID tài khoản.</summary>
    public string AccountId { get; set; } = "";
    /// <summary>Avatar người đánh giá.</summary>
    public string UserAvatar { get; set; } = "";
    /// <summary>Tên người đánh giá.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Điểm đánh giá tổng của lần đánh giá.</summary>
    public double RatingTotalValue { get; set; }
    /// <summary>Nội dung nhận xét.</summary>
    public string Comment { get; set; } = "";
    /// <summary>Tổng số lần đánh giá của sản phẩm.</summary>
    public int pdr_RatingQty { get; set; }
    /// <summary>Kết quả đánh giá tổng hợp của sản phẩm.</summary>
    public double pdr_RatingTotalValue { get; set; }
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian cập nhật log UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật log.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Điểm đánh giá chi tiết theo từng tiêu chuẩn — port 1:1 RptSvND_RatingTimesInstStandard.cs.</summary>
public class RptSvNDRatingTimesInstStandard : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã lần đánh giá.</summary>
    public string RatingNo { get; set; } = "";
    /// <summary>Mã tiêu chuẩn đánh giá.</summary>
    public string RateStandardNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số điểm chấm cho tiêu chuẩn.</summary>
    public double RatingStandardValue { get; set; }
    /// <summary>Tên tiêu chuẩn.</summary>
    public string mrsd_RateStandardName { get; set; } = "";
    /// <summary>Trọng số tiêu chuẩn.</summary>
    public double mrsipd_PointValue { get; set; } = 1;
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chủ đề thông báo đăng ký của người dùng — port 1:1 RptSvND_UserRegisterTopic.cs.</summary>
public class RptSvNDUserRegisterTopic : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID đăng ký chủ đề.</summary>
    public string RegisterTopicID { get; set; } = "";
    /// <summary>ID người dùng.</summary>
    public string UserID { get; set; } = "";
    /// <summary>Loại chủ đề (WARRANTY | PROMO | SYSTEM).</summary>
    public string TopicType { get; set; } = "";
    /// <summary>Giá trị dữ liệu 1.</summary>
    public string DataValue1 { get; set; } = "";
    /// <summary>Giá trị dữ liệu 2.</summary>
    public string DataValue2 { get; set; } = "";
    /// <summary>Khóa chủ đề FCM/Notify.</summary>
    public string TopicKey { get; set; } = "";
    /// <summary>Mã chủ đề hệ thống.</summary>
    public string rsndurt_TopicID { get; set; } = "";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Thông báo cập nhật phiên bản ứng dụng — port 1:1 Mst_NotifyUpdVersion.cs.</summary>
public class MstNotifyUpdVersion : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã thông báo.</summary>
    public string NotifyNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Tên thông báo.</summary>
    public string NotifyName { get; set; } = "";
    /// <summary>Nội dung thông báo cập nhật.</summary>
    public string NotifyContent { get; set; } = "";
    /// <summary>Đường dẫn tải phiên bản mới.</summary>
    public string LinkUpdUrl { get; set; } = "";
    /// <summary>Phiên bản tối thiểu bắt buộc.</summary>
    public string MinVersion { get; set; } = "1.0.0";
    /// <summary>Phiên bản mới nhất hiện có.</summary>
    public string LatestVersion { get; set; } = "2.1.0";
    /// <summary>Cờ có phiên bản mới (1/0).</summary>
    public string FlagNewVersion { get; set; } = "0";
    /// <summary>Cờ bắt buộc cập nhật (1/0).</summary>
    public string FlagForcedUpdate { get; set; } = "0";
    /// <summary>Cờ bắt buộc cập nhật ngay (1/0).</summary>
    public string FlagStrongForcedUpdate { get; set; } = "0";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Nhật ký lượt tra cứu tem điện tử eTEM — port 1:1 Rpt_Inv_InventoryVerifiedIDForSearchQueryCount &amp; QueryLocation.</summary>
public class EltsEtemQueryLog : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã đối tượng ElasticSearch (ELTSObjectId).</summary>
    public string ELTSObjectId { get; set; } = "";
    /// <summary>Loại đối tượng eTEM (ELTSObjectType).</summary>
    public string ELTSObjectType { get; set; } = "";
    /// <summary>Mã hỗn hợp ElasticSearch (ELTSMixObjectId).</summary>
    public string ELTSMixObjectId { get; set; } = "";
    /// <summary>Mã tra cứu eTEM.</summary>
    public string TrackingCode { get; set; } = "";
    /// <summary>Mã tem IDNo.</summary>
    public string IDNo { get; set; } = "";
    /// <summary>Số điện thoại người tra cứu.</summary>
    public string PhoneNumber { get; set; } = "";
    /// <summary>ID người dùng tra cứu.</summary>
    public string UserID { get; set; } = "";
    /// <summary>Thời điểm tra cứu (QueryDTime).</summary>
    public string QueryDTime { get; set; } = "";
    /// <summary>Tọa độ kinh độ.</summary>
    public string MapLongitude { get; set; } = "";
    /// <summary>Tọa độ vĩ độ.</summary>
    public string MapLatitude { get; set; } = "";
    /// <summary>Vị trí địa lý.</summary>
    public string Location { get; set; } = "";
    /// <summary>Địa chỉ IP tra cứu.</summary>
    public string IPAddress { get; set; } = "";
    /// <summary>Số lần tra cứu (ValSearchCount).</summary>
    public int ValSearchCount { get; set; } = 1;
    /// <summary>Số lần tra cứu.</summary>
    public int QueryCount { get; set; } = 1;
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LogLUBy { get; set; } = "";
}

