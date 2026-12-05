using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvInosLicOrderCommissionController.cs (6 POST actions) — Quản lý &amp; Thống kê Hoa hồng đơn hàng Inos License.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvInosLicOrderCommissionController.cs &amp; ReportServer.cs &amp; RptSv.System.cs
/// </summary>
public class RptSvInosLicOrderCommissionController : MgApiControllerBase
{
    private const string CtrlName = "RptSvInosLicOrderCommission";

    public RptSvInosLicOrderCommissionController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.RptSvInosLicOrderCommissions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.OrderId, pat, "\\")
                              || EF.Functions.Like(x.MST, pat, "\\")
                              || EF.Functions.Like(x.InosLicOrderOrgName, pat, "\\")
                              || EF.Functions.Like(x.DLCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.CommissionStatus == status.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InosLicOrder_Commission_Get(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_InosLicOrder_Commission);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var f = rq.RptSv_InosLicOrder_Commission;
            var q = Db.RptSvInosLicOrderCommissions.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(f?.OrderId)) q = q.Where(x => x.OrderId == f.OrderId.Trim());
            if (!string.IsNullOrWhiteSpace(f?.DLCode)) q = q.Where(x => x.DLCode == f.DLCode.Trim());
            if (!string.IsNullOrWhiteSpace(f?.MST)) q = q.Where(x => x.MST == f.MST.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InosOrgId)) q = q.Where(x => x.InosOrgId == f.InosOrgId.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InosNetworkId)) q = q.Where(x => x.InosNetworkId == f.InosNetworkId.Trim());
            if (!string.IsNullOrWhiteSpace(f?.CommissionStatus)) q = q.Where(x => x.CommissionStatus == f.CommissionStatus.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InosLicOrderStatus)) q = q.Where(x => x.InosLicOrderStatus == f.InosLicOrderStatus.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InosLicPaymentStatuses)) q = q.Where(x => x.InosLicPaymentStatuses == f.InosLicPaymentStatuses.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InosLicOrderCreateDTimeFrom))
                q = q.Where(x => string.Compare(x.InosLicOrderCreateDTime, f.InosLicOrderCreateDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(f?.InosLicOrderCreateDTimeTo))
                q = q.Where(x => string.Compare(x.InosLicOrderCreateDTime, f.InosLicOrderCreateDTimeTo.Trim()) <= 0);
            if (!string.IsNullOrWhiteSpace(f?.InosLicOrderOrgName))
            {
                var pat = Wave12Helper.EscapeLikePattern(f.InosLicOrderOrgName);
                q = q.Where(x => EF.Functions.Like(x.InosLicOrderOrgName, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            if (f?.PageSize is > 0)
            {
                count = Math.Min(f.PageSize.Value, 1000);
                start = Math.Max(0, (f.PageIndex ?? 0) * count);
            }
            var total = await q.CountAsync();
            var rows = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var dtos = rows.Select(ToFilterDto).ToList();

            return ServiceSuccess(new MgRT_RptSv_InosLicOrder_Commission
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = dtos.Count, MyTotal = total },
                Lst_RptSv_InosLicOrder_Commission = dtos
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_InosLicOrder_Commission(), CtrlName, nameof(WA_RptSv_InosLicOrder_Commission_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InosLicOrder_Commission_Save(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_InosLicOrder_Commission);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<RptSvInosLicOrderCommission>();
            if (rq.Lst_RptSv_InosLicOrder_Commission != null) items.AddRange(rq.Lst_RptSv_InosLicOrder_Commission);
            else if (rq.RptSv_InosLicOrder_Commission != null) items.Add(rq.RptSv_InosLicOrder_Commission);

            if (items.Count == 0)
                throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_TblInvalid, "Danh sách RptSv_InosLicOrder_Commission rỗng.");

            var isDelete = string.Equals(rq.FlagIsDelete, "1", StringComparison.Ordinal);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<RptSvInosLicOrderCommission>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var oid = it.OrderId?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(oid))
                        throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_TblInvalid, "Thiếu OrderId.");

                    var existing = await Db.RptSvInosLicOrderCommissions.FirstOrDefaultAsync(x => x.OrderId == oid);
                    if (isDelete)
                    {
                        if (existing == null)
                            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_OrderIdNotFound, $"Không tìm thấy OrderId '{oid}'.");
                        if (existing.CommissionStatus != "PENDING")
                            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_CheckDB_OrderIdStatusNotMatched, $"OrderId '{oid}' không ở trạng thái PENDING.");
                        Db.RptSvInosLicOrderCommissions.Remove(existing);
                        saved.Add(existing);
                        continue;
                    }

                    ValidateCommissions(it);

                    if (existing != null)
                    {
                        if (existing.CommissionStatus != "PENDING")
                            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_CheckDB_OrderIdStatusNotMatched, $"OrderId '{oid}' đã duyệt, không thể sửa.");

                        existing.DLCode = string.IsNullOrWhiteSpace(it.DLCode) ? existing.DLCode : it.DLCode.Trim();
                        existing.MST = string.IsNullOrWhiteSpace(it.MST) ? existing.MST : it.MST.Trim();
                        existing.InosLicOrderOrgName = string.IsNullOrWhiteSpace(it.InosLicOrderOrgName) ? existing.InosLicOrderOrgName : it.InosLicOrderOrgName.Trim();
                        existing.Presenter1 = it.Presenter1?.Trim() ?? "";
                        existing.Presenter2 = it.Presenter2?.Trim() ?? "";
                        existing.Telesale = it.Telesale?.Trim() ?? "";
                        existing.Consultants = it.Consultants?.Trim() ?? "";
                        existing.Implementer = it.Implementer?.Trim() ?? "";
                        existing.CommissionPresenter1 = it.CommissionPresenter1;
                        existing.CommissionPresenter2 = it.CommissionPresenter2;
                        existing.CommissionTelesale = it.CommissionTelesale;
                        existing.CommissionConsultants = it.CommissionConsultants;
                        existing.CommissionImplementer = it.CommissionImplementer;
                        existing.Remark = it.Remark?.Trim() ?? existing.Remark;
                        existing.LUDTimeUTC = now;
                        existing.LUBy = actor;
                        existing.LogLUDTimeUTC = now;
                        existing.LogLUBy = actor;
                        saved.Add(existing);
                    }
                    else
                    {
                        var entity = new RptSvInosLicOrderCommission
                        {
                            OrderId = oid,
                            DLCode = it.DLCode?.Trim() ?? "",
                            MST = it.MST?.Trim() ?? "",
                            InosLicOrderId = string.IsNullOrWhiteSpace(it.InosLicOrderId) ? oid : it.InosLicOrderId.Trim(),
                            InosLicOrderOrgId = it.InosLicOrderOrgId?.Trim() ?? orgId,
                            InosLicOrderOrgName = it.InosLicOrderOrgName?.Trim() ?? "",
                            InosLicOrderDiscountCode = it.InosLicOrderDiscountCode?.Trim() ?? "",
                            InosLicOrderDiscountVal = it.InosLicOrderDiscountVal,
                            InosLicOrderTotalCost = it.InosLicOrderTotalCost,
                            InosLicOrderPrice = it.InosLicOrderPrice,
                            InosLicOrderPaymentCode = it.InosLicOrderPaymentCode?.Trim() ?? "",
                            InosLicOrderPaymentStatusDesc = it.InosLicOrderPaymentStatusDesc?.Trim() ?? "",
                            InosLicOrderStatus = string.IsNullOrWhiteSpace(it.InosLicOrderStatus) ? "1" : it.InosLicOrderStatus.Trim(),
                            InosLicPaymentStatuses = it.InosLicPaymentStatuses?.Trim() ?? "PENDING",
                            InosLicOrderCreateDTime = string.IsNullOrWhiteSpace(it.InosLicOrderCreateDTime) ? now : it.InosLicOrderCreateDTime.Trim(),
                            InosLicOrderApproveDTime = it.InosLicOrderApproveDTime?.Trim() ?? "",
                            InosLicOrderCreateUserId = string.IsNullOrWhiteSpace(it.InosLicOrderCreateUserId) ? actor : it.InosLicOrderCreateUserId.Trim(),
                            InosLicOrderRemark = it.InosLicOrderRemark?.Trim() ?? "",
                            InosOrgId = string.IsNullOrWhiteSpace(it.InosOrgId) ? orgId : it.InosOrgId.Trim(),
                            InosNetworkId = string.IsNullOrWhiteSpace(it.InosNetworkId) ? netId : it.InosNetworkId.Trim(),
                            Presenter1 = it.Presenter1?.Trim() ?? "",
                            Presenter2 = it.Presenter2?.Trim() ?? "",
                            Telesale = it.Telesale?.Trim() ?? "",
                            Consultants = it.Consultants?.Trim() ?? "",
                            Implementer = it.Implementer?.Trim() ?? "",
                            CommissionPresenter1 = it.CommissionPresenter1,
                            CommissionPresenter2 = it.CommissionPresenter2,
                            CommissionTelesale = it.CommissionTelesale,
                            CommissionConsultants = it.CommissionConsultants,
                            CommissionImplementer = it.CommissionImplementer,
                            CreateDTimeUTC = now,
                            CreateBy = actor,
                            LUDTimeUTC = now,
                            LUBy = actor,
                            CommissionStatus = "PENDING",
                            Remark = it.Remark?.Trim() ?? "",
                            LogLUDTimeUTC = now,
                            LogLUBy = actor
                        };
                        Db.RptSvInosLicOrderCommissions.Add(entity);
                        saved.Add(entity);
                    }
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_InosLicOrder_Commission
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_RptSv_InosLicOrder_Commission = saved.Select(ToFilterDto).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_InosLicOrder_Commission(), CtrlName, nameof(WA_RptSv_InosLicOrder_Commission_Save), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InosLicOrder_Commission_Update(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_InosLicOrder_Commission);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var oid = rq.RptSv_InosLicOrder_Commission?.OrderId?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(oid))
                throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_OrderIdNotFound, "Thiếu OrderId.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var updRemark = cols.Count == 0 || Wave12Helper.HasCol(cols, "RptSv_InosLicOrder_Commission.Remark");
            var remark = rq.RptSv_InosLicOrder_Commission?.Remark?.Trim() ?? "";
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            RptSvInosLicOrderCommission existing;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                existing = await Db.RptSvInosLicOrderCommissions.FirstOrDefaultAsync(x => x.OrderId == oid)
                    ?? throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_OrderIdNotFound, $"Không tìm thấy OrderId '{oid}'.");

                if (updRemark)
                {
                    if (Wave12Helper.HasCol(cols, "RptSv_InosLicOrder_Commission.Remark") && string.IsNullOrWhiteSpace(remark))
                        throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_Update_InvalidRemark, "Remark không được để trống.");
                    if (!string.IsNullOrWhiteSpace(remark))
                        existing.Remark = remark;
                }
                existing.LUDTimeUTC = now;
                existing.LUBy = actor;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_InosLicOrder_Commission
            {
                c_K_DT_Sys = BuildSysInfo(tid, oid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_RptSv_InosLicOrder_Commission = new List<MgRptSv_InosLicOrder_CommissionFilter> { ToFilterDto(existing) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_InosLicOrder_Commission(), CtrlName, nameof(WA_RptSv_InosLicOrder_Commission_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InosLicOrder_Commission_Approve(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_InosLicOrder_Commission);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<RptSvInosLicOrderCommission>();
            if (rq.Lst_RptSv_InosLicOrder_Commission != null) items.AddRange(rq.Lst_RptSv_InosLicOrder_Commission);
            else if (rq.RptSv_InosLicOrder_Commission != null) items.Add(rq.RptSv_InosLicOrder_Commission);

            if (items.Count == 0)
                throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_Approve_TblInvalid, "Thiếu danh sách OrderId cần duyệt.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var approved = new List<RptSvInosLicOrderCommission>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var oid = it.OrderId?.Trim() ?? "";
                    var existing = await Db.RptSvInosLicOrderCommissions.FirstOrDefaultAsync(x => x.OrderId == oid)
                        ?? throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_OrderIdNotFound, $"Không tìm thấy OrderId '{oid}'.");
                    if (existing.CommissionStatus != "PENDING")
                        throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_CheckDB_CheckDB_OrderIdStatusNotMatched, $"OrderId '{oid}' không ở trạng thái PENDING.");

                    existing.CommissionStatus = "APPROVE";
                    existing.ApprDTimeUTC = now;
                    existing.ApprBy = actor;
                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                    approved.Add(existing);
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_InosLicOrder_Commission
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = approved.Count, MyTotal = approved.Count },
                Lst_RptSv_InosLicOrder_Commission = approved.Select(ToFilterDto).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_InosLicOrder_Commission(), CtrlName, nameof(WA_RptSv_InosLicOrder_Commission_Approve), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_RptSv_InosLicOrderCommission_SumByRefCode(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
        => await SumByRefCodeCoreAsync(objRQ_RptSv_InosLicOrder_Commission, detailMode: false, nameof(WA_OS_RptSv_InosLicOrderCommission_SumByRefCode));

    [HttpPost]
    public async Task<IActionResult> WA_OS_RptSv_InosLicOrderCommissionDtl_SumByRefCode(MgRQ_RptSv_InosLicOrder_Commission? objRQ_RptSv_InosLicOrder_Commission)
        => await SumByRefCodeCoreAsync(objRQ_RptSv_InosLicOrder_Commission, detailMode: true, nameof(WA_OS_RptSv_InosLicOrderCommissionDtl_SumByRefCode));

    private async Task<IActionResult> SumByRefCodeCoreAsync(MgRQ_RptSv_InosLicOrder_Commission? bound, bool detailMode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var refCodes = rq.Lst_RefCode?.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                ?? new List<string>();
            if (refCodes.Count == 0 && !string.IsNullOrWhiteSpace(rq.RptSv_InosLicOrder_Commission?.RefCode))
                refCodes.Add(rq.RptSv_InosLicOrder_Commission.RefCode.Trim());

            if (refCodes.Count == 0)
                throw new MgBizException(MgErrW12.WAS_RptSv_InosLicOrder_Commission_Save, "Thiếu danh sách Lst_RefCode.");

            var q = Db.RptSvInosLicOrderCommissions.AsNoTracking().AsQueryable();
            var fromDate = rq.RptSv_InosLicOrder_Commission?.FromDate?.Trim();
            var toDate = rq.RptSv_InosLicOrder_Commission?.ToDate?.Trim();
            if (!string.IsNullOrWhiteSpace(fromDate)) q = q.Where(x => string.Compare(x.ApprDTimeUTC, fromDate) >= 0);
            if (!string.IsNullOrWhiteSpace(toDate)) q = q.Where(x => string.Compare(x.ApprDTimeUTC, toDate) <= 0);

            q = q.Where(x => refCodes.Contains(x.Presenter1)
                          || refCodes.Contains(x.Presenter2)
                          || refCodes.Contains(x.Telesale)
                          || refCodes.Contains(x.Consultants)
                          || refCodes.Contains(x.Implementer));

            var rows = await q.Take(500).ToListAsync();
            var refSet = refCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var dtlEntries = new List<(string RefCode, string RefType, double Val, RptSvInosLicOrderCommission Row)>();
            foreach (var r in rows)
            {
                if (refSet.Contains(r.Presenter1)) dtlEntries.Add((r.Presenter1, "Presenter1", r.CommissionPresenter1, r));
                if (refSet.Contains(r.Presenter2)) dtlEntries.Add((r.Presenter2, "Presenter2", r.CommissionPresenter2, r));
                if (refSet.Contains(r.Telesale)) dtlEntries.Add((r.Telesale, "Telesale", r.CommissionTelesale, r));
                if (refSet.Contains(r.Consultants)) dtlEntries.Add((r.Consultants, "Consultants", r.CommissionConsultants, r));
                if (refSet.Contains(r.Implementer)) dtlEntries.Add((r.Implementer, "Implementer", r.CommissionImplementer, r));
            }

            List<MgRptSv_InosLicOrder_CommissionFilter> result;
            if (detailMode)
            {
                result = dtlEntries.Select(e =>
                {
                    var dto = ToFilterDto(e.Row);
                    dto.RefCode = e.RefCode;
                    dto.RefType = e.RefType;
                    dto.CommissionVal = e.Val;
                    return dto;
                }).ToList();
            }
            else
            {
                result = refCodes.Select(rc => new MgRptSv_InosLicOrder_CommissionFilter
                {
                    RefCode = rc,
                    CommissionVal = dtlEntries.Where(e => string.Equals(e.RefCode, rc, StringComparison.OrdinalIgnoreCase)).Sum(e => e.Val)
                }).ToList();
            }

            return ServiceSuccess(new MgRT_RptSv_InosLicOrder_Commission
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = result.Count, MyTotal = result.Count },
                Lst_RptSv_InosLicOrder_Commission = result
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_InosLicOrder_Commission(), CtrlName, actionName, tid); }
    }

    private static void ValidateCommissions(RptSvInosLicOrderCommission it)
    {
        if (it.CommissionPresenter1 < 0)
            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter1, "CommissionPresenter1 phải >= 0.");
        if (it.CommissionPresenter2 < 0)
            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter2, "CommissionPresenter2 phải >= 0.");
        if (it.CommissionTelesale < 0)
            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_iCommissionTelesale, "CommissionTelesale phải >= 0.");
        if (it.CommissionConsultants < 0)
            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionConsultants, "CommissionConsultants phải >= 0.");
        if (it.CommissionImplementer < 0)
            throw new MgBizException(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionImplementer, "CommissionImplementer phải >= 0.");
    }

    private static MgRptSv_InosLicOrder_CommissionFilter ToFilterDto(RptSvInosLicOrderCommission x) => new()
    {
        Id = x.Id,
        OrderId = x.OrderId,
        DLCode = x.DLCode,
        MST = x.MST,
        InosLicOrderId = x.InosLicOrderId,
        InosLicOrderOrgId = x.InosLicOrderOrgId,
        InosLicOrderOrgName = x.InosLicOrderOrgName,
        InosLicOrderDiscountCode = x.InosLicOrderDiscountCode,
        InosLicOrderDiscountVal = x.InosLicOrderDiscountVal,
        InosLicOrderTotalCost = x.InosLicOrderTotalCost,
        InosLicOrderPrice = x.InosLicOrderPrice,
        InosLicOrderPaymentCode = x.InosLicOrderPaymentCode,
        InosLicOrderPaymentStatusDesc = x.InosLicOrderPaymentStatusDesc,
        InosLicOrderStatus = x.InosLicOrderStatus,
        InosLicPaymentStatuses = x.InosLicPaymentStatuses,
        InosLicOrderCreateDTime = x.InosLicOrderCreateDTime,
        InosLicOrderApproveDTime = x.InosLicOrderApproveDTime,
        InosLicOrderCreateUserId = x.InosLicOrderCreateUserId,
        InosLicOrderRemark = x.InosLicOrderRemark,
        InosOrgId = x.InosOrgId,
        InosNetworkId = x.InosNetworkId,
        Presenter1 = x.Presenter1,
        Presenter2 = x.Presenter2,
        Telesale = x.Telesale,
        Consultants = x.Consultants,
        Implementer = x.Implementer,
        CommissionPresenter1 = x.CommissionPresenter1,
        CommissionPresenter2 = x.CommissionPresenter2,
        CommissionTelesale = x.CommissionTelesale,
        CommissionConsultants = x.CommissionConsultants,
        CommissionImplementer = x.CommissionImplementer,
        CreateDTimeUTC = x.CreateDTimeUTC,
        CreateBy = x.CreateBy,
        ApprDTimeUTC = x.ApprDTimeUTC,
        ApprBy = x.ApprBy,
        LUDTimeUTC = x.LUDTimeUTC,
        LUBy = x.LUBy,
        CommissionStatus = x.CommissionStatus,
        Remark = x.Remark,
        LogLUDTimeUTC = x.LogLUDTimeUTC,
        LogLUBy = x.LogLUBy
    };
}
