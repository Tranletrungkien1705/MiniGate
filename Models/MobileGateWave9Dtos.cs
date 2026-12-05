namespace MiniGate.Models;

// ============================================================================
// WAVE 9 DTOs (RQ / RT) cho 8 controller MobileGate:
// MstNNT, MstGovIDType, MstInvoiceType, MstPaymentMethods,
// MstVATRate, MstInvoiceNNTType, MstUserBlackList, SysGroup
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

#region 1. MstNNT DTOs

public class MgInos_UserInput
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? Language { get; set; }
    public string? TimeZone { get; set; }
    public string? VerificationCode { get; set; }
}

public class MgInos_OrgInput
{
    public string? ParentId { get; set; }
    public string? Name { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNo { get; set; }
    public string? Description { get; set; }
    public bool? Enable { get; set; }
}

public class MgInos_LicOrder
{
    public string? OrderId { get; set; }
    public string? PackageCode { get; set; }
    public int QtyLicense { get; set; }
    public double TotalCost { get; set; }
    public string? DiscountCode { get; set; }
    public double DiscountAmount { get; set; }
    public string? DiscountType { get; set; }
    public double Commission { get; set; }
    public string? Status { get; set; }
}

public class MgRT_Mst_NNT : MgWARTBase
{
    public List<MstNNT> Lst_Mst_NNT { get; set; } = new();
    public MgInos_LicOrder? Inos_LicOrder { get; set; }
    public List<MgInos_LicOrder> Lst_Inos_LicOrder { get; set; } = new();
}

#endregion

#region 2. MstGovIDType DTOs

public class MgRQ_Mst_GovIDType : MgWARQBase
{
    public string? Rt_Cols_Mst_GovIDType { get; set; }
    public MstGovIDType? Mst_GovIDType { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_GovIDType : MgWARTBase
{
    public List<MstGovIDType> Lst_Mst_GovIDType { get; set; } = new();
}

#endregion

#region 3. MstInvoiceType DTOs

public class MgRQ_Mst_InvoiceType : MgWARQBase
{
    public string? Rt_Cols_Mst_InvoiceType { get; set; }
    public MstInvoiceType? Mst_InvoiceType { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_InvoiceType : MgWARTBase
{
    public List<MstInvoiceType> Lst_Mst_InvoiceType { get; set; } = new();
}

#endregion

#region 4. MstPaymentMethods DTOs

public class MgRQ_Mst_PaymentMethods : MgWARQBase
{
    public string? Rt_Cols_Mst_PaymentMethods { get; set; }
    public MstPaymentMethods? Mst_PaymentMethods { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_PaymentMethods : MgWARTBase
{
    public List<MstPaymentMethods> Lst_Mst_PaymentMethods { get; set; } = new();
}

#endregion

#region 5. MstVATRate DTOs

public class MgRQ_Mst_VATRate : MgWARQBase
{
    public string? Rt_Cols_Mst_VATRate { get; set; }
    public MstVATRate? Mst_VATRate { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_VATRate : MgWARTBase
{
    public List<MstVATRate> Lst_Mst_VATRate { get; set; } = new();
}

#endregion

#region 6. MstInvoiceNNTType DTOs

public class MgRQ_Mst_InvoiceNNTType : MgWARQBase
{
    public string? Rt_Cols_Mst_InvoiceNNTType { get; set; }
    public MstInvoiceNNTType? Mst_InvoiceNNTType { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_InvoiceNNTType : MgWARTBase
{
    public List<MstInvoiceNNTType> Lst_Mst_InvoiceNNTType { get; set; } = new();
}

#endregion

#region 7. MstUserBlackList DTOs

public class MgRT_Mst_UserBlackList : MgWARTBase
{
    public List<MstUserBlackList> Lst_Mst_UserBlackList { get; set; } = new();
}

#endregion

#region 8. SysGroup DTOs

public class MgRQ_Sys_Group : MgWARQBase
{
    public string? Rt_Cols_Sys_Group { get; set; }
    public string? Rt_Cols_Sys_UserInGroup { get; set; }
    public SysGroup? Sys_Group { get; set; }
    public List<SysGroup>? Lst_Sys_Group { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Sys_Group : MgWARTBase
{
    public List<SysGroup> Lst_Sys_Group { get; set; } = new();
    public List<SysUserInGroup> Lst_Sys_UserInGroup { get; set; } = new();
}

#endregion
