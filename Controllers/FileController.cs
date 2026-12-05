using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 FileController.cs (3 POST actions) — Tải lên, di chuyển và xóa tệp trong sandbox UploadedFiles.
/// Nguồn canonical: idN.MobileGate.Biz.WebDev/Controllers/FileController.cs
/// </summary>
public class FileController : MgApiControllerBase
{
    private readonly IWebHostEnvironment _env;

    public FileController(AppDbContext db, IConfiguration cfg, IWebHostEnvironment env) : base(db, cfg)
    {
        _env = env;
    }

    private string SandboxRoot
    {
        get
        {
            var root = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "UploadedFiles"));
            Directory.CreateDirectory(root);
            return root;
        }
    }

    private string ResolveSafePath(string? relativePath, string fallbackSubDir = "")
    {
        var raw = (relativePath ?? "").Trim().Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("Đường dẫn tệp không được để trống.");
        if (Path.IsPathRooted(raw) || raw.Contains(':') || raw.Contains(".."))
            throw new InvalidOperationException("Đường dẫn tệp không hợp lệ (chặn path traversal).");

        var segments = raw.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0 && s != ".")
            .ToList();
        if (segments.Count == 0 || segments.Any(s => s == ".." || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
            throw new InvalidOperationException("Tên tệp/thư mục chứa ký tự không hợp lệ.");

        // Bỏ tiền tố UploadedFiles nếu caller truyền kèm
        if (segments[0].Equals("UploadedFiles", StringComparison.OrdinalIgnoreCase))
            segments.RemoveAt(0);

        var root = SandboxRoot;
        var combined = string.IsNullOrEmpty(fallbackSubDir)
            ? Path.Combine(new[] { root }.Concat(segments).ToArray())
            : Path.Combine(new[] { root, fallbackSubDir }.Concat(segments).ToArray());

        var full = Path.GetFullPath(combined);
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Đường dẫn vượt ra ngoài thư mục cho phép.");
        return full;
    }

    private string ToRelativeUnix(string fullPath)
    {
        var rel = Path.GetRelativePath(_env.ContentRootPath, fullPath).Replace('\\', '/');
        return rel;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var qry = Db.MgUploadedFiles.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.FileName, kw) || EF.Functions.Like(x.RelativePath, kw));
        }

        ViewBag.Q = q ?? "";
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_UploadFileNew(MgRQ_File? objRQ_File)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_File);
        var (token, netId, orgId, _) = ExtractHeaders();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            if (string.IsNullOrWhiteSpace(rq.uploadFileAsBase64String))
                return PascalJson(new[] { "false", "Import file không thành công!", "Thiếu nội dung uploadFileAsBase64String." });

            var subDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var safeFolder = string.IsNullOrWhiteSpace(rq.folderUpload) ? "General" : rq.folderUpload.Trim();
            var safeName = Path.GetFileName((rq.fileName ?? "").Trim());
            if (string.IsNullOrWhiteSpace(safeName))
                return PascalJson(new[] { "false", "Import file không thành công!", "Thiếu tên fileName." });

            var destFull = ResolveSafePath($"{safeFolder}/{subDate}/{safeName}");
            Directory.CreateDirectory(Path.GetDirectoryName(destFull)!);
            var bytes = Convert.FromBase64String(rq.uploadFileAsBase64String);
            await System.IO.File.WriteAllBytesAsync(destFull, bytes);

            var rel = ToRelativeUnix(destFull);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            Db.MgUploadedFiles.Add(new MgUploadedFile
            {
                FolderUpload = safeFolder,
                FileName = safeName,
                RelativePath = rel,
                FileSize = bytes.LongLength,
                Status = "ACTIVE",
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim(),
                NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
            await Db.SaveChangesAsync();

            return PascalJson(new[] { "true", "Import file thành công!", rel });
        }
        catch (Exception ex)
        {
            return PascalJson(new[] { "false", "Import file không thành công!", ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MoveFileNew(MgRQ_File? objRQ_File)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_File);
        var (token, _, orgId, _) = ExtractHeaders();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var srcFull = ResolveSafePath(rq.sourceFileName);
            var dstFull = ResolveSafePath(rq.destFileName);
            if (!System.IO.File.Exists(srcFull))
                return PascalJson(new[] { "false", "Move file không thành công!", "Không tìm thấy tệp nguồn." });

            Directory.CreateDirectory(Path.GetDirectoryName(dstFull)!);
            if (System.IO.File.Exists(dstFull)) System.IO.File.Delete(dstFull);
            System.IO.File.Move(srcFull, dstFull);

            var srcRel = ToRelativeUnix(srcFull);
            var dstRel = ToRelativeUnix(dstFull);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            var rec = await Db.MgUploadedFiles.FirstOrDefaultAsync(x => x.RelativePath == srcRel);
            if (rec != null)
            {
                rec.SourcePath = srcRel;
                rec.RelativePath = dstRel;
                rec.FileName = Path.GetFileName(dstFull);
                rec.Status = "MOVED";
                rec.LogLUDTimeUTC = now;
                rec.LogLUBy = actor;
            }
            else
            {
                Db.MgUploadedFiles.Add(new MgUploadedFile
                {
                    FolderUpload = rq.folderUpload ?? "UploadedFiles",
                    FileName = Path.GetFileName(dstFull),
                    SourcePath = srcRel,
                    RelativePath = dstRel,
                    FileSize = new FileInfo(dstFull).Length,
                    Status = "MOVED",
                    OrgID = orgId,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
            await Db.SaveChangesAsync();

            return PascalJson(new[] { "true", "Move file thành công!", dstRel });
        }
        catch (Exception ex)
        {
            return PascalJson(new[] { "false", "Move file không thành công!", ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> WA_DeleteFile(MgRQ_File? objRQ_File)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_File);
        var (token, _, orgId, _) = ExtractHeaders();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var srcFull = ResolveSafePath(rq.sourceFileName);
            var srcRel = ToRelativeUnix(srcFull);
            if (System.IO.File.Exists(srcFull))
                System.IO.File.Delete(srcFull);

            var rec = await Db.MgUploadedFiles.FirstOrDefaultAsync(x => x.RelativePath == srcRel);
            if (rec != null)
            {
                rec.Status = "DELETED";
                rec.LogLUDTimeUTC = NowUtcStr();
                rec.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
                await Db.SaveChangesAsync();
            }

            return PascalJson(new[] { "true", "Delete file thành công!", srcRel });
        }
        catch (Exception ex)
        {
            return PascalJson(new[] { "false", "Delete file không thành công!", ex.Message });
        }
    }
}
