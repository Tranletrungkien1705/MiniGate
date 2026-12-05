using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstCountryController.cs (4 POST actions) — Danh mục Quốc gia (Mst_Country).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstCountryController.cs &amp; Master.cs
/// </summary>
public class MstCountryController : MgApiControllerBase
{
    private const string CtrlName = "MstCountry";

    public MstCountryController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.MstCountries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.CountryCode, kw) || EF.Functions.Like(x.CountryName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.CountryCode).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Country_Get(MgRQ_Mst_Country? objRQ_Mst_Country)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Country);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCountries.AsNoTracking().AsQueryable();
            var code = rq.Mst_Country?.CountryCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.CountryCode == code);
            var name = rq.Mst_Country?.CountryName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.CountryName, $"%{name}%"));
            var flag = rq.Mst_Country?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CountryCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Country
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Country = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Country(), CtrlName, nameof(WA_Mst_Country_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Country_Create(MgRQ_Mst_Country? objRQ_Mst_Country)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Country);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCountry>();
            if (rq.Mst_Country != null) items.Add(rq.Mst_Country);
            if (rq.Lst_Mst_Country != null) items.AddRange(rq.Lst_Mst_Country);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Country_Create, "Thiếu dữ liệu Mst_Country.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstCountry>();

            foreach (var it in items)
            {
                var code = it.CountryCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code))
                    throw new MgBizException(MgErr.Mst_Country_InvalidCode, "Thiếu mã CountryCode.");
                var name = it.CountryName?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(name))
                    throw new MgBizException(MgErr.Mst_Country_InvalidName_Create, "Thiếu tên CountryName.");
                if (await Db.MstCountries.AnyAsync(x => x.CountryCode == code))
                    throw new MgBizException(MgErr.Mst_Country_Exist, $"Quốc gia '{code}' đã tồn tại.");

                it.Id = 0;
                it.CountryCode = code;
                it.CountryName = name;
                if (string.IsNullOrWhiteSpace(it.NetworkID)) it.NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim();
                it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstCountries.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Country
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Country = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Country(), CtrlName, nameof(WA_Mst_Country_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Country_Update(MgRQ_Mst_Country? objRQ_Mst_Country)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Country);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCountry>();
            if (rq.Mst_Country != null) items.Add(rq.Mst_Country);
            if (rq.Lst_Mst_Country != null) items.AddRange(rq.Lst_Mst_Country);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Country_Update, "Thiếu dữ liệu cập nhật Mst_Country.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstCountry>();

            foreach (var it in items)
            {
                var code = it.CountryCode?.Trim() ?? "";
                var existing = await Db.MstCountries.FirstOrDefaultAsync(x => x.CountryCode == code)
                    ?? throw new MgBizException(MgErr.Mst_Country_NotFound, $"Không tìm thấy quốc gia '{code}'.");

                if (hasCols)
                {
                    if (cols.Contains("MST_COUNTRY.COUNTRYNAME"))
                    {
                        if (string.IsNullOrWhiteSpace(it.CountryName))
                            throw new MgBizException(MgErr.Mst_Country_InvalidName_Update, "CountryName không được rỗng.");
                        existing.CountryName = it.CountryName.Trim();
                    }
                    if (cols.Contains("MST_COUNTRY.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                        existing.FlagActive = it.FlagActive.Trim();
                }
                else
                {
                    // Partial update anti-wipe
                    if (!string.IsNullOrWhiteSpace(it.CountryName)) existing.CountryName = it.CountryName.Trim();
                    if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                }
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Country
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Country = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Country(), CtrlName, nameof(WA_Mst_Country_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Country_Delete(MgRQ_Mst_Country? objRQ_Mst_Country)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Country);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_Country?.CountryCode)) codes.Add(rq.Mst_Country.CountryCode.Trim());
            if (rq.Lst_Mst_Country != null)
                codes.AddRange(rq.Lst_Mst_Country.Where(x => !string.IsNullOrWhiteSpace(x.CountryCode)).Select(x => x.CountryCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_Country_Delete, "Thiếu mã CountryCode để xóa.");

            var targets = await Db.MstCountries.Where(x => codes.Contains(x.CountryCode)).ToListAsync();
            if (targets.Count == 0)
                throw new MgBizException(MgErr.Mst_Country_NotFound, "Không tìm thấy quốc gia cần xóa.");

            Db.MstCountries.RemoveRange(targets);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Country
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_Country = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Country(), CtrlName, nameof(WA_Mst_Country_Delete), tid); }
    }
}
