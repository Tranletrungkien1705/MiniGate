namespace MiniGate.Models;

// ============================================================================
// WAVE 7 DTOs (RQ / RT) cho 8 controller MobileGate
// Nguồn canonical: C:\VinaCore\2019.9.MobileGate\Dev\V10\MG.MobileGate.Common\Models
// ============================================================================

#region 1. MstBrand DTOs

public class MgRT_Mst_Brand : MgWARTBase
{
    public List<MstBrand> Lst_Mst_Brand { get; set; } = new();
}

#endregion

#region 2. MstColumnConfig DTOs

public class MgRQ_Mst_ColumnConfig : MgWARQBase
{
    public string? Rt_Cols_Mst_ColumnConfig { get; set; }
    public MstColumnConfig? Mst_ColumnConfig { get; set; }
    public List<MstColumnConfig>? Lst_Mst_ColumnConfig { get; set; }
}

public class MgRT_Mst_ColumnConfig : MgWARTBase
{
    public List<MstColumnConfig> Lst_Mst_ColumnConfig { get; set; } = new();
}

#endregion

#region 3. MstCountry DTOs

public class MgRQ_Mst_Country : MgWARQBase
{
    public string? Rt_Cols_Mst_Country { get; set; }
    public MstCountry? Mst_Country { get; set; }
    public List<MstCountry>? Lst_Mst_Country { get; set; }
}

public class MgRT_Mst_Country : MgWARTBase
{
    public List<MstCountry> Lst_Mst_Country { get; set; } = new();
}

#endregion

#region 4. Common DTOs

public class MgRQ_Common : MgWARQBase
{
    public string? AppVersion { get; set; }
}

public class MgRT_Common : MgWARTBase
{
}

#endregion

#region 5. Email DTOs

public class MgEmailToDto
{
    public string? EmailCode { get; set; }
}

public class MgEmailAttachDto
{
    public string? FilePath { get; set; }
}

public class MgRQ_Email_BatchSendEmail : MgWARQBase
{
    public EmailBatchSendEmail? Email_BatchSendEmail { get; set; }
    public List<MgEmailToDto>? Lst_Email_BatchSendEmailTo { get; set; }
    public List<MgEmailToDto>? Lst_Email_BatchSendEmailCC { get; set; }
    public List<MgEmailToDto>? Lst_Email_BatchSendEmailBCC { get; set; }
    public List<MgEmailAttachDto>? Lst_Email_BatchSendEmailFileAttach { get; set; }
}

public class MgRT_Email_BatchSendEmail : MgWARTBase
{
    public List<EmailBatchSendEmail> Lst_Email_BatchSendEmail { get; set; } = new();
}

#endregion

#region 6. File DTOs

public class MgRQ_File : MgWARQBase
{
    public string? folderUpload { get; set; }
    public string? fileName { get; set; }
    public string? uploadFileAsBase64String { get; set; }
    public string? sourceFileName { get; set; }
    public string? destFileName { get; set; }
}

#endregion

#region 7. INOS DTOs

public class MgInosNotificationUpdateItem
{
    public long Id { get; set; }
    public long NotificationId { get; set; }
    public string? Status { get; set; }
}

public class MgRQ_OrgUser : MgWARQBase
{
    public long UserId { get; set; }
    public long Inos_OrgId { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Status { get; set; }
    public string? Role { get; set; }
}

public class MgRT_InosPermissions : MgWARTBase
{
    public List<InosPermission> Lst_InosPermission { get; set; } = new();
}

#endregion

#region 8. Msg DTOs

public class MgRQ_Msg : MgWARQBase
{
    public string? Name { get; set; }
    public List<long>? UserIdList { get; set; }
    public long sessionId { get; set; }
    public long idx { get; set; }
    public int minIdx { get; set; }
    public int maxIdx { get; set; }
    public int MsgPageSize { get; set; }
    public string? detail { get; set; }
    public int quote { get; set; }
    public string? fileName { get; set; }
    public string? url { get; set; }
    public string? fileBase64 { get; set; }
    public byte[]? fileByteArray { get; set; }
}

#endregion
