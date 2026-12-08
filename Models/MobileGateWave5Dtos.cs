namespace MiniGate.Models;

// ============================================================================
// WAVE 5 DTOs: ETemNN, GatewayCore, InBrandApp, InternalNews,
//              InvoiceInvoice, InvoiceInvoiceInput, InvoiceTempGroup, InvoiceTempInvoice
// ============================================================================

#region ETemNN DTOs

public class MgRQ_ELTS_Event_Event_Search : MgWARQBase
{
    public string? QueryString { get; set; }
    public string? ELTSEventId { get; set; }
    public string? FlagIsGetKDE { get; set; }
}

public class MgRQ_ELTS_Event_EventSpec_SearchByELTSEventId : MgWARQBase
{
    public string? ELTSEventId { get; set; }
    public string? CTECode { get; set; }
}

public class MgRQ_ELTS_Event_EventSpec_GetByKDEValue : MgWARQBase
{
    public string? ELTSEventId { get; set; }
    public List<EventEventSpec>? Lst_Event_EventSpec { get; set; }
}

public class MgRQ_ELTS_Event_EventSpec_GetByEvenList : MgWARQBase
{
    public List<EventEvent>? Lst_Event_Event { get; set; }
}

public class MgRQ_ELTS_Mst_NNT_GetByOrgID : MgWARQBase { }

public class MgRQ_Event_Event : MgWARQBase
{
    public string? Rt_Cols_Event_Event { get; set; }
    public string? Rt_Cols_Event_EventSpec { get; set; }
    public EventEvent? Event_Event { get; set; }
    public List<EventEventSpec>? Lst_Event_EventSpec { get; set; }
    public string? CTECode { get; set; }
    public string? eventNo { get; set; }
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
}

public class MgRQ_Mst_CTE : MgWARQBase
{
    public string? Rt_Cols_Mst_CTE { get; set; }
    public MstCTE? Mst_CTE { get; set; }
    public string? CTECode { get; set; }
}

public class MgRQ_Mst_KDE : MgWARQBase
{
    public string? Rt_Cols_Mst_KDE { get; set; }
    public MstKDE? Mst_KDE { get; set; }
    public string? KDECode { get; set; }
}

public class MgRQ_CTE_KDE : MgWARQBase
{
    public string? Rt_Cols_CTE_KDE { get; set; }
    public CteKde? CTE_KDE { get; set; }
    public string? CTECode { get; set; }
    public string? KDECode { get; set; }
}

public class MgRQ_Mst_Farm : MgWARQBase
{
    public string? Rt_Cols_Mst_Farm { get; set; }
    public MstFarm? Mst_Farm { get; set; }
    public string? FarmCode { get; set; }
}

public class MgRQ_Mst_MasterData : MgWARQBase
{
    public string? Rt_Cols_Mst_MasterData { get; set; }
    public MstMasterData? Mst_MasterData { get; set; }
    public string? MDCode { get; set; }
}

public class MgRQ_Mst_GLN : MgWARQBase
{
    public string? Rt_Cols_Mst_GLN { get; set; }
    public MstGLN? Mst_GLN { get; set; }
    public string? GLNCode { get; set; }
}

public class MgRQ_Mst_OrgIDMapGLN : MgWARQBase
{
    public string? Rt_Cols_Mst_OrgIDMapGLN { get; set; }
    public MstOrgIDMapGLN? Mst_OrgIDMapGLN { get; set; }
    public string? GLNCode { get; set; }
}

public class MgRQ_BLEventLog : MgWARQBase
{
    public string? key { get; set; }
    public string? EventNo { get; set; }
}

#endregion

#region GatewayCore DTOs

public class MgInosUserDto
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Avatar { get; set; } = "";
    public string Language { get; set; } = "vi";
    public int TimeZone { get; set; } = 7;
}

public class MgInosRemindViewModel
{
    public string? UserCode { get; set; }
    public string? Name { get; set; }
    public string? Message { get; set; }
}

public class MgExternalLoginResult
{
    public string? Provider { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public MgInosUserDto? User { get; set; }
}

public class MgRQ_InosUser : MgWARQBase
{
    public string? Email { get; set; }
    public string? Code { get; set; }
    public string? Password { get; set; }
    public MgInosUserDto? InosUser { get; set; }
    public string? UserCode { get; set; }
    public string? Id { get; set; }
}

public class MgRQ_Inos_Sys_User : MgWARQBase
{
    public string? UserCode { get; set; }
    public string? Password { get; set; }
    public string? Refresh_token { get; set; }
}

public class MgRQ_InosCreateUserModel : MgWARQBase
{
    public string? UserCode { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
    public string? Language { get; set; }
    public int TimeZone { get; set; } = 7;
    public string? VerificationCode { get; set; }
}

public class MgRQ_InosEditProfileModel : MgWARQBase
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public string? Language { get; set; }
    public int TimeZone { get; set; } = 7;
    public string? OldPassword { get; set; }
    public string? NewPassword { get; set; }
    public bool ChangePassword { get; set; }
    public bool ChangeAvatar { get; set; }
    public bool ChangeName { get; set; }
    public bool ChangePhone { get; set; }
    public bool ChangeLanguage { get; set; }
    public bool ChangeTimeZone { get; set; }
    public string? AvatarBase64 { get; set; }
    public string? UserCode { get; set; }
    public string? VerifyCode { get; set; }
}

public class MgRQ_ExternalLoginResult : MgWARQBase
{
    public string? provider { get; set; }
    public string? authCode { get; set; }
    public string? identity { get; set; }
    public string? exPassword { get; set; }
}

public class MgRQ_Inos_Notification : MgWARQBase
{
    public string? SolutionCode { get; set; }
    public string? Status { get; set; }
    public string? notifications { get; set; }
    public string? FbKey { get; set; }
}

public class MgRQ_Mst_UserBlackList : MgWARQBase
{
    public string? Rt_Cols_Mst_UserBlackList { get; set; }
    public MstUserBlackList? Mst_UserBlackList { get; set; }
}

#endregion

#region InBrandApp DTOs

public class MgRQ_Ord_OrderSOEndUser : MgWARQBase
{
    public string? Rt_Cols_Ord_OrderSOEndUser { get; set; }
    public string? Rt_Cols_Ord_OrderSO { get; set; }
    public string? Rt_Cols_Ord_OrderSODtl { get; set; }
    public string? Rt_Cols_Ord_OrderSOPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSODtlPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSOOrdPrm { get; set; }
    public OrdOrderSOEndUser? Ord_OrderSOEndUser { get; set; }
    public OrdOrderSO? Ord_OrderSO { get; set; }
    public MstCustomer? Mst_Customer { get; set; }
    public List<MstCustomer>? Lst_Mst_Customer { get; set; }
    public List<OrdOrderSO>? Lst_Ord_OrderSO { get; set; }
    public List<OrdOrderSODtl>? Lst_Ord_OrderSODtl { get; set; }
    public PmtPaymentOrder? Pmt_PaymentOrder { get; set; }
    public List<PmtPaymentOrderVoucher>? Lst_Pmt_PaymentOrderVoucher { get; set; }
    public string? FlagIsEndUser { get; set; }
    public string? FlagPayment { get; set; }
    public string? orderStatus { get; set; }
    public string? orderSOEUNoSys { get; set; }
}

#endregion

#region InternalNews DTOs

public class MgRQ_Mst_CategoryNews : MgWARQBase
{
    public string? Rt_Cols_Mst_CategoryNews { get; set; }
    public MstCategoryNews? Mst_CategoryNews { get; set; }
    public string? categoryCode { get; set; }
}

public class MgRQ_Mst_InternalNews : MgWARQBase
{
    public string? Rt_Cols_Mst_InternalNews { get; set; }
    public string? Rt_Cols_Map_UserInNews { get; set; }
    public string? Rt_Cols_News_AttachFile { get; set; }
    public MstInternalNews? Mst_InternalNews { get; set; }
    public List<MapUserInNews>? Lst_Map_UserInNews { get; set; }
    public List<NewsAttachFile>? Lst_News_AttachFile { get; set; }
    public string? internalNewsCode { get; set; }
    public string? newsTitle { get; set; }
}

#endregion

#region InvoiceInvoice / InvoiceInvoiceInput / InvoiceTempGroup / InvoiceTempInvoice DTOs

public class MgInvoiceCalcItem
{
    public string InvoiceCode { get; set; } = "";
    public string ErrorCode { get; set; } = "";
    public string ErrorDetail { get; set; } = "";
}

public class MgRT_Invoice_Invoice : MgWARTBase
{
    public List<InvoiceInvoice> Lst_Invoice_Invoice { get; set; } = new();
    public List<InvoiceInvoiceDtl> Lst_Invoice_InvoiceDtl { get; set; } = new();
    public List<object> Lst_Invoice_InvoicePrd { get; set; } = new();
    public List<MgInvoiceCalcItem> Lst_Invoice_InvoiceCalc { get; set; } = new();
}

public class MgRT_Invoice_InvoiceInput : MgWARTBase
{
    public List<InvoiceInvoiceInput> Lst_Invoice_InvoiceInput { get; set; } = new();
    public List<InvoiceInvoiceInputDtl> Lst_Invoice_InvoiceInputDtl { get; set; } = new();
}

public class MgRQ_Invoice_TempGroup : MgWARQBase
{
    public string? Rt_Cols_Invoice_TempGroup { get; set; }
    public string? Rt_Cols_Invoice_TempGroupField { get; set; }
    public InvoiceTempGroup? Invoice_TempGroup { get; set; }
    public List<InvoiceTempGroupField>? Lst_Invoice_TempGroupField { get; set; }
    public string? invoiceTGroupCode { get; set; }
    public string? mST { get; set; }
}

public class MgRT_Invoice_TempGroup : MgWARTBase
{
    public List<InvoiceTempGroup> Lst_Invoice_TempGroup { get; set; } = new();
    public List<InvoiceTempGroupField> Lst_Invoice_TempGroupField { get; set; } = new();
}

public class MgRQ_Invoice_TempInvoice : MgWARQBase
{
    public string? Rt_Cols_Invoice_TempInvoice { get; set; }
    public string? Rt_Cols_Invoice_TempCustomField { get; set; }
    public InvoiceTempInvoice? Invoice_TempInvoice { get; set; }
    public InvoiceTempCustomField? Invoice_TempCustomField { get; set; }
    public List<InvoiceTempCustomField>? Lst_Invoice_TempCustomField { get; set; }
    public string? tInvoiceCode { get; set; }
    public string? mST { get; set; }
    public string? tInvoiceStatus { get; set; }
}

public class MgRT_Invoice_TempInvoice : MgWARTBase
{
    public List<InvoiceTempInvoice> Lst_Invoice_TempInvoice { get; set; } = new();
    public List<InvoiceTempCustomField> Lst_Invoice_TempCustomField { get; set; } = new();
}

#endregion
