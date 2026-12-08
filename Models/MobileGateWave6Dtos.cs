namespace MiniGate.Models;

// ============================================================================
// WAVE 6 DTOs (RQ / RT) cho 8 controller MobileGate
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region 1. Invoicelicense DTOs

public class MgRQ_Invoice_license : MgWARQBase
{
    public string? Rt_Cols_Invoice_license { get; set; }
    public string? Rt_Cols_Invoice_licenseCreHist { get; set; }
    public InvoiceLicense? Invoice_license { get; set; }
    public InvoiceLicenseCreHist? Invoice_licenseCreHist { get; set; }
    public List<InvoiceLicenseCreHist>? Lst_Invoice_licenseCreHist { get; set; }
}

public class MgRT_Invoice_license : MgWARTBase
{
    public List<InvoiceLicense> Lst_Invoice_license { get; set; } = new();
    public List<InvoiceLicenseCreHist> Lst_Invoice_licenseCreHist { get; set; } = new();
}

public class MgRQ_Invoice_licenseCreHist : MgWARQBase
{
    public string? Rt_Cols_Invoice_licenseCreHist { get; set; }
    public string? Rt_Cols_OS_Inos_OrgLicense { get; set; }
    public string? Rt_Cols_OS_Inos_Package { get; set; }
    public string? Rt_Cols_OS_Inos_OrgSolution { get; set; }
    public string? Rt_Cols_OS_Inos_Modules { get; set; }
    public InvoiceLicenseCreHist? Invoice_licenseCreHist { get; set; }
    public List<InvoiceLicenseCreHist>? Lst_Invoice_licenseCreHist { get; set; }
}

public class MgRT_Invoice_licenseCreHist : MgWARTBase
{
    public List<InvoiceLicenseCreHist> Lst_Invoice_licenseCreHist { get; set; } = new();
}

#endregion

#region 2–4. InvoiceCustomField / InvoiceDtlCustomField / InvoiceTempCustomField DTOs

public class MgRQ_Invoice_CustomField : MgWARQBase
{
    public string? Rt_Cols_Invoice_CustomField { get; set; }
    public InvoiceCustomField? Invoice_CustomField { get; set; }
    public List<InvoiceCustomField>? Lst_Invoice_CustomField { get; set; }
}

public class MgRT_Invoice_CustomField : MgWARTBase
{
    public List<InvoiceCustomField> Lst_Invoice_CustomField { get; set; } = new();
}

public class MgRQ_Invoice_DtlCustomField : MgWARQBase
{
    public string? Rt_Cols_Invoice_DtlCustomField { get; set; }
    public InvoiceDtlCustomField? Invoice_DtlCustomField { get; set; }
    public List<InvoiceDtlCustomField>? Lst_Invoice_DtlCustomField { get; set; }
}

public class MgRT_Invoice_DtlCustomField : MgWARTBase
{
    public List<InvoiceDtlCustomField> Lst_Invoice_DtlCustomField { get; set; } = new();
}

public class MgRQ_Invoice_TempCustomField : MgWARQBase
{
    public string? Rt_Cols_Invoice_TempCustomField { get; set; }
    public InvoiceTempCustomField? Invoice_TempCustomField { get; set; }
    public List<InvoiceTempCustomField>? Lst_Invoice_TempCustomField { get; set; }
}

public class MgRT_Invoice_TempCustomField : MgWARTBase
{
    public List<InvoiceTempCustomField> Lst_Invoice_TempCustomField { get; set; } = new();
}

#endregion

#region 5. MapDealerDiscount DTOs

public class MgRQ_Map_DealerDiscount : MgWARQBase
{
    public string? Rt_Cols_Map_DealerDiscount { get; set; }
    public MapDealerDiscount? Map_DealerDiscount { get; set; }
    public List<MapDealerDiscount>? Lst_Map_DealerDiscount { get; set; }
}

public class MgRT_Map_DealerDiscount : MgWARTBase
{
    public List<MapDealerDiscount> Lst_Map_DealerDiscount { get; set; } = new();
}

#endregion

#region 6. MasterServer DTOs

public class MgRQ_MstSv_Sys_User_W6 : MgWARQBase
{
    public string? Rt_Cols_MstSv_Sys_User { get; set; }
    public MstSvSysUser? MstSv_Sys_User { get; set; }
    public List<MstSvSysUser>? Lst_MstSv_Sys_User { get; set; }
    public string? UserCode { get; set; }
    public string? UserPassword { get; set; }
}

public class MgRT_MstSv_Sys_User : MgWARTBase
{
    public List<MstSvSysUser> Lst_MstSv_Sys_User { get; set; } = new();
}

public class MgRQ_MstSv_Inos_User : MgWARQBase
{
    public string? Rt_Cols_MstSv_Inos_User { get; set; }
    public MstSvInosUser? MstSv_Inos_User { get; set; }
    public List<MstSvInosUser>? Lst_MstSv_Inos_User { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public class MgRT_MstSv_Inos_User : MgWARTBase
{
    public List<MstSvInosUser> Lst_MstSv_Inos_User { get; set; } = new();
}

public class MgRQ_MstSv_Inos_Org : MgWARQBase
{
    public string? Rt_Cols_MstSv_Inos_Org { get; set; }
    public MstSvInosOrg? MstSv_Inos_Org { get; set; }
    public List<MstSvInosOrg>? Lst_MstSv_Inos_Org { get; set; }
}

public class MgRT_MstSv_Inos_Org : MgWARTBase
{
    public List<MstSvInosOrg> Lst_MstSv_Inos_Org { get; set; } = new();
}

public class MgRQ_MstSv_OrgInNetwork : MgWARQBase
{
    public string? Rt_Cols_MstSv_OrgInNetwork { get; set; }
    public MstSvOrgInNetwork? MstSv_OrgInNetwork { get; set; }
    public List<MstSvOrgInNetwork>? Lst_MstSv_OrgInNetwork { get; set; }
}

public class MgRT_MstSv_OrgInNetwork : MgWARTBase
{
    public List<MstSvOrgInNetwork> Lst_MstSv_OrgInNetwork { get; set; } = new();
}

public class MgRQ_Map_Network_SysOutSide : MgWARQBase
{
    public string? Rt_Cols_Map_Network_SysOutSide { get; set; }
    public MapNetworkSysOutSide? Map_Network_SysOutSide { get; set; }
    public string? TokenID { get; set; }
}

public class MgRT_Map_Network_SysOutSide : MgWARTBase
{
    public List<MapNetworkSysOutSide> Lst_Map_Network_SysOutSide { get; set; } = new();
}

#endregion

#region 7–8. MGProductCenter & LQDMS DTOs

public class MgRQ_LQDMS_Product : MgWARQBase
{
    public string? Rt_Cols_Mst_Product { get; set; }
    public string? Rt_Cols_Prd_BOM { get; set; }
    public string? Rt_Cols_Prd_Attribute { get; set; }
    public string? Rt_Cols_Mst_ProductImages { get; set; }
    public string? Rt_Cols_Mst_ProductFiles { get; set; }
    public string? invCode { get; set; }
    public string? productCodeBase { get; set; }
    public string? productCode { get; set; }
    public string? productCodeUser { get; set; }
    public string? productType { get; set; }
    public string? productGrpCode { get; set; }
    public string? productKeyword { get; set; }
    public string? FlagRecommend { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_LQDMS_Customer : MgWARQBase
{
    public string? Rt_Cols_Mst_Customer { get; set; }
    public string? Rt_Cols_UserOwner_Customer { get; set; }
    public string? Rt_Cols_Mst_CustomerInCustomerGroup { get; set; }
    public MstCustomer? Mst_Customer { get; set; }
    public List<MstCustomer>? Lst_Mst_Customer { get; set; }
    public string? customerKeyword { get; set; }
    public string? customerType { get; set; }
    public string? flagCustomer { get; set; }
    public string? lstCustomerCode { get; set; }
    public string? flagCreate { get; set; }
}

public class MgRQ_LQDMS_Common : MgWARQBase
{
    public string? keyword { get; set; }
    public string? userCode { get; set; }
    public string? areaCode { get; set; }
    public string? provinceCode { get; set; }
    public string? districtCode { get; set; }
    public string? wardCode { get; set; }
    public string? customerType { get; set; }
    public string? customerGrpCode { get; set; }
    public string? customerSourceCode { get; set; }
    public string? govIDType { get; set; }
    public string? govTaxID { get; set; }
    public string? bizFieldCode { get; set; }
    public string? orderType { get; set; }
    public string? customerCode { get; set; }
    public string? customerName { get; set; }
    public string? issueCodeSys { get; set; }
    public string? cmsPolicyCodeSys { get; set; }
    public string? orderPDNoSys { get; set; }
    public string? cmsPmtNoSys { get; set; }
    public string? debtPmtNoSys { get; set; }
    public string? dealCode { get; set; }
    public string? dealStatus { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? orderStatus { get; set; }
    public string? orderNoSys { get; set; }
    public string? orderNo { get; set; }
    public string? mst { get; set; }
    public string? acemail { get; set; }
    public string? acName { get; set; }
    public string? prmCodeSys { get; set; }
    public string? prmMainType { get; set; }
    public string? prmPrmType { get; set; }
    public string? prdPriceCode { get; set; }
    public string? pmtOrdNoSys { get; set; }
    public string? FlagActive { get; set; }
    public MstCustomerPotential? Mst_Customer_Potential { get; set; }
    public List<MstCustomerPotential>? Lst_Mst_Customer_Potential { get; set; }
    public List<MstCustomerPotentialDtl>? Lst_Mst_Customer_PotentialDtl { get; set; }
    public OrdOrderSR? Ord_OrderSR { get; set; }
    public List<OrdOrderSR>? Lst_Ord_OrderSR { get; set; }
    public List<OrdOrderSRDtl>? Lst_Ord_OrderSRDtl { get; set; }
    public PmtPaymentOrder? Pmt_PaymentOrder { get; set; }
    public List<PmtPaymentOrder>? Lst_Pmt_PaymentOrder { get; set; }
    public List<PmtPaymentOrderVoucher>? Lst_Pmt_PaymentOrderVoucher { get; set; }
}

#endregion
