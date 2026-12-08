using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 10 ENTITIES: RptSvSysObject, SysUserLicense, SysUserLicenseModule,
//                   SysOrgLicenseModule, MstInvInType, MQMstNetwork
// (SysObject, SysObjectInModules, SysModules, SysSolution, SysUserInGroup
//  từ MobileGateWave4Entities.cs; SysAccess, SysGroup từ MobileGateWave3Entities.cs;
//  MstSvNetwork từ MobileGateEntities.cs)
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 41: SysObjectController.cs — Đối tượng phân quyền ReportServer

/// <summary>Đối tượng phân quyền ReportServer — port 1:1 RptSv_Sys_Object.cs (9 cột nghiệp vụ).</summary>
public class RptSvSysObject : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã đối tượng phân quyền.</summary>
    public string ObjectCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên đối tượng phân quyền.</summary>
    public string ObjectName { get; set; } = "";
    /// <summary>Mã dịch vụ / phân hệ.</summary>
    public string ServiceCode { get; set; } = "";
    /// <summary>Loại đối tượng (MENU, FUNC...).</summary>
    public string ObjectType { get; set; } = "";
    /// <summary>Cờ mở modal thực thi (1/0).</summary>
    public string FlagExecModal { get; set; } = "0";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 46: SysUserLicenseController.cs — Bản quyền người dùng & tổ chức

/// <summary>Bản quyền người dùng — port 1:1 bảng Sys_UserLicense trong System.cs (7 cột nghiệp vụ).</summary>
public class SysUserLicense : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mật khẩu mã hóa Base64 (ẩn khỏi JSON trả về).</summary>
    [JsonIgnore] public string UserPasswordEncode { get; set; } = "";
    /// <summary>Mật khẩu băm SHA256 (ẩn khỏi JSON trả về).</summary>
    [JsonIgnore] public string UserPasswordHash { get; set; } = "";
    /// <summary>Thời điểm truy cập gần nhất UTC.</summary>
    public string LastAccessDTimeUTC { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Module bản quyền của người dùng — port 1:1 bảng Sys_UserLicenseModules trong System.cs (5 cột nghiệp vụ).</summary>
public class SysUserLicenseModule : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Mã module.</summary>
    public string ModuleCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Module bản quyền theo tổ chức — port 1:1 bảng Sys_OrgLicenseModules trong System.cs (6 cột nghiệp vụ).</summary>
public class SysOrgLicenseModule : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã module.</summary>
    public string ModuleCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số lượng bản quyền.</summary>
    public double Qty { get; set; }
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 47: Mst_InvInTypeController.cs — Danh mục Loại nhập kho

/// <summary>Danh mục loại nhập kho — port 1:1 Mst_InvInType.cs (8 cột nghiệp vụ).</summary>
public class MstInvInType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã loại nhập kho (IN_BUY, IN_PROD, IN_RETURN...).</summary>
    public string InvInType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại nhập kho.</summary>
    public string InvInTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Cờ thống kê báo cáo (1/0).</summary>
    public string FlagStatistic { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 48: MstSvMstNetworkController.cs — Hàng đợi khởi tạo Network MasterServer

/// <summary>Hàng đợi khởi tạo Network — port 1:1 bảng MQ_Mst_Network trong MasterServer.cs (10 cột nghiệp vụ).</summary>
public class MQMstNetwork : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã số thuế.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã tổ chức MobileGate (map cột MgOrgID trên DB).</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã OrgID theo giải pháp (Solution).</summary>
    public string OrgIDSln { get; set; } = "";
    /// <summary>Tên Network.</summary>
    public string NetworkName { get; set; } = "";
    /// <summary>Địa chỉ WebService.</summary>
    public string WSUrlAddr { get; set; } = "";
    /// <summary>Địa chỉ Database.</summary>
    public string DBUrlAddr { get; set; } = "";
    /// <summary>Cờ đã khởi tạo hoàn tất (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion
