using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class Dashboard : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetRevalidation(System.Web.HttpCacheRevalidation.AllCaches);
            if (IsPostBack) return;
            LoadDashboard();
        }

        void LoadDashboard()
        {
            var role = Security.CurrentRole();
            int userId = Security.CurrentUserId();
            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            string scope = Security.ReceiptMarketScopePredicate();
            string adminExclusion = Security.SuperAdminUserExclusionPredicate("u.UserId");
            string receiptAdminExclusion = Security.SuperAdminUserExclusionPredicate("r.EmployeeUserId");
            var parameters = new System.Collections.Generic.List<SqlParameter>();
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", userId));

            var month = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var today = DateTime.Today;
            string employeeUserFilter = role == "Employee" ? " AND u.UserId=@UserId" : "";

            var todayValue = Convert.ToDecimal(Database.Scalar(
                "SELECT COALESCE(SUM(TotalAmount),0) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.IssueDate>=@Today AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters, new SqlParameter("@Today", today))));
            ltToday.Text = "₹" + todayValue.ToString("N2");
            var monthValue = Convert.ToDecimal(Database.Scalar(
                "SELECT COALESCE(SUM(TotalAmount),0) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.IssueDate>=@Month AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters, new SqlParameter("@Month", month))));
            ltMonth.Text = "₹" + monthValue.ToString("N2");
            var cashValue = Convert.ToDecimal(Database.Scalar(
                "SELECT COALESCE(SUM(TotalAmount),0) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.PaymentMode='Cash' AND r.IssueDate>=@Month AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters, new SqlParameter("@Month", month))));
            ltCash.Text = "₹" + cashValue.ToString("N2");
            var onlineValue = Convert.ToDecimal(Database.Scalar(
                "SELECT COALESCE(SUM(TotalAmount),0) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.PaymentMode<> 'Cash' AND r.IssueDate>=@Month AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters, new SqlParameter("@Month", month))));
            ltOnline.Text = "₹" + onlineValue.ToString("N2");
            ltCount.Text = Convert.ToString(Database.Scalar(
                "SELECT COUNT(*) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.IssueDate>=@Month AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters, new SqlParameter("@Month", month))));
            ltPending.Text = Convert.ToString(Database.Scalar(
                "SELECT COUNT(*) FROM New_Receipts r WHERE r.IsDeleted=0 AND r.Status='Pending' AND " + receiptTypeFilter + scope + receiptAdminExclusion,
                Combine(parameters)));

            var employeeData = Database.Table(
                @"SELECT u.FullName AS EmployeeName,
                         COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.IssueDate>=@Month THEN r.TotalAmount ELSE 0 END),0) AS TotalAmount
                  FROM Users u
                  LEFT JOIN New_Receipts r ON r.EmployeeUserId=u.UserId AND r.IsDeleted=0 AND " + receiptTypeFilter + @"
                  WHERE u.IsActive=1" + employeeUserFilter + scope +
                  adminExclusion +
                  " GROUP BY u.FullName,u.UserId ORDER BY TotalAmount DESC,u.FullName,u.UserId",
                Combine(parameters, new SqlParameter("@Month", month)));
            ViewState["EmployeeMax"] = GetMaxAmount(employeeData);
            gvEmployees.DataSource = employeeData;
            gvEmployees.DataBind();
            ltEmployeeChart.Text = BuildChart(employeeData, "EmployeeName", "Employee");

            var marketData = Database.Table(
                @"SELECT m.MarketName,
                         COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.IssueDate>=@Month THEN r.TotalAmount ELSE 0 END),0) AS TotalAmount
                  FROM Markets m
                  LEFT JOIN New_Receipts r ON r.MarketId=m.MarketId AND r.IsDeleted=0 AND " + receiptTypeFilter + @"
                  WHERE 1=1" + scope + receiptAdminExclusion +
                  " GROUP BY m.MarketName,m.MarketId ORDER BY TotalAmount DESC,m.MarketName,m.MarketId",
                Combine(parameters, new SqlParameter("@Month", month)));
            ViewState["MarketMax"] = GetMaxAmount(marketData);
            gvMarkets.DataSource = marketData;
            gvMarkets.DataBind();
            ltMarketChart.Text = BuildChart(marketData, "MarketName", "Market");

            string recentFrom =
                @" FROM New_Receipts r INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                   INNER JOIN Markets m ON m.MarketId=r.MarketId
                   WHERE r.IsDeleted=0 AND r.Status='Paid' AND " + receiptTypeFilter + scope + receiptAdminExclusion;
            int recentCount = Convert.ToInt32(Database.Scalar(
                "SELECT COUNT_BIG(*)" + recentFrom, Combine(parameters)));
            int lastPageIndex = recentCount == 0 ? 0 : (recentCount - 1) / gvRecent.PageSize;
            if (gvRecent.PageIndex > lastPageIndex)
                gvRecent.PageIndex = lastPageIndex;
            gvRecent.VirtualItemCount = recentCount;
            gvRecent.DataSource = Database.Table(
                @"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,c.FullName AS CustomerName,m.MarketName,
                         r.TotalAmount,r.PaymentMode,r.Status" + recentFrom +
                " ORDER BY r.IssueDate DESC,r.ReceiptId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
                Combine(parameters,
                    new SqlParameter("@Offset", gvRecent.PageIndex * gvRecent.PageSize),
                    new SqlParameter("@PageSize", gvRecent.PageSize)));
            gvRecent.DataBind();
            FindDashboardControl<System.Web.UI.WebControls.Label>("lblRecentPageInfo").Text =
                string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "Page {0} of {1} - {2} receipts",
                    recentCount == 0 ? 0 : gvRecent.PageIndex + 1,
                    recentCount == 0 ? 0 : lastPageIndex + 1, recentCount);
        }

        SqlParameter[] Combine(System.Collections.Generic.List<SqlParameter> parameters, params SqlParameter[] extras)
        {
            var values = new System.Collections.Generic.List<SqlParameter>();
            values.AddRange(parameters);
            values.AddRange(extras);
            return values.ToArray();
        }

        decimal GetMaxAmount(DataTable table)
        {
            decimal max = 0m;
            foreach (DataRow row in table.Rows)
            {
                decimal amount = Convert.ToDecimal(row["TotalAmount"]);
                if (amount > max) max = amount;
            }
            return max;
        }

        T FindDashboardControl<T>(string id) where T : System.Web.UI.Control
        {
            var content = Master.FindControl("MainContent");
            var control = content == null ? null : content.FindControl(id) as T;
            if (control == null)
                throw new InvalidOperationException("The page control '" + id + "' was not found.");
            return control;
        }

        string BuildChart(DataTable table, string labelColumn, string chartType)
        {
            if (table.Rows.Count == 0)
                return "<p class=\"muted\">No collection recorded this month.</p>";

            decimal max = GetMaxAmount(table);
            var html = new System.Text.StringBuilder();
            html.Append("<div class=\"collection-chart\">");
            foreach (DataRow row in table.Rows)
            {
                decimal amount = Convert.ToDecimal(row["TotalAmount"]);
                int width = max <= 0m ? 0 : Math.Max(3, (int)Math.Round(amount / max * 100m));
                string label = Convert.ToString(row[labelColumn]);
                html.Append("<div class=\"collection-chart-row\"><div class=\"collection-chart-label\">")
                    .Append(System.Web.HttpUtility.HtmlEncode(label))
                    .Append("</div><div class=\"collection-chart-track\"><span class=\"")
                    .Append(chartType == "Employee" ? "employee-fill" : "market-fill")
                    .Append("\" style=\"width:")
                    .Append(width)
                    .Append("%\"></span></div><strong>₹")
                    .Append(amount.ToString("N2"))
                    .Append("</strong></div>");
            }
            html.Append("</div>");
            return html.ToString();
        }

        protected void gvEmployees_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var row = (DataRowView)e.Row.DataItem;
            decimal amount = Convert.ToDecimal(row["TotalAmount"]);
            decimal max = ViewState["EmployeeMax"] == null ? amount : Convert.ToDecimal(ViewState["EmployeeMax"]);
            int width = max <= 0m ? 0 : Math.Max(4, (int)Math.Round(amount / max * 100m));
            ((Literal)e.Row.FindControl("ltEmployeeAmount")).Text = "₹" + amount.ToString("N2");
            ((Literal)e.Row.FindControl("ltEmployeeBar")).Text =
                "<span class=\"bar-fill employee-fill\" style=\"width:" + width + "%\"></span>";
        }

        protected void gvMarkets_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var row = (DataRowView)e.Row.DataItem;
            decimal amount = Convert.ToDecimal(row["TotalAmount"]);
            decimal max = ViewState["MarketMax"] == null ? amount : Convert.ToDecimal(ViewState["MarketMax"]);
            int width = max <= 0m ? 0 : Math.Max(4, (int)Math.Round(amount / max * 100m));
            ((Literal)e.Row.FindControl("ltMarketAmount")).Text = "₹" + amount.ToString("N2");
            ((Literal)e.Row.FindControl("ltMarketBar")).Text =
                "<span class=\"bar-fill market-fill\" style=\"width:" + width + "%\"></span>";
        }

        protected void gvRecent_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvRecent.PageIndex = e.NewPageIndex;
            LoadDashboard();
        }
    }
}
