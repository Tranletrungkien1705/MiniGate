using System.Text.Json.Serialization;

namespace MiniGate.Models;

// ============================================================================
// Port 1:1 Entities Wave 3: iGossController (54), DMSController (35), QContractController (24)
// Nguồn canonical:
//   - idn.igoss.sdk.dll (idn.igoss.sdk.Models)
//   - idN.MobileGate.Common/Models/Skycic_DMS/*, InBrandApp/*, ProductCenter/*, Mst_Brand.cs
//   - idN.MobileGate.Common/Models/QContract/*, Sys_Access.cs, Sys_User.cs
// ============================================================================

#region CỤM 4: iGossController.cs — Hội thoại, Công việc, Tin nhắn, Tri thức KB, Menu & Shortcut

/// <summary>Loại hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvType.</summary>
public class IgossConvType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại hội thoại iGoss.</summary>
    public int TypeId { get; set; }
    /// <summary>Tên loại hội thoại.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên hiển thị cho khách hàng.</summary>
    public string NameCustomer { get; set; } = "";
    /// <summary>Cờ loại hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Cờ bắt buộc.</summary>
    public bool IsRequired { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Trạng thái hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvStatus.</summary>
public class IgossConvStatus : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã trạng thái iGoss.</summary>
    public int StatusId { get; set; }
    /// <summary>Mã OrgID iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Tên trạng thái.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên hiển thị khách hàng.</summary>
    public string NameCustomer { get; set; } = "";
    /// <summary>Cờ hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Cờ bắt buộc.</summary>
    public bool IsRequired { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Độ ưu tiên hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvPriority.</summary>
public class IgossConvPriority : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã độ ưu tiên.</summary>
    public int PriorityId { get; set; }
    /// <summary>Tên độ ưu tiên.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên hiển thị khách hàng.</summary>
    public string NameCustomer { get; set; } = "";
    /// <summary>Cờ hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Cờ bắt buộc.</summary>
    public bool IsRequired { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>Kênh hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvChannel.</summary>
public class IgossConvChannel : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã kênh hội thoại.</summary>
    public int ChannelId { get; set; }
    /// <summary>Mã OrgID iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Tên kênh.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên hiển thị khách hàng.</summary>
    public string NameCustomer { get; set; } = "";
    /// <summary>Cờ hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Cờ bắt buộc.</summary>
    public bool IsRequired { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Nguồn hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvSource.</summary>
public class IgossConvSource : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã nguồn hội thoại.</summary>
    public int SourceId { get; set; }
    /// <summary>Mã OrgID iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Tên nguồn.</summary>
    public string Name { get; set; } = "";
    /// <summary>Tên hiển thị khách hàng.</summary>
    public string NameCustomer { get; set; } = "";
    /// <summary>Cờ hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Cờ bắt buộc.</summary>
    public bool IsRequired { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Người dùng trong tổ chức iGoss — port 1:1 idn.igoss.sdk.Models.IgossUser.</summary>
public class IgossUserEntity : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID người dùng iGoss.</summary>
    public long UserId { get; set; }
    /// <summary>Tên hiển thị.</summary>
    public string Name { get; set; } = "";
    /// <summary>Ảnh đại diện.</summary>
    public string Avatar { get; set; } = "";
    /// <summary>Số điện thoại.</summary>
    public string Phone { get; set; } = "";
    /// <summary>Email.</summary>
    public string Email { get; set; } = "";
    /// <summary>Quyền quản trị viên.</summary>
    public bool IsAdmin { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Công ty iGoss — port 1:1 idn.igoss.sdk.Models.Company.</summary>
public class IgossCompany : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID công ty iGoss.</summary>
    public long CompanyId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Tên công ty.</summary>
    public string Name { get; set; } = "";
    /// <summary>Mã số thuế.</summary>
    public string TaxCode { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Khách hàng iGoss — port 1:1 idn.igoss.sdk.Models.Customer.</summary>
public class IgossCustomer : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID khách hàng iGoss.</summary>
    public long CustomerId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Mã khách hàng.</summary>
    public string Code { get; set; } = "";
    /// <summary>Tên khách hàng.</summary>
    public string Name { get; set; } = "";
    /// <summary>Số điện thoại.</summary>
    public string PhoneNo { get; set; } = "";
    /// <summary>Địa chỉ.</summary>
    public string Address { get; set; } = "";
    /// <summary>Email.</summary>
    public string Email { get; set; } = "";
    /// <summary>ID công ty liên kết.</summary>
    public long CompanyId { get; set; }
    /// <summary>Ảnh đại diện.</summary>
    public string Avatar { get; set; } = "";
    /// <summary>Múi giờ.</summary>
    public int TimeZone { get; set; } = 7;
    /// <summary>Thời điểm tương tác gần nhất.</summary>
    public string LastActivityDTime { get; set; } = "";
    /// <summary>Số lượng hội thoại.</summary>
    public int ConversationCount { get; set; }
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Sản phẩm iGoss — port 1:1 idn.igoss.sdk.Models.Product.</summary>
public class IgossProduct : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID sản phẩm iGoss.</summary>
    public long ProductId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = "";
    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = "";
    /// <summary>Mã nhóm sản phẩm.</summary>
    public string GroupCode { get; set; } = "";
    /// <summary>Tên thương hiệu.</summary>
    public string BrandName { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Nhóm xử lý iGoss — port 1:1 idn.igoss.sdk.Models.Team.</summary>
public class IgossTeam : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID nhóm.</summary>
    public long TeamId { get; set; }
    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = "";
    /// <summary>Ảnh đại diện nhóm.</summary>
    public string Image { get; set; } = "";
    /// <summary>Danh sách thành viên JSON.</summary>
    public string MembersJson { get; set; } = "[]";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Hội thoại CSKH iGoss — port 1:1 idn.igoss.sdk.Models.Conversation (23 cột).</summary>
public class IgossConversation : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID hội thoại iGoss.</summary>
    public long ConvId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>ID khách hàng iGoss.</summary>
    public long CustomerId { get; set; }
    /// <summary>Tiêu đề hội thoại.</summary>
    public string Title { get; set; } = "";
    /// <summary>ID tin nhắn cuối.</summary>
    public long LastMessageId { get; set; }
    /// <summary>Tóm tắt tin nhắn cuối.</summary>
    public string LastMessageSumary { get; set; } = "";
    /// <summary>ID kênh.</summary>
    public int ChannelId { get; set; }
    /// <summary>ID nguồn.</summary>
    public int SourceId { get; set; }
    /// <summary>ID loại hội thoại.</summary>
    public int TypeId { get; set; }
    /// <summary>ID trạng thái hội thoại.</summary>
    public int StatusId { get; set; }
    /// <summary>ID độ ưu tiên.</summary>
    public int PriorityId { get; set; }
    /// <summary>ID sản phẩm.</summary>
    public long ProductId { get; set; }
    /// <summary>ID giờ làm việc.</summary>
    public long BizHourId { get; set; }
    /// <summary>ID SLA.</summary>
    public long SLAId { get; set; }
    /// <summary>Nhãn gắn thẻ.</summary>
    public string Tags { get; set; } = "";
    /// <summary>Hạn xử lý.</summary>
    public string Deadline { get; set; } = "";
    /// <summary>ID nhóm phụ trách.</summary>
    public long TeamId { get; set; }
    /// <summary>ID nhân viên phụ trách (PIC).</summary>
    public long PicId { get; set; }
    /// <summary>ID quy trình xử lý.</summary>
    public long WorkflowId { get; set; }
    /// <summary>ID người tạo.</summary>
    public long CreatorId { get; set; }
    /// <summary>Số tin nhắn chưa đọc.</summary>
    public int UnreadCount { get; set; }
    /// <summary>Danh sách người theo dõi JSON.</summary>
    public string FollowersJson { get; set; } = "[]";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Tin nhắn hội thoại iGoss — port 1:1 idn.igoss.sdk.Models.ConvMessage.</summary>
public class IgossConvMessage : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID tin nhắn iGoss.</summary>
    public long MsgId { get; set; }
    /// <summary>ID hội thoại.</summary>
    public long ConvId { get; set; }
    /// <summary>Loại tin nhắn (Msg, Note, Email, SMS, Log).</summary>
    public string MsgType { get; set; } = "WebChat";
    /// <summary>Object ID kênh ngoài.</summary>
    public string ObjectId { get; set; } = "";
    /// <summary>Object Parent ID.</summary>
    public string ObjectParentId { get; set; } = "";
    /// <summary>Page ID.</summary>
    public long PageId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>ID kênh.</summary>
    public int ChannelId { get; set; }
    /// <summary>Mô tả ngắn.</summary>
    public string Description { get; set; } = "";
    /// <summary>Nội dung chi tiết tin nhắn.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Thời điểm tin nhắn.</summary>
    public string MsgDTime { get; set; } = "";
    /// <summary>ID người gửi kênh ngoài.</summary>
    public string ObjectSenderId { get; set; } = "";
    /// <summary>ID người dùng nội bộ.</summary>
    public long UserId { get; set; }
    /// <summary>Cờ tin nhắn chiều đến.</summary>
    public bool IsIncoming { get; set; }
    /// <summary>Cờ ghim tin nhắn.</summary>
    public bool IsPin { get; set; }
    /// <summary>Trạng thái tin nhắn (Sent/Read/Unread/Pending/Error).</summary>
    public string Status { get; set; } = "Sent";
    /// <summary>Tệp đính kèm JSON.</summary>
    public string AttachmentsJson { get; set; } = "[]";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Loại công việc iGoss — port 1:1 idn.igoss.sdk.Models.WorkType.</summary>
public class IgossWorkType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID loại công việc.</summary>
    public long WorkTypeId { get; set; }
    /// <summary>Tên loại công việc.</summary>
    public string Name { get; set; } = "";
}

/// <summary>Loại quy trình iGoss — port 1:1 idn.igoss.sdk.Models.WorkflowType.</summary>
public class IgossWorkflowType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID loại quy trình.</summary>
    public long WorkflowTypeId { get; set; }
    /// <summary>Tên loại quy trình.</summary>
    public string Name { get; set; } = "";
}

/// <summary>Đơn vị/đầu việc chuẩn iGoss — port 1:1 idn.igoss.sdk.Models.WorkUnit.</summary>
public class IgossWorkUnit : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID đơn vị việc.</summary>
    public long WorkUnitId { get; set; }
    /// <summary>ID loại việc.</summary>
    public long TypeId { get; set; }
    /// <summary>ID nhóm việc.</summary>
    public long GroupId { get; set; }
    /// <summary>Tên đơn vị việc.</summary>
    public string Name { get; set; } = "";
    /// <summary>Thời gian định mức (phút).</summary>
    public int StdTime { get; set; }
}

/// <summary>Quy trình công việc iGoss — port 1:1 idn.igoss.sdk.Models.WorkFlow.</summary>
public class IgossWorkFlow : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID quy trình.</summary>
    public long WorkflowId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>Tên quy trình.</summary>
    public string Name { get; set; } = "";
    /// <summary>ID loại quy trình.</summary>
    public long TypeId { get; set; }
    /// <summary>Mô tả quy trình.</summary>
    public string Description { get; set; } = "";
    /// <summary>ID sản phẩm áp dụng.</summary>
    public long ProductId { get; set; }
    /// <summary>ID SLA.</summary>
    public long SLAId { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Công việc/Task iGoss — port 1:1 idn.igoss.sdk.Models.Work (31 cột).</summary>
public class IgossWork : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID công việc iGoss.</summary>
    public long WorkId { get; set; }
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>ID hội thoại liên kết.</summary>
    public long ConvId { get; set; }
    /// <summary>ID công việc cha.</summary>
    public long ParentId { get; set; }
    /// <summary>ID sản phẩm.</summary>
    public long ProductId { get; set; }
    /// <summary>ID công việc gốc.</summary>
    public long RootId { get; set; }
    /// <summary>ID công việc nguồn.</summary>
    public long OriginalId { get; set; }
    /// <summary>ID loại việc.</summary>
    public long TypeId { get; set; }
    /// <summary>ID nhóm việc.</summary>
    public long GroupId { get; set; }
    /// <summary>ID luồng chat Messenger.</summary>
    public long MessengerId { get; set; }
    /// <summary>Thứ tự sắp xếp.</summary>
    public int Idx { get; set; }
    /// <summary>Cờ nhóm công việc.</summary>
    public bool IsGroup { get; set; }
    /// <summary>Tên công việc.</summary>
    public string Name { get; set; } = "";
    /// <summary>Mô tả công việc.</summary>
    public string Description { get; set; } = "";
    /// <summary>Ghi chú công việc.</summary>
    public string Remark { get; set; } = "";
    /// <summary>ID WorkUnit.</summary>
    public long WUId { get; set; }
    /// <summary>ID nhóm thực hiện.</summary>
    public long TeamId { get; set; }
    /// <summary>Địa điểm thực hiện.</summary>
    public string WorkPlace { get; set; } = "";
    /// <summary>ID nhân sự phụ trách.</summary>
    public long UserId { get; set; }
    /// <summary>ID người tạo.</summary>
    public long CreatorId { get; set; }
    /// <summary>Thời gian định mức.</summary>
    public int StdTime { get; set; }
    /// <summary>Thời gian thực tế.</summary>
    public int ActualTime { get; set; }
    /// <summary>Thời lượng dự kiến.</summary>
    public int Duration { get; set; }
    /// <summary>Thời gian bắt đầu dự kiến.</summary>
    public string Start { get; set; } = "";
    /// <summary>Thời gian kết thúc dự kiến.</summary>
    public string End { get; set; } = "";
    /// <summary>Thời gian bắt đầu thực tế.</summary>
    public string StartActual { get; set; } = "";
    /// <summary>Thời gian kết thúc thực tế.</summary>
    public string EndActual { get; set; } = "";
    /// <summary>Hạn hoàn thành.</summary>
    public string Deadline { get; set; } = "";
    /// <summary>Trạng thái (Pending/Open/Processing/Cancelled/Finished).</summary>
    public string Status { get; set; } = "Open";
    /// <summary>Mức ưu tiên (Low/Normal/High/Urgent).</summary>
    public string Priority { get; set; } = "Normal";
    /// <summary>Danh sách thành viên JSON.</summary>
    public string MembersJson { get; set; } = "[]";
    /// <summary>Tệp đính kèm JSON.</summary>
    public string AttachmentsJson { get; set; } = "[]";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Tin nhắn trao đổi trong công việc iGoss — port 1:1 idn.igoss.sdk.Models.MsgMessage.</summary>
public class IgossWorkMsg : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID phiên chat công việc.</summary>
    public long SessionId { get; set; }
    /// <summary>ID công việc.</summary>
    public long WorkId { get; set; }
    /// <summary>Thứ tự tin nhắn.</summary>
    public int Idx { get; set; }
    /// <summary>Nội dung tin nhắn.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Thông tin file đính kèm JSON.</summary>
    public string FileJson { get; set; } = "";
    /// <summary>Hoạt động chat (Normal/SendFile/Edit/...).</summary>
    public string Activ { get; set; } = "Normal";
    /// <summary>Trạng thái tin nhắn (Normal/Edited/Deleted).</summary>
    public string Status { get; set; } = "Normal";
    /// <summary>ID người gửi.</summary>
    public long UserId { get; set; }
    /// <summary>Tên người gửi.</summary>
    public string UserFullName { get; set; } = "";
    /// <summary>Ảnh người gửi.</summary>
    public string UserAvatar { get; set; } = "";
    /// <summary>Email người gửi.</summary>
    public string UserEmail { get; set; } = "";
    /// <summary>Ngày gửi.</summary>
    public string Date { get; set; } = "";
    /// <summary>Giờ gửi.</summary>
    public string Time { get; set; } = "";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thứ tự tin nhắn được trích dẫn.</summary>
    public int QuoteIdx { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Danh mục bài viết tri thức KB — port 1:1 idn.igoss.sdk.Models.KBCategory.</summary>
public class IgossKBCategory : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID danh mục KB.</summary>
    public long CategoryId { get; set; }
    /// <summary>ID danh mục cha.</summary>
    public long ParentId { get; set; }
    /// <summary>Tên danh mục KB.</summary>
    public string Name { get; set; } = "";
    /// <summary>Cờ kích hoạt.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Bài viết tri thức KB — port 1:1 idn.igoss.sdk.Models.KB.</summary>
public class IgossKB : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID bài viết KB.</summary>
    public long KBId { get; set; }
    /// <summary>ID danh mục KB.</summary>
    public long CategoryId { get; set; }
    /// <summary>Tiêu đề bài viết.</summary>
    public string Title { get; set; } = "";
    /// <summary>Nội dung bài viết.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Từ khóa gắn thẻ.</summary>
    public string Tag { get; set; } = "";
    /// <summary>Trạng thái công khai (Private/Org/Public).</summary>
    public string Status { get; set; } = "Public";
    /// <summary>ID người tạo.</summary>
    public long CreateUserId { get; set; }
    /// <summary>Tệp đính kèm JSON.</summary>
    public string AttachmentsJson { get; set; } = "[]";
    /// <summary>Thời gian tạo.</summary>
    public string CreateDTime { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Mục menu iGoss — port 1:1 idn.igoss.sdk.Models.MenuItem.</summary>
public class IgossMenuItem : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã mục menu.</summary>
    public string Code { get; set; } = "";
    /// <summary>Nhóm menu.</summary>
    public string Menu { get; set; } = "";
    /// <summary>Tiêu đề hiển thị.</summary>
    public string Title { get; set; } = "";
    /// <summary>Đường dẫn biểu tượng.</summary>
    public string ImageUrl { get; set; } = "";
    /// <summary>Thứ tự sắp xếp.</summary>
    public int Idx { get; set; }
    /// <summary>ID shortcut liên kết.</summary>
    public long ShortcutId { get; set; }
    /// <summary>Đường dẫn điều hướng.</summary>
    public string Url { get; set; } = "";
    /// <summary>ID ứng dụng.</summary>
    public long AppId { get; set; }
    /// <summary>Cờ menu tùy biến.</summary>
    public bool IsCustom { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Lối tắt người dùng iGoss — port 1:1 idn.igoss.sdk.Models.UserShortcut.</summary>
public class IgossUserShortcut : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>ID shortcut.</summary>
    public long ShortcutId { get; set; }
    /// <summary>Loại shortcut (Web/Mobile/IgossApp/All).</summary>
    public string Type { get; set; } = "Web";
    /// <summary>ID tổ chức iGoss.</summary>
    public long IgossOrgId { get; set; }
    /// <summary>ID ứng dụng.</summary>
    public long AppId { get; set; }
    /// <summary>ID người dùng.</summary>
    public long UserId { get; set; }
    /// <summary>Tiêu đề shortcut.</summary>
    public string Title { get; set; } = "";
    /// <summary>Phân loại phụ.</summary>
    public string SubType { get; set; } = "";
    /// <summary>URL đích.</summary>
    public string Url { get; set; } = "";
    /// <summary>Ảnh mặc định.</summary>
    public string DefaultImageUrl { get; set; } = "";
    /// <summary>Cờ shortcut hệ thống.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Mô tả chi tiết.</summary>
    public string Detail { get; set; } = "";
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
}

/// <summary>Cấu hình biểu tượng trợ lý ảo iGoss.</summary>
public class IgossAssistantConfig : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID MobileGate.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã người dùng.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>URL biểu tượng trợ lý.</summary>
    public string IconUrl { get; set; } = "";
    /// <summary>Thời gian cập nhật.</summary>
    public string UpdateDTime { get; set; } = "";
}

#endregion

#region CỤM 5: DMSController.cs — Khuyến mãi, Bảng giá, Voucher, Đơn hàng DL/SO/SR, Thanh toán, License

/// <summary>Thương hiệu hàng hóa — port 1:1 Mst_Brand.cs (9 cột).</summary>
public class MstBrand : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã thương hiệu.</summary>
    public string BrandCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên thương hiệu.</summary>
    public string BrandName { get; set; } = "";
    /// <summary>Mã thương hiệu cấp Network.</summary>
    public string NetworkBrandCode { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Loại sản phẩm — port 1:1 ProductCenter.Mst_ProductType.cs (5 cột).</summary>
public class MstProductType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã loại sản phẩm.</summary>
    public string ProductType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại sản phẩm.</summary>
    public string ProductTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Loại đơn hàng DMS — port 1:1 Mst_OrderType.cs (10 cột).</summary>
public class MstOrderType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã loại đơn hàng.</summary>
    public string OrderType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên loại đơn hàng.</summary>
    public string OrderTypeName { get; set; } = "";
    /// <summary>Cờ bán ngoài (1/0).</summary>
    public string FlagSellOut { get; set; } = "0";
    /// <summary>Cờ bán đại lý (1/0).</summary>
    public string FlagSellDealer { get; set; } = "1";
    /// <summary>Cờ bán lẻ (1/0).</summary>
    public string FlagSellDetail { get; set; } = "0";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Kiểu khuyến mãi chính — port 1:1 Mst_PromotionMainType.cs (6 cột).</summary>
public class MstPromotionMainType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã kiểu KM chính.</summary>
    public string PRMMainType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên kiểu KM chính.</summary>
    public string PRMMainTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Hình thức khuyến mãi — port 1:1 Mst_PromotionPrmType.cs (6 cột).</summary>
public class MstPromotionPrmType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hình thức KM.</summary>
    public string PRMPrmType { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên hình thức KM.</summary>
    public string PRMPrmTypeName { get; set; } = "";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chương trình khuyến mãi DMS — port 1:1 Prm_Promotion.cs (35 cột).</summary>
public class PrmPromotion : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống chương trình KM.</summary>
    public string PRMCodeSys { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã khách hàng hệ thống.</summary>
    public string CustomerCodeSys { get; set; } = "";
    /// <summary>Mã chương trình người dùng nhập.</summary>
    public string PRMCode { get; set; } = "";
    /// <summary>Khuyến mãi theo (kiểu chính).</summary>
    public string PRMMainType { get; set; } = "";
    /// <summary>Hình thức khuyến mãi.</summary>
    public string PRMPrdType { get; set; } = "";
    /// <summary>Tên chương trình khuyến mãi.</summary>
    public string PRMName { get; set; } = "";
    /// <summary>Ngân sách chương trình.</summary>
    public double BudgetVal { get; set; }
    /// <summary>Thời gian bắt đầu hiệu lực.</summary>
    public string EffDTimeStart { get; set; } = "";
    /// <summary>Thời gian kết thúc hiệu lực.</summary>
    public string EffDTimeEnd { get; set; } = "";
    /// <summary>Cờ áp dụng song song.</summary>
    public string FlagParallel { get; set; } = "1";
    /// <summary>Cờ nhân theo số lượng mua.</summary>
    public string FlagMulti { get; set; } = "0";
    /// <summary>Cờ áp dụng tất cả chi nhánh.</summary>
    public string FlagAllOrg { get; set; } = "1";
    /// <summary>Cờ áp dụng tất cả người tạo.</summary>
    public string FlagAllUserCode { get; set; } = "1";
    /// <summary>Cờ áp dụng tất cả nhóm khách hàng.</summary>
    public string FlagAllCustomerGrp { get; set; } = "1";
    /// <summary>Cờ tất cả các tháng.</summary>
    public string FlagAllMonth { get; set; } = "1";
    /// <summary>Cờ tất cả các ngày.</summary>
    public string FlagAllDay { get; set; } = "1";
    /// <summary>Cờ tất cả các thứ.</summary>
    public string FlagAllDayOfWeek { get; set; } = "1";
    /// <summary>Cờ tất cả các giờ.</summary>
    public string FlagAllTime { get; set; } = "1";
    /// <summary>Cờ tất cả loại sinh nhật.</summary>
    public string FlagAllBirthDay { get; set; } = "1";
    /// <summary>Áp dụng sinh nhật khách hàng.</summary>
    public string BirthDayEffType { get; set; } = "";
    /// <summary>Thời gian tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời gian cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Thời gian ngừng hoạt động.</summary>
    public string InActiveDTimeUTC { get; set; } = "";
    /// <summary>Người ngừng hoạt động.</summary>
    public string InActiveBy { get; set; } = "";
    /// <summary>Trạng thái chương trình KM.</summary>
    public string PRMStatus { get; set; } = "ACTIVE";
    /// <summary>Cờ hiển thị hiệu lực.</summary>
    public string FlagShow { get; set; } = "1";
    /// <summary>Mô tả chương trình.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời gian log cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người log cập nhật.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã kiểu KM tham chiếu.</summary>
    public string mprmmt_PRMMainType { get; set; } = "";
    /// <summary>Tên kiểu KM tham chiếu.</summary>
    public string mprmmt_PRMMainTypeName { get; set; } = "";
    /// <summary>Mã hình thức KM tham chiếu.</summary>
    public string mprmpt_PRMPrmType { get; set; } = "";
    /// <summary>Tên hình thức KM tham chiếu.</summary>
    public string mprmpt_PRMPrmTypeName { get; set; } = "";
}

/// <summary>Điều kiện chính của khuyến mãi — port 1:1 Prm_PromotionMain.cs (12 cột).</summary>
public class PrmPromotionMain : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống KM.</summary>
    public string PRMCodeSys { get; set; } = "";
    /// <summary>Thứ tự điều kiện.</summary>
    public int Idx { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số lượng điều kiện.</summary>
    public double Qty { get; set; }
    /// <summary>Số tiền điều kiện.</summary>
    public double Amount { get; set; }
    /// <summary>Tổng tiền hàng điều kiện.</summary>
    public double TotalValOrd { get; set; }
    /// <summary>Loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Chỉ số ánh xạ bậc KM.</summary>
    public int MapIdx { get; set; }
}

/// <summary>Chi tiết ưu đãi khuyến mãi — port 1:1 Prm_PromotionPrm.cs (19 cột).</summary>
public class PrmPromotionPrm : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống KM.</summary>
    public string PRMCodeSys { get; set; } = "";
    /// <summary>Thứ tự ưu đãi.</summary>
    public int Idx { get; set; }
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Số lượng tặng/áp dụng.</summary>
    public double Qty { get; set; }
    /// <summary>Giảm giá SP theo tiền.</summary>
    public double UPDc { get; set; }
    /// <summary>Giảm giá SP theo %.</summary>
    public double UPRateDc { get; set; }
    /// <summary>Giảm giá SP tối đa.</summary>
    public double UPDcMax { get; set; }
    /// <summary>Giảm giá đơn hàng theo tiền.</summary>
    public double ValOrdDc { get; set; }
    /// <summary>Giảm giá đơn hàng theo %.</summary>
    public double ValOrdRateDc { get; set; }
    /// <summary>Giảm giá đơn hàng tối đa.</summary>
    public double ValOrdDcMax { get; set; }
    /// <summary>Loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Cờ ghi đè giá bán.</summary>
    public string FlagOverwriteUPSell { get; set; } = "0";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ nhân bội.</summary>
    public string FlagMulti { get; set; } = "0";
    /// <summary>Số lần áp dụng trên đơn.</summary>
    public int SetCountOrd { get; set; }
    /// <summary>Chỉ số ánh xạ bậc KM.</summary>
    public int MapIdx { get; set; }
}

/// <summary>Sản phẩm/Nhóm áp dụng khuyến mãi — port 1:1 Prm_PromotionPrmSpec.cs (15 cột).</summary>
public class PrmPromotionPrmSpec : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã hệ thống KM.</summary>
    public string PRMCodeSys { get; set; } = "";
    /// <summary>Thứ tự.</summary>
    public int Idx { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã tham chiếu (SP/Nhóm SP/Voucher).</summary>
    public string RefCode { get; set; } = "";
    /// <summary>Loại tham chiếu.</summary>
    public string RefType { get; set; } = "PRODUCT";
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời gian cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Mã hiển thị người dùng.</summary>
    public string U_RefCode { get; set; } = "";
    /// <summary>Tên hiển thị người dùng.</summary>
    public string U_RefName { get; set; } = "";
    /// <summary>Đơn vị tính.</summary>
    public string U_UnitCode { get; set; } = "";
    /// <summary>Mã thuế VAT.</summary>
    public string U_VATRateCode { get; set; } = "";
    /// <summary>Thuế suất VAT.</summary>
    public double U_VATRate { get; set; }
    /// <summary>Chỉ số ánh xạ bậc KM.</summary>
    public int MapIdx { get; set; }
    /// <summary>Đường dẫn ảnh SP.</summary>
    public string ProductImagePath { get; set; } = "";
}

/// <summary>Bảng giá sản phẩm DMS — port 1:1 Mst_PrdPrice.cs (21 cột).</summary>
public class MstPrdPrice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã bảng giá.</summary>
    public string PrdPriceCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên bảng giá.</summary>
    public string PrdPriceName { get; set; } = "";
    /// <summary>Ngày hiệu lực từ.</summary>
    public string EffDateStart { get; set; } = "";
    /// <summary>Ngày hiệu lực đến.</summary>
    public string EffDateEnd { get; set; } = "";
    /// <summary>Cờ bảng giá chung (1/0).</summary>
    public string FlagCommon { get; set; } = "1";
    /// <summary>Cờ phạm vi chi nhánh (1=tất cả).</summary>
    public string FlagScopeBranch { get; set; } = "1";
    /// <summary>Cờ phạm vi người tạo đơn (1=tất cả).</summary>
    public string FlagScopeOrderCreate { get; set; } = "1";
    /// <summary>Cờ phạm vi nhóm khách hàng (1=tất cả).</summary>
    public string FlagScopeCusType { get; set; } = "1";
    /// <summary>Trạng thái áp dụng (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời điểm tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời điểm cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời điểm log cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người log cập nhật.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ đang hiệu lực thực tế.</summary>
    public string FlagShow { get; set; } = "1";
    /// <summary>Số chi nhánh phạm vi.</summary>
    public int CountScopeBranch { get; set; }
    /// <summary>Số người dùng phạm vi.</summary>
    public int CountScopeUser { get; set; }
    /// <summary>Số nhóm KH phạm vi.</summary>
    public int CountScopeCustomerGroup { get; set; }
}

/// <summary>Chi tiết bảng giá theo sản phẩm — port 1:1 Mst_PrdPriceDtl.cs (8 cột).</summary>
public class MstPrdPriceDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã bảng giá.</summary>
    public string PrdPriceCode { get; set; } = "";
    /// <summary>Mã hàng hóa.</summary>
    public string ProductCode { get; set; } = "";
    /// <summary>Giá bán.</summary>
    public double ValPrice { get; set; }
    /// <summary>Loại tiền tệ.</summary>
    public string CurrencyCode { get; set; } = "VND";
    /// <summary>Tỷ giá.</summary>
    public double ExchangeRate { get; set; } = 1;
    /// <summary>Thời điểm cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phạm vi chi nhánh của bảng giá — port 1:1 Mst_PrdPriceScopeBranch.cs.</summary>
public class MstPrdPriceScopeBranch : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string BranchCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phạm vi người tạo đơn của bảng giá — port 1:1 Mst_PrdPriceScopeUser.cs.</summary>
public class MstPrdPriceScopeUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phạm vi nhóm KH của bảng giá — port 1:1 Mst_PrdPriceScopeCusGroup.cs.</summary>
public class MstPrdPriceScopeCusGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string CustomerGroupCode { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Phạm vi loại đơn hàng của bảng giá — port 1:1 Mst_PrdPriceScopeOrderType.cs.</summary>
public class MstPrdPriceScopeOrderType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Đợt phát hành Voucher — port 1:1 Mst_IssueVoucher.cs (35 cột).</summary>
public class MstIssueVoucher : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã hệ thống đợt phát hành.</summary>
    public string IssueCodeSys { get; set; } = "";
    /// <summary>Mã đợt phát hành người dùng nhập.</summary>
    public string IssueCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên đợt phát hành.</summary>
    public string IssueName { get; set; } = "";
    /// <summary>Ngày hiệu lực từ.</summary>
    public string EffDateStart { get; set; } = "";
    /// <summary>Ngày hiệu lực đến.</summary>
    public string EffDateEnd { get; set; } = "";
    /// <summary>Số lượng voucher.</summary>
    public int QtyVoucher { get; set; }
    /// <summary>Thời hạn sử dụng (ngày).</summary>
    public int QtyDateUse { get; set; }
    /// <summary>Cờ hoạt động (1/0).</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Kiểu ưu đãi (DISCOUNT / FREESHIP).</summary>
    public string FavorType { get; set; } = "DISCOUNT";
    /// <summary>Hình thức phát hành (SELL / GIVE).</summary>
    public string IssueForm { get; set; } = "GIVE";
    /// <summary>Cờ điều kiện áp dụng sản phẩm.</summary>
    public string FlagConditionUsePrd { get; set; } = "1";
    /// <summary>Cờ phạm vi chi nhánh.</summary>
    public string FlagScopeBranch { get; set; } = "1";
    /// <summary>Cờ phạm vi người tạo đơn.</summary>
    public string FlagScopeOrderCreate { get; set; } = "1";
    /// <summary>Cờ phạm vi nhóm KH.</summary>
    public string FlagScopeCusType { get; set; } = "1";
    /// <summary>Thời điểm tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Thời điểm cập nhật UTC.</summary>
    public string LUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật.</summary>
    public string LUBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
    /// <summary>Thời điểm log cập nhật UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người log cập nhật.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Cờ hiển thị hiệu lực.</summary>
    public string FlagShow { get; set; } = "1";
    /// <summary>Số chi nhánh phạm vi.</summary>
    public int CountScopeBranch { get; set; }
    /// <summary>Số người tạo phạm vi.</summary>
    public int CountScopeUser { get; set; }
    /// <summary>Số nhóm KH phạm vi.</summary>
    public int CountScopeCustomerGroup { get; set; }
    /// <summary>Ngày tạo UTC (yyyy-MM-dd).</summary>
    public string CreateDateUTC { get; set; } = "";
    /// <summary>Giá trị voucher.</summary>
    public double ValIssue { get; set; }
    /// <summary>Điều kiện giá trị đơn tối thiểu.</summary>
    public double TotalValOrder { get; set; }
    /// <summary>Điều kiện giá bán.</summary>
    public double ValSell { get; set; }
    /// <summary>Giảm giá tiền.</summary>
    public double ValUPDc { get; set; }
    /// <summary>Giảm chiết khấu (%).</summary>
    public double ValUPRateDc { get; set; }
    /// <summary>Mã chi nhánh điều kiện.</summary>
    public string BranchCode { get; set; } = "";
    /// <summary>Mã người tạo điều kiện.</summary>
    public string UserCode { get; set; } = "";
    /// <summary>Mã nhóm KH điều kiện.</summary>
    public string CustomerGroupCode { get; set; } = "";
}

/// <summary>Chi tiết mã Voucher — port 1:1 Mst_IssueVoucherDtl.cs (34 cột).</summary>
public class MstIssueVoucherDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Mã OrgID.</summary>
    public string OrgID { get; set; } = "";
    /// <summary>Mã hệ thống đợt phát hành.</summary>
    public string IssueCodeSys { get; set; } = "";
    /// <summary>Mã voucher.</summary>
    public string VoucherID { get; set; } = "";
    /// <summary>Người nhận.</summary>
    public string Reciever { get; set; } = "";
    /// <summary>Trạng thái phát hành (ISSUED/USED/PENDING/EXPIRED).</summary>
    public string IssueStatus { get; set; } = "ISSUED";
    /// <summary>Ngày phát hành.</summary>
    public string IssueDate { get; set; } = "";
    /// <summary>Ngày hết hạn.</summary>
    public string ExpDate { get; set; } = "";
    /// <summary>Ngày sử dụng.</summary>
    public string UseDate { get; set; } = "";
    /// <summary>Số đơn hàng sử dụng.</summary>
    public string OrderNo { get; set; } = "";
    /// <summary>Thời điểm cập nhật cuối UTC.</summary>
    public string LogLUDTimeUTC { get; set; } = "";
    /// <summary>Người cập nhật cuối.</summary>
    public string LogLUBy { get; set; } = "";
    /// <summary>Kiểu ưu đãi giảm giá.</summary>
    public string IssueTypeDtl_FavorType { get; set; } = "DISCOUNT";
    /// <summary>Số tiền giảm.</summary>
    public double UPDc_FavorType { get; set; }
    /// <summary>Phần trăm giảm.</summary>
    public double UPRateDc_FavorType { get; set; }
    /// <summary>Giá trị giảm tối đa.</summary>
    public double UPDcMax_FavorType { get; set; }
    /// <summary>Loại tiền tệ.</summary>
    public string CurrencyCode_FavorType { get; set; } = "VND";
    /// <summary>Tỷ giá.</summary>
    public double ExchangeRate_FavorType { get; set; } = 1;
    /// <summary>Mã đợt phát hành.</summary>
    public string IssueCode { get; set; } = "";
    /// <summary>Mã Network.</summary>
    public string NetworkID { get; set; } = "";
    /// <summary>Tên đợt phát hành.</summary>
    public string IssueName { get; set; } = "";
    /// <summary>Ngày hiệu lực từ.</summary>
    public string EffDateStart { get; set; } = "";
    /// <summary>Ngày hiệu lực đến.</summary>
    public string EffDateEnd { get; set; } = "";
    /// <summary>Số lượng voucher.</summary>
    public int QtyVoucher { get; set; }
    /// <summary>Thời hạn sử dụng (ngày).</summary>
    public int QtyDateUse { get; set; }
    /// <summary>Cờ hoạt động.</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Kiểu ưu đãi.</summary>
    public string FavorType { get; set; } = "DISCOUNT";
    /// <summary>Hình thức phát hành.</summary>
    public string IssueForm { get; set; } = "GIVE";
    /// <summary>Cờ điều kiện sản phẩm.</summary>
    public string FlagConditionUsePrd { get; set; } = "1";
    /// <summary>Cờ phạm vi chi nhánh.</summary>
    public string FlagScopeBranch { get; set; } = "1";
    /// <summary>Cờ phạm vi người tạo.</summary>
    public string FlagScopeOrderCreate { get; set; } = "1";
    /// <summary>Cờ phạm vi nhóm KH.</summary>
    public string FlagScopeCusType { get; set; } = "1";
    /// <summary>Thời điểm tạo UTC.</summary>
    public string CreateDTimeUTC { get; set; } = "";
    /// <summary>Người tạo.</summary>
    public string CreateBy { get; set; } = "";
    /// <summary>Ghi chú.</summary>
    public string Remark { get; set; } = "";
}

/// <summary>Đơn hàng Đại lý (DL) — port 1:1 Ord_OrderDL.cs (67 cột).</summary>
public class OrdOrderDL : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    /// <summary>Số ĐH hệ thống.</summary>
    public string OrderDLNoSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string UserCodeOwner { get; set; } = "";
    public string CustomerCodeSysUser { get; set; } = "";
    public string CustomerCodeUser { get; set; } = "";
    public string CustomerNameUser { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerContactName { get; set; } = "";
    public string CustomerContactPhone { get; set; } = "";
    public string CustomerAreaCode { get; set; } = "";
    public string CustomerAreaName { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string RemarkDL { get; set; } = "";
    public string RemarkOrg { get; set; } = "";
    public string FlagInvoice { get; set; } = "0";
    public double TotalValOrderAppr { get; set; }
    public double TotalValOrderApprAfterDiffer { get; set; }
    public double TotalValOrderDc { get; set; }
    public double TotalValReceivables { get; set; }
    public double TotalValDifferReturn { get; set; }
    public double TotalValPmt { get; set; }
    public double TotalValRemain { get; set; }
    public string ExpectedDeliverDate { get; set; } = "";
    public string EstimatedDeliverDate { get; set; } = "";
    public string ActualDeliverDate { get; set; } = "";
    public string InvoiceCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string InvoiceFormNo { get; set; } = "";
    public string InvoiceSign { get; set; } = "";
    public string PaymentMethodCode { get; set; } = "";
    public string ShipperAddress { get; set; } = "";
    public string CustomerCodeSysShipper { get; set; } = "";
    public string CustomerCodeShipper { get; set; } = "";
    public string CustomerNameShipper { get; set; } = "";
    public double ValShipper { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string CreateByCustomerCodeSys { get; set; } = "";
    public string CreateByCustomerCode { get; set; } = "";
    public string CreateByCustomerName { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string LUByCustomerCodeSys { get; set; } = "";
    public string LUByCustomerCode { get; set; } = "";
    public string LUByCustomerName { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ApprByCustomerCodeSys { get; set; } = "";
    public string ApprByCustomerCode { get; set; } = "";
    public string ApprByCustomerName { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string CancelByCustomerCodeSys { get; set; } = "";
    public string CancelByCustomerCode { get; set; } = "";
    public string CancelByCustomerName { get; set; } = "";
    public string OrderStatus { get; set; } = "PENDING";
    public string DeliverStatus { get; set; } = "PENDING";
    public string InvoiceStatus { get; set; } = "NONE";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết đơn hàng Đại lý — port 1:1 Ord_OrderDLDtl.cs (33 cột).</summary>
public class OrdOrderDLDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderDLNoSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public double QtyOrd { get; set; }
    public double QtyAppr { get; set; }
    public double UPOrd { get; set; }
    public double UPAppr { get; set; }
    public double UPDc { get; set; }
    public double UPRateDc { get; set; }
    public double TPAppr { get; set; }
    public double TPDc { get; set; }
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public double UPDiffer { get; set; }
    public double TaxDiffer { get; set; }
    public double TPApprAfterDiffer { get; set; }
    public double ValReceipt { get; set; }
    public double TPDifferReturn { get; set; }
    public double QtyInvOut { get; set; }
    public double QtyInvReturn { get; set; }
    public double UPInvoice { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string OrderStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ProductImagePath { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
}

/// <summary>Khuyến mãi cấp đơn hàng DL — port 1:1 Ord_OrderDLOrdPrm.cs (18 cột).</summary>
public class OrdOrderDLOrdPrm : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderDLNoSys { get; set; } = "";
    public string PRMCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public double Qty { get; set; }
    public double UPDc { get; set; }
    public double UPRateDc { get; set; }
    public double UPDcMax { get; set; }
    public double ValOrdDc { get; set; }
    public double ValOrdRateDc { get; set; }
    public double ValOrdDcMax { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string FlagOverwriteUPSell { get; set; } = "0";
    public string OrderStatusOrdPrm { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Sản phẩm tặng/ưu đãi của đơn hàng DL — port 1:1 Ord_OrderDLPrm.cs (36 cột).</summary>
public class OrdOrderDLPrm : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderDLNoSys { get; set; } = "";
    public string PRMCodeSys { get; set; } = "";
    public int Idx { get; set; }
    public string OrgID { get; set; } = "";
    public string RefCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string RefType { get; set; } = "PRODUCT";
    public string RefName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public double QtyOrd { get; set; }
    public double QtyAppr { get; set; }
    public double UPOrd { get; set; }
    public double UPAppr { get; set; }
    public double UPDc { get; set; }
    public double UPRateDc { get; set; }
    public double TPAppr { get; set; }
    public double TPDc { get; set; }
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public double UPDiffer { get; set; }
    public double TaxDiffer { get; set; }
    public double TPApprAfterDiffer { get; set; }
    public double ValReceipt { get; set; }
    public double TPDifferReturn { get; set; }
    public double QtyInvOut { get; set; }
    public double QtyInvReturn { get; set; }
    public double UPInvoice { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string OrderStatusPrm { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ProductImagePath { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
}

/// <summary>Thông tin hóa đơn kèm đơn hàng DL — port 1:1 Ord_OrderDLInvoice.cs (13 cột).</summary>
public class OrdOrderDLInvoice : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderDLNoSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string MST { get; set; } = "";
    public string NNTFullName { get; set; } = "";
    public string NNTAddress { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string NMHFullName { get; set; } = "";
    public string PmtMethodType { get; set; } = "";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string pmmt_PmtMethodTypeName { get; set; } = "";
}

/// <summary>Đơn hàng bán lẻ / EndUser (SO) — port 1:1 InBrandApp.Ord_OrderSO.cs (67 cột).</summary>
public class OrdOrderSO : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderSONoSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string UserCodeOwner { get; set; } = "";
    public string CustomerCodeSysUser { get; set; } = "";
    public string CustomerCodeUser { get; set; } = "";
    public string CustomerNameUser { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerContactName { get; set; } = "";
    public string CustomerContactPhone { get; set; } = "";
    public string CustomerAreaCode { get; set; } = "";
    public string CustomerAreaName { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string RemarkDL { get; set; } = "";
    public string RemarkOrg { get; set; } = "";
    public string FlagInvoice { get; set; } = "0";
    public double TotalValOrderAppr { get; set; }
    public double TotalValOrderApprAfterDiffer { get; set; }
    public double TotalValOrderDc { get; set; }
    public double TotalValReceivables { get; set; }
    public double TotalValDifferReturn { get; set; }
    public double TotalValPmt { get; set; }
    public double TotalValRemain { get; set; }
    public string ExpectedDeliverDate { get; set; } = "";
    public string EstimatedDeliverDate { get; set; } = "";
    public string ActualDeliverDate { get; set; } = "";
    public string InvoiceCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string InvoiceFormNo { get; set; } = "";
    public string InvoiceSign { get; set; } = "";
    public string PaymentMethodCode { get; set; } = "";
    public string ShipperAddress { get; set; } = "";
    public string CustomerCodeSysShipper { get; set; } = "";
    public string CustomerCodeShipper { get; set; } = "";
    public string CustomerNameShipper { get; set; } = "";
    public double ValShipper { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string CreateByCustomerCodeSys { get; set; } = "";
    public string CreateByCustomerCode { get; set; } = "";
    public string CreateByCustomerName { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string LUByCustomerCodeSys { get; set; } = "";
    public string LUByCustomerCode { get; set; } = "";
    public string LUByCustomerName { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ApprByCustomerCodeSys { get; set; } = "";
    public string ApprByCustomerCode { get; set; } = "";
    public string ApprByCustomerName { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string CancelByCustomerCodeSys { get; set; } = "";
    public string CancelByCustomerCode { get; set; } = "";
    public string CancelByCustomerName { get; set; } = "";
    public string OrderStatus { get; set; } = "PENDING";
    public string DeliverStatus { get; set; } = "PENDING";
    public string InvoiceStatus { get; set; } = "NONE";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết đơn hàng bán lẻ SO — port 1:1 Ord_OrderSODtl.cs (32 cột).</summary>
public class OrdOrderSODtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderSONoSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public double QtyOrd { get; set; }
    public double QtyAppr { get; set; }
    public double UPOrd { get; set; }
    public double UPAppr { get; set; }
    public double UPDc { get; set; }
    public double UPRateDc { get; set; }
    public double TPAppr { get; set; }
    public double TPDc { get; set; }
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public double UPDiffer { get; set; }
    public double TaxDiffer { get; set; }
    public double TPApprAfterDiffer { get; set; }
    public double ValReceipt { get; set; }
    public double TPDifferReturn { get; set; }
    public double QtyInvOut { get; set; }
    public double QtyInvReturn { get; set; }
    public double UPInvoice { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string OrderStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
}

/// <summary>Đơn hàng trả lại (SR) — port 1:1 Ord_OrderSR.cs (67 cột).</summary>
public class OrdOrderSR : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderSRNoSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string UserCodeOwner { get; set; } = "";
    public string CustomerCodeSysUser { get; set; } = "";
    public string CustomerCodeUser { get; set; } = "";
    public string CustomerNameUser { get; set; } = "";
    public string OrderType { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerContactName { get; set; } = "";
    public string CustomerContactPhone { get; set; } = "";
    public string CustomerAreaCode { get; set; } = "";
    public string CustomerAreaName { get; set; } = "";
    public string PrdPriceCode { get; set; } = "";
    public string RemarkDL { get; set; } = "";
    public string RemarkOrg { get; set; } = "";
    public string FlagInvoice { get; set; } = "0";
    public double TotalValOrderAppr { get; set; }
    public double TotalValOrderApprAfterDiffer { get; set; }
    public double TotalValOrderDc { get; set; }
    public double TotalValReceivables { get; set; }
    public double TotalValDifferReturn { get; set; }
    public double TotalValPmt { get; set; }
    public double TotalValRemain { get; set; }
    public string ExpectedDeliverDate { get; set; } = "";
    public string EstimatedDeliverDate { get; set; } = "";
    public string ActualDeliverDate { get; set; } = "";
    public string InvoiceCode { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string InvoiceFormNo { get; set; } = "";
    public string InvoiceSign { get; set; } = "";
    public string PaymentMethodCode { get; set; } = "";
    public string ShipperAddress { get; set; } = "";
    public string CustomerCodeSysShipper { get; set; } = "";
    public string CustomerCodeShipper { get; set; } = "";
    public string CustomerNameShipper { get; set; } = "";
    public double ValShipper { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string CreateByCustomerCodeSys { get; set; } = "";
    public string CreateByCustomerCode { get; set; } = "";
    public string CreateByCustomerName { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string LUByCustomerCodeSys { get; set; } = "";
    public string LUByCustomerCode { get; set; } = "";
    public string LUByCustomerName { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ApprByCustomerCodeSys { get; set; } = "";
    public string ApprByCustomerCode { get; set; } = "";
    public string ApprByCustomerName { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string CancelByCustomerCodeSys { get; set; } = "";
    public string CancelByCustomerCode { get; set; } = "";
    public string CancelByCustomerName { get; set; } = "";
    public string OrderStatus { get; set; } = "PENDING";
    public string DeliverStatus { get; set; } = "PENDING";
    public string InvoiceStatus { get; set; } = "NONE";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết đơn hàng trả lại SR — port 1:1 Ord_OrderSRDtl.cs (33 cột).</summary>
public class OrdOrderSRDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrderSRNoSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public double QtyOrd { get; set; }
    public double QtyAppr { get; set; }
    public double UPOrd { get; set; }
    public double UPAppr { get; set; }
    public double UPDc { get; set; }
    public double UPRateDc { get; set; }
    public double TPAppr { get; set; }
    public double TPDc { get; set; }
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public double UPDiffer { get; set; }
    public double TaxDiffer { get; set; }
    public double TPApprAfterDiffer { get; set; }
    public double ValReceipt { get; set; }
    public double TPDifferReturn { get; set; }
    public double QtyInvOut { get; set; }
    public double QtyInvReturn { get; set; }
    public double UPInvoice { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string OrderStatusDtl { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ProductImagePath { get; set; } = "";
    public string mp_ProductCodeUser { get; set; } = "";
}

/// <summary>Phiếu thanh toán đơn hàng — port 1:1 Pmt_PaymentOrder.cs (45 cột).</summary>
public class PmtPaymentOrder : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string PmtOrdNoSys { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string CustomerCodeSysUser { get; set; } = "";
    public string CustomerCodeUser { get; set; } = "";
    public string CustomerNameUser { get; set; } = "";
    public string PmtOrdType { get; set; } = "PAY";
    public string PmtOrdNoPayGate { get; set; } = "";
    public string PmtPayGateOSCode { get; set; } = "";
    public string PmtMethodType { get; set; } = "TRANSFER";
    public string OrderNoSys { get; set; } = "";
    public string OrderNo { get; set; } = "";
    public string OrderSysType { get; set; } = "DL";
    public string UserCodeOwner { get; set; } = "";
    public double PmtVal { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public double ExchangeRate { get; set; } = 1;
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string CreateByCustomerCodeSys { get; set; } = "";
    public string CreateByCustomerCode { get; set; } = "";
    public string CreateByCustomerName { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string LUByCustomerCodeSys { get; set; } = "";
    public string LUByCustomerCode { get; set; } = "";
    public string LUByCustomerName { get; set; } = "";
    public string ProcessDTimeUTC { get; set; } = "";
    public string ProcessBy { get; set; } = "";
    public string ProcessByCustomerCodeSys { get; set; } = "";
    public string ProcessByCustomerCode { get; set; } = "";
    public string ProcessByCustomerName { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ApprByCustomerCodeSys { get; set; } = "";
    public string ApprByCustomerCode { get; set; } = "";
    public string ApprByCustomerName { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string CancelByCustomerCodeSys { get; set; } = "";
    public string CancelByCustomerCode { get; set; } = "";
    public string CancelByCustomerName { get; set; } = "";
    public string PmtStatus { get; set; } = "PENDING";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Voucher thanh toán gắn với phiếu thanh toán — port 1:1 Pmt_PaymentOrderVoucher.cs (7 cột).</summary>
public class PmtPaymentOrderVoucher : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string PmtOrdNoSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string IssueCodeSys { get; set; } = "";
    public string VoucherID { get; set; } = "";
    public string PmtStatusVc { get; set; } = "PENDING";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Doanh số & thưởng khách hàng DMS — port 1:1 Customer_Sales.cs (17 cột).</summary>
public class CustomerSales : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string Month { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string RewardTypes { get; set; } = "";
    public double SalesLevel0 { get; set; }
    public double ValAwardLevel0 { get; set; }
    public double SalesLevel1 { get; set; }
    public double ValAwardLevel1 { get; set; }
    public double SalesLevel2 { get; set; }
    public double ValAwardLevel2 { get; set; }
    public string LUDTime { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDateTime { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string mc_CustomerCode { get; set; } = "";
    public string mc_CustomerName { get; set; } = "";
}

/// <summary>Giải pháp được cấp phép cho tổ chức — port 1:1 Inos_LicOrgSolution.cs.</summary>
public class InosLicOrgSolution : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string SolutionCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Domain { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string LicId { get; set; } = "";
    public string PackageId { get; set; } = "";
    public string FlagCurrentUser { get; set; } = "1";
}

/// <summary>Tài khoản người dùng hệ thống MobileGate — port 1:1 Sys_User.cs (31 cột).</summary>
public class SysUserAccount : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string UserName { get; set; } = "";
    public string UserPassword { get; set; } = "";
    public string PhoneNo { get; set; } = "";
    public string EMail { get; set; } = "";
    public string MST { get; set; } = "";
    public string OrganCode { get; set; } = "";
    public string DepartmentCode { get; set; } = "";
    public string Position { get; set; } = "";
    public string VerificationCode { get; set; } = "";
    public string Avatar { get; set; } = "";
    public string UUID { get; set; } = "";
    public string FlagDLAdmin { get; set; } = "0";
    public string FlagSysAdmin { get; set; } = "0";
    public string FlagNNTAdmin { get; set; } = "0";
    public string FlagSaleAdmin { get; set; } = "0";
    public string OrgID { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ACId { get; set; } = "";
    public string ACAvatar { get; set; } = "";
    public string ACEmail { get; set; } = "";
    public string ACLanguage { get; set; } = "vi";
    public string ACName { get; set; } = "";
    public string ACPhone { get; set; } = "";
    public string ACTimeZone { get; set; } = "7";
    public string mo_OrganCode { get; set; } = "";
    public string mo_OrganName { get; set; } = "";
    public string mdept_DepartmentCode { get; set; } = "";
    public string mdept_DepartmentName { get; set; } = "";
    public string mnnt_DealerType { get; set; } = "";
    public string ctitctg_CustomerGrpCode { get; set; } = "";
}

#endregion

#region CỤM 6: QContractController.cs — Hợp đồng điện tử, Ký số, Đối tác, Tỷ giá, Phân quyền

/// <summary>Loại hợp đồng điện tử — port 1:1 Mst_ContractType.cs (9 cột).</summary>
public class MstContractType : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string NetworkID { get; set; } = "";
    public string ContractType { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ContractTypeName { get; set; } = "";
    public string Description { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string FlagIsEndUser { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tỷ giá ngoại tệ — port 1:1 QContract.Mst_CurrencyEx.cs (11 cột).</summary>
public class MstCurrencyEx : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string CurrencyCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string CurrencyName { get; set; } = "";
    public string BaseCurrencyCode { get; set; } = "VND";
    public double BuyRate { get; set; } = 1;
    public double SellRate { get; set; } = 1;
    public string UpdatedTime { get; set; } = "";
    public string InterEx { get; set; } = "";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Hợp đồng điện tử QContract — port 1:1 Contract_Contract.cs (53 cột).</summary>
public class ContractContract : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string ContractNo { get; set; } = "";
    public string ContractRefNo { get; set; } = "";
    public string TContractCode { get; set; } = "";
    public string ContractName { get; set; } = "";
    public string ContractDateUTC { get; set; } = "";
    public string EffDateStart { get; set; } = "";
    public string EffDateEnd { get; set; } = "";
    public string ContractType { get; set; } = "";
    public double ValContract { get; set; }
    public double ValPaymented { get; set; }
    public double ValRemain { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public string CurrencyName { get; set; } = "Việt Nam Đồng";
    public double CurrencyRate { get; set; } = 1;
    public double ValExchange { get; set; }
    public string ContractStatus { get; set; } = "PENDING";
    public string EffStatus { get; set; } = "PENDING";
    public string ContractFileSpec { get; set; } = "";
    public string ContractFileName { get; set; } = "";
    public string ContractFilePath { get; set; } = "";
    public string ContractFileVersion { get; set; } = "1";
    public string FlagContractAnnex { get; set; } = "0";
    public string FlagOrgCreate { get; set; } = "1";
    public string ApprDTimeUTC { get; set; } = "";
    public string ApprBy { get; set; } = "";
    public string ContractFinishReasonCode { get; set; } = "";
    public string ContractFinishReasonName { get; set; } = "";
    public string FinishDescription { get; set; } = "";
    public string ContractFinishReasonFilePath { get; set; } = "";
    public string FinishFileDesc { get; set; } = "";
    public string FinishedDTimeUTC { get; set; } = "";
    public string UserCodeCreate { get; set; } = "";
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string ConfirmDTimeUTC { get; set; } = "";
    public string ConfirmBy { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LUDTimeUTC { get; set; } = "";
    public string LUBy { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string TContracName { get; set; } = "";
    public string ctc_TContracName { get; set; } = "";
    public string NNTFullName { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string UserNameCreate { get; set; } = "";
    public string PhoneNoCreate { get; set; } = "";
    public string EMailCreate { get; set; } = "";
    public string FilePathActual { get; set; } = "";
    public string FlagElement { get; set; } = "1";
    public string FlagCheckOTP { get; set; } = "0";
    public string ChannelTypeOTP { get; set; } = "EMAIL";
    public string FlagCheckOrderSign { get; set; } = "0";
    public string FlagSendUserAll { get; set; } = "0";
}

/// <summary>Chi tiết hàng hóa/dịch vụ trong hợp đồng — port 1:1 Contract_ContractDtl.cs (19 cột).</summary>
public class ContractContractDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public string SpecCode { get; set; } = "";
    public string SpecName { get; set; } = "";
    public string VATRateCode { get; set; } = "";
    public double VATRate { get; set; }
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public double UnitPrice { get; set; }
    public double Qty { get; set; }
    public double ValContract { get; set; }
    public double ValTax { get; set; }
    public double DiscountRate { get; set; }
    public double ValDiscount { get; set; }
    public string ContractDtlStatus { get; set; } = "ACTIVE";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Bên tham gia hợp đồng — port 1:1 Contract_ContractParty.cs (55 cột).</summary>
public class ContractContractParty : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string PartyCode { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string NetworkIDParty { get; set; } = "";
    public string OrgIDParty { get; set; } = "";
    public string MST { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerPhoneNo { get; set; } = "";
    public string CustomerWebsite { get; set; } = "";
    public string BankCode { get; set; } = "";
    public string BankName { get; set; } = "";
    public string BankAccountNo { get; set; } = "";
    public string RepresentName { get; set; } = "";
    public string RepresentPosition { get; set; } = "";
    public string UserCodeSign { get; set; } = "";
    public string UserNameSign { get; set; } = "";
    public string SignDateUTC { get; set; } = "";
    public string SignBy { get; set; } = "";
    public string SignPosition { get; set; } = "";
    public double ValContract { get; set; }
    public double ValPaymented { get; set; }
    public double ValRemain { get; set; }
    public double ValExchange { get; set; }
    public string ContractFinishReasonCode { get; set; } = "";
    public string ContractFinishReasonName { get; set; } = "";
    public string ContractFinishReasonFilePath { get; set; } = "";
    public string FinishFileDesc { get; set; } = "";
    public string FinishDescription { get; set; } = "";
    public string FinishedDate { get; set; } = "";
    public string FinishedDTimeUTC { get; set; } = "";
    public string FinishedBy { get; set; } = "";
    public string CancelDTimeUTC { get; set; } = "";
    public string CancelBy { get; set; } = "";
    public string Description { get; set; } = "";
    public string Remark { get; set; } = "";
    public string EmailSend { get; set; } = "";
    public string SendEmailDTimeUTC { get; set; } = "";
    public string SendEmailBy { get; set; } = "";
    public string ContractType { get; set; } = "";
    public string ContractTypeName { get; set; } = "";
    public string FlagOrgCreate { get; set; } = "0";
    public string ContractPartyStatus { get; set; } = "PENDING";
    public string UserToken { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ContractFileSpec { get; set; } = "";
    public string ContractFileName { get; set; } = "";
    public string ContractFileRef { get; set; } = "";
    public string ContractFileRefName { get; set; } = "";
    public string ContractFileVersion { get; set; } = "1";
}

/// <summary>Người kiểm tra / duyệt hợp đồng — port 1:1 Contract_Checker.cs (17 cột).</summary>
public class ContractChecker : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public int Idx { get; set; }
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Position { get; set; } = "";
    public string FlagChecker { get; set; } = "1";
    public string FlagCheck { get; set; } = "0";
    public string FlagSeq { get; set; } = "0";
    public string Remark { get; set; } = "";
    public string ACAvatar { get; set; } = "";
    public string CheckDTimeUTC { get; set; } = "";
    public string ApprovedDTimeUTC { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Tệp đính kèm hợp đồng — port 1:1 Contract_ContractFiles.cs (14 cột).</summary>
public class ContractContractFiles : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string AutoID { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public int Idx { get; set; }
    public string OrgID { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string ContractFilePath { get; set; } = "";
    public string ContractFileName { get; set; } = "";
    public string ContractFileDesc { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string ContractFileSpec { get; set; } = "";
    public string FlagIsFilePath { get; set; } = "1";
    public string FlagPublic { get; set; } = "1";
}

/// <summary>Nội dung thân hợp đồng — port 1:1 Contract_ContractTBody.cs (9 cột).</summary>
public class ContractContractTBody : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string TContractBody { get; set; } = "";
    public string ContractFileSpec { get; set; } = "";
    public string ContractFilePath { get; set; } = "";
    public string ContractFileName { get; set; } = "";
    public string FlagIsFilePath { get; set; } = "1";
    public string FlagContractAvailable { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Thuộc tính mở rộng hợp đồng — port 1:1 Contract_Attribute_Contract.cs (9 cột).</summary>
public class ContractAttributeContract : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string AttributeContractCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string AttributeName { get; set; } = "";
    public string AttributeValue { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Chi tiết thuộc tính hợp đồng — port 1:1 Contract_Attribute_ContractDtl.cs (9 cột).</summary>
public class ContractAttributeContractDtl : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string OrgID { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string AttributeContractCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string AttributeName { get; set; } = "";
    public string AttributeValue { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Đối tượng ký trong hợp đồng — port 1:1 Contract_ContractUser.cs (18 cột).</summary>
public class ContractContractUser : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string PartyCode { get; set; } = "";
    public string UserCodeSysSign { get; set; } = "";
    public int Idx { get; set; }
    public string UserCodeSign { get; set; } = "";
    public string UserToken { get; set; } = "";
    public string UserNameSign { get; set; } = "";
    public string UserEmail { get; set; } = "";
    public string UserPhone { get; set; } = "";
    public string UserZalo { get; set; } = "";
    public string UserSignSatus { get; set; } = "PENDING";
    public string ConfirmDTimeUTC { get; set; } = "";
    public string ConfirmBy { get; set; } = "";
    public string SendDateUTC { get; set; } = "";
    public string SendBy { get; set; } = "";
    public string FlagSendUser { get; set; } = "0";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Người dùng được phân quyền theo dõi hợp đồng — port 1:1 Contract_UserInContract.cs (6 cột).</summary>
public class ContractUserInContract : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string EMail { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Kênh gửi hợp đồng — port 1:1 Contract_ContractChannel.cs (5 cột).</summary>
public class ContractContractChannel : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string ChannelType { get; set; } = "EMAIL";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Kênh gửi OTP hợp đồng — port 1:1 Contract_ContractChannelOTP.cs (5 cột).</summary>
public class ContractContractChannelOTP : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";
    public string ChannelTypeOTP { get; set; } = "EMAIL";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Lịch sử thao tác trên hợp đồng — port 1:1 Contract_Contract_HistAction.cs (17 cột).</summary>
public class ContractContractHistAction : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string AutoId { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string Version { get; set; } = "1";
    public string UserCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Description { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string Remark { get; set; } = "";
    public string FunctionName { get; set; } = "";
    public string FunctionActionType { get; set; } = "";
    public string FunctionRemark { get; set; } = "";
    public string HistRefType { get; set; } = "";
    public string RefCode00 { get; set; } = "";
    public string RefCode01 { get; set; } = "";
    public string RefCode02 { get; set; } = "";
    public string RefCode03 { get; set; } = "";
}

/// <summary>Lịch sử gửi hợp đồng tới đối tác — port 1:1 Contract_SendHist.cs (18 cột).</summary>
public class ContractSendHist : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string AutoID { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string PartyCode { get; set; } = "";
    public string UserToken { get; set; } = "";
    public string UserName { get; set; } = "";
    public string DTimeSend { get; set; } = "";
    public string ChannelType { get; set; } = "EMAIL";
    public string BulletinType { get; set; } = "SIGN";
    public string InfoReceive { get; set; } = "";
    public string PartyName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string RefCode00 { get; set; } = "";
    public string RefCode01 { get; set; } = "";
    public string RefCode02 { get; set; } = "";
    public string RefCode03 { get; set; } = "";
}

/// <summary>Nhóm quyền hệ thống — port 1:1 Sys_Group.cs.</summary>
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string GroupName { get; set; } = "";
    public string MST { get; set; } = "";
    public string FlagActive { get; set; } = "1";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
}

/// <summary>Quyền truy cập theo nhóm — port 1:1 Sys_Access.cs (10 cột).</summary>
public class SysAccess : IOrgOwned
{
    public int Id { get; set; }
    [JsonIgnore] public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";
    public string ObjectCode { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string LogLUDTimeUTC { get; set; } = "";
    public string LogLUBy { get; set; } = "";
    public string so_ObjectCode { get; set; } = "";
    public string so_ObjectName { get; set; } = "";
    public string so_ServiceCode { get; set; } = "";
    public string so_ObjectType { get; set; } = "";
    public string so_FlagExecModal { get; set; } = "0";
    public string so_FlagActive { get; set; } = "1";
}

#endregion
