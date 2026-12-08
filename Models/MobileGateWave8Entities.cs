using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 8 ENTITIES: MstDepartment, MstDealer, MstNNTType, MstCustomerNNT, MstCustomerNNTType
// (MstProvince, MstDistrict, MstGovTaxID dùng chung từ MobileGateWave6Entities.cs)
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 32: MstDepartmentController.cs — Danh mục Phòng ban / Bộ phận

/// <summary>Danh mục phòng ban / bộ phận — port 1:1 Mst_Department.cs (11 cột nghiệp vụ).</summary>
public class MstDepartment : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã phòng ban / bộ phận.</summary>
    public string DepartmentCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã phòng ban cấp cha.</summary>
    public string DepartmentCodeParent { get; set; } = "";
    /// <summary>Mã phân cấp Business Unit.</summary>
    public string DepartmentBUCode { get; set; } = "";
    /// <summary>Mẫu tìm kiếm phân cấp Business Unit.</summary>
    public string DepartmentBUPattern { get; set; } = "";
    /// <summary>Cấp bậc phòng ban.</summary>
    public string DepartmentLevel { get; set; } = "1";
    /// <summary>Mã số thuế đơn vị.</summary>
    public string MST { get; set; } = "";
    /// <summary>Tên phòng ban / bộ phận.</summary>
    public string DepartmentName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 33: MstDealerController.cs — Danh mục Đại lý

/// <summary>Danh mục đại lý — port 1:1 Mst_Dealer.cs (20 cột nghiệp vụ).</summary>
public class MstDealer : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã đại lý.</summary>
    public string DLCode { get; set; } = "";
    /// <summary>Mã đại lý cấp trên.</summary>
    public string DLCodeParent { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã phân cấp Business Unit đại lý.</summary>
    public string DLBUCode { get; set; } = "";
    /// <summary>Mẫu phân cấp Business Unit đại lý.</summary>
    public string DLBUPattern { get; set; } = "";
    /// <summary>Cấp bậc đại lý.</summary>
    public string DLLevel { get; set; } = "1";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Tên đại lý.</summary>
    public string DLName { get; set; } = "";
    /// <summary>Loại đại lý.</summary>
    public string DLType { get; set; } = "";
    /// <summary>Địa chỉ đại lý.</summary>
    public string DLAddress { get; set; } = "";
    /// <summary>Người đại diện đại lý.</summary>
    public string DLPresentBy { get; set; } = "";
    /// <summary>Số giấy tờ / CMND / CCCD người đại diện.</summary>
    public string DLGovIDNumber { get; set; } = "";
    /// <summary>Email đại lý.</summary>
    public string DLEmail { get; set; } = "";
    /// <summary>Số điện thoại đại lý.</summary>
    public string DLPhoneNo { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Số lượng khách hàng MST trực thuộc.</summary>
    public int count_MST { get; set; }
    /// <summary>Mã tỉnh (join Mst_Province).</summary>
    public string mp_ProvinceCode { get; set; } = "";
    /// <summary>Tên tỉnh (join Mst_Province).</summary>
    public string mp_ProvinceName { get; set; } = "";
}

#endregion

#region CỤM 34: MstNNTTypeController.cs — Danh mục Loại người nộp thuế

/// <summary>Danh mục loại người nộp thuế — port 1:1 Mst_NNTType.cs (5 cột nghiệp vụ).</summary>
public class MstNNTType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại người nộp thuế.</summary>
    public string NNTType { get; set; } = "";
    /// <summary>Tên loại người nộp thuế.</summary>
    public string NNTTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 35-36: MstCustomerNNTController & MstCustomerNNTTypeController — Khách hàng NNT & Loại KH NNT

/// <summary>Danh mục loại khách hàng NNT — port 1:1 Mst_CustomerNNTType.cs (7 cột nghiệp vụ).</summary>
public class MstCustomerNNTType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại khách hàng NNT.</summary>
    public string CustomerNNTType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại khách hàng NNT.</summary>
    public string CustomerNNTTypeName { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh mục khách hàng người nộp thuế — port 1:1 Mst_CustomerNNT.cs (29 cột nghiệp vụ).</summary>
public class MstCustomerNNT : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã khách hàng NNT.</summary>
    public string CustomerNNTCode { get; set; } = "";
    /// <summary>Mã số thuế đơn vị sở hữu.</summary>
    public string MST { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã tài khoản trung tâm.</summary>
    public string AccCenterCode { get; set; } = "";
    /// <summary>Tên khách hàng NNT.</summary>
    public string CustomerNNTName { get; set; } = "";
    /// <summary>Loại khách hàng NNT.</summary>
    public string CustomerNNTType { get; set; } = "";
    /// <summary>Địa chỉ khách hàng.</summary>
    public string CustomerNNTAddress { get; set; } = "";
    /// <summary>Email khách hàng.</summary>
    public string CustomerNNTEmail { get; set; } = "";
    /// <summary>Số điện thoại khách hàng.</summary>
    public string CustomerNNTPhone { get; set; } = "";
    /// <summary>Số Fax khách hàng.</summary>
    public string CustomerNNTFax { get; set; } = "";
    /// <summary>Tên người liên hệ.</summary>
    public string ContactName { get; set; } = "";
    /// <summary>Số điện thoại người liên hệ.</summary>
    public string ContactPhone { get; set; } = "";
    /// <summary>Email người liên hệ.</summary>
    public string ContactEmail { get; set; } = "";
    /// <summary>Ngày sinh khách hàng.</summary>
    public string CustomerNNTDOB { get; set; } = "";
    /// <summary>Mã số thuế của khách hàng.</summary>
    public string CustomerMST { get; set; } = "";
    /// <summary>Mã tỉnh/thành phố.</summary>
    public string ProvinceCode { get; set; } = "";
    /// <summary>Mã quận/huyện.</summary>
    public string DistrictCode { get; set; } = "";
    /// <summary>Số tài khoản ngân hàng.</summary>
    public string AccNo { get; set; } = "";
    /// <summary>Tên ngân hàng.</summary>
    public string BankName { get; set; } = "";
    /// <summary>Loại giấy tờ định danh.</summary>
    public string GovIDType { get; set; } = "";
    /// <summary>Số giấy tờ định danh.</summary>
    public string GovID { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã tỉnh (join Mst_Province).</summary>
    public string mp_ProvinceCode { get; set; } = "";
    /// <summary>Tên tỉnh (join Mst_Province).</summary>
    public string mp_ProvinceName { get; set; } = "";
    /// <summary>Mã huyện (join Mst_District).</summary>
    public string md_DistrictCode { get; set; } = "";
    /// <summary>Tên huyện (join Mst_District).</summary>
    public string md_DistrictName { get; set; } = "";
}

#endregion
