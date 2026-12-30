using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class AuditLogs : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!IsAdministrator())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "AuditLogs", null,
                    "Unauthorized attempt to open audit logs.", null, null, false,
                    "Administrator role required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                LoadFilterOptions();
                LoadReceiptActivityFilterOptions();
                txtReceiptTo.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                txtReceiptFrom.Text = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                LoadLogs();
            }
        }

        static bool IsAdministrator()
        {
            return Security.CanViewAudit();
        }

        void LoadFilterOptions()
        {
            ddlEmployee.Items.Clear();
            ddlEmployee.Items.Add(new ListItem("All employees", ""));
            string employeeSql =
                @"SELECT u.UserId,COALESCE(MAX(a.UserNameSnapshot),u.FullName) AS DisplayName
                  FROM Users u
                  LEFT JOIN AuditLogs a ON a.UserId=u.UserId
                  WHERE COALESCE(a.UserNameSnapshot,u.FullName) IS NOT NULL";
            employeeSql += Security.SuperAdminUserExclusionPredicate("u.UserId")
                .Replace(" AND NOT EXISTS", " AND NOT EXISTS");
            var employeeParameters = new List<SqlParameter>();
            if (Security.IsMarketScopedRole())
            {
                employeeSql += " AND u.UserId=@CurrentUserId";
                employeeParameters.Add(new SqlParameter("@CurrentUserId", Security.CurrentUserId()));
            }
            employeeSql +=
                @" GROUP BY u.UserId,u.FullName
                  ORDER BY DisplayName";
            foreach (DataRow row in Database.Table(employeeSql, employeeParameters.ToArray()).Rows)
            {
                string userId = Convert.ToString(row["UserId"]);
                if (!string.IsNullOrEmpty(userId))
                    ddlEmployee.Items.Add(new ListItem(Convert.ToString(row["DisplayName"]), userId));
            }

            LoadDistinctFilter(ddlModule, "ModuleName", "All modules");
            LoadDistinctFilter(ddlAction, "Action", "All actions");
        }

        static void LoadDistinctFilter(DropDownList list, string columnName, string allText)
        {
            list.Items.Clear();
            list.Items.Add(new ListItem(allText, ""));
            string sql = "SELECT DISTINCT " + columnName + " FROM dbo.AuditLogs " +
                "WHERE NULLIF(LTRIM(RTRIM(" + columnName + ")),N'') IS NOT NULL ORDER BY " + columnName;
            foreach (DataRow row in Database.Table(sql).Rows)
                list.Items.Add(new ListItem(Convert.ToString(row[0]), Convert.ToString(row[0])));
        }

        void LoadReceiptActivityFilterOptions()
        {
            string scope = Security.ReceiptMarketScopePredicate();
            string visibleTypes = Security.ReceiptTypeVisibilityPredicate();
            string adminExclusion = Security.SuperAdminUserExclusionPredicate("r.EmployeeUserId");
            var parameters = Security.IsMarketScopedRole()
                ? new[] { new SqlParameter("@UserId", Security.CurrentUserId()) }
                : new SqlParameter[0];
            BindMultiSelect(lstReceiptEmployees,
                @"SELECT DISTINCT u.UserId, u.FullName
                  FROM dbo.New_Receipts r
                  INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
                  WHERE r.IsDeleted=0 AND " + visibleTypes + scope + adminExclusion + " ORDER BY u.FullName",
                "UserId", "FullName", parameters);
            BindMultiSelect(lstReceiptMarkets,
                @"SELECT DISTINCT m.MarketId,m.MarketName
                  FROM dbo.New_Receipts r
                  INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
                  WHERE r.IsDeleted=0 AND " + visibleTypes + scope + adminExclusion + " ORDER BY m.MarketName",
                "MarketId", "MarketName", parameters);
            BindMultiSelect(lstReceiptTypes,
                @"SELECT DISTINCT rt.ReceiptTypeId,rt.TypeName
                  FROM dbo.New_Receipts r
                  INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  WHERE r.IsDeleted=0 AND " + visibleTypes + scope + adminExclusion + " ORDER BY rt.TypeName",
                "ReceiptTypeId", "TypeName", parameters);
            BindMultiSelect(lstReceiptModes,
                @"SELECT DISTINCT r.PaymentMode,
                         CASE WHEN r.PaymentMode='Cash' THEN 'Cash'
                              ELSE 'Online - ' + r.PaymentMode END AS DisplayName
                  FROM dbo.New_Receipts r
                  WHERE r.IsDeleted=0 AND NULLIF(LTRIM(RTRIM(r.PaymentMode)),'') IS NOT NULL
                    AND " + visibleTypes + scope + adminExclusion + " ORDER BY DisplayName",
                "PaymentMode", "DisplayName", parameters);
            BindMultiSelect(lstReceiptStatuses,
                @"SELECT DISTINCT r.Status,r.Status AS DisplayName
                  FROM dbo.New_Receipts r
                  WHERE r.IsDeleted=0 AND NULLIF(LTRIM(RTRIM(r.Status)),'') IS NOT NULL
                    AND " + visibleTypes + scope + adminExclusion + " ORDER BY DisplayName",
                "Status", "DisplayName", parameters);
        }

        static void BindMultiSelect(ListBox list, string sql, string valueField, string textField,
            params SqlParameter[] parameters)
        {
            list.DataSource = Database.Table(sql, parameters);
            list.DataValueField = valueField;
            list.DataTextField = textField;
            list.DataBind();
        }

        bool TryBuildReceiptActivityQuery(
            out string sql, out List<SqlParameter> parameters, out string error)
        {
            sql = null;
            parameters = new List<SqlParameter>();
            error = null;
            DateTime from = DateTime.MinValue;
            DateTime to = DateTime.MinValue;
            if (!string.IsNullOrWhiteSpace(txtReceiptFrom.Text) &&
                !DateTime.TryParseExact(txtReceiptFrom.Text, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out from))
            {
                error = "Select a valid receipt start date.";
                return false;
            }
            if (!string.IsNullOrWhiteSpace(txtReceiptTo.Text) &&
                !DateTime.TryParseExact(txtReceiptTo.Text, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
            {
                error = "Select a valid receipt end date.";
                return false;
            }
            if (!string.IsNullOrWhiteSpace(txtReceiptFrom.Text) &&
                !string.IsNullOrWhiteSpace(txtReceiptTo.Text) && from > to)
            {
                error = "Receipt start date must not be after the end date.";
                return false;
            }

            string where = " WHERE r.IsDeleted=0";
            where += " AND " + Security.ReceiptTypeVisibilityPredicate();
            where += Security.ReceiptMarketScopePredicate();
            where += Security.SuperAdminUserExclusionPredicate("r.EmployeeUserId");
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));
            if (!string.IsNullOrWhiteSpace(txtReceiptFrom.Text))
            {
                where += " AND r.IssueDate>=@ReceiptFrom";
                parameters.Add(new SqlParameter("@ReceiptFrom", from));
            }
            if (!string.IsNullOrWhiteSpace(txtReceiptTo.Text))
            {
                where += " AND r.IssueDate<@ReceiptTo";
                parameters.Add(new SqlParameter("@ReceiptTo", to.AddDays(1)));
            }

            AppendMultiSelectFilter(lstReceiptEmployees, "r.EmployeeUserId", "@Employee",
                true, ref where, parameters);
            AppendMultiSelectFilter(lstReceiptMarkets, "r.MarketId", "@Market",
                true, ref where, parameters);
            AppendMultiSelectFilter(lstReceiptTypes, "r.ReceiptTypeId", "@ReceiptType",
                true, ref where, parameters);
            AppendMultiSelectFilter(lstReceiptModes, "r.PaymentMode", "@PaymentMode",
                false, ref where, parameters);
            AppendMultiSelectFilter(lstReceiptStatuses, "r.Status", "@ReceiptStatus",
                false, ref where, parameters);

            sql = @"SELECT u.FullName AS EmployeeName,u.UserId AS EmployeeUserId,
                           m.MarketName,rt.TypeName AS ReceiptType,
                           r.PaymentMode,r.Status AS ReceiptStatus,COUNT_BIG(*) AS ReceiptCount,
                           SUM(r.TotalAmount) AS TotalAmount,
                           SUM(COALESCE(r.AmountReceived,0)) AS AmountReceived,
                           SUM(COALESCE(r.RemainingPendingAmount,0)) AS OutstandingAmount
                    FROM dbo.New_Receipts r
                    INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
                    INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
                    INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId" +
                    where +
                    @" GROUP BY u.FullName,u.UserId,m.MarketName,rt.TypeName,r.PaymentMode,r.Status
                       ORDER BY u.FullName,u.UserId,m.MarketName,rt.TypeName,r.PaymentMode,r.Status";
            return true;
        }

        static void AppendMultiSelectFilter(ListBox list, string column, string parameterPrefix,
            bool integerValues, ref string where, List<SqlParameter> parameters)
        {
            var names = new List<string>();
            int selectedIndex = 0;
            foreach (ListItem item in list.Items)
            {
                if (!item.Selected) continue;
                string name = parameterPrefix + selectedIndex.ToString(CultureInfo.InvariantCulture);
                names.Add(name);
                if (integerValues)
                {
                    int value;
                    if (!int.TryParse(item.Value, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out value))
                        throw new InvalidOperationException("An audit report filter contains an invalid identifier.");
                    parameters.Add(new SqlParameter(name, SqlDbType.Int) { Value = value });
                }
                else
                {
                    parameters.Add(new SqlParameter(name, SqlDbType.VarChar, 50)
                    {
                        Value = item.Value
                    });
                }
                selectedIndex++;
            }
            if (names.Count > 0)
                where += " AND " + column + " IN (" + string.Join(",", names) + ")";
        }

        protected void btnRunReceiptActivity_Click(object sender, EventArgs e)
        {
            if (!Security.CanViewAudit()) return;
            gvReceiptActivity.PageIndex = 0;
            ShowReceiptActivity();
        }

        void ShowReceiptActivity()
        {
            string sql;
            string error;
            List<SqlParameter> parameters;
            if (!TryBuildReceiptActivityQuery(out sql, out parameters, out error))
            {
                lblReceiptActivityMessage.CssClass = "error";
                lblReceiptActivityMessage.Text = error;
                gvReceiptActivity.DataSource = null;
                gvReceiptActivity.DataBind();
                return;
            }

            DataTable rows = Database.Table(sql, parameters.ToArray());
            gvReceiptActivity.DataSource = rows;
            gvReceiptActivity.DataBind();
            lblReceiptActivityMessage.CssClass = "muted";
            lblReceiptActivityMessage.Text = rows.Rows.Count.ToString(CultureInfo.InvariantCulture) +
                " employee / market / type / payment groups.";
        }

        protected void gvReceiptActivity_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            if (!Security.CanViewAudit())
                return;
            gvReceiptActivity.PageIndex = e.NewPageIndex;
            ShowReceiptActivity();
        }

        protected void btnExportReceiptActivityExcel_Click(object sender, EventArgs e)
        {
            ExportReceiptActivity(false);
        }

        protected void btnExportReceiptActivityPdf_Click(object sender, EventArgs e)
        {
            ExportReceiptActivity(true);
        }

        void ExportReceiptActivity(bool asPdf)
        {
            if (!Security.CanViewAudit())
            {
                Response.StatusCode = 403;
                return;
            }

            string sql;
            string error;
            List<SqlParameter> parameters;
            if (!TryBuildReceiptActivityQuery(out sql, out parameters, out error))
            {
                lblReceiptActivityMessage.CssClass = "error";
                lblReceiptActivityMessage.Text = error;
                return;
            }
            DataTable rows = Database.Table(sql, parameters.ToArray());
            byte[] bytes;
            string fileName;
            if (asPdf)
            {
                bytes = ReceiptPdfGenerator.GenerateReceiptActivityReport(rows,
                    txtReceiptFrom.Text, txtReceiptTo.Text);
                fileName = "Receipt-Activity-Report.pdf";
                Response.ContentType = "application/pdf";
            }
            else
            {
                bytes = ExcelMasterService.WriteWorkbook("ReceiptActivity",
                    new[]
                    {
                        "Employee", "Employee ID", "Market", "Receipt Type", "Payment Mode", "Status",
                        "Receipt Count", "Total Payable", "Amount Received", "Outstanding"
                    },
                    new ReceiptActivityDataProvider(rows).GetRows());
                fileName = "Receipt-Activity-Report.xlsx";
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            }

            AuditLogger.Write(Context, "EXPORT", "ReceiptActivity", null,
                "Filtered receipt activity report exported.", null,
                new Dictionary<string, object>
                {
                    { "fileName", fileName }, { "groupCount", rows.Rows.Count },
                    { "from", txtReceiptFrom.Text }, { "to", txtReceiptTo.Text }
                }, true, null);
            Response.Clear();
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.BinaryWrite(bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        sealed class ReceiptActivityDataProvider
        {
            readonly DataTable table;
            public ReceiptActivityDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetRows()
            {
                foreach (DataRow row in table.Rows)
                    yield return new object[]
                    {
                        row["EmployeeName"], row["EmployeeUserId"], row["MarketName"], row["ReceiptType"],
                        row["PaymentMode"], row["ReceiptStatus"], row["ReceiptCount"],
                        row["TotalAmount"], row["AmountReceived"], row["OutstandingAmount"]
                    };
            }
        }

        void LoadLogs()
        {
            if (!Security.CanViewAudit())
                return;
            string where = " WHERE 1=1";
            where += Security.SuperAdminUserExclusionPredicate("a.UserId");
            var parameters = new System.Collections.Generic.List<SqlParameter>();
            if (Security.IsMarketScopedRole())
            {
                where += " AND a.UserId=@CurrentUserId";
                parameters.Add(new SqlParameter("@CurrentUserId", Security.CurrentUserId()));
            }

            if (!string.IsNullOrEmpty(ddlEmployee.SelectedValue))
            {
                int userId;
                if (!int.TryParse(ddlEmployee.SelectedValue, out userId))
                    throw new InvalidOperationException("Invalid employee filter.");
                where += " AND a.UserId=@UserId";
                parameters.Add(new SqlParameter("@UserId", userId));
            }
            if (!string.IsNullOrEmpty(ddlModule.SelectedValue))
            {
                where += " AND a.ModuleName=@Module";
                parameters.Add(new SqlParameter("@Module", ddlModule.SelectedValue));
            }
            if (!string.IsNullOrEmpty(ddlAction.SelectedValue))
            {
                where += " AND a.Action=@Action";
                parameters.Add(new SqlParameter("@Action", ddlAction.SelectedValue));
            }
            if (!string.IsNullOrEmpty(txtFrom.Text))
            {
                DateTime from;
                if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out from))
                    throw new InvalidOperationException("Select a valid start date.");
                where += " AND a.Timestamp>=@From";
                parameters.Add(new SqlParameter("@From", from));
            }
            if (!string.IsNullOrEmpty(txtTo.Text))
            {
                DateTime to;
                if (!DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out to))
                    throw new InvalidOperationException("Select a valid end date.");
                where += " AND a.Timestamp<@To";
                parameters.Add(new SqlParameter("@To", to.AddDays(1)));
            }
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
            {
                where += " AND a.Success=@Success";
                parameters.Add(new SqlParameter("@Success", ddlStatus.SelectedValue == "1"));
            }

            int totalRecords = Convert.ToInt32(Database.Scalar(
                "SELECT COUNT_BIG(*) FROM dbo.AuditLogs a" + where, parameters.ToArray()));
            int lastPageIndex = totalRecords == 0 ? 0 : (totalRecords - 1) / gvLogs.PageSize;
            if (gvLogs.PageIndex > lastPageIndex)
                gvLogs.PageIndex = lastPageIndex;
            gvLogs.VirtualItemCount = totalRecords;

            var pageParameters = new List<SqlParameter>(parameters)
            {
                new SqlParameter("@Offset", gvLogs.PageIndex * gvLogs.PageSize),
                new SqlParameter("@PageSize", gvLogs.PageSize)
            };
            gvLogs.DataSource = Database.Table(
                @"SELECT a.AuditLogId,
                         ROW_NUMBER() OVER(ORDER BY a.Timestamp DESC,a.AuditLogId DESC) AS SerialNumber,
                         COALESCE(a.UserNameSnapshot,u.FullName,N'Unknown') AS UserName,
                         a.ModuleName,a.Action,
                         CONCAT(a.EntityType,N' #',a.EntityId) AS AffectedRecord,
                         COALESCE(a.Description,N'') AS Description,
                         a.Timestamp,CASE WHEN a.Success=1 THEN N'Success' ELSE N'Failure' END AS ActionStatus,
                         a.EmployeeId,a.UserRoleSnapshot,a.PageName,a.BeforeJson,a.AfterJson,
                         a.FailureReason,a.IPAddress,a.DeviceInfo
                  FROM dbo.AuditLogs a
                  LEFT JOIN dbo.Users u ON u.UserId=a.UserId" + where +
                " ORDER BY a.Timestamp DESC,a.AuditLogId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
                pageParameters.ToArray());
            gvLogs.DataBind();
            FindAuditControl<Label>("lblLogPageInfo").Text = string.Format(
                CultureInfo.InvariantCulture, "Page {0} of {1} - {2} records",
                totalRecords == 0 ? 0 : gvLogs.PageIndex + 1,
                totalRecords == 0 ? 0 : lastPageIndex + 1, totalRecords);
        }

        T FindAuditControl<T>(string id) where T : System.Web.UI.Control
        {
            var content = Master.FindControl("MainContent");
            var control = content == null ? null : content.FindControl(id) as T;
            if (control == null)
                throw new InvalidOperationException("The page control '" + id + "' was not found.");
            return control;
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            if (!Security.CanViewAudit())
                return;
            gvLogs.PageIndex = 0;
            pnlDetails.Visible = false;
            try { LoadLogs(); }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not apply audit filters: " + ex.Message;
            }
        }

        protected void gvLogs_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            if (!Security.CanViewAudit())
                return;
            gvLogs.PageIndex = e.NewPageIndex;
            LoadLogs();
        }

        protected void gvLogs_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ViewAuditDetails") return;
            if (!Security.CanViewAudit())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "AuditLog", Convert.ToString(e.CommandArgument),
                    "Unauthorized attempt to view audit details.", null, null, false,
                    "Administrator role required.");
                Response.StatusCode = 403;
                return;
            }

            long auditLogId;
            if (!long.TryParse(Convert.ToString(e.CommandArgument), out auditLogId)) return;
            string detailScope = Security.IsMarketScopedRole() ? " AND a.UserId=@CurrentUserId" : "";
            var detailParameters = new List<SqlParameter>
            {
                new SqlParameter("@Id", auditLogId)
            };
            if (Security.IsMarketScopedRole())
                detailParameters.Add(new SqlParameter("@CurrentUserId", Security.CurrentUserId()));
            DataTable rows = Database.Table(
                @"SELECT a.AuditLogId,COALESCE(a.UserNameSnapshot,u.FullName,N'Unknown') AS UserName,
                         a.EmployeeId,a.UserRoleSnapshot,a.ModuleName,a.PageName,a.Action,a.EntityType,a.EntityId,
                         a.Description,a.Timestamp,a.IPAddress,a.DeviceInfo,a.Success,a.FailureReason,
                         a.BeforeJson,a.AfterJson
                  FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.UserId=a.UserId
                  WHERE a.AuditLogId=@Id" + detailScope,
                detailParameters.ToArray());
            if (rows.Rows.Count == 0) return;

            DataRow row = rows.Rows[0];
            ltDetailUser.Text = Encode(row["UserName"]);
            ltDetailEmployeeId.Text = Encode(row["EmployeeId"]);
            ltDetailRole.Text = Encode(row["UserRoleSnapshot"]);
            ltDetailPage.Text = Encode(Convert.ToString(row["ModuleName"]) + " / " + Convert.ToString(row["PageName"]));
            ltDetailAction.Text = Encode(row["Action"]);
            ltDetailRecord.Text = Encode(Convert.ToString(row["EntityType"]) + " #" + Convert.ToString(row["EntityId"]));
            ltDetailDescription.Text = Encode(row["Description"]);
            ltDetailTimestamp.Text = Convert.ToDateTime(row["Timestamp"]).ToString("dd-MM-yyyy HH:mm:ss");
            ltDetailIp.Text = Encode(row["IPAddress"]);
            ltDetailDevice.Text = Encode(row["DeviceInfo"]);
            string status = Convert.ToBoolean(row["Success"]) ? "Success" : "Failure";
            string failure = row["FailureReason"] == DBNull.Value ? "" : " — " + Convert.ToString(row["FailureReason"]);
            ltDetailStatus.Text = Encode(status + failure);
            ltBeforeValues.Text = Encode(row["BeforeJson"]);
            ltAfterValues.Text = Encode(row["AfterJson"]);
            pnlDetails.Visible = true;

            AuditLogger.Write(Context, "VIEW", "AuditLog", auditLogId.ToString(CultureInfo.InvariantCulture),
                "Viewed audit log details.", null, null, true, null);
        }

        static string Encode(object value)
        {
            return value == null || value == DBNull.Value
                ? ""
                : HttpUtility.HtmlEncode(Convert.ToString(value));
        }
    }
}
