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
    public DbSet<GwClientRouteScope> ClientRouteScopes => Set<GwClientRouteScope>();
    public DbSet<GwWebhookSubscription> WebhookSubscriptions => Set<GwWebhookSubscription>();
    public DbSet<GwWebhookDelivery> WebhookDeliveries => Set<GwWebhookDelivery>();
    public DbSet<AppAccessPolicy> AppAccessPolicies => Set<AppAccessPolicy>();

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

    // Wave 3: iGoss (23 bảng)
    public DbSet<IgossConvType> IgossConvTypes => Set<IgossConvType>();
    public DbSet<IgossConvStatus> IgossConvStatuses => Set<IgossConvStatus>();
    public DbSet<IgossConvPriority> IgossConvPriorities => Set<IgossConvPriority>();
    public DbSet<IgossConvChannel> IgossConvChannels => Set<IgossConvChannel>();
    public DbSet<IgossConvSource> IgossConvSources => Set<IgossConvSource>();
    public DbSet<IgossUserEntity> IgossUsers => Set<IgossUserEntity>();
    public DbSet<IgossCompany> IgossCompanies => Set<IgossCompany>();
    public DbSet<IgossCustomer> IgossCustomers => Set<IgossCustomer>();
    public DbSet<IgossProduct> IgossProducts => Set<IgossProduct>();
    public DbSet<IgossTeam> IgossTeams => Set<IgossTeam>();
    public DbSet<IgossConversation> IgossConversations => Set<IgossConversation>();
    public DbSet<IgossConvMessage> IgossConvMessages => Set<IgossConvMessage>();
    public DbSet<IgossWorkType> IgossWorkTypes => Set<IgossWorkType>();
    public DbSet<IgossWorkflowType> IgossWorkflowTypes => Set<IgossWorkflowType>();
    public DbSet<IgossWorkUnit> IgossWorkUnits => Set<IgossWorkUnit>();
    public DbSet<IgossWorkFlow> IgossWorkFlows => Set<IgossWorkFlow>();
    public DbSet<IgossWork> IgossWorks => Set<IgossWork>();
    public DbSet<IgossWorkMsg> IgossWorkMsgs => Set<IgossWorkMsg>();
    public DbSet<IgossKBCategory> IgossKBCategories => Set<IgossKBCategory>();
    public DbSet<IgossKB> IgossKBs => Set<IgossKB>();
    public DbSet<IgossMenuItem> IgossMenuItems => Set<IgossMenuItem>();
    public DbSet<IgossUserShortcut> IgossUserShortcuts => Set<IgossUserShortcut>();
    public DbSet<IgossAssistantConfig> IgossAssistantConfigs => Set<IgossAssistantConfig>();

    // Wave 3: DMS (29 bảng)
    public DbSet<MstBrand> MstBrands => Set<MstBrand>();
    public DbSet<MstProductType> MstProductTypes => Set<MstProductType>();
    public DbSet<MstOrderType> MstOrderTypes => Set<MstOrderType>();
    public DbSet<MstPromotionMainType> MstPromotionMainTypes => Set<MstPromotionMainType>();
    public DbSet<MstPromotionPrmType> MstPromotionPrmTypes => Set<MstPromotionPrmType>();
    public DbSet<PrmPromotion> PrmPromotions => Set<PrmPromotion>();
    public DbSet<PrmPromotionMain> PrmPromotionMains => Set<PrmPromotionMain>();
    public DbSet<PrmPromotionPrm> PrmPromotionPrms => Set<PrmPromotionPrm>();
    public DbSet<PrmPromotionPrmSpec> PrmPromotionPrmSpecs => Set<PrmPromotionPrmSpec>();
    public DbSet<MstPrdPrice> MstPrdPrices => Set<MstPrdPrice>();
    public DbSet<MstPrdPriceDtl> MstPrdPriceDtls => Set<MstPrdPriceDtl>();
    public DbSet<MstPrdPriceScopeBranch> MstPrdPriceScopeBranches => Set<MstPrdPriceScopeBranch>();
    public DbSet<MstPrdPriceScopeUser> MstPrdPriceScopeUsers => Set<MstPrdPriceScopeUser>();
    public DbSet<MstPrdPriceScopeCusGroup> MstPrdPriceScopeCusGroups => Set<MstPrdPriceScopeCusGroup>();
    public DbSet<MstPrdPriceScopeOrderType> MstPrdPriceScopeOrderTypes => Set<MstPrdPriceScopeOrderType>();
    public DbSet<MstIssueVoucher> MstIssueVouchers => Set<MstIssueVoucher>();
    public DbSet<MstIssueVoucherDtl> MstIssueVoucherDtls => Set<MstIssueVoucherDtl>();
    public DbSet<OrdOrderDL> OrdOrderDLs => Set<OrdOrderDL>();
    public DbSet<OrdOrderDLDtl> OrdOrderDLDtls => Set<OrdOrderDLDtl>();
    public DbSet<OrdOrderDLOrdPrm> OrdOrderDLOrdPrms => Set<OrdOrderDLOrdPrm>();
    public DbSet<OrdOrderDLPrm> OrdOrderDLPrms => Set<OrdOrderDLPrm>();
    public DbSet<OrdOrderDLInvoice> OrdOrderDLInvoices => Set<OrdOrderDLInvoice>();
    public DbSet<OrdOrderSO> OrdOrderSOs => Set<OrdOrderSO>();
    public DbSet<OrdOrderSODtl> OrdOrderSODtls => Set<OrdOrderSODtl>();
    public DbSet<OrdOrderSR> OrdOrderSRs => Set<OrdOrderSR>();
    public DbSet<OrdOrderSRDtl> OrdOrderSRDtls => Set<OrdOrderSRDtl>();
    public DbSet<PmtPaymentOrder> PmtPaymentOrders => Set<PmtPaymentOrder>();
    public DbSet<PmtPaymentOrderVoucher> PmtPaymentOrderVouchers => Set<PmtPaymentOrderVoucher>();
    public DbSet<CustomerSales> CustomerSales => Set<CustomerSales>();
    public DbSet<InosLicOrgSolution> InosLicOrgSolutions => Set<InosLicOrgSolution>();

    // Wave 3: QContract (16 bảng + SysUserAccount dùng chung DMS/QContract)
    public DbSet<SysUserAccount> SysUserAccounts => Set<SysUserAccount>();
    public DbSet<MstContractType> MstContractTypes => Set<MstContractType>();
    public DbSet<MstCurrencyEx> MstCurrencyExes => Set<MstCurrencyEx>();
    public DbSet<ContractContract> ContractContracts => Set<ContractContract>();
    public DbSet<ContractContractDtl> ContractContractDtls => Set<ContractContractDtl>();
    public DbSet<ContractContractParty> ContractContractParties => Set<ContractContractParty>();
    public DbSet<ContractChecker> ContractCheckers => Set<ContractChecker>();
    public DbSet<ContractContractFiles> ContractContractFiles => Set<ContractContractFiles>();
    public DbSet<ContractContractTBody> ContractContractTBodies => Set<ContractContractTBody>();
    public DbSet<ContractAttributeContract> ContractAttributeContracts => Set<ContractAttributeContract>();
    public DbSet<ContractAttributeContractDtl> ContractAttributeContractDtls => Set<ContractAttributeContractDtl>();
    public DbSet<ContractContractUser> ContractContractUsers => Set<ContractContractUser>();
    public DbSet<ContractUserInContract> ContractUserInContracts => Set<ContractUserInContract>();
    public DbSet<ContractContractChannel> ContractContractChannels => Set<ContractContractChannel>();
    public DbSet<ContractContractChannelOTP> ContractContractChannelOTPs => Set<ContractContractChannelOTP>();
    public DbSet<ContractContractHistAction> ContractContractHistActions => Set<ContractContractHistAction>();
    public DbSet<ContractSendHist> ContractSendHists => Set<ContractSendHist>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysAccess> SysAccesses => Set<SysAccess>();

    // Wave 4: Qinvoice, Approvals, SysUser, SysModules, RptSvSysUser (27 bảng)
    public DbSet<InvoiceInvoiceInput> InvoiceInvoiceInputs => Set<InvoiceInvoiceInput>();
    public DbSet<InvoiceInvoiceInputDtl> InvoiceInvoiceInputDtls => Set<InvoiceInvoiceInputDtl>();
    public DbSet<MstInvoiceType> MstInvoiceTypes => Set<MstInvoiceType>();
    public DbSet<InvoiceLicense> InvoiceLicenses => Set<InvoiceLicense>();
    public DbSet<MstSvSysUser> MstSvSysUsers => Set<MstSvSysUser>();
    public DbSet<MstCategoryTemplateType> MstCategoryTemplateTypes => Set<MstCategoryTemplateType>();
    public DbSet<MstTemplate> MstTemplates => Set<MstTemplate>();
    public DbSet<TplDynamicField> TplDynamicFields => Set<TplDynamicField>();
    public DbSet<TplSignFlow> TplSignFlows => Set<TplSignFlow>();
    public DbSet<TplSignFlowUser> TplSignFlowUsers => Set<TplSignFlowUser>();
    public DbSet<MstDataType> MstDataTypes => Set<MstDataType>();
    public DbSet<MstApprovalType> MstApprovalTypes => Set<MstApprovalType>();
    public DbSet<ApprvApproval> ApprvApprovals => Set<ApprvApproval>();
    public DbSet<ApprvApprovalDynamicField> ApprvApprovalDynamicFields => Set<ApprvApprovalDynamicField>();
    public DbSet<ApprvApprovalWorkFlow> ApprvApprovalWorkFlows => Set<ApprvApprovalWorkFlow>();
    public DbSet<ApprvApprovalWorkFlowUser> ApprvApprovalWorkFlowUsers => Set<ApprvApprovalWorkFlowUser>();
    public DbSet<ApprvApprovalAttachFile> ApprvApprovalAttachFiles => Set<ApprvApprovalAttachFile>();
    public DbSet<ApprvApprovalWorkFlowUserFileAttach> ApprvApprovalWorkFlowUserFileAttaches => Set<ApprvApprovalWorkFlowUserFileAttach>();
    public DbSet<SysUserInGroup> SysUserInGroups => Set<SysUserInGroup>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<SysObjectInModules> SysObjectInModules => Set<SysObjectInModules>();
    public DbSet<SysSolution> SysSolutions => Set<SysSolution>();
    public DbSet<SysModules> SysModules => Set<SysModules>();
    public DbSet<RptSvSysUser> RptSvSysUsers => Set<RptSvSysUser>();
    public DbSet<RptSvSysUserInGroup> RptSvSysUserInGroups => Set<RptSvSysUserInGroup>();
    public DbSet<RptSvSysGroup> RptSvSysGroups => Set<RptSvSysGroup>();
    public DbSet<RptSvSysAccess> RptSvSysAccesses => Set<RptSvSysAccess>();

    // Wave 5: ETemNN, GatewayCore, InBrandApp, InternalNews, InvoiceTempGroup, InvoiceTempInvoice (22 bảng)
    public DbSet<EventEvent> EventEvents => Set<EventEvent>();
    public DbSet<EventEventSpec> EventEventSpecs => Set<EventEventSpec>();
    public DbSet<MstCTE> MstCTEs => Set<MstCTE>();
    public DbSet<MstKDE> MstKDEs => Set<MstKDE>();
    public DbSet<CteKde> CteKdes => Set<CteKde>();
    public DbSet<MstFarm> MstFarms => Set<MstFarm>();
    public DbSet<MstMasterData> MstMasterDatas => Set<MstMasterData>();
    public DbSet<MstGLN> MstGLNs => Set<MstGLN>();
    public DbSet<MstOrgIDMapGLN> MstOrgIDMapGLNs => Set<MstOrgIDMapGLN>();
    public DbSet<BlEventLog> BlEventLogs => Set<BlEventLog>();
    public DbSet<InosUserProfile> InosUserProfiles => Set<InosUserProfile>();
    public DbSet<InosFirebaseAccount> InosFirebaseAccounts => Set<InosFirebaseAccount>();
    public DbSet<MstUserBlackList> MstUserBlackLists => Set<MstUserBlackList>();
    public DbSet<OrdOrderSOEndUser> OrdOrderSOEndUsers => Set<OrdOrderSOEndUser>();
    public DbSet<MstCategoryNews> MstCategoryNewss => Set<MstCategoryNews>();
    public DbSet<MstInternalNews> MstInternalNewss => Set<MstInternalNews>();
    public DbSet<MapUserInNews> MapUserInNewss => Set<MapUserInNews>();
    public DbSet<NewsAttachFile> NewsAttachFiles => Set<NewsAttachFile>();
    public DbSet<InvoiceTempGroup> InvoiceTempGroups => Set<InvoiceTempGroup>();
    public DbSet<InvoiceTempGroupField> InvoiceTempGroupFields => Set<InvoiceTempGroupField>();
    public DbSet<InvoiceTempInvoice> InvoiceTempInvoices => Set<InvoiceTempInvoice>();
    public DbSet<InvoiceTempCustomField> InvoiceTempCustomFields => Set<InvoiceTempCustomField>();

    // Wave 6: Invoicelicense, InvoiceCustomField, InvoiceDtlCustomField, MapDealerDiscount, MasterServer, MGProductCenter, LQDMS (35 bảng)
    public DbSet<InvoiceLicenseCreHist> InvoiceLicenseCreHists => Set<InvoiceLicenseCreHist>();
    public DbSet<InvoiceCustomField> InvoiceCustomFields => Set<InvoiceCustomField>();
    public DbSet<InvoiceDtlCustomField> InvoiceDtlCustomFields => Set<InvoiceDtlCustomField>();
    public DbSet<MapDealerDiscount> MapDealerDiscounts => Set<MapDealerDiscount>();
    public DbSet<MstSvInosUser> MstSvInosUsers => Set<MstSvInosUser>();
    public DbSet<MstSvInosOrg> MstSvInosOrgs => Set<MstSvInosOrg>();
    public DbSet<MstSvOrgInNetwork> MstSvOrgInNetworks => Set<MstSvOrgInNetwork>();
    public DbSet<MapNetworkSysOutSide> MapNetworkSysOutSides => Set<MapNetworkSysOutSide>();
    public DbSet<PrdBOM> PrdBOMs => Set<PrdBOM>();
    public DbSet<PrdAttribute> PrdAttributes => Set<PrdAttribute>();
    public DbSet<MstProductImage> MstProductImages => Set<MstProductImage>();
    public DbSet<MstProductFile> MstProductFiles => Set<MstProductFile>();
    public DbSet<MstArea> MstAreas => Set<MstArea>();
    public DbSet<MstProvince> MstProvinces => Set<MstProvince>();
    public DbSet<MstDistrict> MstDistricts => Set<MstDistrict>();
    public DbSet<MstWard> MstWards => Set<MstWard>();
    public DbSet<MstCustomerType> MstCustomerTypes => Set<MstCustomerType>();
    public DbSet<MstCustomerGroup> MstCustomerGroups => Set<MstCustomerGroup>();
    public DbSet<MstCustomerSource> MstCustomerSources => Set<MstCustomerSource>();
    public DbSet<MstGovIDType> MstGovIDTypes => Set<MstGovIDType>();
    public DbSet<MstPartner> MstPartners => Set<MstPartner>();
    public DbSet<MstCommissionPolicy> MstCommissionPolicies => Set<MstCommissionPolicy>();
    public DbSet<MstCommissionPolicyDtl> MstCommissionPolicyDtls => Set<MstCommissionPolicyDtl>();
    public DbSet<OrdOrderPD> OrdOrderPDs => Set<OrdOrderPD>();
    public DbSet<OrdOrderPDDtl> OrdOrderPDDtls => Set<OrdOrderPDDtl>();
    public DbSet<CmsCommissionPmt> CmsCommissionPmts => Set<CmsCommissionPmt>();
    public DbSet<CmsCommissionPmtDtl> CmsCommissionPmtDtls => Set<CmsCommissionPmtDtl>();
    public DbSet<CmsDebtPmt> CmsDebtPmts => Set<CmsDebtPmt>();
    public DbSet<CmsDebtPmtDtl> CmsDebtPmtDtls => Set<CmsDebtPmtDtl>();
    public DbSet<RptDebtSumOfPartner> RptDebtSumOfPartners => Set<RptDebtSumOfPartner>();
    public DbSet<RptDebtSumOfLQ> RptDebtSumOfLQs => Set<RptDebtSumOfLQ>();
    public DbSet<MstGovTaxID> MstGovTaxIDs => Set<MstGovTaxID>();
    public DbSet<InosMstBizField> InosMstBizFields => Set<InosMstBizField>();
    public DbSet<MstCustomerPotential> MstCustomerPotentials => Set<MstCustomerPotential>();
    public DbSet<MstCustomerPotentialDtl> MstCustomerPotentialDtls => Set<MstCustomerPotentialDtl>();

    // Wave 7: MstColumnConfig, MstCountry, Email, File, INOS, Msg (10 bảng mới; MstBrand/InosLicOrgSolution/InosUserProfile dùng chung)
    public DbSet<MstColumnConfig> MstColumnConfigs => Set<MstColumnConfig>();
    public DbSet<MstCountry> MstCountries => Set<MstCountry>();
    public DbSet<EmailBatchSendEmail> EmailBatchSendEmails => Set<EmailBatchSendEmail>();
    public DbSet<EmailBatchSendEmailDtl> EmailBatchSendEmailDtls => Set<EmailBatchSendEmailDtl>();
    public DbSet<MgUploadedFile> MgUploadedFiles => Set<MgUploadedFile>();
    public DbSet<InosNotification> InosNotifications => Set<InosNotification>();
    public DbSet<InosPermission> InosPermissions => Set<InosPermission>();
    public DbSet<MsgSession> MsgSessions => Set<MsgSession>();
    public DbSet<MsgMessage> MsgMessages => Set<MsgMessage>();
    public DbSet<MsgAttachment> MsgAttachments => Set<MsgAttachment>();

    // Wave 8: MstDepartment, MstDealer, MstNNTType, MstCustomerNNT, MstCustomerNNTType (5 bảng mới; MstProvince/MstDistrict/MstGovTaxID dùng chung từ Wave 6)
    public DbSet<MstDepartment> MstDepartments => Set<MstDepartment>();
    public DbSet<MstDealer> MstDealers => Set<MstDealer>();
    public DbSet<MstNNTType> MstNNTTypes => Set<MstNNTType>();
    public DbSet<MstCustomerNNT> MstCustomerNNTs => Set<MstCustomerNNT>();
    public DbSet<MstCustomerNNTType> MstCustomerNNTTypes => Set<MstCustomerNNTType>();

    // Wave 9: MstPaymentMethods, MstVATRate, MstInvoiceNNTType (3 bảng mới; MstNNT/MstGovIDType/MstInvoiceType/MstUserBlackList/SysGroup dùng chung)
    public DbSet<MstPaymentMethods> MstPaymentMethods => Set<MstPaymentMethods>();
    public DbSet<MstVATRate> MstVATRates => Set<MstVATRate>();
    public DbSet<MstInvoiceNNTType> MstInvoiceNNTTypes => Set<MstInvoiceNNTType>();

    // Wave 10: RptSvSysObject, SysUserLicense, SysUserLicenseModule, SysOrgLicenseModule, MstInvInType, MQMstNetwork (6 bảng mới)
    public DbSet<RptSvSysObject> RptSvSysObjects => Set<RptSvSysObject>();
    public DbSet<SysUserLicense> SysUserLicenses => Set<SysUserLicense>();
    public DbSet<SysUserLicenseModule> SysUserLicenseModules => Set<SysUserLicenseModule>();
    public DbSet<SysOrgLicenseModule> SysOrgLicenseModules => Set<SysOrgLicenseModule>();
    public DbSet<MstInvInType> MstInvInTypes => Set<MstInvInType>();
    public DbSet<MQMstNetwork> MQMstNetworks => Set<MQMstNetwork>();

    // Wave 11: InosMstBizSize, InosMstBizType (2 bảng mới; InosMstBizField, MapDealerDiscount, MstSvOrgInNetwork, RptSvSysGroup/Access/UserInGroup dùng chung)
    public DbSet<InosMstBizSize> InosMstBizSizes => Set<InosMstBizSize>();
    public DbSet<InosMstBizType> InosMstBizTypes => Set<InosMstBizType>();

    // Wave 12 FINAL: RptSvRptInvoiceSummary01, RptSvInosLicOrderCommission, OSInos*, OSInvoiceInvoiceTemp* (14 bảng mới)
    public DbSet<RptSvRptInvoiceSummary01> RptSvRptInvoiceSummary01s => Set<RptSvRptInvoiceSummary01>();
    public DbSet<RptSvInosLicOrderCommission> RptSvInosLicOrderCommissions => Set<RptSvInosLicOrderCommission>();
    public DbSet<OSInosPackage> OSInosPackages => Set<OSInosPackage>();
    public DbSet<OSInosOrg> OSInosOrgs => Set<OSInosOrg>();
    public DbSet<OSInosOrgLicense> OSInosOrgLicenses => Set<OSInosOrgLicense>();
    public DbSet<OSInosOrgSolution> OSInosOrgSolutions => Set<OSInosOrgSolution>();
    public DbSet<OSInosModule> OSInosModules => Set<OSInosModule>();
    public DbSet<OSInosUser> OSInosUsers => Set<OSInosUser>();
    public DbSet<OSInosDiscountCode> OSInosDiscountCodes => Set<OSInosDiscountCode>();
    public DbSet<OSInosLicOrder> OSInosLicOrders => Set<OSInosLicOrder>();
    public DbSet<OSInosLicOrderDetail> OSInosLicOrderDetails => Set<OSInosLicOrderDetail>();
    public DbSet<OSVerificationEmail> OSVerificationEmails => Set<OSVerificationEmail>();
    public DbSet<OSInvoiceInvoiceTemp> OSInvoiceInvoiceTemps => Set<OSInvoiceInvoiceTemp>();
    public DbSet<OSInvoiceInvoiceTempDtl> OSInvoiceInvoiceTempDtls => Set<OSInvoiceInvoiceTempDtl>();

    // Wave 13: Mobile Catalog Sync (MstModel, MstSpec, MstSpecPrice, PrdProductID, SyncLog)
    public DbSet<MstModel> MstModels => Set<MstModel>();
    public DbSet<MstSpec> MstSpecs => Set<MstSpec>();
    public DbSet<MstSpecPrice> MstSpecPrices => Set<MstSpecPrice>();
    public DbSet<PrdProductID> PrdProductIDs => Set<PrdProductID>();
    public DbSet<MobileCatalogSyncLog> MobileCatalogSyncLogs => Set<MobileCatalogSyncLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("minigate");

        // Core Gateway
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<GwRoute>(e => { e.HasIndex(x => new { x.OrgId, x.Prefix }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApiClient>(e => { e.HasIndex(x => x.ApiKey).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RequestLog>(e => { e.HasIndex(x => x.At); e.HasIndex(x => new { x.OrgId, x.At }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<GwClientRouteScope>(e => { e.HasIndex(x => new { x.OrgId, x.ClientId, x.RoutePrefix }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<GwWebhookSubscription>(e => { e.HasIndex(x => new { x.OrgId, x.PartnerName }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<GwWebhookDelivery>(e => { e.HasIndex(x => new { x.OrgId, x.Status, x.CreatedAt }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<AppAccessPolicy>(e => { e.HasIndex(x => new { x.PrincipalType, x.PrincipalKey }).IsUnique(); });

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
        b.Entity<EltsEtemQueryLog>(e => { e.HasIndex(x => new { x.OrgId, x.TrackingCode }); e.HasIndex(x => new { x.OrgId, x.ELTSObjectId }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 3: iGoss
        b.Entity<IgossConvType>(e => { e.HasIndex(x => new { x.OrgId, x.TypeId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConvStatus>(e => { e.HasIndex(x => new { x.OrgId, x.StatusId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConvPriority>(e => { e.HasIndex(x => new { x.OrgId, x.PriorityId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConvChannel>(e => { e.HasIndex(x => new { x.OrgId, x.ChannelId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConvSource>(e => { e.HasIndex(x => new { x.OrgId, x.SourceId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossUserEntity>(e => { e.HasIndex(x => new { x.OrgId, x.UserId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossCompany>(e => { e.HasIndex(x => new { x.OrgId, x.CompanyId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossCustomer>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossProduct>(e => { e.HasIndex(x => new { x.OrgId, x.ProductId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossTeam>(e => { e.HasIndex(x => new { x.OrgId, x.TeamId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConversation>(e => { e.HasIndex(x => new { x.OrgId, x.ConvId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossConvMessage>(e => { e.HasIndex(x => new { x.OrgId, x.ConvId, x.MsgId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWorkType>(e => { e.HasIndex(x => new { x.OrgId, x.WorkTypeId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWorkflowType>(e => { e.HasIndex(x => new { x.OrgId, x.WorkflowTypeId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWorkUnit>(e => { e.HasIndex(x => new { x.OrgId, x.WorkUnitId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWorkFlow>(e => { e.HasIndex(x => new { x.OrgId, x.WorkflowId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWork>(e => { e.HasIndex(x => new { x.OrgId, x.WorkId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossWorkMsg>(e => { e.HasIndex(x => new { x.OrgId, x.WorkId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossKBCategory>(e => { e.HasIndex(x => new { x.OrgId, x.CategoryId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossKB>(e => { e.HasIndex(x => new { x.OrgId, x.KBId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossMenuItem>(e => { e.HasIndex(x => new { x.OrgId, x.Code }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossUserShortcut>(e => { e.HasIndex(x => new { x.OrgId, x.ShortcutId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<IgossAssistantConfig>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 3: DMS
        b.Entity<MstBrand>(e => { e.HasIndex(x => new { x.OrgId, x.BrandCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProductType>(e => { e.HasIndex(x => new { x.OrgId, x.ProductType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstOrderType>(e => { e.HasIndex(x => new { x.OrgId, x.OrderType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPromotionMainType>(e => { e.HasIndex(x => new { x.OrgId, x.PRMMainType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPromotionPrmType>(e => { e.HasIndex(x => new { x.OrgId, x.PRMPrmType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrmPromotion>(e => { e.HasIndex(x => new { x.OrgId, x.PRMCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrmPromotionMain>(e => { e.HasIndex(x => new { x.OrgId, x.PRMCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrmPromotionPrm>(e => { e.HasIndex(x => new { x.OrgId, x.PRMCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrmPromotionPrmSpec>(e => { e.HasIndex(x => new { x.OrgId, x.PRMCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPrice>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPriceDtl>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode, x.ProductCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPriceScopeBranch>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPriceScopeUser>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPriceScopeCusGroup>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPrdPriceScopeOrderType>(e => { e.HasIndex(x => new { x.OrgId, x.PrdPriceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstIssueVoucher>(e => { e.HasIndex(x => new { x.OrgId, x.IssueCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstIssueVoucherDtl>(e => { e.HasIndex(x => new { x.OrgId, x.IssueCodeSys, x.VoucherID }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderDL>(e => { e.HasIndex(x => new { x.OrgId, x.OrderDLNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderDLDtl>(e => { e.HasIndex(x => new { x.OrgId, x.OrderDLNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderDLOrdPrm>(e => { e.HasIndex(x => new { x.OrgId, x.OrderDLNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderDLPrm>(e => { e.HasIndex(x => new { x.OrgId, x.OrderDLNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderDLInvoice>(e => { e.HasIndex(x => new { x.OrgId, x.OrderDLNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderSO>(e => { e.HasIndex(x => new { x.OrgId, x.OrderSONoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderSODtl>(e => { e.HasIndex(x => new { x.OrgId, x.OrderSONoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderSR>(e => { e.HasIndex(x => new { x.OrgId, x.OrderSRNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderSRDtl>(e => { e.HasIndex(x => new { x.OrgId, x.OrderSRNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PmtPaymentOrder>(e => { e.HasIndex(x => new { x.OrgId, x.PmtOrdNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PmtPaymentOrderVoucher>(e => { e.HasIndex(x => new { x.OrgId, x.PmtOrdNoSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CustomerSales>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosLicOrgSolution>(e => { e.HasIndex(x => new { x.OrgId, x.SolutionCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 3: QContract
        b.Entity<SysUserAccount>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstContractType>(e => { e.HasIndex(x => new { x.OrgId, x.ContractType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCurrencyEx>(e => { e.HasIndex(x => new { x.OrgId, x.CurrencyCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContract>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractDtl>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractParty>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractChecker>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractFiles>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractTBody>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractAttributeContract>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractAttributeContractDtl>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractUser>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractUserInContract>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractChannel>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractChannelOTP>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractContractHistAction>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ContractSendHist>(e => { e.HasIndex(x => new { x.OrgId, x.ContractCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysGroup>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysAccess>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 4: Qinvoice, Approvals, SysUser, SysModules, RptSvSysUser
        b.Entity<InvoiceInvoiceInput>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceInvoiceInputDtl>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInvoiceType>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceLicense>(e => { e.HasIndex(x => new { x.OrgId, x.MST }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSvSysUser>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCategoryTemplateType>(e => { e.HasIndex(x => new { x.OrgId, x.CatTplType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstTemplate>(e => { e.HasIndex(x => new { x.OrgId, x.TplCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<TplDynamicField>(e => { e.HasIndex(x => new { x.OrgId, x.TplCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<TplSignFlow>(e => { e.HasIndex(x => new { x.OrgId, x.TplCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<TplSignFlowUser>(e => { e.HasIndex(x => new { x.OrgId, x.TplCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstDataType>(e => { e.HasIndex(x => new { x.OrgId, x.DataType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstApprovalType>(e => { e.HasIndex(x => new { x.OrgId, x.ApprovalType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApproval>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApprovalDynamicField>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApprovalWorkFlow>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApprovalWorkFlowUser>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApprovalAttachFile>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ApprvApprovalWorkFlowUserFileAttach>(e => { e.HasIndex(x => new { x.OrgId, x.ApprvCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysUserInGroup>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysObject>(e => { e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysObjectInModules>(e => { e.HasIndex(x => new { x.OrgId, x.ModuleCode, x.ObjectCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysSolution>(e => { e.HasIndex(x => new { x.OrgId, x.SolutionCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysModules>(e => { e.HasIndex(x => new { x.OrgId, x.ModuleCode, x.FlagRptSv }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvSysUser>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvSysUserInGroup>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvSysGroup>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvSysAccess>(e => { e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 5: ETemNN, GatewayCore, InBrandApp, InternalNews, InvoiceTempGroup, InvoiceTempInvoice
        b.Entity<EventEvent>(e => { e.HasIndex(x => new { x.OrgId, x.EventNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<EventEventSpec>(e => { e.HasIndex(x => new { x.OrgId, x.EventNo, x.KDECode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCTE>(e => { e.HasIndex(x => new { x.OrgId, x.CTECode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstKDE>(e => { e.HasIndex(x => new { x.OrgId, x.KDECode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CteKde>(e => { e.HasIndex(x => new { x.OrgId, x.CTECode, x.KDECode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstFarm>(e => { e.HasIndex(x => new { x.OrgId, x.FarmCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstMasterData>(e => { e.HasIndex(x => new { x.OrgId, x.MDCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstGLN>(e => { e.HasIndex(x => new { x.OrgId, x.GLNCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstOrgIDMapGLN>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.GLNCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<BlEventLog>(e => { e.HasIndex(x => new { x.OrgId, x.key }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosUserProfile>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosFirebaseAccount>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode, x.SolutionCode, x.FbKey }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstUserBlackList>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderSOEndUser>(e => { e.HasIndex(x => new { x.OrgId, x.OrderSOEUNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCategoryNews>(e => { e.HasIndex(x => new { x.OrgId, x.CategoryCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInternalNews>(e => { e.HasIndex(x => new { x.OrgId, x.InternalNewsCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapUserInNews>(e => { e.HasIndex(x => new { x.OrgId, x.InternalNewsCode, x.UserID }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<NewsAttachFile>(e => { e.HasIndex(x => new { x.OrgId, x.InternalNewsCode, x.AttachFileCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceTempGroup>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceTempGroupField>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode, x.DBFieldName }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceTempInvoice>(e => { e.HasIndex(x => new { x.OrgId, x.TInvoiceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceTempCustomField>(e => { e.HasIndex(x => new { x.OrgId, x.TInvoiceCode, x.DBFieldName }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 6: Invoicelicense, InvoiceCustomField, InvoiceDtlCustomField, MapDealerDiscount, MasterServer, MGProductCenter, LQDMS
        b.Entity<InvoiceLicenseCreHist>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.PackageId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceCustomField>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCustomFieldCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InvoiceDtlCustomField>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceDtlCustomFieldCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapDealerDiscount>(e => { e.HasIndex(x => new { x.OrgId, x.DLCode, x.DiscountCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSvInosUser>(e => { e.HasIndex(x => new { x.OrgId, x.Email }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSvInosOrg>(e => { e.HasIndex(x => new { x.OrgId, x.InosOrgId }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSvOrgInNetwork>(e => { e.HasIndex(x => new { x.OrgId, x.OrgIDSln, x.NetworkID }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MapNetworkSysOutSide>(e => { e.HasIndex(x => new { x.OrgId, x.NetworkID, x.SysOSCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrdBOM>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCodeParent, x.ProductCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrdAttribute>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCode, x.AttributeCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProductImage>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCode, x.Idx }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProductFile>(e => { e.HasIndex(x => new { x.OrgId, x.ProductCode, x.Idx }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstArea>(e => { e.HasIndex(x => new { x.OrgId, x.AreaCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstProvince>(e => { e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstDistrict>(e => { e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstWard>(e => { e.HasIndex(x => new { x.OrgId, x.WardCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerType>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerGroup>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerGrpCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerSource>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerSourceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstGovIDType>(e => { e.HasIndex(x => new { x.OrgId, x.GovIDType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstPartner>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCommissionPolicy>(e => { e.HasIndex(x => new { x.OrgId, x.CmsPolicyCodeSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCommissionPolicyDtl>(e => { e.HasIndex(x => new { x.OrgId, x.CmsPolicyCodeSys, x.ProductCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderPD>(e => { e.HasIndex(x => new { x.OrgId, x.OrderPDNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OrdOrderPDDtl>(e => { e.HasIndex(x => new { x.OrgId, x.OrderPDNoSys, x.ProductCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CmsCommissionPmt>(e => { e.HasIndex(x => new { x.OrgId, x.CmsPmtNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CmsCommissionPmtDtl>(e => { e.HasIndex(x => new { x.OrgId, x.CmsPmtNoSys, x.CustomerCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CmsDebtPmt>(e => { e.HasIndex(x => new { x.OrgId, x.DebtPmtNoSys }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<CmsDebtPmtDtl>(e => { e.HasIndex(x => new { x.OrgId, x.DebtPmtNoSys, x.CustomerCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptDebtSumOfPartner>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptDebtSumOfLQ>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstGovTaxID>(e => { e.HasIndex(x => new { x.OrgId, x.GovTaxID }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosMstBizField>(e => { e.HasIndex(x => new { x.OrgId, x.BizFieldCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerPotential>(e => { e.HasIndex(x => new { x.OrgId, x.DealCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerPotentialDtl>(e => { e.HasIndex(x => new { x.OrgId, x.DealCode, x.Idx }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 7: MstColumnConfig, MstCountry, Email, File, INOS, Msg
        b.Entity<MstColumnConfig>(e => { e.HasIndex(x => new { x.OrgId, x.TableName, x.ColumnName }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCountry>(e => { e.HasIndex(x => new { x.OrgId, x.CountryCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<EmailBatchSendEmail>(e => { e.HasIndex(x => new { x.OrgId, x.BatchNo }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<EmailBatchSendEmailDtl>(e => { e.HasIndex(x => new { x.OrgId, x.BatchNo, x.RecipientType }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MgUploadedFile>(e => { e.HasIndex(x => new { x.OrgId, x.RelativePath }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosNotification>(e => { e.HasIndex(x => new { x.OrgId, x.NotificationId }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosPermission>(e => { e.HasIndex(x => new { x.OrgId, x.Code, x.Role }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MsgSession>(e => { e.HasIndex(x => new { x.OrgId, x.SessionId }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MsgMessage>(e => { e.HasIndex(x => new { x.OrgId, x.SessionId, x.Idx }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MsgAttachment>(e => { e.HasIndex(x => new { x.OrgId, x.AttachmentId }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 8: MstDepartment, MstDealer, MstNNTType, MstCustomerNNT, MstCustomerNNTType
        b.Entity<MstDepartment>(e => { e.HasIndex(x => new { x.OrgId, x.DepartmentCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstDealer>(e => { e.HasIndex(x => new { x.OrgId, x.DLCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstNNTType>(e => { e.HasIndex(x => new { x.OrgId, x.NNTType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerNNTType>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerNNTType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstCustomerNNT>(e => { e.HasIndex(x => new { x.OrgId, x.CustomerNNTCode, x.MST }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 9: MstPaymentMethods, MstVATRate, MstInvoiceNNTType
        b.Entity<MstPaymentMethods>(e => { e.HasIndex(x => new { x.OrgId, x.PaymentMethodCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstVATRate>(e => { e.HasIndex(x => new { x.OrgId, x.VATRateCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInvoiceNNTType>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceNNTTypeCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 10: RptSvSysObject, SysUserLicense, SysUserLicenseModule, SysOrgLicenseModule, MstInvInType, MQMstNetwork
        b.Entity<RptSvSysObject>(e => { e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysUserLicense>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysUserLicenseModule>(e => { e.HasIndex(x => new { x.OrgId, x.UserCode, x.ModuleCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<SysOrgLicenseModule>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.ModuleCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstInvInType>(e => { e.HasIndex(x => new { x.OrgId, x.InvInType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MQMstNetwork>(e => { e.HasIndex(x => new { x.OrgId, x.MST }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 11: InosMstBizSize, InosMstBizType
        b.Entity<InosMstBizSize>(e => { e.HasIndex(x => new { x.OrgId, x.BizSizeCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<InosMstBizType>(e => { e.HasIndex(x => new { x.OrgId, x.BizType }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 12 FINAL: 14 bảng mới với HasQueryFilter(OrgId)
        b.Entity<RptSvRptInvoiceSummary01>(e => { e.HasIndex(x => new { x.OrgId, x.Month, x.MST, x.FormNo, x.Sign }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<RptSvInosLicOrderCommission>(e => { e.HasIndex(x => new { x.OrgId, x.OrderId }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosPackage>(e => { e.HasIndex(x => new { x.OrgId, x.Name }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosOrg>(e => { e.HasIndex(x => new { x.OrgId, x.Name }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosOrgLicense>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.PackageId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosOrgSolution>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.SolutionCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosModule>(e => { e.HasIndex(x => new { x.OrgId, x.OrgID, x.ModulesCode }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosUser>(e => { e.HasIndex(x => new { x.OrgId, x.Email }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosDiscountCode>(e => { e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosLicOrder>(e => { e.HasIndex(x => new { x.OrgId, x.InosOrgId, x.Status }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInosLicOrderDetail>(e => { e.HasIndex(x => new { x.OrgId, x.OrderId, x.PackageId }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSVerificationEmail>(e => { e.HasIndex(x => new { x.OrgId, x.email }); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInvoiceInvoiceTemp>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<OSInvoiceInvoiceTempDtl>(e => { e.HasIndex(x => new { x.OrgId, x.InvoiceCode, x.Idx }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // Wave 13: Mobile Catalog (MstModel, MstSpec, MstSpecPrice, PrdProductID, MobileCatalogSyncLog)
        b.Entity<MstModel>(e => { e.HasIndex(x => new { x.OrgId, x.ModelCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSpec>(e => { e.HasIndex(x => new { x.OrgId, x.SpecCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MstSpecPrice>(e => { e.HasIndex(x => new { x.OrgId, x.SpecCode, x.UnitCode }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<PrdProductID>(e => { e.HasIndex(x => new { x.OrgId, x.ProductID }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<MobileCatalogSyncLog>(e => { e.HasIndex(x => new { x.OrgId, x.SyncedAtUtc }); e.HasQueryFilter(x => x.OrgId == _orgId); });

        // SQLite không phân biệt hoa/thường tên cột: tách cột DB cho thuộc tính OrgID (string MobileGate)
        // khỏi OrgId (Guid IOrgOwned) trong khi vẫn giữ nguyên tên property C#/JSON là "OrgID".
        foreach (var et in b.Model.GetEntityTypes())
        {
            if (et.FindProperty("OrgId") != null && et.FindProperty("OrgID") is { } mgOrgProp)
                mgOrgProp.SetColumnName("MgOrgID");
        }

        // Hai người cùng duyệt hay ghi sổ một chứng từ thì chỉ một lượt thắng: UPDATE kèm giá trị cũ, lệch thì DbUpdateConcurrencyException (API trả 409).
        foreach (var p in b.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Where(p => !p.IsPrimaryKey() && (p.Name.EndsWith("Status"))))
            p.IsConcurrencyToken = true;
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    /// <summary>Tổ chức luôn lấy từ phiên: không nhận mã tổ chức trong thân yêu cầu khi thêm, không cho đổi tổ chức khi sửa.</summary>
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _orgId;
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId) is { IsModified: true } org)
            {
                org.CurrentValue = org.OriginalValue;
                org.IsModified = false;
            }
    }
}
