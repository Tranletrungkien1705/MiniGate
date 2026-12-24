using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 13 MOBILE CATALOG & DEVICE ENTITIES (MstModel, MstSpec, MstSpecPrice, PrdProductID, Sync)
// ============================================================================

public static class MgErrW13
{
    public const string Mst_Model_Get = "ErridNPrdCenter.WA_Mst_Model_Get";
    public const string Mst_Model_Create = "ErridNPrdCenter.WA_Mst_Model_Create";
    public const string Mst_Model_Update = "ErridNPrdCenter.WA_Mst_Model_Update";
    public const string Mst_Model_Delete = "ErridNPrdCenter.WA_Mst_Model_Delete";
    public const string Mst_Model_Exist = "ErridNPrdCenter.Mst_Model_CheckDB_ModelExist";
    public const string Mst_Model_NotFound = "ErridNPrdCenter.Mst_Model_CheckDB_ModelNotFound";

    public const string Mst_Spec_Get = "ErridNPrdCenter.WA_Mst_Spec_Get";
    public const string Mst_Spec_Add = "ErridNPrdCenter.WA_Mst_Spec_Add";
    public const string Mst_Spec_Upd = "ErridNPrdCenter.WA_Mst_Spec_Upd";
    public const string Mst_Spec_Del = "ErridNPrdCenter.WA_Mst_Spec_Del";
    public const string Mst_Spec_Exist = "ErridNPrdCenter.Mst_Spec_CheckDB_SpecExist";
    public const string Mst_Spec_NotFound = "ErridNPrdCenter.Mst_Spec_CheckDB_SpecNotFound";

    public const string Mst_SpecPrice_Get = "ErridNPrdCenter.WA_Mst_SpecPrice_Get";
    public const string Mst_SpecPrice_Create = "ErridNPrdCenter.WA_Mst_SpecPrice_Create";
    public const string Mst_SpecPrice_Update = "ErridNPrdCenter.WA_Mst_SpecPrice_Update";
    public const string Mst_SpecPrice_Delete = "ErridNPrdCenter.WA_Mst_SpecPrice_Delete";
    public const string Mst_SpecPrice_NotFound = "ErridNPrdCenter.Mst_SpecPrice_CheckDB_NotFound";

    public const string Prd_ProductID_Get = "ErridNPrdCenter.WA_Prd_ProductID_Get";
    public const string Prd_ProductID_Create = "ErridNPrdCenter.WA_Prd_ProductID_Create";
    public const string Prd_ProductID_Update = "ErridNPrdCenter.WA_Prd_ProductID_Update";
    public const string Prd_ProductID_Delete = "ErridNPrdCenter.WA_Prd_ProductID_Delete";
    public const string Prd_ProductID_Exist = "ErridNPrdCenter.Prd_ProductID_CheckDB_Exist";
    public const string Prd_ProductID_NotFound = "ErridNPrdCenter.Prd_ProductID_CheckDB_NotFound";
}

/// <summary>Danh mục dòng sản phẩm (Mst_Model) — port 1:1 Mst_Model.cs.</summary>
public class MstModel : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "1001";
    public string ModelCode { get; set; } = "";
    public string NetworkID { get; set; } = "DEMO";
    public string ModelName { get; set; } = "";
    public string OrgModelCode { get; set; } = "";
    public string BrandCode { get; set; } = "";
    public string NetworkModelCode { get; set; } = "";
    /// <summary>Ảnh, video, PDF đính kèm: mỗi dòng một địa chỉ.</summary>
    public string MediaUrls { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục đặc tả sản phẩm/hàng hóa (Mst_Spec) — port 1:1 Mst_Spec.cs.</summary>
public class MstSpec : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "1001";
    public string SpecCode { get; set; } = "";
    public string NetworkID { get; set; } = "DEMO";
    public string SpecName { get; set; } = "";
    public string SpecDesc { get; set; } = "";
    public string ModelCode { get; set; } = "";
    public string BrandCode { get; set; } = "";
    public string SpecType1 { get; set; } = "MOBILE";
    public string SpecType2 { get; set; } = "STD";
    public string Color { get; set; } = "";
    public string FlagHasSerial { get; set; } = "1";
    public string FlagHasLOT { get; set; } = "0";
    public string DefaultUnitCode { get; set; } = "CAI";
    public string StandardUnitCode { get; set; } = "CAI";
    public string NetworkSpecCode { get; set; } = "";
    public string CustomField1 { get; set; } = "";
    public string CustomField2 { get; set; } = "";
    /// <summary>Ảnh, video, PDF đính kèm: mỗi dòng một địa chỉ.</summary>
    public string MediaUrls { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string FlagExist { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Bảng giá đặc tả sản phẩm theo đơn vị tính (Mst_SpecPrice) — port 1:1 Mst_SpecPrice.cs.</summary>
public class MstSpecPrice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "1001";
    public string SpecCode { get; set; } = "";
    public string UnitCode { get; set; } = "CAI";
    public string NetworkID { get; set; } = "DEMO";
    public double BuyPrice { get; set; }
    public double SellPrice { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double DiscountVND { get; set; }
    public string VATRateCode { get; set; } = "VAT10";
    public string EffectDTimeStart { get; set; } = "";
    public string EffectDTimeEnd { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Định danh serial / sản phẩm đơn chiếc (Prd_ProductID) — port 1:1 Prd_ProductID.cs.</summary>
public class PrdProductID : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "1001";
    public string ProductID { get; set; } = "";
    public string SpecCode { get; set; } = "";
    public string PrdCustomFieldCode { get; set; } = "";
    public string ProductionDate { get; set; } = "";
    public string LOTNo { get; set; } = "";
    public string BuyDate { get; set; } = "";
    public string SecretNo { get; set; } = "";
    public string WarrantyStartDate { get; set; } = "";
    public string WarrantyExpiredDate { get; set; } = "";
    public double WarrantyDuration { get; set; } = 12;
    public string RefNo1 { get; set; } = "";
    public string RefBiz1 { get; set; } = "";
    public string Buyer { get; set; } = "";
    public string NetworkProductIDCode { get; set; } = "";
    public string ProductIDStatus { get; set; } = "ACTIVE";
    public string FlagExist { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Nhật ký đồng bộ Mobile Catalog cho ứng dụng di động &amp; PDA.</summary>
public class MobileCatalogSyncLog : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "1001";
    public string NetworkID { get; set; } = "DEMO";
    public string DeviceCode { get; set; } = "PDA01";
    public string SyncCursorUtc { get; set; } = "";
    public int SyncedModels { get; set; }
    public int SyncedSpecs { get; set; }
    public int SyncedPrices { get; set; }
    public int SyncedProductIds { get; set; }
    public string ChecksumSha256 { get; set; } = "";
    public string SyncedAtUtc { get; set; } = "";
}

// ── DTOs Request / Response (port 1:1 WebDev & OS_PrdCenter) ──

public class MgRQ_Mst_Model : MgWARQBase
{
    public string? modelCode { get; set; }
    public string? modelKeyword { get; set; }
    public string? brandCode { get; set; }
    public MstModel? Mst_Model { get; set; }
    public List<MstModel>? Lst_Mst_Model { get; set; }
}

public class MgRT_Mst_Model : MgWARTBase
{
    public List<MstModel> Lst_Mst_Model { get; set; } = new();
}

public class MgRQ_Mst_Spec : MgWARQBase
{
    public string? specCode { get; set; }
    public string? specKeyword { get; set; }
    public string? modelCode { get; set; }
    public string? flagActive { get; set; }
    public MstSpec? Mst_Spec { get; set; }
    public List<MstSpec>? Lst_Mst_Spec { get; set; }
}

public class MgRT_Mst_Spec : MgWARTBase
{
    public List<MstSpec> Lst_Mst_Spec { get; set; } = new();
}

public class MgRQ_Mst_SpecPrice : MgWARQBase
{
    public string? specCode { get; set; }
    public string? unitCode { get; set; }
    public string? flagActive { get; set; }
    public MstSpecPrice? Mst_SpecPrice { get; set; }
    public List<MstSpecPrice>? Lst_Mst_SpecPrice { get; set; }
}

public class MgRT_Mst_SpecPrice : MgWARTBase
{
    public List<MstSpecPrice> Lst_Mst_SpecPrice { get; set; } = new();
}

public class MgRQ_Prd_ProductID : MgWARQBase
{
    public string? productID { get; set; }
    public string? specCode { get; set; }
    public string? lotNo { get; set; }
    public string? productIDStatus { get; set; }
    public PrdProductID? Prd_ProductID { get; set; }
    public List<PrdProductID>? Lst_Prd_ProductID { get; set; }
}

public class MgRT_Prd_ProductID : MgWARTBase
{
    public List<PrdProductID> Lst_Prd_ProductID { get; set; } = new();
}

public class MgRQ_MobileCatalogSync : MgWARQBase
{
    public string? SinceUtc { get; set; }
    public string? DeviceCode { get; set; }
    public bool IncludeInactive { get; set; }
}
