namespace MiniGate.Models;

// ============================================================================
// WAVE 4 DTOs: Qinvoice, Approvals, SysUser, SysModules, RptSvSysUser, Seq
// ============================================================================

#region Qinvoice DTOs

public class MgRQ_Qinvoice_Invoice : MgWARQBase
{
    public string? Rt_Cols_Invoice_Invoice { get; set; }
    public string? Rt_Cols_Invoice_InvoiceDtl { get; set; }
    public string? Rt_Cols_Invoice_InvoicePrd { get; set; }
    public string? Rt_Cols_Invoice_InvoiceVAT { get; set; }
    public string? FlagIsCheckInvoiceTotal { get; set; }
    public InvoiceInvoice? Invoice_Invoice { get; set; }
    public List<InvoiceInvoice>? Lst_Invoice_Invoice { get; set; }
    public List<InvoiceInvoiceDtl>? Lst_Invoice_InvoiceDtl { get; set; }
    public string? invoiceStatus { get; set; }
    public string? createDTimeUTCForm { get; set; }
    public string? createDTimeUTCTo { get; set; }
    public string? invoiceDateUTCForm { get; set; }
    public string? invoiceDateUTCTo { get; set; }
    public string? invoiceCode { get; set; }
    public string? invoiceNo { get; set; }
    public string? formNo { get; set; }
    public string? sign { get; set; }
    public string? invoiceType { get; set; }
    public string? refNo { get; set; }
    public string? mST { get; set; }
    public string? customerNNTCode { get; set; }
    public string? customerNNTName { get; set; }
    public string? customerMST { get; set; }
    public string? sourceInvoiceCode { get; set; }
}

public class MgRQ_Qinvoice_InvoiceInput : MgWARQBase
{
    public string? Rt_Cols_Invoice_InvoiceInput { get; set; }
    public string? Rt_Cols_Invoice_InvoiceInputDtl { get; set; }
    public InvoiceInvoiceInput? Invoice_InvoiceInput { get; set; }
    public List<InvoiceInvoiceInput>? Lst_Invoice_InvoiceInput { get; set; }
    public List<InvoiceInvoiceInputDtl>? Lst_Invoice_InvoiceInputDtl { get; set; }
    public string? invoiceStatus { get; set; }
    public string? invoiceDateUTCForm { get; set; }
    public string? invoiceDateUTCTo { get; set; }
    public string? invoiceCode { get; set; }
    public string? invoiceNo { get; set; }
    public string? formNo { get; set; }
    public string? sign { get; set; }
    public string? invoiceType { get; set; }
    public string? refNo { get; set; }
    public string? mST { get; set; }
    public string? nNTFullName { get; set; }
    public string? customerNNTCode { get; set; }
    public string? customerNNTName { get; set; }
    public string? customerMST { get; set; }
}

public class MgRQ_Qinvoice_Mst_NNT : MgWARQBase
{
    public string? Rt_Cols_Mst_NNT { get; set; }
    public MstNNT? Mst_NNT { get; set; }
    public string? mST { get; set; }
}

public class MgRQ_Qinvoice_Mst_InvoiceType : MgWARQBase
{
    public string? Rt_Cols_Mst_InvoiceType { get; set; }
    public MstInvoiceType? Mst_InvoiceType { get; set; }
    public string? invoiceType { get; set; }
}

public class MgRQ_Qinvoice_Rpt_Dashboard : MgWARQBase
{
    public string? ReportDTimeFrom { get; set; }
    public string? ReportDTimeTo { get; set; }
}

public class MgRpt_InvoiceForDashboard
{
    public string MST { get; set; } = "";
    public string ReportType { get; set; } = "";
    public double TotalAmontAfterVAT { get; set; }
    public int TotalQtyInvoice { get; set; }
    public double TotalQty { get; set; }
    public double TotalQtyIssued { get; set; }
    public double TotalQtyUsed { get; set; }
    public double TotalQtyCancel { get; set; }
    public double QtyRemain { get; set; }
}

#endregion

#region Approvals DTOs

public class MgRQ_Apprv_Approval : MgWARQBase
{
    public string? Rt_Cols_Apprv_Approval { get; set; }
    public string? Rt_Cols_Apprv_ApprovalDynamicField { get; set; }
    public string? Rt_Cols_Apprv_ApprovalWorkFlow { get; set; }
    public string? Rt_Cols_Apprv_ApprovalWorkFlowUser { get; set; }
    public string? Rt_Cols_Apprv_ApprovalAttachFile { get; set; }
    public string? Rt_Cols_Apprv_ApprovalWorkFlowUserFileAttach { get; set; }
    public string? Rt_Cols_OrderBy { get; set; }
    public string? strKeyword { get; set; }
    public string? strApprvStatus { get; set; }
    public string? strApprvCodeSys { get; set; }
    public string? strFilterStatus { get; set; }
    public string? strCreateBy { get; set; }
    public string? strCreateDTimeFrom { get; set; }
    public string? strCreateDTimeTo { get; set; }
    public string? strLUDTimeFrom { get; set; }
    public string? strLUDTimeTo { get; set; }
    public string? strUserCodeActual { get; set; }
    public string? strUserCodeActualVA { get; set; }
    public string? strTplName { get; set; }
    public string? strOrderBy { get; set; }
    public ApprvApproval? Apprv_Approval { get; set; }
    public List<ApprvApprovalDynamicField>? Lst_Apprv_ApprovalDynamicField { get; set; }
    public List<ApprvApprovalWorkFlow>? Lst_Apprv_ApprovalWorkFlow { get; set; }
    public List<ApprvApprovalWorkFlowUser>? Lst_Apprv_ApprovalWorkFlowUser { get; set; }
    public List<ApprvApprovalAttachFile>? Lst_Apprv_ApprovalAttachFile { get; set; }
    public List<ApprvApprovalWorkFlowUserFileAttach>? Lst_Apprv_ApprovalWorkFlowUserFileAttach { get; set; }
}

public class MgRQ_Apprv_ApprovalWorkFlowUser : MgWARQBase
{
    public string? Rt_Cols_Apprv_ApprovalWorkFlowUser { get; set; }
    public ApprvApprovalWorkFlowUser? Apprv_ApprovalWorkFlowUser { get; set; }
    public List<ApprvApprovalWorkFlowUserFileAttach>? Lst_Apprv_ApprovalWorkFlowUserFileAttach { get; set; }
}

public class MgRQ_Mst_Template : MgWARQBase
{
    public string? Rt_Cols_Mst_Template { get; set; }
    public string? Rt_Cols_Tpl_DynamicField { get; set; }
    public string? Rt_Cols_Tpl_WorkFlow { get; set; }
    public string? Rt_Cols_Tpl_WorkFlowUser { get; set; }
    public string? Rt_Cols_Mst_CategoryTemplateType { get; set; }
    public MstTemplate? Mst_Template { get; set; }
}

public class MgRQ_Mst_DataType : MgWARQBase
{
    public string? Rt_Cols_Mst_DataType { get; set; }
    public MstDataType? Mst_DataType { get; set; }
    public string? DataType { get; set; }
}

public class MgRQ_Mst_ApprovalType : MgWARQBase
{
    public string? Rt_Cols_Mst_ApprovalType { get; set; }
    public MstApprovalType? Mst_ApprovalType { get; set; }
}

public class MgRQ_Apprv_Seq_Common : MgWARQBase
{
    public MgSeqCommonInput? Seq_Common { get; set; }
    public string? SequenceType { get; set; }
    public string? SequenceAmount { get; set; }
}

public class MgSeqCommonInput
{
    public string? SequenceType { get; set; }
    public string? Param_Prefix { get; set; }
    public string? Param_Postfix { get; set; }
    public string? SequenceAmount { get; set; }
}

#endregion

#region SysUser / SysModules / RptSvSysUser / Seq DTOs

public class MgSysUserInput
{
    public string? UserCode { get; set; }
    public string? NetworkID { get; set; }
    public string? UserName { get; set; }
    public string? UserPassword { get; set; }
    public string? UserPasswordNew { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? MST { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? VerificationCode { get; set; }
    public string? Avatar { get; set; }
    public string? UUID { get; set; }
    public string? FlagDLAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNNTAdmin { get; set; }
    public string? FlagSaleAdmin { get; set; }
    public string? OrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? FlagActive { get; set; }
    public string? ACId { get; set; }
    public string? ACAvatar { get; set; }
    public string? ACEmail { get; set; }
    public string? ACLanguage { get; set; }
    public string? ACName { get; set; }
    public string? ACPhone { get; set; }
    public string? ACTimeZone { get; set; }
}

public class MgRQ_Sys_User_W4 : MgWARQBase
{
    public string? Rt_Cols_Sys_User { get; set; }
    public string? Rt_Cols_Sys_UserInGroup { get; set; }
    public MgSysUserInput? Sys_User { get; set; }
    public string? ServiceCode { get; set; }
    public string? flagBG { get; set; }
    public string? customerCodeSys { get; set; }
    public string? userCode { get; set; }
    public string? orgIdSearch { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Sys_User : MgWARTBase
{
    public string UrlBase { get; set; } = "";
    public List<SysUserAccount> Lst_Sys_User { get; set; } = new();
    public List<SysUserInGroup> Lst_Sys_UserInGroup { get; set; } = new();
    public List<SysAccess> Lst_Sys_Access { get; set; } = new();
    public List<SysObjectInModules> Lst_Sys_ObjectInModules { get; set; } = new();
}

public class MgSysModulesInput
{
    public string? ModuleCode { get; set; }
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? ModuleName { get; set; }
    public string? Description { get; set; }
    public double? QtyInvoice { get; set; }
    public double? ValCapacity { get; set; }
    public string? FlagActive { get; set; }
    public string? ss_SolutionCode { get; set; }
    public string? ss_SolutionName { get; set; }
}

public class MgRQ_Sys_Modules : MgWARQBase
{
    public string? Rt_Cols_Sys_Modules { get; set; }
    public MgSysModulesInput? Sys_Modules { get; set; }
}

public class MgRT_Sys_Modules : MgWARTBase
{
    public List<SysModules> Lst_Sys_Modules { get; set; } = new();
}

public class MgRptSvSysUserInput
{
    public string? UserCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DLCode { get; set; }
    public string? UserName { get; set; }
    public string? UserPassword { get; set; }
    public string? UserPasswordNew { get; set; }
    public string? PhoneNo { get; set; }
    public string? UserID { get; set; }
    public string? md_DLBUCode { get; set; }
    public string? md_DLBUPattern { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagRanking { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_RptSv_Sys_User : MgWARQBase
{
    public string? Rt_Cols_RptSv_Sys_User { get; set; }
    public string? Rt_Cols_RptSv_Sys_UserInGroup { get; set; }
    public MgRptSvSysUserInput? RptSv_Sys_User { get; set; }
}

public class MgRT_RptSv_Sys_User : MgWARTBase
{
    public List<RptSvSysUser> Lst_RptSv_Sys_User { get; set; } = new();
    public List<RptSvSysUserInGroup> Lst_RptSv_Sys_UserInGroup { get; set; } = new();
    public List<RptSvSysAccess> Lst_RptSv_Sys_Access { get; set; } = new();
}

public class MgRQ_Seq_TranNo : MgWARQBase { }
public class MgRT_Seq_TranNo : MgWARTBase { }
public class MgRQ_Seq_TCTTranNo : MgWARQBase { }
public class MgRT_Seq_TCTTranNo : MgWARTBase { }

public class MgRQ_Seq_InvoiceCode : MgWARQBase
{
    public int? InvoiceAmount { get; set; }
}

public class MgRT_Seq_InvoiceCode : MgWARTBase
{
    public List<string> Lst_Seq_InvoiceCode { get; set; } = new();
}

public class MgSeqFormNoInput
{
    public string? InvoiceType { get; set; }
    public string? MST { get; set; }
}

public class MgRQ_Seq_FormNo : MgWARQBase
{
    public MgSeqFormNoInput? Seq_FormNo { get; set; }
}

public class MgRT_Seq_FormNo : MgWARTBase { }

#endregion
