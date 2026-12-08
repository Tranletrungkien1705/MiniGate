namespace MiniGate.Models;

// ============================================================================
// WAVE 10 DTOs (RQ / RT) cho 8 controller MobileGate:
// SysObject, SysObjectInModules, SysSolution, SysAccess,
// SysUserInGroup, SysUserLicense, Mst_InvInType, MstSvMstNetwork
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region 1. SysObject DTOs

public class MgRQ_Sys_Object : MgWARQBase
{
    public string? Rt_Cols_Sys_Object { get; set; }
    public SysObject? Sys_Object { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Sys_Object : MgWARTBase
{
    public List<SysObject> Lst_Sys_Object { get; set; } = new();
}

public class MgRQ_RptSv_Sys_Object : MgWARQBase
{
    public string? Rt_Cols_RptSv_Sys_Object { get; set; }
    public RptSvSysObject? RptSv_Sys_Object { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_RptSv_Sys_Object : MgWARTBase
{
    public List<RptSvSysObject> Lst_RptSv_Sys_Object { get; set; } = new();
}

#endregion

#region 2. SysObjectInModules DTOs

public class MgRQ_Sys_ObjectInModules : MgWARQBase
{
    public string? Rt_Cols_Sys_ObjectInModules { get; set; }
    public SysModules? Sys_Modules { get; set; }
    public SysObjectInModules? Sys_ObjectInModules { get; set; }
    public List<SysObjectInModules>? Lst_Sys_ObjectInModules { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Sys_ObjectInModules : MgWARTBase
{
    public List<SysObjectInModules> Lst_Sys_ObjectInModules { get; set; } = new();
}

#endregion

#region 3. SysSolution DTOs

public class MgRQ_Sys_Solution : MgWARQBase
{
    public string? Rt_Cols_Sys_Solution { get; set; }
    public SysSolution? Sys_Solution { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Sys_Solution : MgWARTBase
{
    public List<SysSolution> Lst_Sys_Solution { get; set; } = new();
}

#endregion

#region 4. SysAccess DTOs

public class MgRT_Sys_Access : MgWARTBase
{
    public List<SysAccess> Lst_Sys_Access { get; set; } = new();
}

#endregion

#region 5. SysUserInGroup DTOs

public class MgRQ_Sys_UserInGroup : MgWARQBase
{
    public SysGroup? Sys_Group { get; set; }
    public List<SysUserInGroup>? Lst_Sys_UserInGroup { get; set; }
    public string? sysGroup { get; set; }
    public string? sysUserInGroup { get; set; }
}

public class MgRT_Sys_UserInGroup : MgWARTBase
{
    public List<SysUserInGroup> Lst_Sys_UserInGroup { get; set; } = new();
}

#endregion

#region 6. SysUserLicense DTOs

public class MgRQ_Sys_UserLicense : MgWARQBase
{
}

public class MgRT_Sys_UserLicense : MgWARTBase
{
    public List<SysUserLicense> Lst_Sys_UserLicense { get; set; } = new();
    public List<SysUserLicenseModule> Lst_Sys_UserLicenseModules { get; set; } = new();
    public List<SysOrgLicenseModule> Lst_Sys_OrgLicenseModules { get; set; } = new();
}

#endregion

#region 7. Mst_InvInType DTOs

public class MgRQ_Mst_InvInType : MgWARQBase
{
    public string? AppVersion { get; set; }
    public string? Rt_Cols_Mst_InvInType { get; set; }
    public MstInvInType? Mst_InvInType { get; set; }
    public string? keyword { get; set; }
}

public class MgRT_Mst_InvInType : MgWARTBase
{
    public List<MstInvInType> Lst_Mst_InvInType { get; set; } = new();
}

#endregion

#region 8. MstSvMstNetwork DTOs

public class MgRQ_MstSv_Mst_Network : MgWARQBase
{
    public string? Rt_Cols_MstSv_Mst_Network { get; set; }
    public MstSvNetwork? MstSv_Mst_Network { get; set; }
    public string? SysCodeOS { get; set; }
    public List<string>? LstSolutionCode { get; set; }
}

public class MgRT_MstSv_Mst_Network : MgWARTBase
{
    public List<MstSvNetwork> Lst_MstSv_Mst_Network { get; set; } = new();
}

#endregion
