using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 9 ENTITIES: MstPaymentMethods, MstVATRate, MstInvoiceNNTType
// (MstNNT dùng từ MobileGateEntities.cs; SysGroup từ MobileGateWave3Entities.cs;
//  MstInvoiceType từ MobileGateWave4Entities.cs; MstUserBlackList từ MobileGateWave5Entities.cs;
//  MstGovIDType từ MobileGateWave6Entities.cs)
// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Common\Models
// ============================================================================

#region CỤM 37: MstPaymentMethodsController.cs — Danh mục Phương thức thanh toán

/// <summary>Danh mục phương thức thanh toán — port 1:1 Mst_PaymentMethods.cs (7 cột nghiệp vụ).</summary>
public class MstPaymentMethods : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phương thức thanh toán (TM, CK, TM/CK...).</summary>
    public string PaymentMethodCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên phương thức thanh toán.</summary>
    public string PaymentMethodName { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 38: MstVATRateController.cs — Danh mục Thuế suất GTGT

/// <summary>Danh mục thuế suất GTGT — port 1:1 Mst_VATRate.cs (8 cột nghiệp vụ).</summary>
public class MstVATRate : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã thuế suất GTGT (0, 5, 8, 10, KCT, KKKNT).</summary>
    public string VATRateCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Giá trị thuế suất (% hoặc ký hiệu).</summary>
    public double VATRate { get; set; }
    /// <summary>Mô tả thuế suất GTGT.</summary>
    public string VATDesc { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 39: MstInvoiceNNTTypeController.cs — Danh mục Loại người nộp thuế hóa đơn

/// <summary>Danh mục loại người nộp thuế hóa đơn — port 1:1 Mst_InvoiceNNTType.cs (5 cột nghiệp vụ).</summary>
public class MstInvoiceNNTType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại NNT hóa đơn.</summary>
    public string InvoiceNNTTypeCode { get; set; } = "";
    /// <summary>Mô tả loại NNT hóa đơn.</summary>
    public string Desc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion
