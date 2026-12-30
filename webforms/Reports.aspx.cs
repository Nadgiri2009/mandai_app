using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Globalization;

namespace MandaiSystem
{
    public partial class Reports : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanViewReports())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Reports", null,
                    "Unauthorized attempt to view reports.", null, null, false,
                    "Report.View is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!IsPostBack)
            {
                txtTo.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtFrom.Text = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
                LoadRoles();
                LoadMarkets();
            }
        }

        void LoadMarkets()
        {
            var marketFilter = FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlMarket");
            marketFilter.Items.Clear();
            marketFilter.Items.Add(new System.Web.UI.WebControls.ListItem("All authorized markets", ""));
            string sql = "SELECT MarketId,MarketName FROM dbo.Markets";
            var parameters = new List<SqlParameter>();
            if (Security.IsMarketScopedRole())
            {
                sql += @" WHERE IsActive=1 AND MarketId IN (
                    SELECT MarketId FROM dbo.EmployeeMarketAssignment
                    WHERE UserId=@UserId AND IsActive=1
                      AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                      AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));
            }
            sql += " ORDER BY MarketName,MarketId";
            foreach (DataRow row in Database.Table(sql, parameters.ToArray()).Rows)
                marketFilter.Items.Add(new System.Web.UI.WebControls.ListItem(
                    Convert.ToString(row["MarketName"]), Convert.ToString(row["MarketId"])));
        }

        void LoadRoles()
        {
            ddlRole.Items.Clear();
            ddlRole.Items.Add(new System.Web.UI.WebControls.ListItem("All employee roles", ""));
            string sql = "SELECT RoleName FROM dbo.Roles WHERE IsActive=1";
            if (Security.IsMarketScopedRole())
                sql += " AND RoleName IN ('Employee','Market Officer')";
            sql += " AND RoleName<> 'SuperAdmin' ORDER BY RoleName";
            foreach (DataRow row in Database.Table(sql).Rows)
                ddlRole.Items.Add(new System.Web.UI.WebControls.ListItem(
                    Convert.ToString(row["RoleName"]), Convert.ToString(row["RoleName"])));
        }

        bool TryBuildReportFilters(out string filters, out List<SqlParameter> parameters, out string error)
        {
            filters = null;
            parameters = new List<SqlParameter>();
            error = null;
            DateTime from, to;
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out to))
            {
                error = "Select valid start and end dates.";
                return false;
            }
            if (from > to)
            {
                error = "Start date must not be after the end date.";
                return false;
            }
            parameters.Add(new SqlParameter("@From", from));
            parameters.Add(new SqlParameter("@To", to.AddDays(1)));

            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            string scope = Security.ReceiptMarketScopePredicate();
            string adminExclusion = Security.SuperAdminUserExclusionPredicate("r.EmployeeUserId");
            filters = " WHERE r.IsDeleted=0 AND r.IssueDate>=@From AND r.IssueDate<@To AND " +
                receiptTypeFilter + scope + adminExclusion;
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));

            string marketIdValue =
                FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlMarket").SelectedValue;
            if (!string.IsNullOrEmpty(marketIdValue))
            {
                int marketId;
                if (!int.TryParse(marketIdValue, out marketId) ||
                    !Security.CanAccessMarket(marketId))
                {
                    error = "You are not authorized to report on that market.";
                    return false;
                }
                filters += " AND r.MarketId=@MarketId";
                parameters.Add(new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId });
            }

            if (!string.IsNullOrEmpty(ddlRole.SelectedValue))
            {
                filters += @" AND EXISTS (
                    SELECT 1 FROM dbo.Users ru
                    INNER JOIN dbo.Roles rr ON rr.RoleId=ru.RoleId
                    WHERE ru.UserId=r.EmployeeUserId AND rr.RoleName=@RoleName)";
                parameters.Add(new SqlParameter("@RoleName", SqlDbType.NVarChar, 50)
                {
                    Value = ddlRole.SelectedValue
                });
            }

            string reportType =
                FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlReportType").SelectedValue;
            switch (reportType)
            {
                case "cash":
                    filters += " AND r.Status='Paid' AND r.PaymentMode='Cash'";
                    break;
                case "online":
                    filters += " AND r.Status='Paid' AND r.PaymentMode IS NOT NULL AND r.PaymentMode<>'Cash'";
                    break;
                case "pending":
                    filters += " AND r.Status='Pending'";
                    break;
                default:
                    filters += " AND r.Status='Paid'";
                    break;
            }

            return true;
        }

        bool TryBuildReportQuery(out string sql, out List<SqlParameter> parameters, out string error)
        {
            string filters;
            if (!TryBuildReportFilters(out filters, out parameters, out error))
            {
                sql = null;
                return false;
            }

            string joins = "";
            string summary;
            string groupBy;
            string orderBy;
            switch (ddlGroup.SelectedValue)
            {
                case "employee":
                    joins = " INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId";
                    summary = "u.FullName";
                    groupBy = "u.FullName,u.UserId";
                    orderBy = "TotalAmount DESC,u.FullName,u.UserId";
                    break;
                case "market":
                    joins = " INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId";
                    summary = "m.MarketName";
                    groupBy = "m.MarketName,m.MarketId";
                    orderBy = "TotalAmount DESC,m.MarketName,m.MarketId";
                    break;
                case "type":
                    joins = " INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId";
                    summary = "rt.TypeName";
                    groupBy = "rt.TypeName,rt.ReceiptTypeId";
                    orderBy = "TotalAmount DESC,rt.TypeName,rt.ReceiptTypeId";
                    break;
                case "month":
                    summary = "CONVERT(varchar(7),r.IssueDate,120)";
                    groupBy = "CONVERT(varchar(7),r.IssueDate,120)";
                    orderBy = "SummaryKey";
                    break;
                default:
                    summary = "CONVERT(varchar(10),r.IssueDate,23)";
                    groupBy = "CONVERT(varchar(10),r.IssueDate,23)";
                    orderBy = "SummaryKey";
                    break;
            }

            string amount =
                FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlReportType").SelectedValue == "pending"
                    ? "COALESCE(r.RemainingPendingAmount,r.TotalAmount)"
                    : "r.TotalAmount";

            sql = @"SELECT " + summary + @" AS SummaryKey,
                           COALESCE(SUM(" + amount + @"),0) AS TotalAmount,
                           COUNT_BIG(*) AS ReceiptCount,
                           COALESCE(SUM(r.BaseAmount),0) AS BaseAmount,
                           COALESCE(SUM(r.CGSTAmount),0) AS CGSTAmount,
                           COALESCE(SUM(r.SGSTAmount),0) AS SGSTAmount,
                           COALESCE(SUM(r.ParvanaFeeAmount),0) AS ParvanaAmount
                    FROM dbo.New_Receipts r" + joins + filters +
                    " GROUP BY " + groupBy + " ORDER BY " + orderBy;
            return true;
        }

        DataTable LoadCollectionReport()
        {
            string sql, error;
            List<SqlParameter> parameters;
            if (!TryBuildReportQuery(out sql, out parameters, out error))
                throw new InvalidOperationException(error);
            return Database.Table(sql, parameters.ToArray());
        }

        protected void btnRun_Click(object sender, EventArgs e)
        {
            if (!Security.CanViewReports())
                return;
            try
            {
                DataTable collection = LoadCollectionReport();
                gvCollection.PageIndex = 0;
                gvCollection.DataSource = collection;
                gvCollection.DataBind();

                string gstSql;
                string gstError;
                List<SqlParameter> gstParameters;
                if (!TryBuildGstQuery(out gstSql, out gstParameters, out gstError))
                {
                    lblMessage.Text = gstError;
                    return;
                }
                gvGst.DataSource = Database.Table(gstSql, gstParameters.ToArray());
                gvGst.DataBind();
                lblMessage.CssClass = "muted";
                lblMessage.Text = collection.Rows.Count.ToString(CultureInfo.InvariantCulture) +
                    " report rows.";
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not load report: " + ex.Message;
            }
        }

        bool TryBuildGstQuery(out string sql, out List<SqlParameter> parameters, out string error)
        {
            string filters;
            if (!TryBuildReportFilters(out filters, out parameters, out error))
            {
                sql = null;
                return false;
            }
            sql = @"SELECT COALESCE(SUM(r.BaseAmount),0) AS BaseAmount,
                           COALESCE(SUM(r.CGSTAmount),0) AS CGSTAmount,
                           COALESCE(SUM(r.SGSTAmount),0) AS SGSTAmount,
                           COALESCE(SUM(r.ParvanaFeeAmount),0) AS ParvanaAmount
                    FROM dbo.New_Receipts r
                    " + filters;
            return true;
        }

        T FindReportControl<T>(string id) where T : System.Web.UI.Control
        {
            var content = Master.FindControl("MainContent");
            var control = content == null ? null : content.FindControl(id) as T;
            if (control == null)
                throw new InvalidOperationException("The page control '" + id + "' was not found.");
            return control;
        }

        protected void gvCollection_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            if (!Security.CanViewReports())
                return;
            gvCollection.PageIndex = e.NewPageIndex;
            try
            {
                gvCollection.DataSource = LoadCollectionReport();
                gvCollection.DataBind();
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not load report: " + ex.Message;
            }
        }

        protected void btnExportPdf_Click(object sender, EventArgs e)
        {
            ExportReport(true);
        }

        protected void btnExportExcel_Click(object sender, EventArgs e)
        {
            ExportReport(false);
        }

        void ExportReport(bool asPdf)
        {
            if (!Security.CanViewReports())
                return;
            try
            {
                DataTable rows = LoadCollectionReport();
                byte[] bytes;
                string fileName;
                if (asPdf)
                {
                    bytes = ReceiptPdfGenerator.GenerateCollectionSummaryReport(
                        rows,
                        FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlReportType").SelectedItem.Text,
                        ddlGroup.SelectedItem == null ? "Date" : ddlGroup.SelectedItem.Text,
                        txtFrom.Text, txtTo.Text,
                        "Market: " + FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlMarket").SelectedItem.Text +
                        "; Employee role: " + (ddlRole.SelectedItem == null || string.IsNullOrEmpty(ddlRole.SelectedValue)
                            ? "All employee roles" : ddlRole.SelectedItem.Text));
                    fileName = "Mandai-Report.pdf";
                    Response.ContentType = "application/pdf";
                }
                else
                {
                    bytes = ExcelMasterService.WriteWorkbook("Report",
                        new[] { "Summary", "Amount", "Receipt Count", "Base Amount",
                            "CGST", "SGST", "Parvana Fee" },
                        new CollectionReportDataProvider(rows).GetRows());
                    fileName = "Mandai-Report.xlsx";
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                }
                AuditLogger.Write(Context, "EXPORT", "Report", fileName,
                    "Filtered collection report exported.", null,
                    new System.Collections.Generic.Dictionary<string, object>
                    {
                        { "reportType", FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlReportType").SelectedValue },
                        { "group", ddlGroup.SelectedValue },
                        { "marketId", FindReportControl<System.Web.UI.WebControls.DropDownList>("ddlMarket").SelectedValue },
                        { "employeeRole", ddlRole.SelectedValue },
                        { "from", txtFrom.Text },
                        { "to", txtTo.Text },
                        { "rowCount", rows.Rows.Count }
                    }, true, null);
                Response.Clear();
                Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
                Response.BinaryWrite(bytes);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not export report: " + ex.Message;
            }
        }

        sealed class CollectionReportDataProvider
        {
            readonly DataTable table;
            public CollectionReportDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetRows()
            {
                decimal totalAmount = 0m;
                long receiptCount = 0;
                decimal baseAmount = 0m;
                decimal cgstAmount = 0m;
                decimal sgstAmount = 0m;
                decimal parvanaAmount = 0m;
                foreach (DataRow row in table.Rows)
                {
                    totalAmount += Convert.ToDecimal(row["TotalAmount"], CultureInfo.InvariantCulture);
                    receiptCount += Convert.ToInt64(row["ReceiptCount"], CultureInfo.InvariantCulture);
                    baseAmount += Convert.ToDecimal(row["BaseAmount"], CultureInfo.InvariantCulture);
                    cgstAmount += Convert.ToDecimal(row["CGSTAmount"], CultureInfo.InvariantCulture);
                    sgstAmount += Convert.ToDecimal(row["SGSTAmount"], CultureInfo.InvariantCulture);
                    parvanaAmount += Convert.ToDecimal(row["ParvanaAmount"], CultureInfo.InvariantCulture);
                    yield return new object[]
                    {
                        row["SummaryKey"], row["TotalAmount"], row["ReceiptCount"],
                        row["BaseAmount"], row["CGSTAmount"], row["SGSTAmount"], row["ParvanaAmount"]
                    };
                }
                yield return new object[]
                {
                    "TOTAL", totalAmount, receiptCount, baseAmount,
                    cgstAmount, sgstAmount, parvanaAmount
                };
            }
        }
    }
}
