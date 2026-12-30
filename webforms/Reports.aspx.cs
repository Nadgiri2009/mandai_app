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
            }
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

        bool TryBuildReportQuery(out string sql, out List<SqlParameter> parameters, out string error)
        {
            sql = null;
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
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));

            string roleFilter = "";
            if (!string.IsNullOrEmpty(ddlRole.SelectedValue))
            {
                roleFilter = @" AND EXISTS (
                    SELECT 1 FROM dbo.Users ru
                    INNER JOIN dbo.Roles rr ON rr.RoleId=ru.RoleId
                    WHERE ru.UserId=r.EmployeeUserId AND rr.RoleName=@RoleName)";
                parameters.Add(new SqlParameter("@RoleName", SqlDbType.NVarChar, 50)
                {
                    Value = ddlRole.SelectedValue
                });
            }

            if (ddlGroup.SelectedValue == "employee")
                sql = @"SELECT u.FullName AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM dbo.New_Receipts r
                        INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " +
                        receiptTypeFilter + scope + adminExclusion + roleFilter +
                        " GROUP BY u.FullName,u.UserId ORDER BY TotalAmount DESC";
            else if (ddlGroup.SelectedValue == "market")
                sql = @"SELECT m.MarketName AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM dbo.New_Receipts r
                        INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
                        INNER JOIN dbo.Users ru ON ru.UserId=r.EmployeeUserId
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " +
                        receiptTypeFilter + scope + adminExclusion + roleFilter +
                        " GROUP BY m.MarketName ORDER BY TotalAmount DESC";
            else
                sql = @"SELECT CONVERT(varchar(10),r.IssueDate,23) AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM dbo.New_Receipts r
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " +
                        receiptTypeFilter + scope + adminExclusion + roleFilter +
                        " GROUP BY CONVERT(varchar(10),r.IssueDate,23) ORDER BY SummaryKey";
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
            string unusedSql;
            if (!TryBuildReportQuery(out unusedSql, out parameters, out error))
            {
                sql = null;
                return false;
            }
            DateTime from, to;
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out to))
            {
                sql = null;
                error = "Select valid start and end dates.";
                return false;
            }
            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            string scope = Security.ReceiptMarketScopePredicate();
            string adminExclusion = Security.SuperAdminUserExclusionPredicate("r.EmployeeUserId");
            string roleFilter = "";
            if (!string.IsNullOrEmpty(ddlRole.SelectedValue))
            {
                roleFilter = @" AND EXISTS (
                    SELECT 1 FROM dbo.Users ru
                    INNER JOIN dbo.Roles rr ON rr.RoleId=ru.RoleId
                    WHERE ru.UserId=r.EmployeeUserId AND rr.RoleName=@RoleName)";
            }
            sql = @"SELECT COALESCE(SUM(r.BaseAmount),0) AS BaseAmount,
                           COALESCE(SUM(r.CGSTAmount),0) AS CGSTAmount,
                           COALESCE(SUM(r.SGSTAmount),0) AS SGSTAmount,
                           COALESCE(SUM(r.ParvanaFeeAmount),0) AS ParvanaAmount
                    FROM dbo.New_Receipts r
                    WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " +
                    receiptTypeFilter + scope + adminExclusion + roleFilter;
            return true;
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
                        rows, ddlGroup.SelectedItem == null ? "Date" : ddlGroup.SelectedItem.Text,
                        txtFrom.Text, txtTo.Text);
                    fileName = "Mandai-Report.pdf";
                    Response.ContentType = "application/pdf";
                }
                else
                {
                    bytes = ExcelMasterService.WriteWorkbook("Report",
                        new[] { "Summary", "Amount", "Receipt Count" },
                        new CollectionReportDataProvider(rows).GetRows());
                    fileName = "Mandai-Report.xlsx";
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                }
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
                foreach (DataRow row in table.Rows)
                    yield return new object[]
                    {
                        row["SummaryKey"], row["TotalAmount"], row["ReceiptCount"]
                    };
            }
        }
    }
}
