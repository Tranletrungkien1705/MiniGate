using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// WAVE 7 ENTITIES: MstColumnConfig, MstCountry, Email, File, INOS, Msg
// (MstBrand & InosLicOrgSolution dùng chung từ MobileGateWave3Entities.cs;
//  InosUserProfile dùng chung từ MobileGateWave5Entities.cs)
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region CỤM 26: MstColumnConfigController.cs — Cấu hình cột bảng dữ liệu

/// <summary>Cấu hình định dạng cột bảng — port 1:1 Mst_ColumnConfig.cs (8 cột nghiệp vụ).</summary>
public class MstColumnConfig : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã tự tăng định danh cấu hình cột.</summary>
    public long AutoId { get; set; }
    /// <summary>Tên bảng dữ liệu.</summary>
    public string TableName { get; set; } = "";
    /// <summary>Tên cột dữ liệu.</summary>
    public string ColumnName { get; set; } = "";
    /// <summary>Định dạng hiển thị/lưu trữ cột.</summary>
    public string ColumnFormat { get; set; } = "";
    /// <summary>Mô tả cột.</summary>
    public string ColumnDesc { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 27: MstCountryController.cs — Danh mục quốc gia

/// <summary>Danh mục quốc gia — port 1:1 Mst_Country.cs &amp; Master.cs (6 cột nghiệp vụ).</summary>
public class MstCountry : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã quốc gia.</summary>
    public string CountryCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên quốc gia.</summary>
    public string CountryName { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 28: EmailController.cs — Lô gửi Email hàng loạt

/// <summary>Lô gửi email hàng loạt — port 1:1 Email_BatchSendEmail.cs &amp; Email.cs:208-224 (15 cột nghiệp vụ).</summary>
public class EmailBatchSendEmail : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số lô gửi email.</summary>
    public string BatchNo { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã cấu hình SMTP/Email.</summary>
    public string ConfigCode { get; set; } = "";
    /// <summary>Mã mẫu email.</summary>
    public string TEmailCode { get; set; } = "";
    /// <summary>Tiêu đề email.</summary>
    public string Subject { get; set; } = "";
    /// <summary>Nội dung dạng văn bản thuần.</summary>
    public string BodyText { get; set; } = "";
    /// <summary>Nội dung dạng HTML.</summary>
    public string BodyHTML { get; set; } = "";
    /// <summary>Đường dẫn dịch vụ xử lý.</summary>
    public string WSPath { get; set; } = "";
    /// <summary>Ngày tạo lô gửi.</summary>
    public string CreatedDate { get; set; } = "";
    /// <summary>Ngày hiệu lực gửi.</summary>
    public string EffectDate { get; set; } = "";
    /// <summary>Người gửi / Ngày gửi.</summary>
    public string SendBy { get; set; } = "";
    /// <summary>Mã đại lý gốc.</summary>
    public string DealerCode { get; set; } = "";
    /// <summary>Trạng thái lô gửi (APPROVE/SENT/FAILED).</summary>
    public string BatchStatus { get; set; } = "APPROVE";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Danh sách người nhận &amp; file đính kèm lô email — port 1:1 Email_BatchSendEmailTo/CC/BCC/FileAttach.</summary>
public class EmailBatchSendEmailDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số lô gửi email.</summary>
    public string BatchNo { get; set; } = "";
    /// <summary>Loại mục chi tiết (TO / CC / BCC / ATTACH).</summary>
    public string RecipientType { get; set; } = "TO";
    /// <summary>Địa chỉ email người nhận.</summary>
    public string EmailCode { get; set; } = "";
    /// <summary>Đường dẫn tệp đính kèm.</summary>
    public string FilePath { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 29: FileController.cs — Quản lý tệp tải lên & di chuyển

/// <summary>Nhật ký tệp tải lên/di chuyển/xóa — port 1:1 FileController.cs &amp; RQ_File.cs (10 cột nghiệp vụ).</summary>
public class MgUploadedFile : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Thư mục gốc tải lên.</summary>
    public string FolderUpload { get; set; } = "UploadedFiles";
    /// <summary>Tên tệp gốc.</summary>
    public string FileName { get; set; } = "";
    /// <summary>Đường dẫn tương đối đã lưu.</summary>
    public string RelativePath { get; set; } = "";
    /// <summary>Dung lượng tệp (byte).</summary>
    public long FileSize { get; set; }
    /// <summary>Đường dẫn nguồn trước khi di chuyển.</summary>
    public string SourcePath { get; set; } = "";
    /// <summary>Trạng thái tệp (ACTIVE/MOVED/DELETED).</summary>
    public string Status { get; set; } = "ACTIVE";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 30: INOSController.cs — Thông báo & Phân quyền Inos

/// <summary>Thông báo Inos — port 1:1 inos.common.Model.InosNotification (15 cột nghiệp vụ).</summary>
public class InosNotification : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID thông báo Inos.</summary>
    public long NotificationId { get; set; }
    /// <summary>ID Network Inos.</summary>
    public long NetworkId { get; set; }
    /// <summary>Mã giải pháp (SolutionCode).</summary>
    public string SolutionCode { get; set; } = "";
    /// <summary>Mã loại thông báo.</summary>
    public string TypeCode { get; set; } = "";
    /// <summary>Phân loại phụ.</summary>
    public string SubType { get; set; } = "";
    /// <summary>ID người nhận.</summary>
    public long UserId { get; set; }
    /// <summary>Nội dung chi tiết thông báo.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Hành động liên kết.</summary>
    public string Action { get; set; } = "";
    /// <summary>ID người gửi.</summary>
    public long SendUserId { get; set; }
    /// <summary>Tham số mở rộng JSON.</summary>
    public string ParamsJson { get; set; } = "{}";
    /// <summary>Trạng thái đọc (Unread/Read).</summary>
    public string Status { get; set; } = "Unread";
    /// <summary>Trạng thái gửi Email.</summary>
    public string EmailStatus { get; set; } = "None";
    /// <summary>Trạng thái gửi Firebase.</summary>
    public string FirebaseStatus { get; set; } = "None";
    /// <summary>Thời gian tạo thông báo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Quyền người dùng Inos — port 1:1 inos.common.Model.InosPermission (9 cột nghiệp vụ).</summary>
public class InosPermission : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã quyền.</summary>
    public string Code { get; set; } = "";
    /// <summary>Mô tả quyền.</summary>
    public string Description { get; set; } = "";
    /// <summary>Loại quyền.</summary>
    public string Type { get; set; } = "FUNCTION";
    /// <summary>Vai trò áp dụng.</summary>
    public string Role { get; set; } = "User";
    /// <summary>ID người dùng Inos.</summary>
    public long UserId { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian ghi log cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người ghi log cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

#endregion

#region CỤM 31: MsgController.cs — Phiên chat, Tin nhắn & Tệp Messenger

/// <summary>Phiên chat Messenger — port 1:1 idn.msg.sdk.Models.MsgSession (17 cột nghiệp vụ).</summary>
public class MsgSession : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID phiên chat.</summary>
    public long SessionId { get; set; }
    /// <summary>ID liên hệ đối tác.</summary>
    public long ContactId { get; set; }
    /// <summary>Tên/tiêu đề phiên chat.</summary>
    public string Title { get; set; } = "";
    /// <summary>Tóm tắt tin nhắn gần nhất.</summary>
    public string Summary { get; set; } = "";
    /// <summary>Ảnh đại diện phiên chat.</summary>
    public string Image { get; set; } = "";
    /// <summary>Danh sách UserId thành viên JSON.</summary>
    public string UserListJson { get; set; } = "[]";
    /// <summary>Loại phiên chat (Group/Direct).</summary>
    public string Type { get; set; } = "Group";
    /// <summary>Trạng thái hiển thị (Normal/Archived).</summary>
    public string ViewStatus { get; set; } = "Normal";
    /// <summary>Cờ ghim phiên chat.</summary>
    public bool IsStick { get; set; }
    /// <summary>Cờ chủ phòng chat.</summary>
    public bool IsHost { get; set; } = true;
    /// <summary>Chỉ số tin nhắn đã đọc.</summary>
    public int ReadIdx { get; set; }
    /// <summary>Số tin nhắn chưa đọc.</summary>
    public int UnreadCount { get; set; }
    /// <summary>Thời gian tin nhắn cuối.</summary>
    public string LastMessageTime { get; set; } = "";
    /// <summary>Giờ tin nhắn cuối.</summary>
    public string Time { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
}

/// <summary>Tin nhắn Messenger — port 1:1 idn.msg.sdk.Models.MsgMessage (17 cột nghiệp vụ).</summary>
public class MsgMessage : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID phiên chat.</summary>
    public long SessionId { get; set; }
    /// <summary>Thứ tự tin nhắn trong phiên.</summary>
    public int Idx { get; set; }
    /// <summary>Nội dung tin nhắn.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Đường dẫn tệp đính kèm.</summary>
    public string FileUrl { get; set; } = "";
    /// <summary>Tên tệp đính kèm.</summary>
    public string FileName { get; set; } = "";
    /// <summary>Dung lượng tệp (byte).</summary>
    public long FileSize { get; set; }
    /// <summary>Hoạt động chat (Normal/SendFile/Pin/Edit).</summary>
    public string Activ { get; set; } = "Normal";
    /// <summary>Trạng thái tin nhắn (Normal/Edited/Deleted).</summary>
    public string Status { get; set; } = "Normal";
    /// <summary>Cờ ghim tin nhắn.</summary>
    public bool IsPinned { get; set; }
    /// <summary>ID người gửi.</summary>
    public long UserId { get; set; }
    /// <summary>Tên người gửi.</summary>
    public string UserFullName { get; set; } = "";
    /// <summary>Email người gửi.</summary>
    public string UserEmail { get; set; } = "";
    /// <summary>Ngày gửi.</summary>
    public string Date { get; set; } = "";
    /// <summary>Giờ gửi.</summary>
    public string Time { get; set; } = "";
    /// <summary>Thời gian tạo tin nhắn.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Chỉ số tin nhắn trích dẫn.</summary>
    public int QuoteIdx { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Tệp đính kèm Messenger — port 1:1 idn.msg.sdk.Models.Attachment (9 cột nghiệp vụ).</summary>
public class MsgAttachment : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã định danh tệp.</summary>
    public string AttachmentId { get; set; } = "";
    /// <summary>ID phiên chat liên quan.</summary>
    public long SessionId { get; set; }
    /// <summary>URL truy cập tệp.</summary>
    public string Url { get; set; } = "";
    /// <summary>Tên tệp lưu trữ.</summary>
    public string FileName { get; set; } = "";
    /// <summary>Tên tệp hiển thị.</summary>
    public string Name { get; set; } = "";
    /// <summary>Dung lượng tệp (byte).</summary>
    public long FileSize { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Thời gian tải lên.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Người tải lên.</summary>
    public string CreateBy { get; set; } = "";
}

#endregion
