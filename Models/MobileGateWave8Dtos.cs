namespace MiniGate.Models;

// ============================================================================
// WAVE 8 DTOs (RQ / RT) cho 8 controller MobileGate
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

#region 1. MstDepartment DTOs

public class MgRQ_Mst_Department : MgWARQBase
{
    public string? Rt_Cols_Mst_Department { get; set; }
    public MstDepartment? Mst_Department { get; set; }
    public List<MstDepartment>? Lst_Mst_Department { get; set; }
}

public class MgRT_Mst_Department : MgWARTBase
{
    public List<MstDepartment> Lst_Mst_Department { get; set; } = new();
}

#endregion

#region 2. MstDealer DTOs

public class MgRQ_Mst_Dealer : MgWARQBase
{
    public string? Rt_Cols_Mst_Dealer { get; set; }
    public MstDealer? Mst_Dealer { get; set; }
    public List<MstDealer>? Lst_Mst_Dealer { get; set; }
}

public class MgRT_Mst_Dealer : MgWARTBase
{
    public List<MstDealer> Lst_Mst_Dealer { get; set; } = new();
}

#endregion

#region 3. MstProvince DTOs

public class MgRQ_Mst_Province : MgWARQBase
{
    public string? Rt_Cols_Mst_Province { get; set; }
    public MstProvince? Mst_Province { get; set; }
    public List<MstProvince>? Lst_Mst_Province { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_Province : MgWARTBase
{
    public List<MstProvince> Lst_Mst_Province { get; set; } = new();
}

#endregion

#region 4. MstDistrict DTOs

public class MgRQ_Mst_District : MgWARQBase
{
    public string? Rt_Cols_Mst_District { get; set; }
    public MstDistrict? Mst_District { get; set; }
    public List<MstDistrict>? Lst_Mst_District { get; set; }
    public string? provinceCode { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_District : MgWARTBase
{
    public List<MstDistrict> Lst_Mst_District { get; set; } = new();
}

#endregion

#region 5. MstGovTaxID DTOs

public class MgRQ_Mst_GovTaxID : MgWARQBase
{
    public string? Rt_Cols_Mst_GovTaxID { get; set; }
    public MstGovTaxID? Mst_GovTaxID { get; set; }
    public List<MstGovTaxID>? Lst_Mst_GovTaxID { get; set; }
    public string? provinceCode { get; set; }
    public string? districtCode { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_GovTaxID : MgWARTBase
{
    public List<MstGovTaxID> Lst_Mst_GovTaxID { get; set; } = new();
}

#endregion

#region 6. MstNNTType DTOs

public class MgRQ_Mst_NNTType : MgWARQBase
{
    public string? Rt_Cols_Mst_NNTType { get; set; }
    public MstNNTType? Mst_NNTType { get; set; }
    public List<MstNNTType>? Lst_Mst_NNTType { get; set; }
}

public class MgRT_Mst_NNTType : MgWARTBase
{
    public List<MstNNTType> Lst_Mst_NNTType { get; set; } = new();
}

#endregion

#region 7. MstCustomerNNT DTOs

public class MgRQ_Mst_CustomerNNT : MgWARQBase
{
    public string? Rt_Cols_Mst_CustomerNNT { get; set; }
    public MstCustomerNNT? Mst_CustomerNNT { get; set; }
    public List<MstCustomerNNT>? Lst_Mst_CustomerNNT { get; set; }
}

public class MgRT_Mst_CustomerNNT : MgWARTBase
{
    public List<MstCustomerNNT> Lst_Mst_CustomerNNT { get; set; } = new();
}

#endregion

#region 8. MstCustomerNNTType DTOs

public class MgRQ_Mst_CustomerNNTType : MgWARQBase
{
    public string? Rt_Cols_Mst_CustomerNNTType { get; set; }
    public MstCustomerNNTType? Mst_CustomerNNTType { get; set; }
    public List<MstCustomerNNTType>? Lst_Mst_CustomerNNTType { get; set; }
}

public class MgRT_Mst_CustomerNNTType : MgWARTBase
{
    public List<MstCustomerNNTType> Lst_Mst_CustomerNNTType { get; set; } = new();
}

#endregion
