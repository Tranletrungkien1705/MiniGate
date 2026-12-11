namespace MiniGate.Models;

// ============================================================================
// Port 1:1 MobileGate Envelope, Constants, RQ/RT DTOs
// Nguồn canonical:
//   - MG.MobileGate.Common/Models/JsonResult.cs
//   - MG.MobileGate.Common/Models/WARQBase.cs, WARTBase.cs, c_K_DT_Sys.cs
//   - MG.MobileGate.Constants/Error.DMS.Chain.cs, Error.MG.InBrand.cs
// ============================================================================

public static class MgErr
{
    public const string CmSys_GatewayAuthenticateFailed = "ErrMG.MobileGate.CmSys_GatewayAuthenticateFailed";
    public const string CmSys_InvalidTid = "ErrMG.MobileGate.CmSys_InvalidTid";
    public const string CmSys_InvalidOutSite = "ErrMG.MobileGate.CmSys_InvalidOutSite";

    // InventoryController errors (MG.MobileGate.Constants/Error.MG.InBrand.cs)
    public const string InvF_InventoryIn_NotFound = "ErroriNOSInBrand.WAS_InvF_InventoryIn_Get";
    public const string InvF_InventoryIn_InvalidStatus = "ErroriNOSInventory.WAS_InvF_InventoryIn_Appr";
    public const string InvF_InventoryIn_InvalidInput = "ErroriNOSInventory.WAS_InvF_InventoryIn_Save";
    public const string InvF_InventoryOut_NotFound = "ErroriNOSInBrand.WAS_InvF_InventoryOut_Get";
    public const string InvF_InventoryOut_InvalidStatus = "ErroriNOSInventory.WAS_InvF_InventoryOut_Appr";
    public const string InvF_InventoryOut_InsufficientStock = "ErroriNOSInventory.WAS_InvF_InventoryOut_Save";
    public const string InvF_InventoryOut_InvalidInput = "ErroriNOSInventory.WAS_InvF_InventoryOut_Save";
    public const string InvF_InvAudit_NotFound = "ErroriNOSInventory.WA_InventoryInvF_InvAudit_Get";
    public const string InvF_InvAudit_InvalidStatus = "ErroriNOSInventory.WAS_InvF_InvAudit_Appr";
    public const string InvF_InvAudit_InvalidInput = "ErroriNOSInventory.WAS_InvF_InvAudit_Save";
    public const string InvF_MoveOrd_NotFound = "ErroriNOSInventory.WAS_InvF_MoveOrd_Get";
    public const string InvF_MoveOrd_InvalidStatus = "ErroriNOSInventory.WAS_InvF_MoveOrd_Appr";
    public const string InvF_MoveOrd_InvalidInput = "ErroriNOSInventory.WAS_InvF_MoveOrd_Save";

    // InBrandController errors (MG.MobileGate.Constants/Error.MG.InBrand.cs & Error.MG.TVANMasterServer.cs)
    public const string InBrand_IDNoNotFound = "ErroriNOSInBrand.WAS_RptSv_Inv_InventoryVerifiedID_Get";
    public const string InBrand_InvalidPIN = "ErridInBrand.WAS_RptSv_WarrantyDateStartFromPIN_Activate";
    public const string InBrand_WarrantyAlreadyActivated = "ErridInBrand.WAS_RptSv_WarrantyDateStartFromPIN_Activate";
    public const string InBrand_DuplicateIDInBox = "WAS_Map_IDInBox_Add";
    public const string InBrand_BoxNotFound = "ErroriNOSInBrand.WAS_Map_IDInBox_GetAllByIDNo";
    public const string InBrand_InvalidInput = "ErroriNOSInBrand.WAS_Inv_InventoryVerifiedID_OutInv";
    public const string InBrand_AlreadySoldOrOut = "ErroriNOSInBrand.WAS_Inv_InventoryVerifiedID_OutInv";
    public const string InBrand_InOutNotFound = "ErridInBrand.WAS_Inv_VerifiedIDInOut_Cancel";
    public const string InBrand_InOutAlreadyCancelled = "ErridInBrand.WAS_Inv_VerifiedIDInOut_Cancel";
    public const string InBrand_BlockNotFound = "ErridInBrand.WAS_Map_Block_GetAllByIDNo";
    public const string InBrand_DeviceNotFound = "ErridInBrand.WAS_Mst_Device_GetByDeviceID";
    public const string InBrand_NetworkNotFound = "ErridNTVAN.MstSv_Mst_Network_CheckDB_NetworkNotFound";

    // Wave 2: EQRController & QRBrandController errors (MG.MobileGate.Constants/Error.MG.InBrand.cs)
    public const string GenTimes_NotFound = "ErroriNOSInBrand.WAS_Inv_GenTimes_Get";
    public const string InvID_AddMultiFailed = "ErroriNOSInventory.WAS_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn";
    public const string Box_NotFound = "ErroriNOSInventory.WAS_Inv_InventoryVerifiedID_UpdCanFromBox";
    public const string InvID_ListEmpty = "ErroriNOSInventory.WAS_Inv_InventoryVerifiedID_UpdBox";
    public const string InvID_NotIN = "ErridInBrand.WAS_Inv_InventoryVerifiedID_OutByBox";
    public const string InvID_NotFound = "ErroriNOSInventory.WAS_Inv_InventoryVerifiedID_UpdPrdDTime";
    public const string Pack_Block_SamePrd_NotFound = "ErridInBrand.WAS_Pack_Block_SamePrd_Get";
    public const string Pack_Block_MixPrd_NotFound = "ErridInBrand.WAS_Pack_Block_MixPrd_Get";
    public const string FrmOut_NotFound = "ErridInBrand.WAS_InvF_FrmOut_Get";
    public const string FrmOut_InvalidStatus = "ErridInBrand.WAS_InvF_FrmOut_UpdateStatus";
    public const string ModeSupporter_InvalidPassword = "WAS_ModeSupporter_CheckInfo";
    public const string StorePoint_NotFound = "ErridInBrand.WAS_RptSvND_StorePoint_Get";
    public const string ExchangePoint_NotFound = "ErridInBrand.WAS_RptSvND_ExchangePoint_Get";
    public const string ProductRating_NotFound = "ErridInBrand.WAS_RptSvND_ProductRating_Get";
    public const string RatingTimes_NotFound = "ErridInBrand.WAS_RptSvND_RatingTimes_Update";
    public const string ProductionSession_Invalid = "ErroriNOSDMS.WAS_Inbrand_InvF_ProductionSession_Add";
    public const string BlockBySession_Invalid = "ErroriNOSDMS.WAS_Map_BlockBySession_Add";

    // Wave 3: DMSController errors (MG.MobileGate.Constants/Error.MG.InBrand.cs)
    public const string DMS_Prm_Promotion_Get = "ErroriNOSDMS.DMS_WA_Prm_Promotion_Get";
    public const string DMS_Ord_Order_CalcPrm = "ErroriNOSDMS.DMS_WA_Ord_Order_CalcPrm";
    public const string DMS_Ord_OrderDL_Save = "ErroriNOSDMS.WAS_Ord_OrderDL_Save";
    public const string DMS_Ord_OrderDL_Get = "ErroriNOSDMS.WAS_Ord_OrderDL_Get";
    public const string DMS_Ord_OrderDL_Approve = "ErroriNOSDMS.WAS_Ord_OrderDL_Approve";
    public const string DMS_Ord_OrderSO_Save = "ErroriNOSDMS.WAS_Ord_OrderSO_Save";
    public const string DMS_Ord_OrderSO_Get = "ErroriNOSDMS.WAS_DMSOrd_OrderSO_Get";
    public const string DMS_Ord_OrderSO_Approve = "ErroriNOSDMS.WAS_Ord_OrderSO_Approve";
    public const string DMS_Ord_OrderSR_Save = "ErroriNOSDMS.WAS_Ord_OrderSR_Save";
    public const string DMS_Ord_OrderSR_Get = "ErroriNOSDMS.WAS_DMSOrd_OrderSR_Get";
    public const string DMS_Ord_OrderSR_Approve = "ErroriNOSDMS.WAS_Ord_OrderSR_Approve";
    public const string DMS_Mst_PrdPrice_Get = "ErroriNOSDMS.DMS_WA_Mst_PrdPrice_Get";
    public const string DMS_Mst_IssueVoucher_Get = "ErroriNOSDMS.WAS_Mst_IssueVoucher_Get";
    public const string DMS_Pmt_PaymentOrder_Get = "ErroriNOSDMS.DMS_WA_Pmt_PaymentOrder_Get";
    public const string DMS_Pmt_PaymentOrder_Save = "ErroriNOSDMS.DMS_WA_Pmt_PaymentOrder_Save";
    public const string DMS_Pmt_PaymentOrder_Process = "ErroriNOSDMS.DMS_WA_Pmt_PaymentOrder_Process";

    // Wave 3: QContractController errors (MG.MobileGate.Constants/Error.MG.InBrand.cs)
    public const string QContract_Contract_Get = "ErrorVinaCoreContract.WAS_Contract_Contract_Get";
    public const string QContract_Contract_Save = "ErrorVinaCoreContract.WAS_Contract_Contract_Save";
    public const string QContract_Checker_Accept = "ErrorVinaCoreContract.WAS_Contract_Checker_Accept";
    public const string QContract_Party_UpdAfterApproved = "ErrorVinaCoreContract.WAS_Contract_ContractParty_UpdAfterApproved";
    public const string QContract_Party_Cancel = "ErrorVinaCoreContract.WAS_Contract_ContractParty_Cancel";
    public const string QContract_Sys_Access_Save = "ErrorVinaCoreContract.QContract_WAS_Sys_Access_Save";
    public const string QContract_UserInContract_Save = "ErrorVinaCoreContract.WAS_Contract_UserInContract_Save";
    public const string QContract_User_Login = "ErrorVinaCoreContract.QContract_WA_MstSv_Sys_User_Login";
    public const string QContract_ESign = "ErroriNOSInventory.WAS_Contract_ESign";
    public const string QContract_SendMail = "ErroriNOSInventory.WAS_Contract_SendMail";
    public const string QContract_SendParty = "ErroriNOSInventory.WAS_Contract_SendParty";

    // Wave 3: iGossController errors (MG.MobileGate.Constants/Error.MG.iGoss.cs)
    public const string IGoss_CustomerGet = "ErrorAppr.WAS_iGoss_CustomerGet";
    public const string IGoss_CompanyGet = "ErrorIGoss.WAS_iGoss_CompanyGet";
    public const string IGoss_AssistantMenuIconGet = "ErrorIGoss.WAS_iGoss_AssistantMenuIconGet";
    public const string IGoss_AssistantMenuIconSave = "ErrorIGoss.WAS_iGoss_AssistantMenuIconSave";
    public const string IGoss_MenuItemDelete = "ErrorIGoss.WAS_iGoss_MenuItemDelete";
    public const string IGoss_MenuItemGet = "ErrorIGoss.WAS_iGoss_MenuItemGet";
    public const string IGoss_MenuItemSave = "ErrorIGoss.WAS_iGoss_MenuItemSave";
    public const string IGoss_ShortcutAdd = "ErrorIGoss.WAS_iGoss_ShortcutAdd";
    public const string IGoss_ShortcutDelete = "ErrorIGoss.WAS_iGoss_ShortcutDelete";
    public const string IGoss_ShortcutGet = "ErrorIGoss.WAS_iGoss_ShortcutGet";
    public const string IGoss_ShortcutGetAll = "ErrorIGoss.WAS_iGoss_ShortcutGetAll";
    public const string IGoss_Common = "ErrMG.MobileGate.WAS_Inos_GetUser";

    // Wave 4: QinvoiceController errors (Error.MG.TVAN.cs & Error.DMS.Chain.cs)
    public const string Qinvoice_Invoice_Get = "ErridNTVAN.WAS_Mobigate_Invoice_Invoice_Get";
    public const string Qinvoice_Invoice_NotFound = "ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound";
    public const string Qinvoice_Invoice_Save = "ErridNTVAN.WAS_MobileGate_Invoice_Invoice_Save";
    public const string Qinvoice_Invoice_AllocatedInv = "ErridNTVAN.WAS_MobileGate_Invoice_Invoice_AllocatedInv";
    public const string Qinvoice_Invoice_AllocatedInv_NotAllow = "ErridNTVAN.Invoice_Invoice_AllocatedInv_NotAllowAllocatedInv";
    public const string Qinvoice_Invoice_Cancel = "ErridNTVAN.WAS_MobileGate_Invoice_Invoice_Cancel";
    public const string Qinvoice_Invoice_Issued = "ErridNTVAN.WAS_MobileGate_Invoice_Invoice_Issued";
    public const string Qinvoice_Mst_NNT_Get = "ErridNTVAN.WAS_Mst_NNT_Get";
    public const string Qinvoice_Mst_InvoiceType_Get = "ErridNTVAN.WAS_Mst_InvoiceType_Get";
    public const string Qinvoice_Rpt_Dashboard = "ErridNTVAN.WAS_Rpt_InvoiceForDashboard";
    public const string Qinvoice_Sys_User_GetCurrent = "ErridNTVAN.Qinvoice_WAS_Sys_User_GetForCurrentUser";
    public const string Qinvoice_InvoiceInput_Get = "ErridNTVAN.WAS_Mobigate_Invoice_InvoiceInput_Get";
    public const string Qinvoice_MstSv_Sys_User_Login = "ErridNTVAN.Qinvoice_WA_MstSv_Sys_User_Login";

    // Wave 4: ApprovalsController errors (Error.Approvals.cs)
    public const string Apprv_Approval_Get = "ErrorAppr.WAS_MobiGate_Apprv_Approval_Get";
    public const string Apprv_Approval_Save = "ErrorAppr.WAS_MobiGate_Apprv_Approval_Save";
    public const string Apprv_WorkFlowUser_Approve = "ErrorAppr.WAS_MobiGate_Apprv_ApprovalWorkFlowUserWorkFlowUser_Approve";
    public const string Apprv_Mst_Template_Get = "ErrorAppr.WAS_MobiGate_Mst_Template_Get";
    public const string Apprv_Seq_Common_GetMulti = "ErrorAppr.Approvals_Seq_Common_GetMulti";
    public const string Apprv_Mst_DataType_Get = "ErrorAppr.WAS_MobiGate_Mst_DataType_Get";
    public const string Apprv_Mst_ApprovalType_Get = "ErrorAppr.WAS_MobiGate_Mst_ApprovalType_Get";
    public const string Apprv_Sys_User_Get = "ErrorAppr.WAS_MobiGate_Sys_User_Get";

    // Wave 4: SysUserController errors (Error.DMS.Chain.cs & Error.DMS.Chain.Bank.cs & Error.MG.TVAN.cs)
    public const string Sys_User_Login = "ErridNTVAN.WAS_Sys_User_Login";
    public const string Sys_User_Login_InvalidPassword = "ErridNTVANBank.Sys_User_Login_InvalidPassword";
    public const string Sys_User_UserCodeNotFound = "ErridNTVANBank.Sys_User_CheckDB_UserCodeNotFound";
    public const string Sys_User_UserCodeExist = "ErridNTVANBank.Sys_User_CheckDB_UserCodeExist";
    public const string Sys_User_FlagActiveNotMatched = "ErridNTVANBank.Sys_User_CheckDB_FlagActiveNotMatched";
    public const string Sys_User_RefreshToken = "ErridNTVAN.WAS_Sys_User_RefreshToken";
    public const string Sys_User_Get = "ErridNTVAN.WAS_Sys_User_Get";
    public const string Sys_User_GetForCurrentUser = "ErridNTVAN.WAS_Sys_User_GetForCurrentUser";
    public const string Sys_User_ChangePassword = "ErridNTVAN.WAS_Sys_User_ChangePassword";
    public const string Sys_User_ChangePassword_InvalidOld = "ErridNTVANBank.Sys_User_ChangePassword_InvalidPasswordOld";
    public const string Sys_User_Create = "ErridNTVAN.WAS_Sys_User_Create";
    public const string Sys_User_Create_InvalidUserCode = "ErridNTVANBank.Sys_User_Create_InvalidUserCode";
    public const string Sys_User_Activate = "ErridNTVAN.WAS_Sys_User_Activate";
    public const string Sys_User_Update = "ErridNTVAN.WAS_Sys_User_Update";
    public const string Sys_User_Delete = "ErridNTVAN.WAS_Sys_User_Delete";

    // Wave 4: SysModulesController errors (Error.DMS.Chain.cs)
    public const string Sys_Modules_Get = "ErridNTVAN.WAS_Sys_Modules_Get";
    public const string Sys_Modules_Create = "ErridNTVAN.WAS_Sys_Modules_Create";
    public const string Sys_Modules_Update = "ErridNTVAN.WAS_Sys_Modules_Update";
    public const string Sys_Modules_Delete = "ErridNTVAN.WAS_Sys_Modules_Delete";
    public const string RptSv_Sys_Modules_Create = "ErridNTVAN.WAS_RptSv_Sys_Modules_Create";
    public const string RptSv_Sys_Modules_Update = "ErridNTVAN.WAS_RptSv_Sys_Modules_Update";
    public const string RptSv_Sys_Modules_Delete = "ErridNTVAN.WAS_RptSv_Sys_Modules_Delete";

    // Wave 4: RptSvSysUserController errors (Error.MG.TVANReportServer.cs)
    public const string RptSv_Sys_User_Login = "ErridNTVAN.WAS_RptSv_Sys_User_Login";
    public const string RptSv_Sys_User_Login_InvalidPassword = "ErridNTVAN.RptSv_Sys_User_Login_InvalidPassword";
    public const string RptSv_Sys_User_Get = "ErridNTVAN.WAS_RptSv_Sys_User_Get";
    public const string RptSv_Sys_User_GetForCurrentUser = "ErridNTVAN.WAS_RptSv_Sys_User_GetForCurrentUser";
    public const string RptSv_Sys_User_ChangePassword = "ErridNTVAN.WAS_RptSv_Sys_User_ChangePassword";
    public const string RptSv_Sys_User_Create = "ErridNTVAN.WAS_RptSv_Sys_User_Create";
    public const string RptSv_Sys_User_Create_InvalidUserCode = "ErridNTVAN.RptSv_Sys_User_Create_InvalidUserCode";
    public const string RptSv_Sys_User_Update = "ErridNTVAN.WAS_RptSv_Sys_User_Update";
    public const string RptSv_Sys_User_Delete = "ErridNTVAN.WAS_RptSv_Sys_User_Delete";
    public const string Rpt_RptSvSysUserSummary_01 = "ErridNTVAN.Rpt_RptSvSysUserSummary_01";

    // Wave 4: SeqController errors (Error.MG.TVAN.cs & Error.DMS.Chain.cs & Error.DMS.Chain.Bank.cs)
    public const string Seq_Common_Get_TranNo = "ErrMG.MobileGate.WAS_Seq_Common_Get_TranNo";
    public const string Seq_TCTTranNo_Get = "ErrMG.MobileGate.WAS_Seq_TCTTranNo_Get";
    public const string Seq_Common_Get = "ErrMG.MobileGate.WAS_Seq_Common_Get";
    public const string Seq_Common_MyGet_InvalidSequenceType = "ErrMG.MobileGate.Seq_Common_MyGet_InvalidSequenceType";
    public const string Seq_InvoiceCode_Get = "ErrMG.MobileGate.WAS_Seq_InvoiceCode_Get";
    public const string Seq_FormNo_Get = "ErrMG.MobileGate.WAS_Seq_FormNo_Get";

    // Wave 5: ETemNNController errors (Error.MG.ETemNN.cs & Error.MG.ElasticSearch.cs)
    public const string ETemNN_ELTS_Event_Event_Search = "ErridNTVAN.WAS_ELTS_Event_Event_Search";
    public const string ETemNN_ELTS_Event_EventSpec_SearchByELTSEventId = "ErridNTVAN.WAS_ELTS_Event_EventSpec_SearchByELTSEventId";
    public const string ETemNN_ELTS_Event_EventSpec_GetByKDEValue = "ErridNTVAN.WAS_ELTS_Event_EventSpec_GetByKDEValue";
    public const string ETemNN_ELTS_Event_EventSpec_GetByEvenList = "ErridNTVAN.WAS_ELTS_Event_EventSpec_GetByEvenList";
    public const string ETemNN_ELTS_Mst_NNT_GetByOrgID = "ErridNTVAN.WAS_ELTS_Mst_NNT_GetByOrgID";
    public const string ETemNN_Event_Event_Get = "ErridNTVAN.WAS_Event_Event_Get";
    public const string ETemNN_Event_Event_Save = "ErridNTVAN.WAS_Event_Event_Save";
    public const string ETemNN_Mst_CTE_Get = "ErridNTVAN.Mst_CTE_Get";
    public const string ETemNN_Mst_KDE_Get = "ErridNTVAN.WAS_Mst_KDE_Get";
    public const string ETemNN_CTE_KDE_Get = "ErridNTVAN.WAS_CTE_KDE_Get";
    public const string ETemNN_Mst_DataType_Get = "ErridNTVAN.WAS_Mst_DataType_Get";
    public const string ETemNN_Mst_Farm_Get = "ErridNTVAN.WAS_Mst_Farm_Get";
    public const string ETemNN_Mst_MasterData_Get = "ErridNTVAN.WAS_Mst_MasterData_Get";
    public const string ETemNN_Mst_Product_Get = "ErridNTVAN.WAS_eTemNNMst_Product_Get";
    public const string ETemNN_Mst_Customer_Get = "ErridNTVAN.WAS_eTemNNMst_Customer_Get";
    public const string ETemNN_Mst_GLN_Get = "ErridNTVAN.WAS_Mst_GLN_Get";
    public const string ETemNN_Mst_OrgIDMapGLN_Get = "ErridNTVAN.WAS_Mst_OrgIDMapGLN_Get";

    // Wave 5: GatewayCoreController errors (Error.MG.GatewayCore.cs & Error.MG.TVAN.cs)
    public const string GatewayCore_Inos_GetCurrentUser = "ErrMG.MobileGate.WAS_Inos_GetCurrentUser";
    public const string GatewayCore_Inos_RequestToken = "ErrMG.MobileGate.WAS_Inos_RequestToken";
    public const string GatewayCore_Inos_InitToken = "ErrMG.MobileGate.WAS_Inos_InitToken";
    public const string GatewayCore_Inos_GetUser = "ErrMG.MobileGate.WAS_Inos_GetUser";
    public const string GatewayCore_Inos_CheckUserExist_Invalid = "ErrMG.MobileGate.Inos_CheckUserExist_UserCodeInvalid";
    public const string GatewayCore_Inos_CheckUserExist_Deleted = "ErrMG.MobileGate.Inos_CheckUserExist_UserCodeDeleted";
    public const string GatewayCore_Inos_RegisterMobile = "ErrMG.MobileGate.WAS_Inos_RegisterMobile";
    public const string GatewayCore_Inos_ActivateMobile = "ErrMG.MobileGate.WAS_Inos_ActivateMobile";
    public const string GatewayCore_Inos_ActivateMobile_EmailActivated = "ErrMG.MobileGate.Inos_ActivateMobile_EmailActivated";
    public const string GatewayCore_Inos_SendForgotPasswordEmail = "ErrMG.MobileGate.WAS_Inos_SendForgotPasswordEmail";
    public const string GatewayCore_Inos_SendForgotPasswordEmail_NotExist = "ErrMG.MobileGate.Inos_SendForgotPasswordEmail_EmailNotExist";
    public const string GatewayCore_Inos_SendForgotPassword_NotExist = "ErrMG.MobileGate.Inos_SendForgotPassword_UserCodeNotExist";
    public const string GatewayCore_Inos_ResetPassword = "ErrMG.MobileGate.WAS_Inos_ResetPassword";
    public const string GatewayCore_Inos_ResetPassword_InvalidCode = "ErrMG.MobileGate.Inos_ActivateMobile_EmailOrCodeInvalid";
    public const string GatewayCore_Inos_GetUserOrg = "ErrMG.MobileGate.WAS_Inos_GetUserOrg";
    public const string GatewayCore_Inos_EditProfile = "ErrMG.MobileGate.WAS_Inos_EditProfile";
    public const string GatewayCore_Inos_RegisterFirebaseAccount = "WAS_Inos_RegisterFirebaseAccount";
    public const string GatewayCore_Inos_RemoveFirebaseAccount = "WAS_Inos_RemoveFirebaseAccount";
    public const string GatewayCore_Mst_UserBlackList_Save = "ErridNTVAN.WAS_Mst_UserBlackList_Save";

    // Wave 5: InBrandAppController errors (Error.MG.InBrand.cs)
    public const string InBrandApp_Seq_Common_Get = "ErroriNOSDMS.InBrandapp_Seq_Common_Get";
    public const string InBrandApp_Ord_OrderSOEndUser_Save = "ErroriNOSDMS.WAS_Ord_OrderSOEndUser_Save";
    public const string InBrandApp_Ord_OrderSOEndUser_Get = "ErroriNOSDMS.Ord_OrderSOEndUser_Get";
    public const string InBrandApp_Ord_Order_CalcPrm = "ErroriNOSDMS.InBrandApp_WA_Ord_Order_CalcPrm";
    public const string InBrandApp_Mst_Customer_Create = "ErroriNOSDMS.InBrandApp_WA_Mst_Customer_Create";
    public const string InBrandApp_Mst_Customer_Update = "ErroriNOSDMS.InBrandApp_WA_Mst_Customer_Update";
    public const string InBrandApp_UpdPhoneNoUserFromPIN = "ErroriNOSInventory.WA_RptSv_InvID_UpdPhoneNoUserFromPIN";
    public const string InBrandApp_UpdGPSLocationFromPIN = "ErroriNOSInventory.WA_RptSv_UpdGPSLocationFromPIN";

    // Wave 5: InternalNewsController errors (Error.MG.InternalNews.cs)
    public const string InternalNews_CategoryNews_Get = "ErridNTVAN.WAS_MobiGate_Mst_CategoryNews_Get";
    public const string InternalNews_InternalNews_Get = "ErridNTVAN.WAS_MobiGate_Mst_InternalNews_Get";

    // Wave 5: InvoiceInvoice / InvoiceInvoiceInput / InvoiceTempGroup / InvoiceTempInvoice errors (Error.MG.TVAN.cs)
    public const string Invoice_Invoice_Get = "ErridNTVAN.Invoice_Invoice_Get";
    public const string Invoice_Invoice_GetNoSession = "ErridNTVAN.WAS_Invoice_Invoice_GetNoSession";
    public const string Invoice_Invoice_Save_Root = "ErridNTVAN.WAS_Invoice_Invoice_Save_Root";
    public const string Invoice_Invoice_Save_Adj = "ErridNTVAN.WAS_Invoice_Invoice_Save_Adj";
    public const string Invoice_Invoice_Save_Replace = "ErridNTVAN.WAS_Invoice_Invoice_Save_Replace";
    public const string Invoice_Invoice_Calc = "ErridNTVAN.WAS_Invoice_Invoice_Calc";
    public const string Invoice_Invoice_Cancel = "ErridNTVAN.WAS_Invoice_Invoice_Cancel";
    public const string Invoice_Invoice_Approved = "ErridNTVAN.WAS_Invoice_Invoice_Approved";
    public const string Invoice_Invoice_Issued = "ErridNTVAN.WAS_Invoice_Invoice_Issued";
    public const string Invoice_Invoice_Deleted = "ErridNTVAN.WAS_Invoice_Invoice_Deleted";
    public const string Invoice_Invoice_AllocatedInv = "ErridNTVAN.WAS_Invoice_Invoice_AllocatedInv";
    public const string Invoice_Invoice_AllocatedAndApprovedAndIssued = "ErridNTVAN.WAS_Invoice_Invoice_AllocatedAndApprovedAndIssued";
    public const string Invoice_Invoice_Change = "ErridNTVAN.WAS_Invoice_Invoice_Change";
    public const string Invoice_Invoice_ApprovedAndIssued = "ErridNTVAN.WAS_Invoice_Invoice_ApprovedAndIssued";
    public const string Invoice_Invoice_UpdMailSentDTimeUTC = "ErridNTVAN.WAS_Invoice_Invoice_UpdMailSentDTimeUTC";
    public const string Invoice_Invoice_StatusNotMatched = "ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched";
    public const string Invoice_OSDMS_Calc = "ErridNTVAN.WAS_OSDMS_Invoice_Invoice_Calc";
    public const string Invoice_OSDMS_SaveAll = "ErridNTVAN.WAS_OSDMS_Invoice_Invoice_SaveAndAllocatedAndApprovedAndIssued";
    public const string Invoice_OSDMS_SaveReplaceAll = "ErridNTVAN.WAS_OSDMS_Invoice_Invoice_SaveReplaceAndAllocatedAndApprovedAndIssued";
    public const string Invoice_OSDMS_SaveAdjAll = "ErridNTVAN.WAS_OSDMS_Invoice_Invoice_SaveAdjAndAllocatedAndApprovedAndIssued";
    public const string Invoice_Invoice_SaveAndAllocatedInv = "ErridNTVAN.WAS_Invoice_Invoice_SaveAndAllocatedInv";
    public const string Invoice_InvoiceInput_Get = "ErridNTVAN.WAS_Invoice_InvoiceInput_Get";
    public const string Invoice_InvoiceInput_Save = "ErridNTVAN.WAS_Invoice_InvoiceInput_Save";
    public const string Invoice_InvoiceInput_Delete = "ErridNTVAN.WAS_Invoice_InvoiceInput_Delete";
    public const string Invoice_InvoiceInput_NotFound = "ErridNTVAN.Invoice_InvoiceInput_CheckDB_InvoiceNotFound";
    public const string Invoice_TempGroup_Get = "ErridNTVAN.WAS_Invoice_TempGroup_Get";
    public const string Invoice_TempGroup_Create = "ErridNTVAN.WAS_Invoice_TempGroup_Create";
    public const string Invoice_TempGroup_Update = "ErridNTVAN.WAS_Invoice_TempGroup_Update";
    public const string Invoice_TempGroup_Delete = "ErridNTVAN.WAS_Invoice_TempGroup_Delete";
    public const string Invoice_TempGroup_NotFound = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound";
    public const string Invoice_TempGroup_Exist = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist";
    public const string RptSv_Invoice_TempGroup_Get = "ErridNTVAN.WAS_RptSv_Invoice_TempGroup_Get";
    public const string RptSv_Invoice_TempGroup_Create = "ErridNTVAN.WAS_RptSv_Invoice_TempGroup_Create";
    public const string RptSv_Invoice_TempGroup_Update = "ErridNTVAN.WAS_RptSv_Invoice_TempGroup_Update";
    public const string RptSv_Invoice_TempGroup_Delete = "ErridNTVAN.WAS_RptSv_Invoice_TempGroup_Delete";
    public const string Invoice_TempInvoice_Get = "ErridNTVAN.Invoice_TempInvoice_Get";
    public const string Invoice_TempInvoice_Save = "ErridNTVAN.Invoice_TempInvoice_Save";
    public const string Invoice_TempInvoice_UpdQtyInvoiceNo = "ErridNTVAN.WAS_Invoice_TempInvoice_UpdQtyInvoiceNo";
    public const string Invoice_TempInvoice_Issued = "ErridNTVAN.WAS_Invoice_TempInvoice_Issued";
    public const string Invoice_TempInvoice_InActive = "ErridNTVAN.WAS_Invoice_TempInvoice_InActive";
    public const string Invoice_TempInvoice_NotFound = "ErridNTVAN.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound";
    public const string Invoice_TempInvoice_StatusNotMatched = "ErridNTVAN.Invoice_TempInvoice_CheckDB_StatusNotMatched";
    public const string Invoice_TempInvoice_Issued_InvalidRange = "ErridNTVAN.Invoice_TempInvoice_IssuedX_InvalidEndInvoiceNoAndStatrInvoiceNo";

    // Wave 6: InvoicelicenseController errors (Error.MG.TVAN.cs)
    public const string Invoice_license_Get = "ErridNTVAN.WAS_Invoice_license_Get";
    public const string Invoice_license_IncreaseQty = "ErridNTVAN.WAS_Invoice_license_IncreaseQty";
    public const string Invoice_license_InvalidQty = "ErridNTVAN.Invoice_license_IncreaseQtyX_InvalidQty";
    public const string Invoice_licenseCreHist_Get = "ErridNTVAN.WAS_Invoice_licenseCreHist_Get";
    public const string Invoice_licenseCreHist_GetAndSave = "ErridNTVAN.WAS_Invoice_licenseCreHist_GetAndSave";

    // Wave 6: InvoiceCustomFieldController errors (Error.MG.TVAN.cs)
    public const string Invoice_CustomField_Get = "ErridNTVAN.WAS_Invoice_CustomField_Get";
    public const string Invoice_CustomField_Create = "ErridNTVAN.WAS_Invoice_CustomField_Create";
    public const string Invoice_CustomField_Update = "ErridNTVAN.WAS_Invoice_CustomField_Update";
    public const string Invoice_CustomField_Delete = "ErridNTVAN.WAS_Invoice_CustomField_Delete";
    public const string Invoice_CustomField_NotFound = "ErridNTVAN.Invoice_CustomField_CheckDB_CustomFieldNotFound";
    public const string Invoice_CustomField_Exist = "ErridNTVAN.Invoice_CustomField_CheckDB_CustomFieldExist";
    public const string Invoice_CustomField_InvalidCode = "ErridNTVAN.Invoice_CustomField_Create_InvalidInvoiceCustomFieldCode";

    // Wave 6: InvoiceDtlCustomFieldController errors (Error.MG.TVAN.cs)
    public const string Invoice_DtlCustomField_Get = "ErridNTVAN.WAS_Invoice_DtlCustomField_Get";
    public const string Invoice_DtlCustomField_Create = "ErridNTVAN.WAS_Invoice_DtlCustomField_Create";
    public const string Invoice_DtlCustomField_Update = "ErridNTVAN.WAS_Invoice_DtlCustomField_Update";
    public const string Invoice_DtlCustomField_Delete = "ErridNTVAN.WAS_Invoice_DtlCustomField_Delete";
    public const string Invoice_DtlCustomField_NotFound = "ErridNTVAN.Invoice_DtlCustomField_CheckDB_CustomFieldNotFound";
    public const string Invoice_DtlCustomField_Exist = "ErridNTVAN.Invoice_DtlCustomField_CheckDB_CustomFieldExist";
    public const string Invoice_DtlCustomField_InvalidCode = "ErridNTVAN.Invoice_DtlCustomField_Create_InvalidInvoiceDtlCustomFieldCode";

    // Wave 6: InvoiceTempCustomFieldController errors (Error.MG.TVAN.cs / Error.MG.TVAN.VN.cs)
    public const string Invoice_TempCustomField_Get = "ErridNTVAN.WAS_Invoice_TempCustomField_Get";
    public const string Invoice_TempCustomField_Create = "ErridNTVAN.WAS_Invoice_TempCustomField_Create";
    public const string Invoice_TempCustomField_Update = "ErridNTVAN.WAS_Invoice_TempCustomField_Update";
    public const string Invoice_TempCustomField_Delete = "ErridNTVAN.WAS_Invoice_TempCustomField_Delete";
    public const string Invoice_TempCustomField_NotFound = "ErridNTVAN.Invoice_TempCustomField_CheckDB_CustomFieldNotFound";
    public const string Invoice_TempCustomField_Exist = "ErridNTVAN.Invoice_TempCustomField_CheckDB_CustomFieldExist";

    // Wave 6: MapDealerDiscountController errors (Error.DMS.Chain.cs)
    public const string Map_DealerDiscount_Get = "ErridNTVAN.WAS_Map_DealerDiscount_Get";

    // Wave 6: MasterServerController errors (Error.MG.TVANMasterServer.cs & Error.MG.OS.MstSvTVAN.cs)
    public const string MstSv_Sys_User_Login = "ErridNTVAN.WAS_MstSv_Sys_User_Login";
    public const string MstSv_Sys_User_Login_InvalidPassword = "ErridNTVAN.MstSv_Sys_User_Login_InvalidPassword";
    public const string MstSv_Sys_User_NotFound = "ErridNTVAN.MstSv_Sys_User_CheckDB_UserNotFound";
    public const string MstSv_Sys_User_GetAccessToken = "ErridNTVAN.WAS_MstSv_Sys_User_GetAccessToken";
    public const string MstSv_Seq_Common_Get = "ErridNTVAN.WAS_OS_MstSvTVAN20_MstSv_Seq_Common_Get";
    public const string MstSv_Inos_User_Activate = "ErridNTVAN.WAS_MstSv_Inos_User_Activate";
    public const string MstSv_Inos_User_NotFound = "ErridNTVAN.MstSv_Inos_User_CheckDB_UserNotFound";
    public const string MstSv_Inos_Org_BuildAndCreate = "ErridNTVAN.WAS_MstSv_Inos_Org_BuildAndCreate";
    public const string MstSv_OrgInNetwork_GetOrgIDSln = "ErridNTVAN.WAS_MstSv_OrgInNetwork_GetOrgIDSln";
    public const string MstSv_OrgInNetwork_GetByOrgIDSln = "ErridNTVAN.WAS_MstSv_OrgInNetwork_GetByOrgIDSln";
    public const string MstSv_OrgInNetwork_NotFound = "ErridNTVAN.MstSv_OrgInNetwork_CheckDB_OrgInNetworkNotFound";
    public const string Map_Network_SysOutSide_GetBySysOS = "ErridNTVAN.WAS_Map_Network_SysOutSide_GetBySysOS";

    // Wave 6: LQDMSController & MGProductCenterController errors (Error.MG.InBrand.cs & Error.MG.TVAN.cs)
    public const string LQDMS_Mst_Customer_Create = "ErridNTVAN.WAS_OS_MstSvPrdCenter_Mst_Customer_Create";
    public const string LQDMS_Mst_Customer_Update = "ErridNTVAN.WAS_OS_MstSvPrdCenter_Mst_Customer_Update";
    public const string LQDMS_Mst_Customer_Delete = "ErridNTVAN.WAS_OS_MstSvPrdCenter_Mst_Customer_Delete";
    public const string LQDMS_Mst_Customer_SaveForCustomer = "ErroriNOSInBrand.WAS_LQ_DMS_Mst_Customer_SaveForCustomer";
    public const string LQDMS_Ord_OrderSR_Get = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_Get";
    public const string LQDMS_Ord_OrderSR_Save = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_Save";
    public const string LQDMS_Ord_OrderSR_Approve = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_Approve";
    public const string LQDMS_Ord_OrderSR_Cancel = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_Cancel";
    public const string LQDMS_Ord_OrderSR_ApprPmt = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_ApprPmt";
    public const string LQDMS_Ord_OrderSR_Generate = "ErroriNOSInBrand.WAS_LQ_DMSOrd_OrderSR_Generate";
    public const string LQDMS_Mst_CommissionPolicy_Get = "ErroriNOSDMS.WAS_Mst_CommissionPolicy_Get";
    public const string LQDMS_Mst_CommissionPolicy_GetForOrder = "ErroriNOSDMS.WAS_Mst_CommissionPolicy_GetForOrder";
    public const string LQDMS_Ord_OrderPD_Get = "ErroriNOSDMS.WAS_LQ_DMSOrd_OrderPD_Get";
    public const string LQDMS_Cms_CommissionPmt_Get = "ErroriNOSDMS.WAS_Cms_CommissionPmt_Get";
    public const string LQDMS_Cms_DebtPmt_Get = "ErroriNOSDMS.WAS_Cms_DebtPmt_Get";
    public const string LQDMS_Rpt_DebtSum_OfPartner = "ErroriNOSDMS.WAS_Rpt_DebtSum_OfPartner";
    public const string LQDMS_Rpt_DebtSum_OfLQ = "ErroriNOSDMS.WAS_Rpt_DebtSum_OfLQ";
    public const string LQDMS_Mst_Customer_Potential_Get = "ErroriNOSDMS.WAS_Mst_Customer_Potential_Get";
    public const string LQDMS_Mst_Customer_Potential_Save = "ErroriNOSInBrand.WAS_LQ_DMSMst_Customer_Potential_Save";
    public const string LQDMS_Mst_Customer_Potential_Confirmed = "ErroriNOSInBrand.WAS_LQ_DMSMst_Customer_Potential_Confirmed";
    public const string LQDMS_Mst_Customer_Potential_Rejected = "ErroriNOSInBrand.WAS_LQ_DMSMst_Customer_Potential_Rejected";
    public const string LQDMS_Mst_Customer_Potential_Closed = "ErroriNOSInBrand.WAS_LQ_DMSMst_Customer_Potential_Closed";
    public const string LQDMS_Mst_Province_Get = "ErridNTVAN.WAS_Mst_Province_Get";
    public const string LQDMS_Mst_District_Get = "ErridNTVAN.WAS_Mst_District_Get";
    public const string LQDMS_Mst_Ward_Get = "ErroriNOSInBrand.LQ_DMS_WAS_Mst_Ward_Get";
    public const string LQDMS_Mst_CustomerType_Get = "ErroriNOSInBrand.LQ_DMS_WAS_Mst_CustomerType_Get";
    public const string LQDMS_Mst_CustomerSource_Get = "ErroriNOSInBrand.LQ_DMS_WAS_Mst_CustomerSource_Get";
    public const string LQDMS_Mst_GovIDType_Get = "ErridNTVAN.WAS_Mst_GovIDType_Get";
    public const string LQDMS_Mst_GovTaxID_Get = "ErridNTVAN.WAS_Mst_GovTaxID_Get";
    public const string LQDMS_iNOS_Mst_BizField_Get = "ErridNTVAN.WAS_iNOS_Mst_BizField_Get";

    // Wave 7: MstBrand, MstColumnConfig, MstCountry, Common, Email, INOS, Msg (Error.MG.TVAN.cs, Error.DMS.Chain.cs, Error.MG.InBrand.cs, Error.MG.TVANMasterServer.cs)
    public const string Mst_Brand_Get = "ErridNTVAN.WAS_Mst_Brand_Get";
    public const string Mst_Brand_Create = "ErridNTVAN.WAS_Mst_Brand_Create";
    public const string Mst_Brand_Update = "ErridNTVAN.WAS_Mst_Brand_Update";
    public const string Mst_Brand_Delete = "ErridNTVAN.WAS_Mst_Brand_Delete";
    public const string Mst_Brand_NotFound = "ErridNTVAN.Mst_Brand_CheckDB_BrandCodeNotFound";
    public const string Mst_Brand_Exist = "ErridNTVAN.Mst_Brand_CheckDB_BrandCodeExist";
    public const string Mst_Brand_InvalidCode = "ErridNTVAN.Mst_Brand_Create_InvalidBrandCode";
    public const string Mst_Brand_InvalidName_Create = "ErridNTVAN.Mst_Brand_Create_InvalidBrandName";
    public const string Mst_Brand_InvalidName_Update = "ErridNTVAN.Mst_Brand_Update_InvalidBrandName";

    public const string Mst_ColumnConfig_Get = "ErridNTVAN.WAS_Mst_ColumnConfig_Get";
    public const string Mst_ColumnConfig_Create = "ErridNTVAN.WAS_Mst_ColumnConfig_Create";
    public const string Mst_ColumnConfig_Update = "ErridNTVAN.WAS_Mst_ColumnConfig_Update";
    public const string Mst_ColumnConfig_Delete = "ErridNTVAN.WAS_Mst_ColumnConfig_Delete";
    public const string Mst_ColumnConfig_NotFound = "ErridNTVAN.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound";
    public const string Mst_ColumnConfig_Exist = "ErridNTVAN.Mst_ColumnConfig_CheckDB_ColumnConfigExist";
    public const string Mst_ColumnConfig_InvalidTableName = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidTableName";
    public const string Mst_ColumnConfig_InvalidColumnName = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidColumnName";
    public const string Mst_ColumnConfig_Update_InvalidTableName = "ErridNTVAN.Mst_ColumnConfig_Update_InvalidTableName";

    public const string Mst_Country_Get = "ErridNTVAN.WAS_Mst_Country_Get";
    public const string Mst_Country_Create = "ErridNTVAN.WAS_Mst_Country_Create";
    public const string Mst_Country_Update = "ErridNTVAN.WAS_Mst_Country_Update";
    public const string Mst_Country_Delete = "ErridNTVAN.WAS_Mst_Country_Delete";
    public const string Mst_Country_NotFound = "ErridNTVAN.Mst_Country_CheckDB_CountryNotFound";
    public const string Mst_Country_Exist = "ErridNTVAN.Mst_Country_CheckDB_CountryExist";
    public const string Mst_Country_InvalidCode = "ErridNTVAN.Mst_Country_Create_InvalidCountryCode";
    public const string Mst_Country_InvalidName_Create = "ErridNTVAN.Mst_Country_Create_InvalidCountryName";
    public const string Mst_Country_InvalidName_Update = "ErridNTVAN.Mst_Country_Update_InvalidCountryName";

    public const string Common_GetDTime = "ErrMG.MobileGate.WAS_Cm_GetDTime";

    public const string Email_BatchSendEmail_SaveAndSend = "ErridNTVAN.WAS_Email_BatchSendEmail_SaveAndSend";
    public const string Email_BatchSendEmail_MstSv_Inos_User_Send = "ErridNTVAN.WAS_Email_BatchSendEmail_MstSv_Inos_User_Send";
    public const string Email_BatchSendEmail_ToNotFound = "ErridNTVAN.Email_BatchSendEmail_SaveX_Input_Email_BatchSendEmailToTblNotFound";
    public const string Email_BatchSendEmail_ToInvalid = "ErridNTVAN.Email_BatchSendEmail_SaveX_Input_Email_BatchSendEmailToTblInvalid";

    public const string Inos_LicService_GetCurrentUserSolutions = "ErridNTVAN.Inos_LicService_GetCurrentUserSolutions";
    public const string Inos_UpdateNotificationStatus = "ErroriNOS.WAS_Inos_UpdateNotificationStatus";
    public const string Inos_GetOrg = "ErridNTVAN.WAS_Inos_GetOrg";

    // Wave 8: MstDepartment, MstDealer, MstProvince, MstDistrict, MstGovTaxID, MstNNTType, MstCustomerNNT, MstCustomerNNTType (Error.MG.TVAN.cs & Error.DMS.Chain.cs)
    public const string Mst_Department_Get = "ErridNTVAN.WAS_Mst_Department_Get";
    public const string Mst_Department_Create = "ErridNTVAN.WAS_Mst_Department_Create";
    public const string Mst_Department_Update = "ErridNTVAN.WAS_Mst_Department_Update";
    public const string Mst_Department_Delete = "ErridNTVAN.WAS_Mst_Department_Delete";
    public const string Mst_Department_NotFound = "ErridNTVAN.Mst_Department_CheckDB_DepartmentNotFound";
    public const string Mst_Department_Exist = "ErridNTVAN.Mst_Department_CheckDB_DepartmentExist";
    public const string Mst_Department_InvalidCode = "ErridNTVAN.Mst_Department_Create_InvalidDepartmentCode";
    public const string Mst_Department_InvalidName_Create = "ErridNTVAN.Mst_Department_Create_InvalidDepartmentName";
    public const string Mst_Department_InvalidName_Update = "ErridNTVAN.Mst_Department_UpdateX_InvalidDepartmentName";

    public const string Mst_Dealer_Get = "ErridNTVAN.WAS_Mst_Dealer_Get";
    public const string Mst_Dealer_Create = "ErridNTVAN.WAS_Mst_Dealer_Create";
    public const string Mst_Dealer_Update = "ErridNTVAN.WAS_Mst_Dealer_Update";
    public const string Mst_Dealer_Delete = "ErridNTVAN.WAS_Mst_Dealer_Delete";
    public const string Mst_Dealer_NotFound = "ErridNTVAN.Mst_Dealer_CheckDB_DLCodeNotFound";
    public const string Mst_Dealer_Exist = "ErridNTVAN.Mst_Dealer_CheckDB_DLCodeExist";
    public const string Mst_Dealer_InvalidCode = "ErridNTVAN.Mst_Dealer_Create_InvalidDLCode";
    public const string Mst_Dealer_InvalidName_Create = "ErridNTVAN.Mst_Dealer_Create_InvalidDLName";
    public const string Mst_Dealer_InvalidName_Update = "ErridNTVAN.Mst_Dealer_Update_InvalidDLName";

    public const string Mst_Province_Get = "ErridNTVAN.WAS_Mst_Province_Get";
    public const string RptSv_Mst_Province_Get = "ErridNTVAN.WAS_RptSv_Mst_Province_Get";
    public const string Mst_Province_Create = "ErridNTVAN.WAS_Mst_Province_Create";
    public const string RptSv_Mst_Province_Create = "ErridNTVAN.WAS_RptSv_Mst_Province_Create";
    public const string Mst_Province_Update = "ErridNTVAN.WAS_Mst_Province_Update";
    public const string RptSv_Mst_Province_Update = "ErridNTVAN.WAS_RptSv_Mst_Province_Update";
    public const string Mst_Province_Delete = "ErridNTVAN.WAS_Mst_Province_Delete";
    public const string RptSv_Mst_Province_Delete = "ErridNTVAN.WAS_RptSv_Mst_Province_Delete";
    public const string Mst_Province_NotFound = "ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound";
    public const string Mst_Province_Exist = "ErridNTVAN.Mst_Province_CheckDB_ProvinceExist";
    public const string Mst_Province_InvalidCode = "ErridNTVAN.Mst_Province_Create_InvalidProvinceCode";
    public const string Mst_Province_InvalidName_Create = "ErridNTVAN.Mst_Province_Create_InvalidProvinceName";
    public const string Mst_Province_InvalidName_Update = "ErridNTVAN.Mst_Province_Update_InvalidProvinceName";

    public const string Mst_District_Get = "ErridNTVAN.WAS_Mst_District_Get";
    public const string RptSv_Mst_District_Get = "ErridNTVAN.WAS_RptSv_Mst_District_Get";
    public const string Mst_District_Create = "ErridNTVAN.WAS_Mst_District_Create";
    public const string RptSv_Mst_District_Create = "ErridNTVAN.WAS_RptSv_Mst_District_Create";
    public const string Mst_District_Update = "ErridNTVAN.WAS_Mst_District_Update";
    public const string RptSv_Mst_District_Update = "ErridNTVAN.WAS_RptSv_Mst_District_Update";
    public const string Mst_District_Delete = "ErridNTVAN.WAS_Mst_District_Delete";
    public const string RptSv_Mst_District_Delete = "ErridNTVAN.WAS_RptSv_Mst_District_Delete";
    public const string Mst_District_NotFound = "ErridNTVAN.Mst_District_CheckDB_DistrictNotFound";
    public const string Mst_District_Exist = "ErridNTVAN.Mst_District_CheckDB_DistrictExist";
    public const string Mst_District_InvalidCode = "ErridNTVAN.Mst_District_Create_InvalidDistrictCode";
    public const string Mst_District_InvalidName_Create = "ErridNTVAN.Mst_District_Create_InvalidDistrictName";
    public const string Mst_District_InvalidName_Update = "ErridNTVAN.Mst_District_Update_InvalidDistrictName";

    public const string Mst_GovTaxID_Get = "ErridNTVAN.WAS_Mst_GovTaxID_Get";
    public const string RptSv_Mst_GovTaxID_Get = "ErridNTVAN.WAS_RptSv_Mst_GovTaxID_Get";
    public const string Mst_GovTaxID_Create = "ErridNTVAN.WAS_Mst_GovTaxID_Create";
    public const string RptSv_Mst_GovTaxID_Create = "ErridNTVAN.WAS_RptSv_Mst_GovTaxID_Create";
    public const string Mst_GovTaxID_Update = "ErridNTVAN.WAS_Mst_GovTaxID_Update";
    public const string RptSv_Mst_GovTaxID_Update = "ErridNTVAN.WAS_RptSv_Mst_GovTaxID_Update";
    public const string Mst_GovTaxID_Delete = "ErridNTVAN.WAS_Mst_GovTaxID_Delete";
    public const string RptSv_Mst_GovTaxID_Delete = "ErridNTVAN.WAS_RptSv_Mst_GovTaxID_Delete";
    public const string Mst_GovTaxID_NotFound = "ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDNotFound";
    public const string Mst_GovTaxID_Exist = "ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDExist";
    public const string Mst_GovTaxID_InvalidCode = "ErridNTVAN.Mst_GovTaxID_Create_InvalidGovTaxID";
    public const string Mst_GovTaxID_InvalidName_Create = "ErridNTVAN.Mst_GovTaxID_Create_InvalidGovTaxName";
    public const string Mst_GovTaxID_InvalidName_Update = "ErridNTVAN.Mst_GovTaxID_Update_InvalidGovTaxName";

    public const string Mst_NNTType_Get = "ErridNTVAN.WAS_Mst_NNTType_Get";
    public const string RptSv_Mst_NNTType_Get = "ErridNTVAN.WAS_RptSv_Mst_NNTType_Get";
    public const string Mst_NNTType_Create = "ErridNTVAN.WAS_Mst_NNTType_Create";
    public const string Mst_NNTType_Update = "ErridNTVAN.WAS_Mst_NNTType_Update";
    public const string Mst_NNTType_Delete = "ErridNTVAN.WAS_Mst_NNTType_Delete";
    public const string Mst_NNTType_NotFound = "ErridNTVAN.Mst_NNTType_CheckDB_NNTTypeNotFound";
    public const string Mst_NNTType_Exist = "ErridNTVAN.Mst_NNTType_CheckDB_NNTTypeExist";
    public const string Mst_NNTType_InvalidCode = "ErridNTVAN.Mst_NNTType_Create_InvalidNNTType";
    public const string Mst_NNTType_InvalidName_Create = "ErridNTVAN.Mst_NNTType_Create_InvalidNNTTypeName";
    public const string Mst_NNTType_InvalidName_Update = "ErridNTVAN.Mst_NNTType_Update_InvalidNNTTypeName";

    public const string Mst_CustomerNNTType_Get = "ErridNTVAN.WAS_Mst_CustomerNNTType_Get";
    public const string Mst_CustomerNNTType_Create = "ErridNTVAN.WAS_Mst_CustomerNNTType_Create";
    public const string Mst_CustomerNNTType_Update = "ErridNTVAN.WAS_Mst_CustomerNNTType_Update";
    public const string Mst_CustomerNNTType_Delete = "ErridNTVAN.WAS_Mst_CustomerNNTType_Delete";
    public const string Mst_CustomerNNTType_NotFound = "ErridNTVAN.Mst_CustomerNNTType_CheckDB_CustomerNNTTypeNotFound";
    public const string Mst_CustomerNNTType_Exist = "ErridNTVAN.Mst_CustomerNNTType_CheckDB_CustomerNNTTypeExist";
    public const string Mst_CustomerNNTType_InvalidCode = "ErridNTVAN.Mst_CustomerNNTType_Create_InvalidCustomerNNTType";
    public const string Mst_CustomerNNTType_InvalidName_Create = "ErridNTVAN.Mst_CustomerNNTType_Create_InvalidCustomerNNTTypeName";
    public const string Mst_CustomerNNTType_InvalidName_Update = "ErridNTVAN.Mst_CustomerNNTType_Update_InvalidCustomerNNTTypeName";

    public const string Mst_CustomerNNT_Get = "ErridNTVAN.WAS_Mst_CustomerNNT_Get";
    public const string Mst_CustomerNNT_Create = "ErridNTVAN.WAS_Mst_CustomerNNT_Create";
    public const string Mst_CustomerNNT_Update = "ErridNTVAN.WAS_Mst_CustomerNNT_Update";
    public const string Mst_CustomerNNT_Delete = "ErridNTVAN.WAS_Mst_CustomerNNT_Delete";
    public const string Mst_CustomerNNT_NotFound = "ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTNotFound";
    public const string Mst_CustomerNNT_Exist = "ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTExist";
    public const string Mst_CustomerNNT_InvalidCode = "ErridNTVAN.Mst_CustomerNNT_Create_InvalidCustomerNNTCode";
    public const string Mst_CustomerNNT_InvalidMST = "ErridNTVAN.Mst_CustomerNNT_Create_InvalidMST";
    public const string Mst_CustomerNNT_InvalidType_Create = "ErridNTVAN.Mst_CustomerNNT_Create_InvalidCustomerNNTType";
    public const string Mst_CustomerNNT_InvalidEmail_Create = "ErridNTVAN.Mst_CustomerNNT_Create_InvalidContactEmail";
    public const string Mst_CustomerNNT_InvalidEmail_Update = "ErridNTVAN.Mst_CustomerNNT_Update_InvalidContactEmail";

    // Wave 9: MstNNT, MstGovIDType, MstInvoiceType, MstPaymentMethods, MstVATRate, MstInvoiceNNTType, MstUserBlackList, SysGroup
    public const string Mst_NNT_Get = "ErridNTVAN.WAS_Mst_NNT_Get";
    public const string Mst_NNT_Create = "ErridNTVAN.WAS_Mst_NNT_Create";
    public const string Mst_NNT_Update = "ErridNTVAN.WAS_Mst_NNT_Update";
    public const string RptSv_Mst_NNT_Update = "ErridNTVAN.WAS_RptSv_Mst_NNT_Update";
    public const string Mst_NNT_UpdateRegisterStatus = "ErridNTVAN.WAS_Mst_NNT_UpdateRegisterStatus";
    public const string RptSv_Mst_NNT_UpdateRegisterStatus = "ErridNTVAN.WAS_RptSv_Mst_NNT_UpdateRegisterStatus";
    public const string Mst_NNT_Delete = "ErridNTVAN.WAS_Mst_NNT_Delete";
    public const string RptSv_Mst_NNT_Delete = "ErridNTVAN.WAS_RptSv_Mst_NNT_Delete";
    public const string Mst_NNT_NotFound = "ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound";
    public const string Mst_NNT_Exist = "ErridNTVAN.Mst_NNT_CheckDB_NNTExist";
    public const string Mst_NNT_InvalidMST_Create = "ErridNTVAN.Mst_NNT_Create_InvalidNNTCode";
    public const string Mst_NNT_InvalidName_Create = "ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName";
    public const string Mst_NNT_InvalidName_Update = "ErridNTVAN.Mst_NNT_Update_InvalidNNTFullName";
    public const string Mst_NNT_Registry = "ErridNTVAN.WA_Mst_NNT_Registry";
    public const string Mst_NNT_MSTChild_Registry = "ErridNTVAN.WA_Mst_NNT_MSTChild_Registry";
    public const string Mst_NNT_RegisterStatusNotMatched = "ErridNTVAN.Mst_NNT_CheckDB_RegisterStatusNotMatched";
    public const string Mst_NNT_MSTChild_Registry_InvalidFlagSysAdmin_User = "ErridNTVAN.Mst_NNT_MSTChild_Registry_InvalidFlagSysAdmin_User";
    public const string RptSv_Mst_NNT_AddByUserExist = "ErridNTVAN.WAS_RptSv_Mst_NNT_AddByUserExist";
    public const string RptSv_Mst_NNT_CalcByUserExist = "ErridNTVAN.WAS_RptSv_Mst_NNT_CalcByUserExist";
    public const string Mst_NNT_CreateForNetwork = "ErridNTVAN.WAS_Mst_NNT_CreateForNetwork";
    public const string RptSv_Mst_NNT_CreateForNetwork = "ErridNTVAN.WAS_RptSv_Mst_NNT_Create";

    public const string Mst_GovIDType_Get = "ErridNTVAN.WAS_Mst_GovIDType_Get";
    public const string Mst_InvoiceType_Get = "ErridNTVAN.WAS_Mst_InvoiceType_Get";
    public const string RptSv_Mst_InvoiceType_Get = "ErridNTVAN.WAS_RptSv_Mst_InvoiceType_Get";
    public const string Mst_PaymentMethods_Get = "ErridNTVAN.WAS_Mst_PaymentMethods_Get";
    public const string RptSv_Mst_PaymentMethods_Get = "ErridNTVAN.WAS_RptSv_Mst_PaymentMethods_Get";
    public const string Mst_VATRate_Get = "ErridNTVAN.WAS_Mst_VATRate_Get";
    public const string RptSv_Mst_VATRate_Get = "ErridNTVAN.WAS_RptSv_Mst_VATRate_Get";
    public const string Mst_InvoiceNNTType_Get = "ErridNTVAN.WAS_Mst_InvoiceNNTType_Get";

    public const string Sys_Group_Get = "ErridNTVAN.WAS_Sys_Group_Get";
    public const string Sys_Group_Create = "ErridNTVAN.WAS_Sys_Group_Create";
    public const string Sys_Group_Update = "ErridNTVAN.WAS_Sys_Group_Update";
    public const string Sys_Group_Delete = "ErridNTVAN.WAS_Sys_Group_Delete";
    public const string Sys_Group_NotFound = "ErridNTVAN.Sys_Group_CheckDB_GroupCodeNotFound";
    public const string Sys_Group_Exist = "ErridNTVAN.Sys_Group_CheckDB_GroupCodeExist";
    public const string Sys_Group_InvalidCode = "ErridNTVAN.Sys_Group_Create_InvalidGroupCode";
    public const string Sys_Group_InvalidName_Create = "ErridNTVAN.Sys_Group_Create_InvalidGroupName";
    public const string Sys_Group_InvalidName_Update = "ErridNTVAN.Sys_Group_Update_InvalidGroupName";

    // Wave 10: SysObject, SysObjectInModules, SysSolution, SysAccess, SysUserInGroup, SysUserLicense, Mst_InvInType, MstSvMstNetwork
    public const string Sys_Object_Get = "ErridNTVAN.WAS_Sys_Object_Get";
    public const string RptSv_Sys_Object_Get = "ErridNTVAN.WAS_RptSv_Sys_Object_Get";
    public const string Sys_Object_NotFound = "ErridNTVAN.Sys_Object_CheckDB_ObjectCodeNotFound";
    public const string Sys_Object_FlagActiveNotMatched = "ErridNTVAN.Sys_Object_CheckDB_FlagActiveNotMatched";
    public const string RptSv_Sys_Object_NotFound = "ErridNTVAN.RptSv_Sys_Object_CheckDB_ObjectCodeNotFound";
    public const string RptSv_Sys_Object_FlagActiveNotMatched = "ErridNTVAN.RptSv_Sys_Object_CheckDB_FlagActiveNotMatched";

    public const string Sys_ObjectInModules_Get = "ErridNTVAN.WAS_Sys_ObjectInModules_Get";
    public const string Sys_ObjectInModules_Save = "ErridNTVAN.WAS_Sys_UserInGroup_Save";
    public const string Sys_ObjectInModules_InputTblDtlNotFound = "ErridNTVAN.Sys_ObjectInModules_Save_InputTblDtlNotFound";
    public const string RptSv_Sys_ObjectInModules_Get = "ErridNTVAN.WAS_RptSv_Sys_ObjectInModules_Get";
    public const string RptSv_Sys_ObjectInModules_Save = "ErridNTVAN.WAS_RptSv_Sys_ObjectInModules_Save";
    public const string Sys_Modules_NotFound = "ErridNTVAN.Sys_Modules_CheckDB_ModulesNotFound";

    public const string Sys_Solution_Get = "ErridNTVAN.WAS_Sys_Solution_Get";
    public const string RptSv_Sys_Solution_Get = "ErridNTVAN.WAS_RptSv_Sys_Solution_Get";

    public const string Sys_Access_Get = "ErridNTVAN.WAS_Sys_Access_Get";
    public const string Sys_Access_Save = "ErridNTVAN.WAS_Sys_Access_Save";
    public const string Sys_Access_InputTblDtlNotFound = "ErridNTVAN.Sys_Access_Save_InputTblDtlNotFound";

    public const string Sys_UserInGroup_Save = "ErridNTVAN.WAS_Sys_UserInGroup_Save";
    public const string Sys_UserInGroup_InputTblDtlNotFound = "ErridNTVAN.Sys_UserInGroup_Save_InputTblDtlNotFound";

    public const string Sys_UserLicense_Save = "ErridNTVAN.WAS_Sys_UserLicense_Save";

    public const string Mst_InvInType_Get = "ErroriNOSInBrand.WAS_Mst_InvInType_Get";

    public const string MstSv_Mst_Network_GetByMST = "ErridNTVAN.WAS_MstSv_Mst_Network_GetByMST";
    public const string MstSv_Mst_Network_GetByMST_NotFound = "ErridNTVAN.MstSv_Mst_Network_GetByMST_NetworkNotFound";
    public const string MstSv_Mst_Network_Gen = "ErridNTVAN.WAS_MstSv_Mst_Network_Gen";
    public const string MstSv_Mst_Network_Gen_InvalidUser = "ErridNTVAN.MstSv_Mst_Network_Gen_Invalid_MstSv_Inos_User";
    public const string MstSv_Mst_Network_Gen_InvalidOrg = "ErridNTVAN.MstSv_Mst_Network_Gen_Invalid_MstSv_Inos_Org";
    public const string MstSv_Mst_Network_Gen_NetworkGenFinish = "ErridNTVAN.MstSv_Mst_Network_Gen_NetworkGenFinish";
    public const string MstSv_Mst_Network_Gen_InitFail = "ErridNTVAN.MstSv_Mst_Network_Gen_InitFail";

    // Wave 11: iNOSMstBizField, iNOSMstBizSize, iNOSMstBizType, MstSvOrgInNetwork, RptSvMapDealerDiscount, RptSvSysGroup, RptSvSysAccess, RptSvSysUserInGroup
    public const string iNOS_Mst_BizField_Get = "ErridNTVAN.WAS_iNOS_Mst_BizField_Get";
    public const string RptSv_iNOS_Mst_BizField_Get = "ErridNTVAN.WAS_RptSv_iNOS_Mst_BizField_Get";
    public const string iNOS_Mst_BizSize_Get = "ErridNTVAN.WAS_iNOS_Mst_BizSize_Get";
    public const string RptSv_iNOS_Mst_BizSize_Get = "ErridNTVAN.WAS_RptSv_iNOS_Mst_BizSize_Get";
    public const string iNOS_Mst_BizType_Get = "ErridNTVAN.WAS_iNOS_Mst_BizType_Get";
    public const string RptSv_iNOS_Mst_BizType_Get = "ErridNTVAN.WAS_RptSv_iNOS_Mst_BizType_Get";

    public const string MstSv_OrgInNetwork_Create = "ErridNTVAN.WAS_MstSv_OrgInNetwork_Create";
    public const string MstSv_OrgInNetwork_Exist = "ErridNTVAN.MstSv_OrgInNetwork_CheckDB_OrgInNetworkExist";
    public const string MstSv_OrgInNetwork_FlagActiveNotMatched = "ErridNTVAN.MstSv_OrgInNetwork_CheckDB_FlagActiveNotMatched";
    public const string MstSv_OrgInNetwork_Create_InvalidNetworkID = "ErridNTVAN.MstSv_OrgInNetwork_Create_InvalidNetworkID";
    public const string MstSv_OrgInNetwork_Create_InvalidOrgIDSln = "ErridNTVAN.MstSv_OrgInNetwork_Create_InvalidOrgIDSln";
    public const string MstSv_OrgInNetwork_Create_InvalidMST = "ErridNTVAN.MstSv_OrgInNetwork_Create_InvalidMST";
    public const string MstSv_OrgInNetwork_Create_InvalidOrgID = "ErridNTVAN.MstSv_OrgInNetwork_Create_InvalidOrgID";

    public const string RptSv_Map_DealerDiscount_Get = "ErridNTVAN.WAS_RptSv_Map_DealerDiscount_Get";

    public const string RptSv_Sys_Group_Get = "ErridNTVAN.WAS_RptSv_Sys_Group_Get";
    public const string RptSv_Sys_Group_Create = "ErridNTVAN.WAS_RptSv_Sys_Group_Create";
    public const string RptSv_Sys_Group_Update = "ErridNTVAN.WAS_RptSv_Sys_Group_Update";
    public const string RptSv_Sys_Group_Delete = "ErridNTVAN.WAS_RptSv_Sys_Group_Delete";
    public const string RptSv_Sys_Group_NotFound = "ErridNTVAN.RptSv_Sys_Group_CheckDB_GroupCodeNotFound";
    public const string RptSv_Sys_Group_Exist = "ErridNTVAN.RptSv_Sys_Group_CheckDB_GroupCodeExist";
    public const string RptSv_Sys_Group_FlagActiveNotMatched = "ErridNTVAN.RptSv_Sys_Group_CheckDB_FlagActiveNotMatched";
    public const string RptSv_Sys_Group_InvalidCode = "ErridNTVAN.RptSv_Sys_Group_Create_InvalidGroupCode";
    public const string RptSv_Sys_Group_InvalidName_Create = "ErridNTVAN.RptSv_Sys_Group_Create_InvalidGroupName";
    public const string RptSv_Sys_Group_InvalidName_Update = "ErridNTVAN.RptSv_Sys_Group_Update_InvalidGroupName";

    public const string RptSv_Sys_Access_Get = "ErridNTVAN.WAS_RptSv_Sys_Access_Get";
    public const string RptSv_Sys_Access_Save = "ErridNTVAN.WAS_RptSv_Sys_Access_Save";
    public const string RptSv_Sys_Access_InputTblDtlNotFound = "ErridNTVAN.RptSv_Sys_Access_Save_InputTblDtlNotFound";

    public const string RptSv_Sys_UserInGroup_Save = "ErridNTVAN.WAS_RptSv_Sys_UserInGroup_Save";
    public const string RptSv_Sys_UserInGroup_InputTblDtlNotFound = "ErridNTVAN.RptSv_Sys_UserInGroup_Save_InputTblDtlNotFound";
    public const string RptSv_Sys_User_NotFound = "ErridNTVAN.RptSv_Sys_User_CheckDB_UserCodeNotFound";
    public const string RptSv_Sys_User_FlagActiveNotMatched = "ErridNTVAN.RptSv_Sys_User_CheckDB_FlagActiveNotMatched";
}

/// <summary>Port 1:1 ServiceResult&lt;T&gt; từ ApiControllerBase.cs (SysUser/SysModules/RptSvSysUser/Seq).</summary>
public class MgServiceResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public object? Exception { get; set; }
}

/// <summary>Port 1:1 JsonResult.cs — FieldError.</summary>
public class MgFieldError
{
    public object? FieldName { get; set; }
    public object? ErrorMessage { get; set; }
}

/// <summary>Port 1:1 JsonResult.cs — ErrorData.</summary>
public class MgErrorData
{
    public string? ErrorCode { get; set; }
    public object? Message { get; set; }
    public List<MgFieldError>? FieldError { get; set; }
    public object? Trace { get; set; }
}

/// <summary>Port 1:1 JsonResult.cs — JsonResultEntry (10 thành viên).</summary>
public class MgJsonResultEntry
{
    public bool Success { get; set; } = true;
    public int ErrorCode { get; set; }
    public object[] Messages { get; set; } = Array.Empty<object>();
    public object? Model { get; set; }
    public object? Data { get; set; }
    public object? Detail { get; set; }
    public object? ErrorData { get; set; } = new MgErrorData();
    public object? RedirectUrl { get; set; }
    public bool RedirectToOpener { get; set; } = true;
    public MgFieldError[] FieldErrors { get; set; } = Array.Empty<MgFieldError>();

    public MgJsonResultEntry SetFailed() { Success = false; return this; }
    public MgJsonResultEntry SetSuccess() { Success = true; return this; }
    public MgJsonResultEntry AddFieldError(object? fieldName, object? message)
    {
        Success = false;
        FieldErrors = FieldErrors.Concat(new[] { new MgFieldError { FieldName = fieldName, ErrorMessage = message } }).ToArray();
        return this;
    }
}

public class Mg_c_K_DT_SysInfo
{
    public string? Tid { get; set; }
    public string? DigitalSignature { get; set; }
    public string? ErrorCode { get; set; }
    public string? FlagCompress { get; set; }
    public string? FlagEncrypt { get; set; }
    public string? FlagWarning { get; set; }
    public string? Remark { get; set; }
}

public class Mg_c_K_DT_SysError
{
    public string? PCode { get; set; }
    public string? PVal { get; set; }
}

public class Mg_c_K_DT_SysWarning
{
    public string? WCode { get; set; }
    public string? WMessage { get; set; }
}

public class Mg_c_K_DT_Sys
{
    public List<Mg_c_K_DT_SysInfo> Lst_c_K_DT_SysInfo { get; set; } = new();
    public List<Mg_c_K_DT_SysError> Lst_c_K_DT_SysError { get; set; } = new();
    public List<Mg_c_K_DT_SysWarning> Lst_c_K_DT_SysWarning { get; set; } = new();
}

public class MgMySummaryTable
{
    public int MyIdx { get; set; }
    public int MyCount { get; set; }
    public int MyTotal { get; set; }
}

/// <summary>Port 1:1 WARQBase.cs (21 thành viên).</summary>
public class MgWARQBase
{
    public string? Tid { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? TokenID { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? UtcOffset { get; set; }
    public string? GwUserCode { get; set; }
    public string? GwPassword { get; set; }
    public string? WAUserCode { get; set; }
    public string? WAUserPassword { get; set; }
    public string? WAUserCodeActual { get; set; }
    public string? FlagIsDelete { get; set; }
    public string? FlagAppr { get; set; }
    public string? FuncType { get; set; }
    public string? Ft_RecordStart { get; set; }
    public string? Ft_RecordCount { get; set; }
    public string? Ft_WhereClause { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public string? pageIndex { get; set; }
    public string? pageSize { get; set; }
    public string? AppVersion { get; set; }
}

/// <summary>Port 1:1 WARTBase.cs.</summary>
public class MgWARTBase
{
    public Mg_c_K_DT_Sys c_K_DT_Sys { get; set; } = new();
    public MgMySummaryTable? MySummaryTable { get; set; }
}

// ============================================================================
// InventoryController RQ / RT DTOs
// ============================================================================

public class MgRQ_InvF_InventoryIn : MgWARQBase
{
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? invInNo { get; set; }
    public string? customerCode { get; set; }
    public string? invInStatus { get; set; }
    public string? productKeyword { get; set; }
    public string? Rt_Cols_InvF_InventoryIn { get; set; }
    public string? Rt_Cols_InvF_InventoryInDtl { get; set; }
    public string? Rt_Cols_InvF_InventoryInInstLot { get; set; }
    public string? Rt_Cols_InvF_InventoryInInstSerial { get; set; }
    public string? Rt_Cols_InvF_InventoryInQR { get; set; }
    public InvFInventoryIn? InvF_InventoryIn { get; set; }
    public List<InvFInventoryInDtl>? Lst_InvF_InventoryInDtl { get; set; }
    public List<InvFInventoryInInstLot>? Lst_InvF_InventoryInInstLot { get; set; }
    public List<InvFInventoryInInstSerial>? Lst_InvF_InventoryInInstSerial { get; set; }
    public List<InvFInventoryInQR>? Lst_InvF_InventoryInQR { get; set; }
}

public class MgRT_InvF_InventoryIn : MgWARTBase
{
    public List<InvFInventoryIn> Lst_InvF_InventoryIn { get; set; } = new();
    public List<InvFInventoryInDtl> Lst_InvF_InventoryInDtl { get; set; } = new();
    public List<InvFInventoryInInstLot> Lst_InvF_InventoryInInstLot { get; set; } = new();
    public List<InvFInventoryInInstSerial> Lst_InvF_InventoryInInstSerial { get; set; } = new();
    public List<InvFInventoryInQR> Lst_InvF_InventoryInQR { get; set; } = new();
}

public class MgRQ_InvF_InventoryOut : MgWARQBase
{
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? invOutNo { get; set; }
    public string? customerCode { get; set; }
    public string? invOutStatus { get; set; }
    public string? productKeyword { get; set; }
    public string? Rt_Cols_InvF_InventoryOut { get; set; }
    public string? Rt_Cols_InvF_InventoryOutDtl { get; set; }
    public string? Rt_Cols_InvF_InventoryOutInstLot { get; set; }
    public string? Rt_Cols_InvF_InventoryOutInstSerial { get; set; }
    public string? Rt_Cols_InvF_InventoryOutQR { get; set; }
    public InvFInventoryOut? InvF_InventoryOut { get; set; }
    public List<InvFInventoryOutDtl>? Lst_InvF_InventoryOutDtl { get; set; }
    public List<InvFInventoryOutInstLot>? Lst_InvF_InventoryOutInstLot { get; set; }
    public List<InvFInventoryOutInstSerial>? Lst_InvF_InventoryOutInstSerial { get; set; }
    public List<InvFInventoryOutQR>? Lst_InvF_InventoryOutQR { get; set; }
}

public class MgRT_InvF_InventoryOut : MgWARTBase
{
    public List<InvFInventoryOut> Lst_InvF_InventoryOut { get; set; } = new();
    public List<InvFInventoryOutDtl> Lst_InvF_InventoryOutDtl { get; set; } = new();
    public List<InvFInventoryOutInstLot> Lst_InvF_InventoryOutInstLot { get; set; } = new();
    public List<InvFInventoryOutInstSerial> Lst_InvF_InventoryOutInstSerial { get; set; } = new();
    public List<InvFInventoryOutQR> Lst_InvF_InventoryOutQR { get; set; } = new();
}

public class MgRQ_InvF_InvAudit : MgWARQBase
{
    public string? productKeyword { get; set; }
    public string? invAudNo { get; set; }
    public string? invCodeAudit { get; set; }
    public string? invAuditStatus { get; set; }
    public string? createDateFrom { get; set; }
    public string? createDateTo { get; set; }
    public string? strInvF_InvAudit { get; set; }
    public InvFInvAudit? InvF_InvAudit { get; set; }
    public List<InvFInvAuditDtl>? Lst_InvF_InvAuditDtl { get; set; }
    public List<InvFInvAuditInstLot>? Lst_InvF_InvAuditInstLot { get; set; }
    public List<InvFInvAuditInstSerial>? Lst_InvF_InvAuditInstSerial { get; set; }
}

public class MgRT_InvF_InvAudit : MgWARTBase
{
    public List<InvFInvAudit> Lst_InvF_InvAudit { get; set; } = new();
    public List<InvFInvAuditDtl> Lst_InvF_InvAuditDtl { get; set; } = new();
    public List<InvFInvAuditInstLot> Lst_InvF_InvAuditInstLot { get; set; } = new();
    public List<InvFInvAuditInstSerial> Lst_InvF_InvAuditInstSerial { get; set; } = new();
}

public class MgRQ_InvF_MoveOrd : MgWARQBase
{
    public string? productCodeUser { get; set; }
    public string? invCodeIn { get; set; }
    public string? invCodeOut { get; set; }
    public string? iFMONo { get; set; }
    public string? iFMOStatus { get; set; }
    public string? createDateFrom { get; set; }
    public string? createDateTo { get; set; }
    public string? strInvF_MoveOrd { get; set; }
    public string? strLst_InvF_MoveOrdDtl { get; set; }
    public string? strLst_InvF_MoveOrdInstLot { get; set; }
    public string? strLst_InvF_MoveOrdInstSerial { get; set; }
    public InvFMoveOrd? InvF_MoveOrd { get; set; }
    public List<InvFMoveOrdDtl>? Lst_InvF_MoveOrdDtl { get; set; }
    public List<InvFMoveOrdInstLot>? Lst_InvF_MoveOrdInstLot { get; set; }
    public List<InvFMoveOrdInstSerial>? Lst_InvF_MoveOrdInstSerial { get; set; }
}

public class MgRT_InvF_MoveOrd : MgWARTBase
{
    public List<InvFMoveOrd> Lst_InvF_MoveOrd { get; set; } = new();
    public List<InvFMoveOrdDtl> Lst_InvF_MoveOrdDtl { get; set; } = new();
    public List<InvFMoveOrdInstLot> Lst_InvF_MoveOrdInstLot { get; set; } = new();
    public List<InvFMoveOrdInstSerial> Lst_InvF_MoveOrdInstSerial { get; set; } = new();
}

public class MgRQ_Mst_Inventory : MgWARQBase
{
    public string? invCode { get; set; }
    public string? flagInOut { get; set; }
    public string? FlagActive { get; set; }
    public string? invKeyword { get; set; }
}

public class MgRQ_Mst_InvOutType : MgWARQBase
{
    public string? invOutType { get; set; }
    public string? FlagActive { get; set; }
}

public class MgRQ_Inv_Balance : MgWARQBase
{
    public string? productCode { get; set; }
    public string? invCode { get; set; }
    public string? productLotNo { get; set; }
    public string? productGrpCode { get; set; }
    public string? reportDate { get; set; }
    public string? dateFrom { get; set; }
    public string? dateTo { get; set; }
    public string? strRQ { get; set; }
}

public class MgRQ_Mst_Product : MgWARQBase
{
    public string? productLevelSys { get; set; }
    public string? invCode { get; set; }
    public string? productCodeBase { get; set; }
    public string? productCode { get; set; }
    public string? productType { get; set; }
    public string? lstProductCode { get; set; }
    public string? flagBuy { get; set; }
    public string? flagSell { get; set; }
    public string? productKeyword { get; set; }
    public string? productGrpCode { get; set; }
    public string? productCodeUser { get; set; }
}

public class MgRQ_Mst_Customer : MgWARQBase
{
    public string? customerKeyword { get; set; }
    public string? flagSupplier { get; set; }
    public string? flagEndUser { get; set; }
    public string? flagDealer { get; set; }
    public string? customerCode { get; set; }
    public string? customerName { get; set; }
    public MstCustomer? Mst_Customer { get; set; }
    public List<MstCustomer>? Lst_Mst_Customer { get; set; }
}

public class MgRQ_DmsOrder : MgWARQBase
{
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? fromApprDate { get; set; }
    public string? toApprDate { get; set; }
    public string? apprDTimeFrom { get; set; }
    public string? apprDTimeTo { get; set; }
    public string? orderDLNoSys { get; set; }
    public string? orderSRNoSys { get; set; }
    public string? orderSONoSys { get; set; }
    public string? orderNoSys { get; set; }
    public string? productName { get; set; }
    public string? productCodeUser { get; set; }
    public string? productCode { get; set; }
    public string? orderStatus { get; set; }
    public string? roNo { get; set; }
    public string? roNoSys { get; set; }
}

public class MgRT_Seq_Common : MgWARTBase
{
    public List<string> Lst_SeqCode { get; set; } = new();
}

// ============================================================================
// InBrandController RQ / RT DTOs
// ============================================================================

public class MgRQ_Inv_GenTimes : MgWARQBase
{
    public string? genTimesNo { get; set; }
    public string? productCode { get; set; }
    public string? qrType { get; set; }
    public string? status { get; set; }
    public string? fromDate { get; set; }
    public string? toDate { get; set; }
    public string? Rt_Cols_Inv_GenTimes { get; set; }
}

public class MgRQ_Inv_InventoryVerifiedID : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? PalletNo { get; set; }
    public string? GenTimesNo { get; set; }
    public string? ProductCode { get; set; }
    public string? CustomerCode { get; set; }
    public string? Status { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public string? ObjectMixCode { get; set; }
    public string? ObjectQRMix { get; set; }
    public string? InvOutCode { get; set; }
    public string? InvCode { get; set; }
    public string? Keyword { get; set; }
    public string? ProductCodeCombo { get; set; }
    public string? strProductionDTimeUTC { get; set; }
    public string? ProductionDTimeUTC { get; set; }
    public string? strLstInvInventoryVerifiedID { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
}

public class MgRQ_Inv_InventoryVerifiedID_OutInv : MgWARQBase
{
    public string? MST { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? IVerifiedIDInOutNo { get; set; }
    public string? FormOutType { get; set; }
    public string? InvOutType { get; set; }
    public string? InvCode { get; set; }
    public string? InvOutCode { get; set; }
    public string? ProductionDate { get; set; }
    public string? ShiftInCode { get; set; }
    public string? ProductionLotNo { get; set; }
    public string? ProductCode { get; set; }
    public string? BoxNo { get; set; }
    public string? BlockNo { get; set; }
    public string? PlateNo { get; set; }
    public string? MoocNo { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhoneNo { get; set; }
    public string? AgentCode { get; set; }
    public string? CustomerName { get; set; }
    public string? Remark { get; set; }
    public string? OrgID_Customer { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerAddress { get; set; }
    public string? UserKCS { get; set; }
    public string? RefNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefType { get; set; }
    public string? TransportType { get; set; }
    public string? ReceivePlace { get; set; }
    public string? datefrom { get; set; }
    public string? dateto { get; set; }
    public string? strLstInvInventoryVerifiedID { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public string? lst_InvVerifiedIDInOut { get; set; }
    public string? lst_InventoryGenBox { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
    public List<InvVerifiedIDInOut>? Lst_Inv_VerifiedIDInOut { get; set; }
    public List<MgInvInventoryGenBox>? Lst_Inv_InventoryGenBox { get; set; }
}

/// <summary>Model canonical Inv_InventoryGenBox.cs (dùng khi xuất theo hộp/thùng sinh sẵn).</summary>
public class MgInvInventoryGenBox
{
    public string? BoxNo { get; set; }
    public string? QR_BoxNo { get; set; }
    public string? GenTimesNo { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductName { get; set; }
    public string? FlagMap { get; set; }
    public string? FlagUsed { get; set; }
    public string? Remark { get; set; }
}

/// <summary>DTO cập nhật BoxNo/PalletNo có trường nullable để tránh ghi đè trắng khi partial update.</summary>
public class MgUpdBoxItem
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? PalletNo { get; set; }
}

public class MgRQ_Inv_InvVerifiedID_ActivateSales : MgWARQBase
{
    public string? IVerifiedIDInOutNo { get; set; }
    public string? IDNo { get; set; }
    public string? OrgID_Product { get; set; }
    public string? ProductCode { get; set; }
    public string? SalesDTime { get; set; }
    public string? OrgID_Customer { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? QtyPlanT { get; set; }
    public string? QtyVerified { get; set; }
    public string? QtyPlan { get; set; }
    public string? PackageDate { get; set; }
    public string? lst_InventoryVerifiedID { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID { get; set; }
}

public class MgRQ_InvID_UpdWarrantyDateStartFromPIN : MgWARQBase
{
    public string? pin { get; set; }
    public string? idNo { get; set; }
    public string? dealerNameUser { get; set; }
    public string? phoneNoUser { get; set; }
    public string? ipAddress { get; set; }
    public string? MapLongitude { get; set; }
    public string? MapLatitude { get; set; }
    public string? UserId { get; set; }
}

public class MgRQ_Map_IDInBox : MgWARQBase
{
    public string? DeviceID { get; set; }
    public string? FlagIsCheckDev { get; set; }
    public string? FlagMerge { get; set; }
    public string? ID_No { get; set; }
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? RefBoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Map_IDInBox { get; set; }
    public MapIDInBox? Map_IDInBox { get; set; }
    public List<MapIDInBox>? Lst_Map_IDInBox { get; set; }
}

public class MgRQ_Map_Block : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Map_Block { get; set; }
    public MapBlock? Map_Block { get; set; }
    public List<MapIDInBox>? Lst_Map_IDInBox { get; set; }
}

public class MgRQ_Map_StampPairHist : MgWARQBase
{
    public string? strRQ_Map_StampPairHist { get; set; }
    public MapStampPairHist? Map_StampPairHist { get; set; }
    public List<MapStampPairHist>? Lst_Map_StampPairHist { get; set; }
}

public class MgRQ_Map_ID_RFId : MgWARQBase
{
    public string? strRQ_Map_ID_RFId { get; set; }
    public string? ShiftCode { get; set; }
    public string? IDNo { get; set; }
    public string? RFId { get; set; }
    public List<MapIDRFId>? Lst_Map_ID_RFId { get; set; }
}

public class MgRQ_InvF_BrokenStamp : MgWARQBase
{
    public string? IF_BSNo { get; set; }
    public string? brokenStampNo { get; set; }
    public string? workShopCode { get; set; }
    public string? invCode { get; set; }
    public string? productCode { get; set; }
    public string? strRQ_InvF_BrokenStamp { get; set; }
    public InvFBrokenStamp? InvF_BrokenStamp { get; set; }
    public List<InvFBrokenStampDtl>? Lst_InvF_BrokenStampDtl { get; set; }
    public List<string>? Lst_IDNo { get; set; }
}

public class MgRQ_Seq_Common : MgWARQBase
{
    public string? SequenceType { get; set; }
    public string? Param_Prefix { get; set; }
    public string? Param_Postfix { get; set; }
}

public class MgRQ_Device : MgWARQBase
{
    public string? DeviceID { get; set; }
    public string? NetworkIDFilter { get; set; }
}

// ============================================================================
// Wave 2: EQRController & QRBrandController RQ DTOs
// ============================================================================

public class MgRQ_Inv_InvVerifiedID_GetStatusQR : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BoxNo { get; set; }
    public string? PalletNo { get; set; }
    public string? ObjectMixCode { get; set; }
    public string? ObjectQRMix { get; set; }
}

public class MgRQ_Mst_NNT : MgWARQBase
{
    public string? MST { get; set; }
    public string? DLCode { get; set; }
    public string? nntKeyword { get; set; }
    public string? Rt_Cols_Mst_NNT { get; set; }
    public MstNNT? Mst_NNT { get; set; }
    public List<MstNNT>? Lst_Mst_NNT { get; set; }
    public List<MstSvInosUser>? Lst_MstSv_Inos_User { get; set; }
    public List<MstSvInosOrg>? Lst_MstSv_Inos_Org { get; set; }
    public MgInos_UserInput? OS_Inos_User { get; set; }
    public MgInos_OrgInput? OS_Inos_Org { get; set; }
    public MgInos_LicOrder? Inos_LicOrder { get; set; }
}

public class MgRQ_Invoice_Invoice : MgWARQBase
{
    public string? invoiceCode { get; set; }
    public string? CustomerCode { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public InvoiceInvoice? Invoice_Invoice { get; set; }
}

public class MgRQ_DVP_Pack_Block_SamePrd : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BlockNo { get; set; }
    public string? BoxNo { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public double? Qty { get; set; }
    public string? strRQ_Pack_Block_SamePrd { get; set; }
    public DvpPackBlockSamePrd? Pack_Block_SamePrd { get; set; }
    public List<DvpPackIdInBox>? Lst_Pack_IDInBox { get; set; }
}

public class MgRQ_DVP_Pack_Block_MixPrd : MgWARQBase
{
    public string? IDNo { get; set; }
    public string? BlockMixNo { get; set; }
    public string? BoxNo { get; set; }
    public string? InvCode { get; set; }
    public string? strRQ_Pack_Block_MixPrd { get; set; }
    public DvpPackBlockMixPrd? Pack_Block_MixPrd { get; set; }
    public List<DvpPackIdInBox>? Lst_Pack_IDInBlockMixPrd { get; set; }
}

public class MgRQ_DVP_Inv_StampGeneral_OutInv : MgWARQBase
{
    public string? MST { get; set; }
    public string? IF_InvOutNo_User { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? InvOutType { get; set; }
    public string? InvCodeOut { get; set; }
    public string? LotNo { get; set; }
    public string? CustomerCode { get; set; }
    public string? InvOutDTime { get; set; }
    public string? Remark { get; set; }
    public string? ProductCode { get; set; }
    public string? AreaCode { get; set; }
    public string? lst_InvStampGeneral { get; set; }
    public string? lst_InvStampGeneralInOut { get; set; }
    public string? lst_InvInventoryGenBox { get; set; }
    public InvVerifiedIDInOut? Inv_StampGeneralInOut { get; set; }
    public List<InvVerifiedIDInOut>? Lst_Inv_StampGeneralInOut { get; set; }
    public List<InvInventoryVerifiedID>? Lst_Inv_StampGeneral { get; set; }
}

public class MgRQ_DVP_InvF_InventoryOut : MgWARQBase
{
    public string? strRQ_InvF_InventoryOut { get; set; }
    public InvFInventoryOut? InvF_InventoryOut { get; set; }
    public List<InvFInventoryOutDtl>? Lst_InvF_InventoryOutDtl { get; set; }
    public List<InvFInventoryOutInstSerial>? Lst_InvF_InventoryOutInstSerial { get; set; }
}

public class MgRQ_InvF_ProductionSession : MgWARQBase
{
    public string? strRQ_InvF_ProductionSession { get; set; }
    public InvFProductionSession? InvF_ProductionSession { get; set; }
    public List<InvFProductionSessionDtl>? Lst_InvF_ProductionSessionDtl { get; set; }
    public List<InvFProductionSessionDtl>? Lst_InvF_ProductionSessionInst { get; set; }
}

public class MgRQ_Map_BlockBySession : MgWARQBase
{
    public string? strRQ_Map_BlockBySession { get; set; }
    public MapBlockBySession? Map_BlockBySession { get; set; }
    public List<MapIdInBlockBySession>? Lst_Map_IDInBlockBySession { get; set; }
}

public class MgRQ_ModeSupporter : MgWARQBase
{
    public string? strRQ_ModeSupporter { get; set; }
    public string? SupporterPassword { get; set; }
    public ModeSupporterConfig? ModeSupporter { get; set; }
}

public class MgRQ_InvF_FrmOut : MgWARQBase
{
    public string? FromDTime { get; set; }
    public string? ToDTime { get; set; }
    public string? FOutStatus { get; set; }
    public string? IF_FONo { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? strRQ_InvF_FrmOut { get; set; }
    public InvFFrmOut? InvF_FrmOut { get; set; }
    public List<InvFFrmOutDtl>? Lst_InvF_FrmOutDtl { get; set; }
}

public class MgRQ_RptSvND_StorePoint : MgWARQBase
{
    public string? UserId { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProgramNoSys { get; set; }
    public RptSvNDStorePoint? RptSvND_StorePoint { get; set; }
}

public class MgRQ_RptSvND_ExchangePoint : MgWARQBase
{
    public string? UserId { get; set; }
    public string? ExchangeNo { get; set; }
    public RptSvNDExchangePoint? RptSvND_ExchangePoint { get; set; }
}

public class MgRQ_Mst_RatingStandard : MgWARQBase
{
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
}

public class MgRQ_RptSvND_ProductRating : MgWARQBase
{
    public string? UserId { get; set; }
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
}

public class MgRQ_RptSvND_RatingTimes : MgWARQBase
{
    public string? UserId { get; set; }
    public string? UserAvatar { get; set; }
    public string? UserName { get; set; }
    public string? RatingNo { get; set; }
    public string? ProductCode { get; set; }
    public string? OrgID_PD { get; set; }
    public double? RatingTotalValue { get; set; }
    public string? Comment { get; set; }
    public string? Remark { get; set; }
    public string? strRatingTimes { get; set; }
    public string? lst_RatingTimesInstStandard { get; set; }
    public RptSvNDRatingTimes? RptSvND_RatingTimes { get; set; }
    public List<RptSvNDRatingTimesInstStandard>? Lst_RptSvND_RatingTimesInstStandard { get; set; }
}

public class MgRQ_ELTS_eTEM_Search : MgWARQBase
{
    public string? URI { get; set; }
    public string? ProdID { get; set; }
    public string? PIN { get; set; }
    public string? Box { get; set; }
    public string? Carton { get; set; }
    public string? tx { get; set; }
    public string? PhoneNumber { get; set; }
    public string? MapLongitude { get; set; }
    public string? MapLatitude { get; set; }
    public string? Location { get; set; }
    public string? FlagIncreaseQueryCount { get; set; }
    public string? UserID { get; set; }
}

public class MgRQ_RptSvND_UserRegisterTopic : MgWARQBase
{
    public string? UserID { get; set; }
}

public class MgRQ_Mst_NotifyUpdVersion : MgWARQBase
{
    public string? NotifyNo { get; set; }
}
