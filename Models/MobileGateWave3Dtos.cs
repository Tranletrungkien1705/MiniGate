namespace MiniGate.Models;

// ============================================================================
// Port 1:1 DTOs Wave 3: iGossController (54), DMSController (35), QContractController (24)
// Nguồn canonical:
//   - idN.MobileGate.Common/Models/iGoss/RQ_Conversation.cs + idn.igoss.sdk.dll
//   - idN.MobileGate.Common/Models/Skycic_DMS/RQ_*.cs + RQ_Mst_Brand.cs
//   - idN.MobileGate.Common/Models/QContract/RQ_*.cs, ESignModel.cs, RQ_Sys_Access.cs, RQ_Sys_User.cs
// ============================================================================

#region CỤM 4: iGossController.cs DTOs

/// <summary>Model phân trang chuẩn idn.igoss.sdk.Models.PageData&lt;T&gt;.</summary>
public class MgPageData<T>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public int PageCount { get; set; }
    public long ItemCount { get; set; }
    public List<T> DataList { get; set; } = new();
}

/// <summary>Bộ lọc tìm kiếm hội thoại — port 1:1 idn.igoss.sdk.Models.ConvFilterModel.</summary>
public class MgConvFilterModel
{
    public List<long>? ConvIds { get; set; }
    public List<long>? CustomerIds { get; set; }
    public List<long>? ProductIds { get; set; }
    public List<int>? TypeIds { get; set; }
    public List<int>? SourceIds { get; set; }
    public List<int>? ChannelIds { get; set; }
    public List<int>? PriorityIds { get; set; }
    public List<long>? PicIds { get; set; }
    public List<int>? StatusIds { get; set; }
    public string? DeadlineFrom { get; set; }
    public string? DeadlineTo { get; set; }
    public string? UpdateFrom { get; set; }
    public string? UpdateTo { get; set; }
    public string? CreateFrom { get; set; }
    public string? CreateTo { get; set; }
    public string? OrderBy { get; set; }
    public bool DescendingOrder { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 20;
    public bool InchargeOnly { get; set; }
}

/// <summary>Bộ lọc tìm kiếm công việc — port 1:1 idn.igoss.sdk.Models.WorkFilterModel.</summary>
public class MgWorkFilterModel
{
    public List<int>? TypeIds { get; set; }
    public long Id { get; set; }
    public long UserId { get; set; }
    public List<long>? ConvIds { get; set; }
    public List<int>? Statuses { get; set; }
    public List<int>? Priorities { get; set; }
    public string? Keyword { get; set; }
    public string? DeadlineFrom { get; set; }
    public string? DeadlineTo { get; set; }
    public string? CreateFrom { get; set; }
    public string? CreateTo { get; set; }
    public string? OrderBy { get; set; }
    public bool DescendingOrder { get; set; }
    public bool FlatView { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 20;
    public bool InchargeOnly { get; set; }
}

/// <summary>Tệp đính kèm tin nhắn — port 1:1 idn.igoss.sdk.Models.Attachment.</summary>
public class MgIgossAttachment
{
    public string? Url { get; set; }
    public string? FileName { get; set; }
    public string? Name { get; set; }
    public long FileSize { get; set; }
}

/// <summary>Request chuẩn của iGossController — port 1:1 RQ_Conversation.cs.</summary>
public class MgRQ_Conversation : MgWARQBase
{
    public object? AppID { get; set; }
    public object? AppSecret { get; set; }
    public string? Keyword { get; set; }
    public long ConvId { get; set; }
    public long preMsgId { get; set; }
    public long toMsgId { get; set; }
    public string? Detail { get; set; }
    public string? ConvReplyTypes { get; set; }
    public List<MgIgossAttachment>? Lst_Attachment { get; set; }
    public MgConvFilterModel? ConvFilterModel { get; set; }
    public IgossConversation? Conversation { get; set; }
    public string? Fields { get; set; }
    public string? FileName { get; set; }
    public string? FileBase64 { get; set; }
    public byte[]? FileUpload { get; set; }

    public MgWorkFilterModel? WorkFilterModel { get; set; }
    public IgossWork? Work { get; set; }
    public string? WorkStatuses { get; set; }
    public long Id { get; set; }
    public long WorkflowId { get; set; }
    public long WorkId { get; set; }
    public long CategoryId { get; set; }
    public List<IgossWork>? Lst_Work { get; set; }

    public string? TextMessage { get; set; }
    public int QuoteIdx { get; set; }
    public IgossKB? KB { get; set; }
    public IgossCompany? Company { get; set; }
    public IgossCustomer? Customer { get; set; }
    public string? url { get; set; }

    public List<IgossMenuItem>? Lst_MenuItem { get; set; }
    public string? strMenu { get; set; }
    public IgossUserShortcut? UserShortcut { get; set; }
    public string? ShortcutTypes { get; set; }
}

#endregion

#region CỤM 5: DMSController.cs DTOs

public class MgRQ_Prm_Promotion : MgWARQBase
{
    public string? Rt_Cols_Prm_Promotion { get; set; }
    public string? Rt_Cols_Prm_PromotionMain { get; set; }
    public string? Rt_Cols_Prm_PromotionPrm { get; set; }
    public string? Rt_Cols_Prm_PromotionMainSpec { get; set; }
    public string? Rt_Cols_Prm_PromotionPrmSpec { get; set; }
    public PrmPromotion? Prm_Promotion { get; set; }
    public List<PrmPromotion>? Lst_Prm_Promotion { get; set; }
    public List<PrmPromotionMain>? Lst_Prm_PromotionMain { get; set; }
    public List<PrmPromotionPrm>? Lst_Prm_PromotionPrm { get; set; }
    public List<PrmPromotionPrmSpec>? Lst_Prm_PromotionPrmSpec { get; set; }
    public string? PRMCodeSys { get; set; }
    public string? PRMCode { get; set; }
    public string? EffDTimeStart { get; set; }
    public string? EffDTimeEnd { get; set; }
    public string? PRMMainType { get; set; }
    public string? PRMPrdType { get; set; }
    public string? PRMName { get; set; }
    public string? RefCode { get; set; }
    public string? RefCodeMain { get; set; }
    public string? prmKeyword { get; set; }
    public string? productKeyword { get; set; }
    public string? DateTo { get; set; }
    public string? DateFrom { get; set; }
}

public class MgOrd_OrderLineDto
{
    public string? ProductCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductName { get; set; }
    public string? UnitCode { get; set; }
    public double Qty { get; set; }
    public double UnitPrice { get; set; }
    public double? UPrice { get; set; }
    public double ValAmount { get; set; }
    public double DiscountRate { get; set; }
    public double ValDiscount { get; set; }
    public double VATRate { get; set; }
    public double ValTax { get; set; }
    public string? FlagFree { get; set; }
    public string? PRMCodeSys { get; set; }
}

public class MgOrd_OrderCalcDto
{
    public string? CustomerCodeSys { get; set; }
    public string? OrderType { get; set; }
    public string? OrderDateUTC { get; set; }
    public double TotalValOrd { get; set; }
    public double TotalValDiscount { get; set; }
    public double TotalValAfterDiscount { get; set; }
    public double TotalValTax { get; set; }
    public double TotalValAmount { get; set; }
    public string? PRMCodeSys { get; set; }
    public List<MgOrd_OrderLineDto>? Lst_Ord_OrderDtl { get; set; }
}

public class MgRQ_Ord_Order : MgWARQBase
{
    public string? Rt_Cols_Ord_Order { get; set; }
    public MgOrd_OrderCalcDto? Ord_Order { get; set; }
    public List<MgOrd_OrderLineDto>? Lst_Ord_OrderDtl { get; set; }
    public string? FlagIsEndUser { get; set; }
}

public class MgRQ_Mst_PromotionMainType : MgWARQBase
{
    public string? Rt_Cols_Mst_PromotionMainType { get; set; }
    public MstPromotionMainType? Mst_PromotionMainType { get; set; }
    public string? flagActive { get; set; }
}

public class MgRQ_Mst_PromotionPrmType : MgWARQBase
{
    public string? Rt_Cols_Mst_PromotionPrmType { get; set; }
    public MstPromotionPrmType? Mst_PromotionPrmType { get; set; }
    public string? flagActive { get; set; }
}

public class MgRQ_Mst_Brand : MgWARQBase
{
    public string? Rt_Cols_Mst_Brand { get; set; }
    public MstBrand? Mst_Brand { get; set; }
    public List<MstBrand>? Lst_Mst_Brand { get; set; }
    public string? brandCode { get; set; }
    public string? brandKeyword { get; set; }
}

public class MgRQ_DmsMst_ProductType : MgWARQBase
{
    public string? Rt_Cols_Mst_ProductType { get; set; }
    public MstProductType? Mst_ProductType { get; set; }
    public string? ProductType { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_Ord_OrderDL : MgWARQBase
{
    public string? Rt_Cols_Ord_OrderDL { get; set; }
    public string? Rt_Cols_Ord_OrderDLDtl { get; set; }
    public string? Rt_Cols_Ord_OrderDLPrm { get; set; }
    public string? Rt_Cols_Ord_OrderDLDtlPrm { get; set; }
    public string? Rt_Cols_Ord_OrderDLOrdPrm { get; set; }
    public string? Rt_Cols_Ord_OrderDLInvoice { get; set; }
    public OrdOrderDL? Ord_OrderDL { get; set; }
    public List<OrdOrderDL>? Lst_Ord_OrderDL { get; set; }
    public List<OrdOrderDLOrdPrm>? Lst_Ord_OrderDLOrdPrm { get; set; }
    public List<OrdOrderDLDtl>? Lst_Ord_OrderDLDtl { get; set; }
    public List<OrdOrderDLPrm>? Lst_Ord_OrderDLPrm { get; set; }
    public List<OrdOrderDLInvoice>? Lst_Ord_OrderDLInvoice { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? fromApprDate { get; set; }
    public string? toApprDate { get; set; }
    public string? orderDLNoSys { get; set; }
    public string? productName { get; set; }
    public string? productCodeUser { get; set; }
    public string? orderStatus { get; set; }
    public string? apprDTimeFrom { get; set; }
    public string? apprDTimeTo { get; set; }
    public string? productCode { get; set; }
    public string? productKey { get; set; }
}

public class MgRQ_Ord_OrderSO : MgWARQBase
{
    public string? Rt_Cols_Ord_OrderSO { get; set; }
    public string? Rt_Cols_Ord_OrderSODtl { get; set; }
    public string? Rt_Cols_Ord_OrderSOPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSODtlPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSOOrdPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSOInvoice { get; set; }
    public OrdOrderSO? Ord_OrderSO { get; set; }
    public List<OrdOrderSO>? Lst_Ord_OrderSO { get; set; }
    public List<OrdOrderSODtl>? Lst_Ord_OrderSODtl { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? fromApprDate { get; set; }
    public string? toApprDate { get; set; }
    public string? orderSONoSys { get; set; }
    public string? productCodeUser { get; set; }
    public string? productName { get; set; }
    public string? orderStatus { get; set; }
    public string? apprDTimeFrom { get; set; }
    public string? apprDTimeTo { get; set; }
    public string? productCode { get; set; }
    public string? productKey { get; set; }
}

public class MgRQ_Ord_OrderSR : MgWARQBase
{
    public string? Rt_Cols_Ord_OrderSR { get; set; }
    public string? Rt_Cols_Ord_OrderSRDtl { get; set; }
    public string? Rt_Cols_Ord_OrderSRPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSRDtlPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSROrdPrm { get; set; }
    public string? Rt_Cols_Ord_OrderSRInvoice { get; set; }
    public OrdOrderSR? Ord_OrderSR { get; set; }
    public List<OrdOrderSR>? Lst_Ord_OrderSR { get; set; }
    public List<OrdOrderSRDtl>? Lst_Ord_OrderSRDtl { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? fromApprDate { get; set; }
    public string? toApprDate { get; set; }
    public string? orderSRNoSys { get; set; }
    public string? productCodeUser { get; set; }
    public string? productName { get; set; }
    public string? orderStatus { get; set; }
    public string? apprDTimeFrom { get; set; }
    public string? apprDTimeTo { get; set; }
    public string? productCode { get; set; }
    public string? productKey { get; set; }
}

public class MgRQ_Mst_PrdPrice : MgWARQBase
{
    public string? Rt_Cols_Mst_PrdPrice { get; set; }
    public string? Rt_Cols_Mst_PrdPriceDtl { get; set; }
    public MstPrdPrice? Mst_PrdPrice { get; set; }
    public List<MstPrdPrice>? Lst_Mst_PrdPrice { get; set; }
    public List<MstPrdPriceDtl>? Lst_Mst_PrdPriceDtl { get; set; }
    public string? prdPriceCode { get; set; }
    public string? prdPriceName { get; set; }
    public string? effDateStart { get; set; }
    public string? effDateEnd { get; set; }
    public string? prdPriceStatus { get; set; }
    public string? userCode { get; set; }
    public string? productCode { get; set; }
    public string? customerCode { get; set; }
    public string? orderType { get; set; }
    public string? flagCommon { get; set; }
    public List<MstPrdPriceScopeCusGroup>? Lst_Mst_CustomerGroup { get; set; }
    public List<MstOrderType>? Lst_Mst_OrderType { get; set; }
    public List<MstProduct>? Lst_Mst_Product { get; set; }
}

public class MgRQ_Mst_ProductGroup : MgWARQBase
{
    public string? productGrpCode { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_Mst_PrdPriceDtl : MgWARQBase
{
    public string? Rt_Cols_Mst_PrdPriceDtl { get; set; }
    public string? productCode { get; set; }
    public string? effDateStart { get; set; }
    public string? effDateEnd { get; set; }
    public string? prdPriceCode { get; set; }
}

public class MgRQ_Mst_IssueVoucher : MgWARQBase
{
    public string? Rt_Cols_Mst_IssueVoucher { get; set; }
    public string? Rt_Cols_Mst_IssueVoucherDtl { get; set; }
    public MstIssueVoucher? Mst_IssueVoucher { get; set; }
    public List<MstIssueVoucher>? Lst_Mst_IssueVoucher { get; set; }
    public List<MstIssueVoucherDtl>? Lst_Mst_IssueVoucherDtl { get; set; }
    public string? issueCode { get; set; }
}

public class MgRQ_Mst_IssueVoucherDtl : MgWARQBase
{
    public string? Rt_Cols_Mst_IssueVoucherDtl { get; set; }
    public MstIssueVoucherDtl? Mst_IssueVoucherDtl { get; set; }
    public List<MstIssueVoucherDtl>? Lst_Mst_IssueVoucherDtl { get; set; }
    public string? lstVoucherID { get; set; }
    public string? IssueCodeSys { get; set; }
    public string? VoucherNo { get; set; }
}

public class MgRQ_Pmt_PaymentOrder : MgWARQBase
{
    public string? Rt_Cols_Pmt_PaymentOrder { get; set; }
    public string? Rt_Cols_Pmt_PaymentOrderVoucher { get; set; }
    public PmtPaymentOrder? Pmt_PaymentOrder { get; set; }
    public List<PmtPaymentOrder>? Lst_Pmt_PaymentOrder { get; set; }
    public List<PmtPaymentOrderVoucher>? Lst_Pmt_PaymentOrderVoucher { get; set; }
    public string? fromCreateDate { get; set; }
    public string? toCreateDate { get; set; }
    public string? apprDTimeUTC { get; set; }
    public string? processDTimeUTC { get; set; }
    public string? pmtStatus { get; set; }
    public string? pmtOrdNoSys { get; set; }
    public string? orderNoSys { get; set; }
    public string? fromApproveDate { get; set; }
    public string? toApproveDate { get; set; }
}

public class MgRQ_Inos_LicOrgSolution : MgWARQBase
{
    public InosLicOrgSolution? Inos_LicOrgSolution { get; set; }
}

public class MgRQ_Customer_Sales : MgWARQBase
{
    public string? Rt_Cols_Customer_Sales { get; set; }
    public CustomerSales? Customer_Sales { get; set; }
    public List<CustomerSales>? Lst_Customer_Sales { get; set; }
}

public class MgRQ_Mst_OrderType : MgWARQBase
{
    public string? Rt_Cols_Mst_OrderType { get; set; }
    public MstOrderType? Mst_OrderType { get; set; }
    public string? flagOrderType { get; set; }
}

#endregion

#region CỤM 6: QContractController.cs DTOs

public class MgRQ_Sys_User : MgWARQBase
{
    public string? Rt_Cols_Sys_User { get; set; }
    public string? Rt_Cols_Sys_UserInGroup { get; set; }
    public SysUserAccount? Sys_User { get; set; }
    public string? ServiceCode { get; set; }
    public string? flagBG { get; set; }
    public string? customerCodeSys { get; set; }
    public string? userCode { get; set; }
    public string? orgIdSearch { get; set; }
    public string? keyword { get; set; }
}

public class MgRQ_MstSv_Sys_User : MgWARQBase
{
    public string? Rt_Cols_MstSv_Sys_User { get; set; }
    public SysUserAccount? MstSv_Sys_User { get; set; }
}

public class MgRQ_Contract_Contract : MgWARQBase
{
    public string? Rt_Cols_Contract_Contract { get; set; }
    public string? Rt_Cols_Contract_ContractDtl { get; set; }
    public string? Rt_Cols_Contract_ContractFiles { get; set; }
    public string? Rt_Cols_Contract_ContractParty { get; set; }
    public string? Rt_Cols_Contract_Checker { get; set; }
    public string? Rt_Cols_Contract_UserInContract { get; set; }
    public ContractContract? Contract_Contract { get; set; }
    public List<ContractContract>? Lst_Contract_Contract { get; set; }
    public List<ContractContractDtl>? Lst_Contract_ContractDtl { get; set; }
    public List<ContractChecker>? Lst_Contract_Checker { get; set; }
    public List<ContractContractParty>? Lst_Contract_ContractParty { get; set; }
    public List<ContractContractFiles>? Lst_Contract_ContractFiles { get; set; }
    public List<ContractContractTBody>? Lst_Contract_ContractTBody { get; set; }
    public List<ContractAttributeContract>? Lst_Contract_Attribute_Contract { get; set; }
    public List<ContractAttributeContractDtl>? Lst_Contract_Attribute_ContractDtl { get; set; }
    public List<ContractContractUser>? Lst_Contract_ContractUser { get; set; }
    public List<ContractContractChannel>? Lst_Contract_ContractChannel { get; set; }
    public List<ContractContractChannelOTP>? Lst_Contract_ContractChannelOTP { get; set; }
    public object? FlagIsEndUser { get; set; }
    public string? FlagSendAll { get; set; }
    public string? contractNo { get; set; }
    public string? contractCode { get; set; }
    public string? contractName { get; set; }
    public string? contractRefNo { get; set; }
    public string? createTimeFrom { get; set; }
    public string? createTimeTo { get; set; }
    public string? customerName { get; set; }
    public string? contractType { get; set; }
    public string? signBy { get; set; }
    public string? contractDateFrom { get; set; }
    public string? contractDateTo { get; set; }
    public string? contractStatus { get; set; }
    public string? effStatus { get; set; }
    public string? contractKeyword { get; set; }
    public string? customerKeyword { get; set; }
    public string? keywordPartner { get; set; }
    public string? contract { get; set; }
    public string? UserSignByMe { get; set; }
    public string? UserSignByOther { get; set; }
    public string? UserSign { get; set; }
    public string? FlagSendPartyCreate { get; set; }
}

public class MgRQ_Mst_ContractType : MgWARQBase
{
    public string? Rt_Cols_Mst_ContractType { get; set; }
    public MstContractType? Mst_ContractType { get; set; }
    public ContractChecker? Contract_Checker { get; set; }
}

public class MgRQ_Contract_Checker : MgWARQBase
{
    public string? Rt_Cols_Contract_Checker { get; set; }
    public ContractChecker? Contract_Checker { get; set; }
    public string? contractChecker { get; set; }
}

public class MgRQ_Contract_ContractParty : MgWARQBase
{
    public string? Rt_Cols_Contract_ContractParty { get; set; }
    public ContractContractParty? Contract_ContractParty { get; set; }
    public List<ContractContractFiles>? Lst_Contract_ContractFiles { get; set; }
    public string? contractParty { get; set; }
    public string? networkIDCreate { get; set; }
}

public class MgRQ_Mst_CurrencyEx : MgWARQBase
{
    public string? Rt_Cols_Mst_CurrencyEx { get; set; }
    public MstCurrencyEx? Mst_CurrencyEx { get; set; }
}

public class MgRQ_Sys_Access : MgWARQBase
{
    public string? Rt_Cols_Sys_Access { get; set; }
    public SysGroup? Sys_Group { get; set; }
    public SysAccess? Sys_Access { get; set; }
    public List<SysAccess>? Lst_Sys_Access { get; set; }
    public string? sysGroup { get; set; }
    public string? sysAccess { get; set; }
    public string? keyword { get; set; }
}

public class MgRQ_Contract_UserInContract : MgWARQBase
{
    public ContractContract? Contract_Contract { get; set; }
    public List<ContractUserInContract>? Lst_Contract_UserInContract { get; set; }
    public string? contract { get; set; }
    public string? userInContract { get; set; }
}

public class MgRQ_Rpt_ContractForDashboard : MgWARQBase
{
    public string? ReportDTimeFrom { get; set; }
    public string? ReportDTimeTo { get; set; }
}

public class MgRQ_Contract_SendHist : MgWARQBase
{
    public string? Rt_Cols_Contract_SendHist { get; set; }
    public ContractSendHist? Contract_SendHist { get; set; }
    public string? BulletinType { get; set; }
    public string? Contractcode { get; set; }
}

public class MgContractAttDto
{
    public object? Code { get; set; }
    public object? Name { get; set; }
    public object? Value { get; set; }
}

public class MgContractCheckerDto
{
    public object? UserCode { get; set; }
    public object? FlagCheck { get; set; }
    public object? FlagChecker { get; set; }
}

public class MgContractPartyDto
{
    public object? PartyCode { get; set; }
    public object? Description { get; set; }
    public object? CustomerCode { get; set; }
    public object? CustomerName { get; set; }
    public object? MST { get; set; }
    public object? CustomerAddress { get; set; }
    public object? CustomerPhoneNo { get; set; }
    public object? CustomerEmail { get; set; }
    public object? CustomerWebsite { get; set; }
    public object? BankAccountNo { get; set; }
    public object? BankName { get; set; }
    public object? RepresentName { get; set; }
    public object? RepresentPosition { get; set; }
    public object? CustomerCodeSys { get; set; }
    public object? ContractType { get; set; }
    public object? ContractTypeName { get; set; }
    public object? Remark { get; set; }
    public object? FlagOrgCreate { get; set; }
    public object? ValContract { get; set; }
    public object? ValPaymented { get; set; }
    public object? ValRemain { get; set; }
    public object? ValExchange { get; set; }
}

public class MgContractFileDto
{
    public object? FileId { get; set; }
    public object? FilePath { get; set; }
    public object? FileName { get; set; }
    public object? Description { get; set; }
    public object? IsFilePath { get; set; }
    public object? IsPublic { get; set; }
}

public class MgContractDetailDto
{
    public object? SpecCode { get; set; }
    public object? SpecName { get; set; }
    public object? VATRateCode { get; set; }
    public object? VATRate { get; set; }
    public object? UnitCode { get; set; }
    public object? UnitName { get; set; }
    public object? UnitPrice { get; set; }
    public object? Qty { get; set; }
    public object? ValContract { get; set; }
    public object? ValTax { get; set; }
    public object? DiscountRate { get; set; }
    public object? ValDiscount { get; set; }
    public object? Remark { get; set; }
}

public class MgContractModelDto
{
    public object? TContractCode { get; set; }
    public object? ContractCode { get; set; }
    public object? ContractName { get; set; }
    public object? ContractNo { get; set; }
    public object? ContractRefNo { get; set; }
    public object? ContractDateUTC { get; set; }
    public object? EffDateStart { get; set; }
    public object? ContractType { get; set; }
    public object? ContractTypeName { get; set; }
    public object? EffDateEnd { get; set; }
    public object? CurrencyCode { get; set; }
    public object? CurrencyName { get; set; }
    public object? CurrencyRate { get; set; }
    public object? ContractBody { get; set; }
    public object? ValContract { get; set; }
    public object? ValExchange { get; set; }
    public object? ValPaymented { get; set; }
    public object? ValRemain { get; set; }
    public object? AttFileId { get; set; }
    public object? AttFileName { get; set; }
    public object? AttIsFilePath { get; set; }
    public object? AttFilePath { get; set; }
    public object? ContractFileVersion { get; set; }
    public object? FlagContractAnnex { get; set; }
    public object? IsAttachFileContract { get; set; }
    public object? FlagFileContract { get; set; }
    public object? SignedFileContent { get; set; }
    public object? ContractFileName { get; set; }
    public object? ContractFilePath { get; set; }
    public object? SignType { get; set; }
    public object? FlagOrgCreate { get; set; }
    public object? ContractStatus { get; set; }
    public object? Remark { get; set; }
    public object? ContractDay { get; set; }
    public object? ContractMonth { get; set; }
    public object? ContractYear { get; set; }
    public object? QRCode { get; set; }
    public List<MgContractAttDto>? AttList { get; set; }
    public List<MgContractFileDto>? FileList { get; set; }
    public List<MgContractPartyDto>? PartyList { get; set; }
    public List<MgContractCheckerDto>? CheckerList { get; set; }
    public List<MgContractDetailDto>? DetailList { get; set; }
}

public class MgESignModel : MgWARQBase
{
    public MgContractModelDto? ContractModel { get; set; }
    public string? contractSign { get; set; }
}

#endregion
