using Microsoft.EntityFrameworkCore;
using MiniGate.Models;

namespace MiniGate.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    // ─── Core Gateway ───
    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<GwRoute> Routes => Set<GwRoute>();
    public DbSet<ApiClient> Clients => Set<ApiClient>();
    public DbSet<RequestLog> Logs => Set<RequestLog>();

    // ─── Master / Network / Sequence (MobileGate) ───
    public DbSet<MstSvNetwork> MstSvNetworks => Set<MstSvNetwork>();
    public DbSet<SeqCounter> SeqCounters => Set<SeqCounter>();
    public DbSet<MstInventory> MstInventories => Set<MstInventory>();
    public DbSet<MstInvOutType> MstInvOutTypes => Set<MstInvOutType>();
    public DbSet<MstProductGroup> MstProductGroups => Set<MstProductGroup>();
    public DbSet<MstProduct> MstProducts => Set<MstProduct>();
    public DbSet<MstCustomer> MstCustomers => Set<MstCustomer>();
    public DbSet<MstDevice> MstDevices => Set<MstDevice>();

    // ─── Cụm 1: InventoryController.cs ───
    public DbSet<InvFInventoryIn> InvFInventoryIns => Set<InvFInventoryIn>();
    public DbSet<InvFInventoryInDtl> InvFInventoryInDtls => Set<InvFInventoryInDtl>();
    public DbSet<InvFInventoryInInstLot> InvFInventoryInInstLots => Set<InvFInventoryInInstLot>();
    public DbSet<InvFInventoryInInstSerial> InvFInventoryInInstSerials => Set<InvFInventoryInInstSerial>();
    public DbSet<InvFInventoryInQR> InvFInventoryInQRs => Set<InvFInventoryInQR>();

    public DbSet<InvFInventoryOut> InvFInventoryOuts => Set<InvFInventoryOut>();
    public DbSet<InvFInventoryOutDtl> InvFInventoryOutDtls => Set<InvFInventoryOutDtl>();
    public DbSet<InvFInventoryOutInstLot> InvFInventoryOutInstLots => Set<InvFInventoryOutInstLot>();
    public DbSet<InvFInventoryOutInstSerial> InvFInventoryOutInstSerials => Set<InvFInventoryOutInstSerial>();
    public DbSet<InvFInventoryOutQR> InvFInventoryOutQRs => Set<InvFInventoryOutQR>();

    public DbSet<InvFInvAudit> InvFInvAudits => Set<InvFInvAudit>();
    public DbSet<InvFInvAuditDtl> InvFInvAuditDtls => Set<InvFInvAuditDtl>();
    public DbSet<InvFInvAuditInstLot> InvFInvAuditInstLots => Set<InvFInvAuditInstLot>();
    public DbSet<InvFInvAuditInstSerial> InvFInvAuditInstSerials => Set<InvFInvAuditInstSerial>();

    public DbSet<InvFMoveOrd> InvFMoveOrds => Set<InvFMoveOrd>();
    public DbSet<InvFMoveOrdDtl> InvFMoveOrdDtls => Set<InvFMoveOrdDtl>();
    public DbSet<InvFMoveOrdInstLot> InvFMoveOrdInstLots => Set<InvFMoveOrdInstLot>();
    public DbSet<InvFMoveOrdInstSerial> InvFMoveOrdInstSerials => Set<InvFMoveOrdInstSerial>();

    public DbSet<InvInventoryBalance> InvInventoryBalances => Set<InvInventoryBalance>();
    public DbSet<InvInventoryBalanceLot> InvInventoryBalanceLots => Set<InvInventoryBalanceLot>();
    public DbSet<InvInventoryBalanceSerial> InvInventoryBalanceSerials => Set<InvInventoryBalanceSerial>();

    public DbSet<SerRODoc> SerRODocs => Set<SerRODoc>();
    public DbSet<DmsOrderDoc> DmsOrderDocs => Set<DmsOrderDoc>();

    // ─── Cụm 2: InBrandController.cs ───
    public DbSet<InvGenTimes> InvGenTimesList => Set<InvGenTimes>();
    public DbSet<InvInventoryVerifiedID> InvInventoryVerifiedIDs => Set<InvInventoryVerifiedID>();
    public DbSet<InvVerifiedIDInOut> InvVerifiedIDInOuts => Set<InvVerifiedIDInOut>();
    public DbSet<MapIDInBox> MapIDInBoxes => Set<MapIDInBox>();
    public DbSet<MapBlock> MapBlocks => Set<MapBlock>();
    public DbSet<MapStampPairHist> MapStampPairHists => Set<MapStampPairHist>();
    public DbSet<MapIDRFId> MapIDRFIds => Set<MapIDRFId>();
    public DbSet<InvFBrokenStamp> InvFBrokenStamps => Set<InvFBrokenStamp>();
    public DbSet<InvFBrokenStampDtl> InvFBrokenStampDtls => Set<InvFBrokenStampDtl>();

    // ─── Cụm 3 (Wave 2): EQRController & QRBrandController ───
    public DbSet<MstNNT> MstNNTs => Set<MstNNT>();
    public DbSet<InvoiceInvoice> InvoiceInvoices => Set<InvoiceInvoice>();
    public DbSet<InvoiceInvoiceDtl> InvoiceInvoiceDtls => Set<InvoiceInvoiceDtl>();
    public DbSet<DvpPackBlockSamePrd> DvpPackBlockSamePrds => Set<DvpPackBlockSamePrd>();
    public DbSet<DvpPackBlockMixPrd> DvpPackBlockMixPrds => Set<DvpPackBlockMixPrd>();
    public DbSet<DvpPackIdInBox> DvpPackIdInBoxes => Set<DvpPackIdInBox>();
    public DbSet<InvFProductionSession> InvFProductionSessions => Set<InvFProductionSession>();
    public DbSet<InvFProductionSessionDtl> InvFProductionSessionDtls => Set<InvFProductionSessionDtl>();
    public DbSet<MapBlockBySession> MapBlockBySessions => Set<MapBlockBySession>();
    public DbSet<MapIdInBlockBySession> MapIdInBlockBySessions => Set<MapIdInBlockBySession>();
    public DbSet<InvFFrmOut> InvFFrmOuts => Set<InvFFrmOut>();
    public DbSet<InvFFrmOutDtl> InvFFrmOutDtls => Set<InvFFrmOutDtl>();
    public DbSet<ModeSupporterConfig> ModeSupporterConfigs => Set<ModeSupporterConfig>();
    public DbSet<RptSvNDStorePoint> RptSvNDStorePoints => Set<RptSvNDStorePoint>();
    public DbSet<RptSvNDStorePointDtl> RptSvNDStorePointDtls => Set<RptSvNDStorePointDtl>();
    public DbSet<RptSvNDExchangePoint> RptSvNDExchangePoints => Set<RptSvNDExchangePoint>();
    public DbSet<RptSvNDExchangePointInstProduct> RptSvNDExchangePointInstProducts => Set<RptSvNDExchangePointInstProduct>();
    public DbSet<RptSvNDExchangePointInstProgram> RptSvNDExchangePointInstPrograms => Set<RptSvNDExchangePointInstProgram>();
    public DbSet<MstRatingStandard> MstRatingStandards => Set<MstRatingStandard>();
    public DbSet<RptSvNDProductRating> RptSvNDProductRatings => Set<RptSvNDProductRating>();
    public DbSet<RptSvNDRatingTimes> RptSvNDRatingTimes => Set<RptSvNDRatingTimes>();
    public DbSet<RptSvNDRatingTimesInstStandard> RptSvNDRatingTimesInstStandards => Set<RptSvNDRatingTimesInstStandard>();
    public DbSet<RptSvNDUserRegisterTopic> RptSvNDUserRegisterTopics => Set<RptSvNDUserRegisterTopic>();
    public DbSet<MstNotifyUpdVersion> MstNotifyUpdVersions => Set<MstNotifyUpdVersion>();
    public DbSet<EltsEtemQueryLog> EltsEtemQueryLogs => Set<EltsEtemQueryLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("minigate");

        // Core Gateway
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<GwRoute>(e => { e.HasIndex(x => new { x.OrgId, x.Prefix }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApiClient>(e => { e.HasIndex(x => x.ApiKey).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RequestLog>(e => { e.HasIndex(x => x.At); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Master / Network / Sequence
        b.Entity<MstSvNetwork>(e => { e.HasIndex(x => new { x.OrgId, x.NetworkID }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SeqCounter>(e => { e.HasIndex(x => new { x.OrgId, x.SequenceType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInventory>(e => { e.HasIndex(x => new { x.OrgId, x.InvCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInvOutType>(e => { e.HasIndex(x => new { x.OrgId, x.InvOutType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProductGroup>(e => { e.HasIndex(x => new { x.OrgId, x.ProductGrpCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProduct>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomer>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstDevice>(e => { e.HasIndex(x => new { x.OrgId, x.DeviceID }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Inventory
        b.Entity<InvFInventoryIn>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvInNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryInDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvInNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryInInstLot>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvInNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryInInstSerial>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvInNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryInQR>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvInNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<InvFInventoryOut>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryOutDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryOutInstLot>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryOutInstSerial>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInventoryOutQR>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<InvFInvAudit>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvAudNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInvAuditDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvAudNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInvAuditInstLot>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvAudNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFInvAuditInstSerial>(e => { e.HasIndex(x => new { x.OrgId, x.IF_InvAudNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<InvFMoveOrd>(e => { e.HasIndex(x => new { x.OrgId, x.IF_MONo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFMoveOrdDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_MONo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFMoveOrdInstLot>(e => { e.HasIndex(x => new { x.OrgId, x.IF_MONo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFMoveOrdInstSerial>(e => { e.HasIndex(x => new { x.OrgId, x.IF_MONo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<InvInventoryBalance>(e => { e.HasIndex(x => new { x.OrgId, x.InvCode, x.ProductCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvInventoryBalanceLot>(e => { e.HasIndex(x => new { x.OrgId, x.InvCode, x.ProductCode, x.ProductLotNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvInventoryBalanceSerial>(e => { e.HasIndex(x => new { x.OrgId, x.SerialNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<SerRODoc>(e => { e.HasIndex(x => new { x.OrgId, x.RONoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<DmsOrderDoc>(e => { e.HasIndex(x => new { x.OrgId, x.OrderCategory, x.OrderNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // InBrand
        b.Entity<InvGenTimes>(e => { e.HasIndex(x => new { x.OrgId, x.GenTimesNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvInventoryVerifiedID>(e => { e.HasIndex(x => new { x.OrgId, x.IDNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvVerifiedIDInOut>(e => { e.HasIndex(x => new { x.OrgId, x.IVerifiedIDInOutNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapIDInBox>(e => { e.HasIndex(x => new { x.OrgId, x.IDNo }); e.HasIndex(x => new { x.OrgId, x.BoxNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapBlock>(e => { e.HasIndex(x => new { x.OrgId, x.BoxNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapStampPairHist>(e => { e.HasIndex(x => new { x.OrgId, x.QR_ID }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapIDRFId>(e => { e.HasIndex(x => new { x.OrgId, x.IDNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFBrokenStamp>(e => { e.HasIndex(x => new { x.OrgId, x.IF_BSNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFBrokenStampDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_BSNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 2: EQR & QRBrand
        b.Entity<MstNNT>(e => { e.HasIndex(x => new { x.OrgId, x.MST }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceInvoice>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceInvoiceDtl>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<DvpPackBlockSamePrd>(e => { e.HasIndex(x => new { x.OrgId, x.BlockNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<DvpPackBlockMixPrd>(e => { e.HasIndex(x => new { x.OrgId, x.BlockMixNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<DvpPackIdInBox>(e => { e.HasIndex(x => new { x.OrgId, x.IDNo }); e.HasIndex(x => new { x.OrgId, x.BlockNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFProductionSession>(e => { e.HasIndex(x => new { x.OrgId, x.IF_PSNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFProductionSessionDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_PSNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapBlockBySession>(e => { e.HasIndex(x => new { x.OrgId, x.BlockNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapIdInBlockBySession>(e => { e.HasIndex(x => new { x.OrgId, x.BlockNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFFrmOut>(e => { e.HasIndex(x => new { x.OrgId, x.IF_FONo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvFFrmOutDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IF_FONo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ModeSupporterConfig>(e => { e.HasIndex(x => new { x.OrgId, x.ParamCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDStorePoint>(e => { e.HasIndex(x => new { x.OrgId, x.UserID, x.ProgramNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDStorePointDtl>(e => { e.HasIndex(x => new { x.OrgId, x.ProgramNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDExchangePoint>(e => { e.HasIndex(x => new { x.OrgId, x.ExchangeNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDExchangePointInstProduct>(e => { e.HasIndex(x => new { x.OrgId, x.ExchangeNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDExchangePointInstProgram>(e => { e.HasIndex(x => new { x.OrgId, x.ExchangeNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstRatingStandard>(e => { e.HasIndex(x => new { x.OrgId, x.RateStandardNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDProductRating>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDRatingTimes>(e => { e.HasIndex(x => new { x.OrgId, x.RatingNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDRatingTimesInstStandard>(e => { e.HasIndex(x => new { x.OrgId, x.RatingNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvNDUserRegisterTopic>(e => { e.HasIndex(x => new { x.OrgId, x.UserID }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstNotifyUpdVersion>(e => { e.HasIndex(x => new { x.OrgId, x.NotifyNo }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<EltsEtemQueryLog>(e => { e.HasIndex(x => new { x.OrgId, x.TrackingCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // SQLite không phân biệt hoa/thường tên cột: tách cột DB cho thuộc tính OrgID (string MobileGate)
        // khỏi OrgId (Guid IOrgOwned) trong khi vẫn giữ nguyên tên property C#/JSON là "OrgID".
        foreach (var et in b.Model.GetEntityTypes())
        {
            if (et.FindProperty("OrgId") != null && et.FindProperty("OrgID") is { } mgOrgProp)
                mgOrgProp.SetColumnName("MgOrgID");
        }
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added && e.Entity.OrgId == Guid.Empty) e.Entity.OrgId = _orgId;
    }
}
