namespace MiniGate.Models;

// ============================================================================
// Port 1:1 MobileGate Envelope, Constants, RQ/RT DTOs
// Nguồn canonical:
//   - idN.MobileGate.Common/Models/JsonResult.cs
//   - idN.MobileGate.Common/Models/WARQBase.cs, WARTBase.cs, c_K_DT_Sys.cs
//   - idN.MobileGate.Constants/Error.DMS.Chain.cs, Error.idN.InBrand.cs
// ============================================================================

public static class MgErr
{
    public const string CmSys_GatewayAuthenticateFailed = "ErridN.MobileGate.CmSys_GatewayAuthenticateFailed";
    public const string CmSys_InvalidTid = "ErridN.MobileGate.CmSys_InvalidTid";

    // InventoryController errors
    public const string InvF_InventoryIn_NotFound = "ErroriNOSInventory.InvF_InventoryIn_NotFound";
    public const string InvF_InventoryIn_InvalidStatus = "ErroriNOSInventory.InvF_InventoryIn_InvalidStatus";
    public const string InvF_InventoryIn_InvalidInput = "ErroriNOSInventory.InvF_InventoryIn_InvalidInput";
    public const string InvF_InventoryOut_NotFound = "ErroriNOSInventory.InvF_InventoryOut_NotFound";
    public const string InvF_InventoryOut_InvalidStatus = "ErroriNOSInventory.InvF_InventoryOut_InvalidStatus";
    public const string InvF_InventoryOut_InsufficientStock = "ErroriNOSInventory.InvF_InventoryOut_InsufficientStock";
    public const string InvF_InventoryOut_InvalidInput = "ErroriNOSInventory.InvF_InventoryOut_InvalidInput";
    public const string InvF_InvAudit_NotFound = "ErroriNOSInventory.InvF_InvAudit_NotFound";
    public const string InvF_InvAudit_InvalidStatus = "ErroriNOSInventory.InvF_InvAudit_InvalidStatus";
    public const string InvF_InvAudit_InvalidInput = "ErroriNOSInventory.InvF_InvAudit_InvalidInput";
    public const string InvF_MoveOrd_NotFound = "ErroriNOSInventory.InvF_MoveOrd_NotFound";
    public const string InvF_MoveOrd_InvalidStatus = "ErroriNOSInventory.InvF_MoveOrd_InvalidStatus";
    public const string InvF_MoveOrd_InvalidInput = "ErroriNOSInventory.InvF_MoveOrd_InvalidInput";

    // InBrandController errors
    public const string InBrand_IDNoNotFound = "ErroriNOSInBrand.Inv_InventoryVerifiedID_NotFound";
    public const string InBrand_InvalidPIN = "ErroriNOSInBrand.InvID_InvalidPIN";
    public const string InBrand_WarrantyAlreadyActivated = "ErroriNOSInBrand.InvID_WarrantyAlreadyActivated";
    public const string InBrand_DuplicateIDInBox = "ErroriNOSInBrand.Map_IDInBox_DuplicateIDNo";
    public const string InBrand_BoxNotFound = "ErroriNOSInBrand.Map_IDInBox_BoxNotFound";
    public const string InBrand_InvalidInput = "ErroriNOSInBrand.InvalidInput";
    public const string InBrand_AlreadySoldOrOut = "ErroriNOSInBrand.Inv_InventoryVerifiedID_AlreadyOut";
    public const string InBrand_InOutNotFound = "ErroriNOSInBrand.Inv_VerifiedIDInOut_NotFound";
    public const string InBrand_InOutAlreadyCancelled = "ErroriNOSInBrand.Inv_VerifiedIDInOut_AlreadyCancelled";
    public const string InBrand_BlockNotFound = "ErroriNOSInBrand.Map_Block_NotFound";
    public const string InBrand_DeviceNotFound = "ErridInBrand.Mst_Device_NotFound";
    public const string InBrand_NetworkNotFound = "ErridInBrand.MstSv_Mst_Network_NotFound";

    // Wave 2: EQRController & QRBrandController errors
    public const string GenTimes_NotFound = "ErroriNOSInBrand.Inv_GenTimes_NotFound";
    public const string InvID_AddMultiFailed = "ErroriNOSInBrand.Inv_InventoryVerifiedID_AddMultiFailed";
    public const string Box_NotFound = "ErroriNOSInBrand.Box_NotFound";
    public const string InvID_ListEmpty = "ErroriNOSInBrand.InvID_ListEmpty";
    public const string InvID_NotIN = "ErroriNOSInBrand.InvID_NotIN";
    public const string InvID_NotFound = "ErroriNOSInBrand.InvID_NotFound";
    public const string Pack_Block_SamePrd_NotFound = "ErridInBrand.WAS_Pack_Block_SamePrd_Get";
    public const string Pack_Block_MixPrd_NotFound = "ErridInBrand.WAS_Pack_Block_MixPrd_Get";
    public const string FrmOut_NotFound = "ErridInBrand.WAS_InvF_FrmOut_Get";
    public const string FrmOut_InvalidStatus = "ErridInBrand.WAS_InvF_FrmOut_UpdateStatus";
    public const string ModeSupporter_InvalidPassword = "WAS_ModeSupporter_CheckInfo";
    public const string StorePoint_NotFound = "ErridInBrand.WAS_RptSvND_StorePoint_Get";
    public const string ExchangePoint_NotFound = "ErridInBrand.WAS_RptSvND_ExchangePoint_Get";
    public const string ProductRating_NotFound = "ErridInBrand.WAS_RptSvND_ProductRating_Get";
    public const string RatingTimes_NotFound = "ErridInBrand.WAS_RptSvND_RatingTimes_Update";
    public const string ProductionSession_Invalid = "ErroriNOSDMS.WAS_Inbrand_InvF_ProductionSession_Add";
    public const string BlockBySession_Invalid = "ErroriNOSDMS.WAS_Map_BlockBySession_Add";
}

/// <summary>Port 1:1 JsonResult.cs — FieldError.</summary>
public class MgFieldError
{
    public object? FieldName { get; set; }
    public object? ErrorMessage { get; set; }
}

/// <summary>Port 1:1 JsonResult.cs — ErrorData.</summary>
public class MgErrorData
{
    public string? ErrorCode { get; set; }
    public object? Message { get; set; }
    public List<MgFieldError>? FieldError { get; set; }
    public object? Trace { get; set; }
}

/// <summary>Port 1:1 JsonResult.cs — JsonResultEntry (10 thành viên).</summary>
public class MgJsonResultEntry
{
    public bool Success { get; set; } = true;
    public int ErrorCode { get; set; }
    public object[] Messages { get; set; } = Array.Empty<object>();
    public object? Model { get; set; }
    public object? Data { get; set; }
    public object? Detail { get; set; }
    public object? ErrorData { get; set; } = new MgErrorData();
    public object? RedirectUrl { get; set; }
    public bool RedirectToOpener { get; set; } = true;
    public MgFieldError[] FieldErrors { get; set; } = Array.Empty<MgFieldError>();

    public MgJsonResultEntry SetFailed() { Success = false; return this; }
    public MgJsonResultEntry SetSuccess() { Success = true; return this; }
    public MgJsonResultEntry AddFieldError(object? fieldName, object? message)
    {
        Success = false;
        FieldErrors = FieldErrors.Concat(new[] { new MgFieldError { FieldName = fieldName, ErrorMessage = message } }).ToArray();
        return this;
    }
}

public class Mg_c_K_DT_SysInfo
{
    public string? Tid { get; set; }
    public string? DigitalSignature { get; set; }
    public string? ErrorCode { get; set; }
    public string? FlagCompress { get; set; }
    public string? FlagEncrypt { get; set; }
    public string? FlagWarning { get; set; }
    public string? Remark { get; set; }
}

public class Mg_c_K_DT_SysError
{
    public string? PCode { get; set; }
    public string? PVal { get; set; }
}

public class Mg_c_K_DT_SysWarning
{
    public string? WCode { get; set; }
    public string? WMessage { get; set; }
}

public class Mg_c_K_DT_Sys
{
    public List<Mg_c_K_DT_SysInfo> Lst_c_K_DT_SysInfo { get; set; } = new();
    public List<Mg_c_K_DT_SysError> Lst_c_K_DT_SysError { get; set; } = new();
    public List<Mg_c_K_DT_SysWarning> Lst_c_K_DT_SysWarning { get; set; } = new();
}

public class MgMySummaryTable
{
    public int MyIdx { get; set; }
    public int MyCount { get; set; }
    public int MyTotal { get; set; }
}

/// <summary>Port 1:1 WARQBase.cs (21 thành viên).</summary>
public class MgWARQBase
{
    public string? Tid { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? TokenID { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? UtcOffset { get; set; }
    public string? GwUserCode { get; set; }
    public string? GwPassword { get; set; }
    public string? WAUserCode { get; set; }
    public string? WAUserPassword { get; set; }
    public string? WAUserCodeActual { get; set; }
    public string? FlagIsDelete { get; set; }
    public string? FlagAppr { get; set; }
    public string? FuncType { get; set; }
    public string? Ft_RecordStart { get; set; }
    public string? Ft_RecordCount { get; set; }
    public string? Ft_WhereClause { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public string? pageIndex { get; set; }
    public string? pageSize { get; set; }
    public string? AppVersion { get; set; }
}

/// <summary>Port 1:1 WARTBase.cs.</summary>
public class MgWARTBase
{
    public Mg_c_K_DT_Sys c_K_DT_Sys { get; set; } = new();
    public MgMySummaryTable? MySummaryTable { get; set; }
}

// ============================================================================
// InventoryController RQ / RT DTOs
// ============================================================================

public class MgRQ_InvF_InventoryIn : MgWARQBase
{
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? invInNo { get; set; }
    public string? customerCode { get; set; }
    public string? invInStatus { get; set; }
    public string? productKeyword { get; set; }
    public string? Rt_Cols_InvF_InventoryIn { get; set; }
    public string? Rt_Cols_InvF_InventoryInDtl { get; set; }
    public string? Rt_Cols_InvF_InventoryInInstLot { get; set; }
    public string? Rt_Cols_InvF_InventoryInInstSerial { get; set; }
    public string? Rt_Cols_InvF_InventoryInQR { get; set; }
    public InvFInventoryIn? InvF_InventoryIn { get; set; }
    public List<InvFInventoryInDtl>? Lst_InvF_InventoryInDtl { get; set; }
    public List<InvFInventoryInInstLot>? Lst_InvF_InventoryInInstLot { get; set; }
    public List<InvFInventoryInInstSerial>? Lst_InvF_InventoryInInstSerial { get; set; }
    public List<InvFInventoryInQR>? Lst_InvF_InventoryInQR { get; set; }
}

public class MgRT_InvF_InventoryIn : MgWARTBase
{
    public List<InvFInventoryIn> Lst_InvF_InventoryIn { get; set; } = new();
    public List<InvFInventoryInDtl> Lst_InvF_InventoryInDtl { get; set; } = new();
    public List<InvFInventoryInInstLot> Lst_InvF_InventoryInInstLot { get; set; } = new();
    public List<InvFInventoryInInstSerial> Lst_InvF_InventoryInInstSerial { get; set; } = new();
    public List<InvFInventoryInQR> Lst_InvF_InventoryInQR { get; set; } = new();
}

public class MgRQ_InvF_InventoryOut : MgWARQBase
{
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? invOutNo { get; set; }
    public string? customerCode { get; set; }
    public string? invOutStatus { get; set; }
    public string? productKeyword { get; set; }
    public string? Rt_Cols_InvF_InventoryOut { get; set; }
    public string? Rt_Cols_InvF_InventoryOutDtl { get; set; }
    public string? Rt_Cols_InvF_InventoryOutInstLot { get; set; }
    public string? Rt_Cols_InvF_InventoryOutInstSerial { get; set; }
    public string? Rt_Cols_InvF_InventoryOutQR { get; set; }
    public InvFInventoryOut? InvF_InventoryOut { get; set; }
    public List<InvFInventoryOutDtl>? Lst_InvF_InventoryOutDtl { get; set; }
    public List<InvFInventoryOutInstLot>? Lst_InvF_InventoryOutInstLot { get; set; }
    public List<InvFInventoryOutInstSerial>? Lst_InvF_InventoryOutInstSerial { get; set; }
    public List<InvFInventoryOutQR>? Lst_InvF_InventoryOutQR { get; set; }
}

public class MgRT_InvF_InventoryOut : MgWARTBase
{
    public List<InvFInventoryOut> Lst_InvF_InventoryOut { get; set; } = new();
    public List<InvFInventoryOutDtl> Lst_InvF_InventoryOutDtl { get; set; } = new();
    public List<InvFInventoryOutInstLot> Lst_InvF_InventoryOutInstLot { get; set; } = new();
    public List<InvFInventoryOutInstSerial> Lst_InvF_InventoryOutInstSerial { get; set; } = new();
    public List<InvFInventoryOutQR> Lst_InvF_InventoryOutQR { get; set; } = new();
}

public class MgRQ_InvF_InvAudit : MgWARQBase
{
    public string? productKeyword { get; set; }
    public string? invAudNo { get; set; }
    public string? invCodeAudit { get; set; }
    public string? invAuditStatus { get; set; }
    public string? createDateFrom { get; set; }
    public string? createDateTo { get; set; }
    public string? strInvF_InvAudit { get; set; }
    public InvFInvAudit? InvF_InvAudit { get; set; }
    public List<InvFInvAuditDtl>? Lst_InvF_InvAuditDtl { get; set; }
    public List<InvFInvAuditInstLot>? Lst_InvF_InvAuditInstLot { get; set; }
    public List<InvFInvAuditInstSerial>? Lst_InvF_InvAuditInstSerial { get; set; }
}

public class MgRT_InvF_InvAudit : MgWARTBase
{
    public List<InvFInvAudit> Lst_InvF_InvAudit { get; set; } = new();
    public List<InvFInvAuditDtl> Lst_InvF_InvAuditDtl { get; set; } = new();
    public List<InvFInvAuditInstLot> Lst_InvF_InvAuditInstLot { get; set; } = new();
    public List<InvFInvAuditInstSerial> Lst_InvF_InvAuditInstSerial { get; set; } = new();
}

public class MgRQ_InvF_MoveOrd : MgWARQBase
{
    public string? productCodeUser { get; set; }
    public string? invCodeIn { get; set; }
    public string? invCodeOut { get; set; }
    public string? iFMONo { get; set; }
    public string? iFMOStatus { get; set; }
    public string? createDateFrom { get; set; }
    public string? createDateTo { get; set; }
    public string? strInvF_MoveOrd { get; set; }
    public string? strLst_InvF_MoveOrdDtl { get; set; }
    public string? strLst_InvF_MoveOrdInstLot { get; set; }
    public string? strLst_InvF_MoveOrdInstSerial { get; set; }
    public InvFMoveOrd? InvF_MoveOrd { get; set; }
    public List<InvFMoveOrdDtl>? Lst_InvF_MoveOrdDtl { get; set; }
    public List<InvFMoveOrdInstLot>? Lst_InvF_MoveOrdInstLot { get; set; }
    public List<InvFMoveOrdInstSerial>? Lst_InvF_MoveOrdInstSerial { get; set; }
}

public class MgRT_InvF_MoveOrd : MgWARTBase
{
    public List<InvFMoveOrd> Lst_InvF_MoveOrd { get; set; } = new();
    public List<InvFMoveOrdDtl> Lst_InvF_MoveOrdDtl { get; set; } = new();
    public List<InvFMoveOrdInstLot> Lst_InvF_MoveOrdInstLot { get; set; } = new();
    public List<InvFMoveOrdInstSerial> Lst_InvF_MoveOrdInstSerial { get; set; } = new();
}

public class MgRQ_Mst_Inventory : MgWARQBase
{
    public string? invCode { get; set; }
    public string? flagInOut { get; set; }
    public string? FlagActive { get; set; }
    public string? invKeyword { get; set; }
}

public class MgRQ_Mst_InvOutType : MgWARQBase
{
    public string? invOutType { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_Inv_Balance : MgWARQBase
{
    public string? productCode { get; set; }
    public string? invCode { get; set; }
    public string? productLotNo { get; set; }
    public string? productGrpCode { get; set; }
    public string? reportDate { get; set; }
    public string? dateFrom { get; set; }
    public string? dateTo { get; set; }
    public string? strRQ { get; set; }
}

public class MgRQ_Mst_Product : MgWARQBase
{
    public string? productLevelSys { get; set; }
    public string? invCode { get; set; }
    public string? productCodeBase { get; set; }
    public string? productCode { get; set; }
    public string? productType { get; set; }
    public string? lstProductCode { get; set; }
    public string? flagBuy { get; set; }
    public string? flagSell { get; set; }
    public string? productKeyword { get; set; }
    public string? productGrpCode { get; set; }
}

public class MgRQ_Mst_Customer : MgWARQBase
{
    public string? customerKeyword { get; set; }
    public string? flagSupplier { get; set; }
    public string? flagEndUser { get; set; }
    public string? flagDealer { get; set; }
}

public class MgRQ_DmsOrder : MgWARQBase
{
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? fromApprDate { get; set; }
    public string? toApprDate { get; set; }
    public string? apprDTimeFrom { get; set; }
    public string? apprDTimeTo { get; set; }
    public string? orderDLNoSys { get; set; }
    public string? orderSRNoSys { get; set; }
    public string? orderSONoSys { get; set; }
    public string? orderNoSys { get; set; }
    public string? productName { get; set; }
    public string? productCodeUser { get; set; }
    public string? productCode { get; set; }
    public string? orderStatus { get; set; }
    public string? roNo { get; set; }
    public string? roNoSys { get; set; }
}

public class MgRT_Seq_Common : MgWARTBase
{
    public List<string> Lst_SeqCode { get; set; } = new();
}

// ============================================================================
// InBrandController RQ / RT DTOs
// ============================================================================

public class MgRQ_Inv_GenTimes : MgWARQBase
{
    public string? genTimesNo { get; set; }
    public string? productCode { get; set; }
    public string? qrType { get; set; }
    public string? status { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? Rt_Cols_Inv_GenTimes { get; set; }
}

public class MgRQ_Inv_InventoryVerifiedID : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? PalletNo { get; set; }
    public string? GenTimesNo { get; set; }
    public string? ProductCode { get; set; }
    public string? CustomerCode { get; set; }
    public string? Status { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public string? ObjectMixCode { get; set; }
    public string? ObjectQRMix { get; set; }
    public string? InvOutCode { get; set; }
    public string? InvCode { get; set; }
    public string? Keyword { get; set; }
    public string? ProductCodeCombo { get; set; }
    public string? strProductionDTimeUTC { get; set; }
    public string? ProductionDTimeUTC { get; set; }
    public string? strLstInvInventoryVerifiedID { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
}

public class MgRQ_Inv_InventoryVerifiedID_OutInv : MgWARQBase
{
    public string? MST { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? IVerifiedIDInOutNo { get; set; }
    public string? FormOutType { get; set; }
    public string? InvOutType { get; set; }
    public string? InvCode { get; set; }
    public string? InvOutCode { get; set; }
    public string? ProductionDate { get; set; }
    public string? ShiftInCode { get; set; }
    public string? ProductionLotNo { get; set; }
    public string? ProductCode { get; set; }
    public string? BoxNo { get; set; }
    public string? BlockNo { get; set; }
    public string? PlateNo { get; set; }
    public string? MoocNo { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhoneNo { get; set; }
    public string? AgentCode { get; set; }
    public string? CustomerName { get; set; }
    public string? Remark { get; set; }
    public string? OrgID_Customer { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerAddress { get; set; }
    public string? UserKCS { get; set; }
    public string? RefNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefType { get; set; }
    public string? TransportType { get; set; }
    public string? ReceivePlace { get; set; }
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? strLstInvInventoryVerifiedID { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public string? lst_InvVerifiedIDInOut { get; set; }
    public string? lst_InventoryGenBox { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
    public List<InvVerifiedIDInOut>? Lst_Inv_VerifiedIDInOut { get; set; }
}

public class MgRQ_Inv_InvVerifiedID_ActivateSales : MgWARQBase
{
    public string? IVerifiedIDInOutNo { get; set; }
    public string? IDNo { get; set; }
    public string? OrgID_Product { get; set; }
    public string? ProductCode { get; set; }
    public string? SalesDTime { get; set; }
    public string? OrgID_Customer { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? QtyPlanT { get; set; }
    public string? QtyVerified { get; set; }
    public string? QtyPlan { get; set; }
    public string? PackageDate { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
}

public class MgRQ_InvID_UpdWarrantyDateStartFromPIN : MgWARQBase
{
    public string? pin { get; set; }
    public string? idNo { get; set; }
    public string? dealerNameUser { get; set; }
    public string? phoneNoUser { get; set; }
    public string? ipAddress { get; set; }
    public string? MapLongitude { get; set; }
    public string? MapLatitude { get; set; }
    public string? UserId { get; set; }
}

public class MgRQ_Map_IDInBox : MgWARQBase
{
    public string? DeviceID { get; set; }
    public string? FlagIsCheckDev { get; set; }
    public string? FlagMerge { get; set; }
    public string? ID_No { get; set; }
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? RefBoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Map_IDInBox { get; set; }
    public MapIDInBox? Map_IDInBox { get; set; }
    public List<MapIDInBox>? Lst_Map_IDInBox { get; set; }
}

public class MgRQ_Map_Block : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Map_Block { get; set; }
    public MapBlock? Map_Block { get; set; }
    public List<MapIDInBox>? Lst_Map_IDInBox { get; set; }
}

public class MgRQ_Map_StampPairHist : MgWARQBase
{
    public string? strRQ_Map_StampPairHist { get; set; }
    public MapStampPairHist? Map_StampPairHist { get; set; }
    public List<MapStampPairHist>? Lst_Map_StampPairHist { get; set; }
}

public class MgRQ_Map_ID_RFId : MgWARQBase
{
    public string? strRQ_Map_ID_RFId { get; set; }
    public string? ShiftCode { get; set; }
    public string? IDNo { get; set; }
    public string? RFId { get; set; }
    public List<MapIDRFId>? Lst_Map_ID_RFId { get; set; }
}

public class MgRQ_InvF_BrokenStamp : MgWARQBase
{
    public string? IF_BSNo { get; set; }
    public string? brokenStampNo { get; set; }
    public string? workShopCode { get; set; }
    public string? invCode { get; set; }
    public string? productCode { get; set; }
    public string? strRQ_InvF_BrokenStamp { get; set; }
    public InvFBrokenStamp? InvF_BrokenStamp { get; set; }
    public List<InvFBrokenStampDtl>? Lst_InvF_BrokenStampDtl { get; set; }
    public List<string>? Lst_IDNo { get; set; }
}

public class MgRQ_Seq_Common : MgWARQBase
{
    public string? SequenceType { get; set; }
    public string? Param_Prefix { get; set; }
    public string? Param_Postfix { get; set; }
}

public class MgRQ_Device : MgWARQBase
{
    public string? DeviceID { get; set; }
    public string? NetworkIDFilter { get; set; }
}

// ============================================================================
// Wave 2: EQRController & QRBrandController RQ DTOs
// ============================================================================

public class MgRQ_Inv_InvVerifiedID_GetStatusQR : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? PalletNo { get; set; }
    public string? ObjectMixCode { get; set; }
    public string? ObjectQRMix { get; set; }
}

public class MgRQ_Mst_NNT : MgWARQBase
{
    public string? MST { get; set; }
    public string? DLCode { get; set; }
    public string? nntKeyword { get; set; }
}

public class MgRQ_Invoice_Invoice : MgWARQBase
{
    public string? invoiceCode { get; set; }
    public string? CustomerCode { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public InvoiceInvoice? Invoice_Invoice { get; set; }
}

public class MgRQ_DVP_Pack_Block_SamePrd : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BlockNo { get; set; }
    public string? BoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public double? Qty { get; set; }
    public string? strRQ_Pack_Block_SamePrd { get; set; }
    public DvpPackBlockSamePrd? Pack_Block_SamePrd { get; set; }
    public List<DvpPackIdInBox>? Lst_Pack_IDInBox { get; set; }
}

public class MgRQ_DVP_Pack_Block_MixPrd : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BlockMixNo { get; set; }
    public string? BoxNo { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Pack_Block_MixPrd { get; set; }
    public DvpPackBlockMixPrd? Pack_Block_MixPrd { get; set; }
    public List<DvpPackIdInBox>? Lst_Pack_IDInBlockMixPrd { get; set; }
}

public class MgRQ_DVP_Inv_StampGeneral_OutInv : MgWARQBase
{
    public string? MST { get; set; }
    public string? IF_InvOutNo_User { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? InvOutType { get; set; }
    public string? InvCodeOut { get; set; }
    public string? LotNo { get; set; }
    public string? CustomerCode { get; set; }
    public string? InvOutDTime { get; set; }
    public string? Remark { get; set; }
    public string? ProductCode { get; set; }
    public string? AreaCode { get; set; }
    public string? lst_InvStampGeneral { get; set; }
    public string? lst_InvStampGeneralInOut { get; set; }
    public string? lst_InvInventoryGenBox { get; set; }
    public InvVerifiedIDInOut? Inv_StampGeneralInOut { get; set; }
    public List<InvVerifiedIDInOut>? Lst_Inv_StampGeneralInOut { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_StampGeneral { get; set; }
}

public class MgRQ_DVP_InvF_InventoryOut : MgWARQBase
{
    public string? strRQ_InvF_InventoryOut { get; set; }
    public InvFInventoryOut? InvF_InventoryOut { get; set; }
    public List<InvFInventoryOutDtl>? Lst_InvF_InventoryOutDtl { get; set; }
    public List<InvFInventoryOutInstSerial>? Lst_InvF_InventoryOutInstSerial { get; set; }
}

public class MgRQ_InvF_ProductionSession : MgWARQBase
{
    public string? strRQ_InvF_ProductionSession { get; set; }
    public InvFProductionSession? InvF_ProductionSession { get; set; }
    public List<InvFProductionSessionDtl>? Lst_InvF_ProductionSessionDtl { get; set; }
    public List<InvFProductionSessionDtl>? Lst_InvF_ProductionSessionInst { get; set; }
}

public class MgRQ_Map_BlockBySession : MgWARQBase
{
    public string? strRQ_Map_BlockBySession { get; set; }
    public MapBlockBySession? Map_BlockBySession { get; set; }
    public List<MapIdInBlockBySession>? Lst_Map_IDInBlockBySession { get; set; }
}

public class MgRQ_ModeSupporter : MgWARQBase
{
    public string? strRQ_ModeSupporter { get; set; }
    public string? SupporterPassword { get; set; }
    public ModeSupporterConfig? ModeSupporter { get; set; }
}

public class MgRQ_InvF_FrmOut : MgWARQBase
{
    public string? FromDTime { get; set; }
    public string? ToDTime { get; set; }
    public string? FOutStatus { get; set; }
    public string? IF_FONo { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? strRQ_InvF_FrmOut { get; set; }
    public InvFFrmOut? InvF_FrmOut { get; set; }
    public List<InvFFrmOutDtl>? Lst_InvF_FrmOutDtl { get; set; }
}

public class MgRQ_RptSvND_StorePoint : MgWARQBase
{
    public string? UserId { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProgramNoSys { get; set; }
    public RptSvNDStorePoint? RptSvND_StorePoint { get; set; }
}

public class MgRQ_RptSvND_ExchangePoint : MgWARQBase
{
    public string? UserId { get; set; }
    public string? ExchangeNo { get; set; }
    public RptSvNDExchangePoint? RptSvND_ExchangePoint { get; set; }
}

public class MgRQ_Mst_RatingStandard : MgWARQBase
{
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
}

public class MgRQ_RptSvND_ProductRating : MgWARQBase
{
    public string? UserId { get; set; }
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
}

public class MgRQ_RptSvND_RatingTimes : MgWARQBase
{
    public string? UserId { get; set; }
    public string? UserAvatar { get; set; }
    public string? UserName { get; set; }
    public string? RatingNo { get; set; }
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
    public double? RatingTotalValue { get; set; }
    public string? Comment { get; set; }
    public string? Remark { get; set; }
    public string? strRatingTimes { get; set; }
    public string? lst_RatingTimesInstStandard { get; set; }
    public RptSvNDRatingTimes? RptSvND_RatingTimes { get; set; }
    public List<RptSvNDRatingTimesInstStandard>? Lst_RptSvND_RatingTimesInstStandard { get; set; }
}

public class MgRQ_ELTS_eTEM_Search : MgWARQBase
{
    public string? URI { get; set; }
    public string? ProdID { get; set; }
    public string? PIN { get; set; }
    public string? Box { get; set; }
    public string? Carton { get; set; }
    public string? tx { get; set; }
    public string? PhoneNumber { get; set; }
    public string? MapLongitude { get; set; }
    public string? MapLatitude { get; set; }
    public string? Location { get; set; }
    public string? FlagIncreaseQueryCount { get; set; }
    public string? UserID { get; set; }
}

public class MgRQ_RptSvND_UserRegisterTopic : MgWARQBase
{
    public string? UserID { get; set; }
}

public class MgRQ_Mst_NotifyUpdVersion : MgWARQBase
{
    public string? NotifyNo { get; set; }
}
