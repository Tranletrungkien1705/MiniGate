namespace MiniGate.Models;

// ============================================================================
// WAVE 11 DTOs (RQ / RT) cho 8 controller MobileGate:
// iNOSMstBizField, iNOSMstBizSize, iNOSMstBizType, MstSvOrgInNetwork,
// RptSvMapDealerDiscount, RptSvSysGroup, RptSvSysAccess, RptSvSysUserInGroup
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

#region 1. iNOSMstBizField DTOs

public class MgRQ_iNOS_Mst_BizField : MgWARQBase
{
    public string? Rt_Cols_iNOS_Mst_BizField { get; set; }
    public InosMstBizField? iNOS_Mst_BizField { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_iNOS_Mst_BizField : MgWARTBase
{
    public List<InosMstBizField> Lst_iNOS_Mst_BizField { get; set; } = new();
}

#endregion

#region 2. iNOSMstBizSize DTOs

public class MgRQ_iNOS_Mst_BizSize : MgWARQBase
{
    public string? Rt_Cols_iNOS_Mst_BizSize { get; set; }
    public InosMstBizSize? iNOS_Mst_BizSize { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_iNOS_Mst_BizSize : MgWARTBase
{
    public List<InosMstBizSize> Lst_iNOS_Mst_BizSize { get; set; } = new();
}

#endregion

#region 3. iNOSMstBizType DTOs

public class MgRQ_iNOS_Mst_BizType : MgWARQBase
{
    public string? Rt_Cols_iNOS_Mst_BizType { get; set; }
    public InosMstBizType? iNOS_Mst_BizType { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_iNOS_Mst_BizType : MgWARTBase
{
    public List<InosMstBizType> Lst_iNOS_Mst_BizType { get; set; } = new();
}

#endregion

#region 4. RptSvSysGroup DTOs

public class MgRQ_RptSv_Sys_Group : MgWARQBase
{
    public string? Rt_Cols_RptSv_Sys_Group { get; set; }
    public string? Rt_Cols_RptSv_Sys_UserInGroup { get; set; }
    public RptSvSysGroup? RptSv_Sys_Group { get; set; }
    public List<RptSvSysGroup>? Lst_RptSv_Sys_Group { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_RptSv_Sys_Group : MgWARTBase
{
    public List<RptSvSysGroup> Lst_RptSv_Sys_Group { get; set; } = new();
    public List<RptSvSysUserInGroup> Lst_RptSv_Sys_UserInGroup { get; set; } = new();
}

#endregion

#region 5. RptSvSysAccess DTOs

public class MgRQ_RptSv_Sys_Access : MgWARQBase
{
    public string? Rt_Cols_RptSv_Sys_Access { get; set; }
    public RptSvSysGroup? RptSv_Sys_Group { get; set; }
    public RptSvSysAccess? RptSv_Sys_Access { get; set; }
    public List<RptSvSysAccess>? Lst_RptSv_Sys_Access { get; set; }
    public string? rptSvSysGroup { get; set; }
    public string? rptSvSysAccess { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_RptSv_Sys_Access : MgWARTBase
{
    public List<RptSvSysAccess> Lst_RptSv_Sys_Access { get; set; } = new();
}

#endregion

#region 6. RptSvSysUserInGroup DTOs

public class MgRQ_RptSv_Sys_UserInGroup : MgWARQBase
{
    public RptSvSysGroup? RptSv_Sys_Group { get; set; }
    public List<RptSvSysUserInGroup>? Lst_RptSv_Sys_UserInGroup { get; set; }
    public string? rptSvSysGroup { get; set; }
    public string? rptSvSysUserInGroup { get; set; }
}

public class MgRT_RptSv_Sys_UserInGroup : MgWARTBase
{
    public List<RptSvSysUserInGroup> Lst_RptSv_Sys_UserInGroup { get; set; } = new();
}

#endregion
