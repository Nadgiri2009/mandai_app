using System;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class Site : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            ltUserName.Text = Security.CurrentName();
            ltRole.Text = Security.CurrentRole();
            var dashboardNav = FindControl("DashboardNav") as HyperLink;
            var masterManagementNav = FindControl("MasterManagementNav") as HyperLink;
            var employeesNav = FindControl("EmployeesNav") as HyperLink;
            var marketsNav = FindControl("MarketsNav") as HyperLink;
            var receiptTypesNav = FindControl("ReceiptTypesNav") as HyperLink;
            var gstConfigurationNav = FindControl("GstConfigurationNav") as HyperLink;
            var otaGaleFeeNav = FindControl("OtaGaleFeeNav") as HyperLink;
            var pethMasterNav = FindControl("PethMasterNav") as HyperLink;
            var galeMasterNav = FindControl("GaleMasterNav") as HyperLink;
            var otaMasterNav = FindControl("OtaMasterNav") as HyperLink;
            var zoneMasterNav = FindControl("ZoneMasterNav") as HyperLink;
            var excelDataManagementNav = FindControl("ExcelDataManagementNav") as HyperLink;
            var rolePermissionsNav = FindControl("RolePermissionsNav") as HyperLink;
            var receiptFieldConfigurationNav = FindControl("ReceiptFieldConfigurationNav") as HyperLink;
            var receiptNav = FindControl("ReceiptNav") as HyperLink;
            var receiptsNav = FindControl("ReceiptsNav") as HyperLink;
            var customersNav = FindControl("CustomersNav") as HyperLink;
            var reportsNav = FindControl("ReportsNav") as HyperLink;
            var auditLogsNav = FindControl("AuditLogsNav") as HyperLink;
            bool canManageRates = Security.CanManageRates();
            bool canManageMasterData = Security.CanManageMasterData();
            bool canManageUsers = Security.CanManageUsers();
            bool canManageMarkets = Security.HasPermission("Market.Manage");
            bool canManagePermissions = Security.CanManagePermissions();
            bool canManageReceiptFields = Security.CanManageReceiptFields();
            SetVisible(employeesNav, canManageUsers);
            SetVisible(marketsNav, canManageMarkets);
            SetVisible(receiptTypesNav, canManageRates);
            SetVisible(gstConfigurationNav, canManageRates);
            SetVisible(otaGaleFeeNav, canManageRates);
            SetVisible(pethMasterNav, canManageMasterData);
            SetVisible(galeMasterNav, canManageMasterData);
            SetVisible(otaMasterNav, canManageMasterData);
            SetVisible(zoneMasterNav, canManageMasterData);
            SetVisible(excelDataManagementNav, canManageMasterData);
            MasterNav.Visible = canManageUsers || canManageMarkets || canManageRates ||
                canManageMasterData || canManageReceiptFields || canManagePermissions;
            if (masterManagementNav != null)
            {
                if (canManageUsers)
                    masterManagementNav.NavigateUrl = "~/Masters.aspx?section=employees";
                else if (canManageMarkets)
                    masterManagementNav.NavigateUrl = "~/Masters.aspx?section=markets";
                else if (canManageRates)
                    masterManagementNav.NavigateUrl = "~/Masters.aspx?section=types";
                else if (canManageMasterData)
                    masterManagementNav.NavigateUrl = "~/MasterData.aspx?section=Peth";
                else if (canManagePermissions)
                    masterManagementNav.NavigateUrl = "~/RolePermissions.aspx";
                else if (canManageReceiptFields)
                    masterManagementNav.NavigateUrl = "~/ReceiptFieldConfiguration.aspx";
            }
            AuditNav.Visible = Security.CanViewAudit();
            SetVisible(rolePermissionsNav, Security.CanManagePermissions());
            SetVisible(receiptFieldConfigurationNav, Security.CanManageReceiptFields());
            SetVisible(receiptNav, Security.CanCreateReceipt());
            SetVisible(receiptsNav, Security.CanViewReceipts());
            SetVisible(customersNav, canManageMasterData);
            SetVisible(reportsNav, Security.CanViewReports());

            string page = VirtualPathUtility.GetFileName(Request.Path);
            SetActive(dashboardNav, page == "Dashboard.aspx");
            SetActive(receiptNav, page == "NewReceipt.aspx");
            SetActive(receiptsNav, page == "Receipts.aspx");
            SetActive(reportsNav, page == "Reports.aspx");
            SetActive(customersNav, page == "Customers.aspx");
            SetActive(auditLogsNav, page == "AuditLogs.aspx");
            SetActive(rolePermissionsNav, page == "RolePermissions.aspx");
            SetActive(receiptFieldConfigurationNav, page == "ReceiptFieldConfiguration.aspx");
            if (page == "Masters.aspx")
            {
                string section = Convert.ToString(Request.QueryString["section"]);
                if (IsPostBack && Request.Form["ctl00$MainContent$ddlSection"] != null)
                    section = Request.Form["ctl00$MainContent$ddlSection"];
                SetActive(employeesNav, section == "employees");
                SetActive(marketsNav, section == "markets");
                SetActive(receiptTypesNav, section == "types");
                SetActive(gstConfigurationNav, section == "gst");
                SetActive(otaGaleFeeNav, section == "ota-gale-fee");
            }
            else if (page == "MasterData.aspx")
            {
                string section = Convert.ToString(Request.QueryString["section"]);
                SetActive(pethMasterNav, section == "Peth");
                SetActive(galeMasterNav, section == "Gale");
                SetActive(otaMasterNav, section == "Ota");
                SetActive(zoneMasterNav, section == "Zone");
                SetActive(excelDataManagementNav, section == "Market2");
            }
        }

        static void SetVisible(HyperLink link, bool visible)
        {
            if (link != null) link.Visible = visible;
        }

        static void SetActive(HyperLink link, bool active)
        {
            if (link == null) return;
            link.CssClass = active ? "active" : "";
            if (active)
                link.Attributes["aria-current"] = "page";
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "LOGOUT", "User", Security.CurrentUserId().ToString(),
                "User signed out.", null, null, true, null);
            Session.Clear();
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx");
        }
    }
}
