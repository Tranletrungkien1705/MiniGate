namespace MiniGate.Models;

// ============================================================================
// WAVE 12 FINAL DTOs, Canonical Error Constants & Shared Helpers
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Constants\Error.*.cs
//                  D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

/// <summary>Hằng số mã lỗi canonical V10 cho 11 controller Wave 12 (0 mã lỗi bịa).</summary>
public static class MgErrW12
{
    // ReportController (Error.idN.TVAN.cs)
    public const string WAS_Rpt_InvoiceInvoice_ResultUsed = "ErridNTVAN.WAS_Rpt_InvoiceInvoice_ResultUsed";
    public const string WAS_Rpt_InvoiceForDashboard = "ErridNTVAN.WAS_Rpt_InvoiceForDashboard";
    public const string WAS_Rpt_InvoiceSummary_01 = "ErridNTVAN.WAS_Rpt_InvoiceSummary_01";

    // ReportServerController (Error.idN.TVANMasterServer.cs & Error.DMS.Chain.cs)
    public const string WAS_RptSv_Invoice_Invoice_Get = "ErridNTVAN.WAS_RptSv_Invoice_Invoice_Get";
    public const string WAS_Mst_NNT_Get = "ErridNTVAN.WAS_Mst_NNT_Get";
    public const string WAS_MstSv_Inos_Org_Get = "ErridNTVAN.WAS_MstSv_Inos_Org_Get";
    public const string WAS_MstSv_Inos_User_Get = "ErridNTVAN.WAS_MstSv_Inos_User_Get";

    // RptSvInosLicOrderCommissionController (Error.idN.TVANReportServer.cs & Error.idN.TVANMasterServer.cs)
    public const string WAS_RptSv_InosLicOrder_Commission = "ErridNTVAN.WAS_RptSv_InosLicOrder_Commission";
    public const string RptSv_InosLicOrder_Commission_CheckDB_OrderIdNotFound = "ErridNTVAN.WAS_RptSv_InosLicOrder_Commission";
    public const string RptSv_InosLicOrder_Commission_CheckDB_OrderIdExist = "ErridNTVAN.RptSv_InosLicOrder_Commission_CheckDB_OrderIdExist";
    public const string RptSv_InosLicOrder_Commission_CheckDB_CheckDB_OrderIdStatusNotMatched = "ErridNTVAN.RptSv_InosLicOrder_Commission_CheckDB_CheckDB_OrderIdStatusNotMatched";
    public const string WAS_RptSv_InosLicOrder_Commission_Approve = "ErridNTVAN.WAS_RptSv_InosLicOrder_Commission_Approve";
    public const string RptSv_InosLicOrder_Commission_Approve_TblInvalid = "ErridNTVAN.RptSv_InosLicOrder_Commission_Approve_Input_RptSv_InosLicOrder_CommissionTblInvalid";
    public const string WAS_RptSv_InosLicOrder_Commission_Save = "ErridNTVAN.WAS_RptSv_InosLicOrder_Commission_Save";
    public const string RptSv_InosLicOrder_Commission_SaveX_TblInvalid = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Input_RptSv_InosLicOrder_CommissionTblInvalid";
    public const string RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter1 = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter1";
    public const string RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter2 = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter2";
    public const string RptSv_InosLicOrder_Commission_SaveX_Invalid_iCommissionTelesale = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Invalid_iCommissionTelesale";
    public const string RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionConsultants = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionConsultants";
    public const string RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionImplementer = "ErridNTVAN.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionImplementer";
    public const string WAS_RptSv_InosLicOrder_Commission_Update = "ErridNTVAN.WAS_RptSv_InosLicOrder_Commission_Update";
    public const string RptSv_InosLicOrder_Commission_Update_InvalidRemark = "ErridNTVAN.RptSv_InosLicOrder_Commission_Update_InvalidRemark";

    // RptSvRptInvoiceSummary01Controller (Error.idN.TVANReportServer.cs)
    public const string WAS_RptSv_Rpt_InvoiceSummary_01_Add = "ErridNTVAN.WAS_RptSv_Rpt_InvoiceSummary_01_Add";
    public const string WAS_RptSv_Rpt_InvoiceSummary_01_Get = "ErridNTVAN.WAS_RptSv_Rpt_InvoiceSummary_01_Get";
    public const string RptSv_Rpt_InvoiceSummary_01_Add_InvalidMonth = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMonth";
    public const string RptSv_Rpt_InvoiceSummary_01_Add_InvalidMST = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMST";
    public const string RptSv_Rpt_InvoiceSummary_01_Add_InvalidFormNo = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidFormNo";
    public const string RptSv_Rpt_InvoiceSummary_01_Add_InvalidSign = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidSign";
    public const string RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthExist = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthExist";

    // OSInosController (Error.idN.TVANMasterServer.cs & Error.idN.TVANReportServer.cs)
    public const string WAS_OS_Inos_Package_Get = "ErridNTVAN.WAS_OS_Inos_Package_Get";
    public const string WAS_RptSv_OS_Inos_Package_Get = "ErridNTVAN.WAS_RptSv_OS_Inos_Package_Get";
    public const string WAS_OS_Inos_Org_GetMyOrgList = "ErridNTVAN.WAS_OS_Inos_Org_GetMyOrgList";
    public const string WAS_OS_Inos_OrgLicense_GetAndSave = "ErridNTVAN.WAS_OS_Inos_OrgLicense_GetAndSave";
    public const string WAS_OS_Inos_OrgSolution_GetAndSave = "ErridNTVAN.WAS_OS_Inos_OrgSolution_GetAndSave";
    public const string WAS_OS_Inos_Org_Create = "ErridNTVAN.WAS_OS_Inos_Org_Create";
    public const string OS_Inos_Org_Create = "ErridNTVAN.OS_Inos_Org_Create";
    public const string WAS_OS_Inos_SendEmailVerificationEmail = "ErridNTVAN.WAS_OS_Inos_SendEmailVerificationEmail";
    public const string Inos_AccountService_SendEmailVerificationEmail = "ErridNTVAN.Inos_AccountService_SendEmailVerificationEmail";
    public const string WAS_OS_Inos_VerifyEmail = "ErridNTVAN.WAS_OS_Inos_VerifyEmail";
    public const string Inos_AccountService_VerifyEmail = "ErridNTVAN.Inos_AccountService_VerifyEmail";
    public const string WAS_OS_Inos_User_Create = "ErridNTVAN.WAS_OS_Inos_User_Create";
    public const string Inos_AccountService_CreateUser = "ErridNTVAN.Inos_AccountService_CreateUser";
    public const string WAS_OS_Inos_OrderService_GetDiscountCode = "ErridNTVAN.WAS_OS_Inos_OrderService_GetDiscountCode";
    public const string WAS_RptSv_OS_Inos_OrderService_GetDiscountCode = "ErridNTVAN.WAS_RptSv_OS_Inos_OrderService_GetDiscountCode";
    public const string Inos_OrderService_GetDiscountCode = "ErridNTVAN.Inos_OrderService_GetDiscountCode";
    public const string WAS_OS_Inos_OrderService_CreateOrder = "ErridNTVAN.WAS_OS_Inos_OrderService_CreateOrder";
    public const string WAS_RptSv_OS_Inos_OrderService_CreateOrder = "ErridNTVAN.WAS_RptSv_OS_Inos_OrderService_CreateOrder";
    public const string Inos_OrderService_CreateOrder = "ErridNTVAN.Inos_OrderService_CreateOrder";
    public const string WAS_OS_Inos_OrderService_CheckOrderStatus = "ErridNTVAN.WAS_OS_Inos_OrderService_CheckOrderStatus";
    public const string WAS_RptSv_OS_Inos_OrderService_CheckOrderStatus = "ErridNTVAN.WAS_RptSv_OS_Inos_OrderService_CheckOrderStatus";
    public const string Inos_OrderService_CheckOrderStatus = "ErridNTVAN.Inos_OrderService_CheckOrderStatus";

    // OSSysController (Error.idN.TVANMasterServer.cs)
    public const string WAS_OS_Sys_AT_3A_Invoice_Delete = "ErridNTVAN.WAS_OS_Sys_AT_3A_Invoice_Delete";

    // OS3A_TVAN_InvoiceInvoiceController (Error.idN.TVAN.cs)
    public const string WAS_OS3A_TVAN_InvoiceInvoice_Get = "ErridNTVAN.WAS_OS3A_TVAN_InvoiceInvoice_Get";
    public const string WAS_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite = "ErridNTVAN.WAS_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite";

    // OSInvoiceInvoiceTempController (Error.idN.TVAN.cs)
    public const string WAS_OS_Invoice_InvoiceTemp_Save = "ErridNTVAN.WAS_OS_Invoice_InvoiceTemp_Save";
    public const string WAS_OS_Invoice_InvoiceTemp_Get = "ErridNTVAN.WAS_OS_Invoice_InvoiceTemp_Get";
    public const string WAS_OS_Invoice_InvoiceTemp_Delete = "ErridNTVAN.WAS_OS_Invoice_InvoiceTemp_Delete";
    public const string WAS_OS_Invoice_InvoiceTemp_UpdMultiSignStatus = "ErridNTVAN.WAS_OS_Invoice_InvoiceTemp_UpdMultiSignStatus";
    public const string OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound";
    public const string OS_Invoice_InvoiceTemp_SaveX_Input_InvoiceTblNotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_SaveX_Input_InvoiceTblNotFound";
    public const string OS_Invoice_InvoiceTemp_SaveX_Input_InvoiceTblInvalid = "ErridNTVAN.OS_Invoice_InvoiceTemp_SaveX_Input_InvoiceTblInvalid";
    public const string OS_Invoice_InvoiceTemp_SaveX_InvalidInvoiceCode = "ErridNTVAN.OS_Invoice_InvoiceTemp_SaveX_InvalidInvoiceCode";
    public const string OS_Invoice_InvoiceTemp_SaveX_StatusNotMatched = "ErridNTVAN.OS_Invoice_InvoiceTemp_SaveX_StatusNotMatched";
    public const string OS_Invoice_InvoiceTemp_SaveX_Invalid_TempInvoice_NotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_SaveX_Invalid_TempInvoice_NotFound";
    public const string OS_Invoice_InvoiceTemp_UpdMultiSignStatus_TblNotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_UpdMultiSignStatus_Input_OS_Invoice_InvoiceTemptblNotFound";
    public const string OS_Invoice_InvoiceTemp_UpdMultiSignStatus_TblInvalid = "ErridNTVAN.OS_Invoice_InvoiceTemp_UpdMultiSignStatus_Input_OS_Invoice_InvoiceTemptblInvalid";

    // OS_MstSvTVAN20_MstSvSeqCommonController & OS_MstSvTVAN_MstSv_Sys_UserController (Error.idN.OS.MstSvTVAN.cs)
    public const string WAS_OS_MstSvTVAN20_MstSv_Seq_Common_Get = "ErridNTVAN.WAS_OS_MstSvTVAN20_MstSv_Seq_Common_Get";
    public const string WAS_OS_MstSvTVAN_MstSv_Sys_User_Login = "ErridNTVAN.WAS_OS_MstSvTVAN_MstSv_Sys_User_Login";
}

/// <summary>Helper chuẩn Tier 1/2 cho Wave 12: escape LIKE backslash &amp; ParseColsSet chống substring wipe.</summary>
public static class Wave12Helper
{
    public static string EscapeLikePattern(string raw)
    {
        var escaped = raw.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{escaped}%";
    }

    public static HashSet<string> ParseColsSet(string? raw)
        => string.IsNullOrWhiteSpace(raw)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static bool HasCol(HashSet<string> cols, string fullName)
    {
        var shortName = fullName.Contains('.') ? fullName[(fullName.IndexOf('.') + 1)..] : fullName;
        return cols.Contains(fullName) || cols.Contains(shortName);
    }
}

#region 1. ReportController DTOs

public class MgRQ_Rpt_InvoiceInvoice_ResultUsed : MgWARQBase
{
    public string? ReportDTimeFrom { get; set; }
    public string? ReportDTimeTo { get; set; }
    public string? InvoiceType { get; set; }
    public string? strSign { get; set; }
    public string? FormNo { get; set; }
    public string? MST { get; set; }
}

public class MgRpt_InvoiceInvoice_ResultUsed
{
    public string TInvoiceCode { get; set; } = "";
    public string InvoiceType { get; set; } = "";
    public string InvoiceTypeName { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Sign { get; set; } = "";
    public double K1_TongSo { get; set; }
    public double K1_BeginPeriod_Start { get; set; }
    public double K1_BeginPeriod_End { get; set; }
    public double K1_InPeriod_Start { get; set; }
    public double K1_InPeriod_End { get; set; }
    public double K2_TongSo_Start { get; set; }
    public double K2_TongSo_End { get; set; }
    public double K2_Total { get; set; }
    public double K2_TotalUsed { get; set; }
    public double K2_TotalDel { get; set; }
    public string K2_ListInvoiceNoDel { get; set; } = "";
    public double K2_TotalCancel { get; set; }
    public double k2_CancelFrom { get; set; }
    public double k2_CancelTo { get; set; }
    public double K3_EndPeriod_Start { get; set; }
    public double K3_EndPeriod_End { get; set; }
    public double K3_EndPeriod_Remain { get; set; }
}

public class MgRT_Rpt_InvoiceInvoice_ResultUsed : MgWARTBase
{
    public List<MgRpt_InvoiceInvoice_ResultUsed> Lst_Rpt_InvoiceInvoice_ResultUsed { get; set; } = new();
}

public class MgRQ_Rpt_InvoiceForDashboard : MgWARQBase
{
    public string? ReportDTimeFrom { get; set; }
    public string? ReportDTimeTo { get; set; }
}

public class MgRT_Rpt_InvoiceForDashboard : MgWARTBase
{
    public List<MgRpt_InvoiceForDashboard> Lst_Rpt_InvoiceForDashboard { get; set; } = new();
    public List<InvoiceLicense> Lst_Invoice_license { get; set; } = new();
}

public class MgRQ_Rpt_InvoiceSummary_01 : MgWARQBase
{
    public string? ReportDTimeFrom { get; set; }
    public string? ReportDTimeTo { get; set; }
    public string? InvoiceType { get; set; }
    public string? strSign { get; set; }
    public string? FormNo { get; set; }
    public string? MST { get; set; }
}

public class MgRpt_InvoiceSummary_01
{
    public string Month { get; set; } = "";
    public string InvoiceType { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Sign { get; set; } = "";
    public double K2_TongSo_Start { get; set; }
    public double K2_TongSo_End { get; set; }
    public double K2_Total { get; set; }
    public double K2_TotalUsed { get; set; }
    public double K2_TotalDel { get; set; }
    public string K2_ListInvoiceNoDel { get; set; } = "";
    public string iti_MST { get; set; } = "";
    public string iti_TInvoiceName { get; set; } = "";
    public string nnt_NNTFullName { get; set; } = "";
    public string nnt_NNTAddress { get; set; } = "";
    public double StartInvoiceNo { get; set; }
    public double EndInvoiceNo { get; set; }
    public double TotalIssued { get; set; }
}

public class MgRT_Rpt_InvoiceSummary_01 : MgWARTBase
{
    public List<MgRpt_InvoiceSummary_01> Lst_Rpt_InvoiceSummary_01 { get; set; } = new();
}

#endregion

#region 2. RptSvInosLicOrderCommission & RptSvRptInvoiceSummary01 DTOs

public class MgRptSv_InosLicOrder_CommissionFilter : RptSvInosLicOrderCommission
{
    public string? InosLicOrderCreateDTimeFrom { get; set; }
    public string? InosLicOrderCreateDTimeTo { get; set; }
    public int? PageIndex { get; set; }
    public int? PageSize { get; set; }
    public int? PageCount { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public string? RefCode { get; set; }
    public string? RefType { get; set; }
    public double? CommissionVal { get; set; }
    public string? FlagRanking { get; set; }
}

public class MgRQ_RptSv_InosLicOrder_Commission : MgWARQBase
{
    public string? Rt_Cols_RptSv_InosLicOrder_Commission { get; set; }
    public MgRptSv_InosLicOrder_CommissionFilter? RptSv_InosLicOrder_Commission { get; set; }
    public List<RptSvInosLicOrderCommission>? Lst_RptSv_InosLicOrder_Commission { get; set; }
    public List<string>? Lst_RefCode { get; set; }
}

public class MgRT_RptSv_InosLicOrder_Commission : MgWARTBase
{
    public List<MgRptSv_InosLicOrder_CommissionFilter> Lst_RptSv_InosLicOrder_Commission { get; set; } = new();
}

public class MgRQ_RptSv_Rpt_InvoiceSummary_01 : MgWARQBase
{
    public string? Rt_Cols_RptSv_Rpt_InvoiceSummary_01 { get; set; }
    public RptSvRptInvoiceSummary01? RptSv_Rpt_InvoiceSummary_01 { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_RptSv_Rpt_InvoiceSummary_01 : MgWARTBase
{
    public List<RptSvRptInvoiceSummary01> Lst_RptSv_Rpt_InvoiceSummary_01 { get; set; } = new();
}

#endregion

#region 3. OSInos DTOs

public enum MgInos_LicOrderStatuses { Pending = 1, Processing = 2, NotPaid = 3, Cancel = 4, Approved = 10 }
public enum MgInos_DiscountCodeTypes { Percent = 1, Absolute = 2 }
public enum MgInos_LicOrderTypes { RegisterLic = 1 }
public enum MgInos_LicenseStatuses { Pending = 0, Active = 1, Expired = 2, Deactived = 3 }

public class MgRQ_OS_Inos_Package : MgWARQBase
{
    public string? Rt_Cols_OS_Inos_Package { get; set; }
    public OSInosPackage? OS_Inos_Package { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_OS_Inos_Package : MgWARTBase
{
    public List<OSInosPackage> Lst_OS_Inos_Package { get; set; } = new();
}

public class MgRQ_OS_Inos_Org : MgWARQBase
{
    public string? Rt_Cols_OS_Inos_Org { get; set; }
    public string? Rt_Cols_iNOS_Mst_BizType { get; set; }
    public string? Rt_Cols_iNOS_Mst_BizField { get; set; }
    public OSInosOrg? OS_Inos_Org { get; set; }
    public InosMstBizType? iNOS_Mst_BizType { get; set; }
    public InosMstBizField? iNOS_Mst_BizField { get; set; }
    public List<OSInosOrg>? Lst_OS_Inos_Org { get; set; }
}

public class MgRT_OS_Inos_Org : MgWARTBase
{
    public List<OSInosOrg> Lst_OS_Inos_Org { get; set; } = new();
    public List<InosMstBizType> Lst_iNOS_Mst_BizType { get; set; } = new();
    public List<InosMstBizField> Lst_iNOS_Mst_BizField { get; set; } = new();
}

public class MgRQ_OS_Inos_OrgLicense : MgWARQBase
{
    public string? Rt_Cols_Invoice_licenseCreHist { get; set; }
    public string? Rt_Cols_OS_Inos_OrgLicense { get; set; }
    public string? Rt_Cols_OS_Inos_Package { get; set; }
    public string? Rt_Cols_OS_Inos_OrgSolution { get; set; }
    public string? Rt_Cols_OS_Inos_Modules { get; set; }
    public OSInosOrgLicense? OS_Inos_OrgLicense { get; set; }
    public OSInosPackage? OS_Inos_Package { get; set; }
    public OSInosOrgSolution? OS_Inos_OrgSolution { get; set; }
    public OSInosModule? OS_Inos_Modules { get; set; }
}

public class MgRT_OS_Inos_OrgLicense : MgWARTBase
{
    public List<OSInosOrgLicense> Lst_OS_Inos_OrgLicense { get; set; } = new();
    public List<OSInosPackage> Lst_OS_Inos_Package { get; set; } = new();
    public List<OSInosOrgSolution> Lst_OS_Inos_OrgSolution { get; set; } = new();
    public List<OSInosModule> Lst_OS_Inos_Modules { get; set; } = new();
    public List<InvoiceLicenseCreHist> Lst_Invoice_licenseCreHist { get; set; } = new();
}

public class MgRQ_OS_Inos_OrgSolution : MgWARQBase
{
    public string? Rt_Cols_OS_Inos_OrgSolution { get; set; }
    public string? Rt_Cols_OS_Inos_Modules { get; set; }
    public OSInosOrgSolution? OS_Inos_OrgSolution { get; set; }
    public OSInosModule? OS_Inos_Modules { get; set; }
}

public class MgRT_OS_Inos_OrgSolution : MgWARTBase
{
    public List<OSInosOrgSolution> Lst_OS_Inos_OrgSolution { get; set; } = new();
    public List<OSInosModule> Lst_OS_Inos_Modules { get; set; } = new();
}

public class MgOS_Inos_UserInput
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? Language { get; set; }
    public int TimeZone { get; set; } = 7;
    public string? VerificationCode { get; set; }
}

public class MgRQ_OS_Inos_User : MgWARQBase
{
    public string? Rt_Cols_OS_Inos_User { get; set; }
    public MgOS_Inos_UserInput? OS_Inos_User { get; set; }
}

public class MgRT_OS_Inos_User : MgWARTBase
{
    public List<OSInosUser> Lst_OS_Inos_User { get; set; } = new();
}

public class MgVerificationEmailDto
{
    public string? email { get; set; }
    public string? emailSubject { get; set; }
    public string? emailTemplate { get; set; }
    public string? code { get; set; }
    public bool IsVerified { get; set; }
}

public class MgRQ_VerificationEmail : MgWARQBase
{
    public bool VerifyEmailId { get; set; }
    public string? Rt_Cols_VerificationEmail { get; set; }
    public MgVerificationEmailDto? VerificationEmail { get; set; }
}

public class MgRT_VerificationEmail : MgWARTBase
{
    public List<MgVerificationEmailDto> Lst_VerificationEmail { get; set; } = new();
}

public class MgInos_OrgLicenseDto
{
    public int Id { get; set; }
    public string OrgId { get; set; } = "";
    public int PackageId { get; set; }
    public string StartDate { get; set; } = "";
    public string EndDate { get; set; } = "";
    public MgInos_LicenseStatuses Status { get; set; } = MgInos_LicenseStatuses.Active;
    public OSInosPackage? Package { get; set; }
}

public class MgInos_LicOrderDetailDto
{
    public int LicId { get; set; }
    public int PackageId { get; set; }
    public MgInos_LicOrderTypes OrderType { get; set; } = MgInos_LicOrderTypes.RegisterLic;
    public MgInos_OrgLicenseDto? Lic { get; set; }
}

public class MgInos_LicOrderDto
{
    public int Id { get; set; }
    public string? OrgId { get; set; }
    public string? DiscountCode { get; set; }
    public double TotalCost { get; set; }
    public string? PaymentCode { get; set; }
    public string? PaymentStatusDesc { get; set; }
    public MgInos_LicOrderStatuses Status { get; set; } = MgInos_LicOrderStatuses.Pending;
    public DateTime CreateDTime { get; set; }
    public DateTime ApproveDTime { get; set; }
    public string? CreateUserId { get; set; }
    public string? Remark { get; set; }
    public List<MgInos_LicOrderDetailDto> Inos_DetailList { get; set; } = new();
}

public class MgInos_DiscountCodeDto
{
    public string Code { get; set; } = "";
    public int RemainQty { get; set; }
    public MgInos_DiscountCodeTypes DiscountType { get; set; }
    public double DiscountAmount { get; set; }
    public string Description { get; set; } = "";
    public bool Enabled { get; set; }
    public DateTime EffectDateFrom { get; set; }
    public DateTime EffectDateTo { get; set; }
}

public class MgRQ_OS_Inos_LicOrder : MgWARQBase
{
    public MgInos_LicOrderDto? Inos_LicOrder { get; set; }
}

public class MgRT_OS_Inos_LicOrder : MgWARTBase
{
    public MgInos_DiscountCodeDto? Inos_DiscountCode { get; set; }
    public MgInos_LicOrderDto? Inos_LicOrder { get; set; }
}

#endregion

#region 4. OS3A, OSInvoiceInvoiceTemp, OS_MstSvTVAN20, OS_MstSvTVAN DTOs

public class MgRQ_OS3A_TVAN_Invoice_Invoice : MgWARQBase
{
    public string? MST { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceDateUTCFrom { get; set; }
    public string? InvoiceDateUTCTo { get; set; }
}

public class MgOS3A_TVAN_Invoice_Invoice
{
    public string InvoiceCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string CustomerNNTCode { get; set; } = "";
    public string CustomerNNTBuyerName { get; set; } = "";
    public string CustomerNNTName { get; set; } = "";
    public string CustomerNNTAddress { get; set; } = "";
    public string CustomerMST { get; set; } = "";
    public string Remark { get; set; } = "";
    public string CurrencyCode { get; set; } = "VND";
    public double CurrencyRate { get; set; } = 1;
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public double TotalValInvoice { get; set; }
    public double TotalValVAT { get; set; }
    public string InvoiceCF9 { get; set; } = "";
    public string InvoiceCF10 { get; set; } = "";
    public double TotalValPmt { get; set; }
    public string CreateBy { get; set; } = "";
    public string InvoiceDateUTC { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string Sign { get; set; } = "";
    public string PaymentMethodCode { get; set; } = "";
    public string InvoiceStatus { get; set; } = "";
}

public class MgOS3A_TVAN_Invoice_InvoiceDtl
{
    public string InvoiceCode { get; set; } = "";
    public string InventoryCode { get; set; } = "";
    public string SpecCode { get; set; } = "";
    public string SpecName { get; set; } = "";
    public string Remark { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public double Qty { get; set; }
    public double UnitPrice { get; set; }
    public double ValInvoice { get; set; }
    public double ValTax { get; set; }
    public double DiscountRate { get; set; }
    public double ValDiscount { get; set; }
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public int Idx { get; set; }
    public string ProductID { get; set; } = "";
    public string InvoiceDCF5 { get; set; } = "";
}

public class MgRT_OS3A_TVAN_Invoice_Invoice : MgWARTBase
{
    public List<MgOS3A_TVAN_Invoice_Invoice> Lst_Invoice_Invoice { get; set; } = new();
    public List<MgOS3A_TVAN_Invoice_InvoiceDtl> Lst_Invoice_InvoiceDtl { get; set; } = new();
}

public class MgRQ_OS_Invoice_InvoiceTemp : MgWARQBase
{
    public string? Rt_Cols_OS_Invoice_InvoiceTemp { get; set; }
    public string? Rt_Cols_OS_Invoice_InvoiceTempDtl { get; set; }
    public OSInvoiceInvoiceTemp? OS_Invoice_InvoiceTemp { get; set; }
    public List<OSInvoiceInvoiceTemp>? Lst_OS_Invoice_InvoiceTemp { get; set; }
    public List<OSInvoiceInvoiceTempDtl>? Lst_OS_Invoice_InvoiceTempDtl { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_OS_Invoice_InvoiceTemp : MgWARTBase
{
    public List<OSInvoiceInvoiceTemp> Lst_OS_Invoice_InvoiceTemp { get; set; } = new();
    public List<OSInvoiceInvoiceTempDtl> Lst_OS_Invoice_InvoiceTempDtl { get; set; } = new();
}

public class MgOS_MstSvTVAN20_MstSv_Seq_Common
{
    public string? SequenceType { get; set; }
    public string? Param_Prefix { get; set; }
    public string? Param_Postfix { get; set; }
}

public class MgRQ_OS_MstSvTVAN20_MstSv_Seq_Common : MgWARQBase
{
    public MgOS_MstSvTVAN20_MstSv_Seq_Common? Seq_Common { get; set; }
}

public class MgRT_OS_MstSvTVAN20_MstSv_Seq_Common : MgWARTBase
{
}

public class MgOS_MstSvTVAN_MstSv_Sys_UserInput
{
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public string? NetworkID { get; set; }
    public string? UserPassword { get; set; }
    public string? UserPasswordNew { get; set; }
    public string? UserEmail { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_OS_MstSvTVAN_MstSv_Sys_User : MgWARQBase
{
    public string? Rt_Cols_MstSv_Sys_User { get; set; }
    public MgOS_MstSvTVAN_MstSv_Sys_UserInput? OS_MstSvTVAN_MstSv_Sys_User { get; set; }
}

public class MgRT_OS_MstSvTVAN_MstSv_Sys_User : MgWARTBase
{
    public List<MstSvSysUser> Lst_MstSv_Sys_User { get; set; } = new();
}

#endregion
