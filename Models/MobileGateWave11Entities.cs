using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 11 ENTITIES: InosMstBizSize, InosMstBizType
// (InosMstBizField, MapDealerDiscount, MstSvOrgInNetwork từ MobileGateWave6Entities.cs;
//  RptSvSysGroup, RptSvSysAccess, RptSvSysUserInGroup từ MobileGateWave4Entities.cs)
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 50: iNOSMstBizSizeController.cs — Danh mục Quy mô doanh nghiệp iNOS

/// <summary>Danh mục quy mô doanh nghiệp iNOS — port 1:1 iNOS_Mst_BizSize.cs (6 cột nghiệp vụ).</summary>
public class InosMstBizSize : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã quy mô doanh nghiệp.</summary>
    public string BizSizeCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên quy mô doanh nghiệp.</summary>
    public string BizSizeName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 51: iNOSMstBizTypeController.cs — Danh mục Loại hình doanh nghiệp iNOS

/// <summary>Danh mục loại hình doanh nghiệp iNOS — port 1:1 iNOS_Mst_BizType.cs (6 cột nghiệp vụ).</summary>
public class InosMstBizType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại hình doanh nghiệp.</summary>
    public string BizType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại hình doanh nghiệp.</summary>
    public string BizTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion
