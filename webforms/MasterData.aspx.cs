using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class MasterData : System.Web.UI.Page
    {
        DataTable market2ActiveMarkets;

        const string PethPreviewSession = "MasterData.PethPreview";
        const string PethPreviewFileNameSession = "MasterData.PethPreviewFileName";
        const string CustomerPreviewSession = "MasterData.CustomerPreview";
        const string CustomerPreviewFileNameSession = "MasterData.CustomerPreviewFileName";
        const string Market2PreviewSession = "MasterData.Market2Preview";
        const string Market2PreviewFileNameSession = "MasterData.Market2PreviewFileName";
        const string Market2SourceHashSession = "MasterData.Market2SourceHash";
        static readonly string Market2RowsCte =
            @";WITH LatestMarket2Import AS
              (
                  SELECT TOP 1 ImportId,BatchId
                  FROM dbo.MasterImportHistory
                  WHERE MasterType='Market2' AND Status='Committed'
                  ORDER BY ImportId DESC
              ),
              Market2Rows AS
              (
                  SELECT s.StagingId,h.ImportId,s.WorksheetName AS SourceSheet,s.WorksheetRow AS ExcelRowNumber,
                         JSON_VALUE(s.RecordJson,'$.RecordKind') AS RecordKind,
                         JSON_VALUE(s.RecordJson,'$.SourceId') AS SourceId,
                         JSON_VALUE(s.RecordJson,'$.SrNo') AS SrNo,
                         JSON_VALUE(s.RecordJson,'$.MandaiCode') AS MandaiCode,
                         TRY_CONVERT(INT,JSON_VALUE(s.RecordJson,'$.ResolvedMarketId')) AS ResolvedMarketId,
                         JSON_VALUE(s.RecordJson,'$.GalaOteNumber') AS GalaOteNumber,
                         JSON_VALUE(s.RecordJson,'$.PTNNumber') AS PTNNumber,
                         JSON_VALUE(s.RecordJson,'$.FirstNameMr') AS FirstNameMr,
                         JSON_VALUE(s.RecordJson,'$.MiddleNameMr') AS MiddleNameMr,
                         JSON_VALUE(s.RecordJson,'$.LastNameMr') AS LastNameMr,
                         JSON_VALUE(s.RecordJson,'$.BusinessType') AS BusinessType,
                         JSON_VALUE(s.RecordJson,'$.MobileNumber') AS MobileNumber,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.MonthlyRent')) AS MonthlyRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousRent')) AS PreviousRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousCst')) AS PreviousCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousGst')) AS PreviousGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousParvanaFee')) AS PreviousParvanaFee,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousSevakar')) AS PreviousSevakar,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousTotal')) AS PreviousTotal,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentRent')) AS CurrentRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentCst')) AS CurrentCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentGst')) AS CurrentGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentParvanaFee')) AS CurrentParvanaFee,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentSevakar')) AS CurrentSevakar,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentTotal')) AS CurrentTotal,
                         TRY_CONVERT(DECIMAL(18,4),JSON_VALUE(s.RecordJson,'$.GalaArea')) AS GalaArea,
                         JSON_VALUE(s.RecordJson,'$.GalaAreaUnit') AS GalaAreaUnit,
                         JSON_QUERY(s.RecordJson,'$.RawDataJson') AS RawDataJson,
                         COUNT(CASE WHEN JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Gale','Ota','Khulijaga')
                                    THEN 1 END)
                             OVER (PARTITION BY h.ImportId,JSON_VALUE(s.RecordJson,'$.PTNNumber')) AS PTNMatchCount
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN dbo.ExcelImportBatch b
                    ON b.BatchId=s.BatchId AND b.Status='Imported'
                  INNER JOIN LatestMarket2Import h ON h.BatchId=s.BatchId
                  WHERE s.IsValid=1 AND s.IsImported=1
              ),
              GaleCustomerMatches AS
              (
                  SELECT PTNNumber,COUNT(*) AS MatchCount,MIN(CustomerMasterId) AS CustomerMasterId
                  FROM dbo.GaleOtaCustomerMaster
                  WHERE SourceType='Gale'
                  GROUP BY PTNNumber
              ),
              OtaCustomerMatches AS
              (
                  SELECT PTNNumber,GaleOtaNumber,COUNT(*) AS MatchCount,
                         MIN(CustomerMasterId) AS CustomerMasterId
                  FROM dbo.GaleOtaCustomerMaster
                  WHERE SourceType='Ota'
                  GROUP BY PTNNumber,GaleOtaNumber
              ),
              Market2RowsWithCustomerMatches AS
              (
                  SELECT r.*,
                         CASE WHEN r.RecordKind='Gale' THEN COALESCE(g.MatchCount,0)
                              WHEN r.RecordKind='Ota' THEN COALESCE(o.MatchCount,0)
                              ELSE 0 END AS MandaiMatchCount,
                         CASE WHEN r.RecordKind='Gale' THEN g.CustomerMasterId
                              WHEN r.RecordKind='Ota' THEN o.CustomerMasterId
                              ELSE NULL END AS MatchedCustomerMasterId
                  FROM Market2Rows r
                  LEFT JOIN GaleCustomerMatches g
                    ON r.RecordKind='Gale' AND r.PTNNumber=g.PTNNumber
                  LEFT JOIN OtaCustomerMatches o
                    ON r.RecordKind='Ota' AND r.PTNNumber=o.PTNNumber
                   AND r.GalaOteNumber=o.GaleOtaNumber
              ) ";

        sealed class Market2ReconciliationRow
        {
            public string SourceSheet;
            public int ExcelRow;
            public string RecordKind;
            public string MandaiCode;
            public string GalaOteNumber;
            public string PTNNumber;
            public int? ResolvedMarketId;
            public decimal? CurrentRent;
            public decimal? CurrentCst;
            public decimal? CurrentGst;
            public decimal? CurrentParvanaFee;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            ((Panel)pnlCustomers.FindControl("pnlGaleSensitiveDetails")).Visible =
                Security.CanViewSensitivePropertyDetails();
            if (!Security.CanManageMasterData())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "MasterData", null,
                    "Unauthorized attempt to open master-data management.",
                    null, null, false, "MasterData.Manage is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx");
                return;
            }
            if (!IsPostBack)
            {
                string section = Request.QueryString["section"];
                if (section == "Gale" || section == "Ota" || section == "Market2" || section == "Zone")
                    ddlSection.SelectedValue = section;
                else ddlSection.SelectedValue = "Peth";
                ShowSection();
                LoadGalePropertyMarkets();
                LoadPeth();
                LoadCustomers();
                if (ddlSection.SelectedValue == "Market2")
                {
                    LoadMarket2Records();
                    LoadMarket2Mappings();
                }
                LoadZones();
            }
        }

        protected void ddlSection_SelectedIndexChanged(object sender, EventArgs e)
        {
            Session.Remove(CustomerPreviewSession);
            Session.Remove(CustomerPreviewFileNameSession);
            gvCustomerPreview.DataSource = null;
            gvCustomerPreview.DataBind();
            lblCustomerPreview.Text = "";
            btnCommitCustomer.Visible = false;
            btnCancelCustomer.Visible = false;
            ClearMarket2Preview();
            ShowSection();
            LoadGalePropertyMarkets();
            LoadCustomers();
            if (ddlSection.SelectedValue == "Market2")
            {
                LoadMarket2Records();
                LoadMarket2Mappings();
            }
        }

        void ShowSection()
        {
            string section = ddlSection.SelectedValue;
            pnlPeth.Visible = section == "Peth";
            pnlCustomers.Visible = section == "Gale" || section == "Ota";
            pnlMarket2.Visible = section == "Market2";
            pnlZones.Visible = section == "Zone";
            ((Panel)pnlCustomers.FindControl("pnlGalePropertyAdmin")).Visible = section == "Gale";
            pnlCustomerOtaNumber.Visible = section == "Ota";
            ltCustomerTitle.Text = section == "Ota"
                ? "Ota Customer Master"
                : "Gale Customer Master";
        }

        void LoadGalePropertyMarkets()
        {
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            marketList.DataSource = Database.Table(
                "SELECT MarketId,MarketName FROM dbo.Markets WHERE IsActive=1 ORDER BY MarketName");
            marketList.DataTextField = "MarketName";
            marketList.DataValueField = "MarketId";
            marketList.DataBind();
            marketList.Items.Insert(0, new ListItem("Select market...", ""));
        }

        protected void btnFindGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;
            BindGaleProperties();
        }

        void BindGaleProperties()
        {
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            var searchBox = (TextBox)pnlCustomers.FindControl("txtGalePropertySearch");
            var grid = (GridView)pnlCustomers.FindControl("gvGaleProperties");
            int marketId;
            if (!int.TryParse(marketList.SelectedValue, out marketId))
            {
                grid.DataSource = null;
                grid.DataBind();
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a market before searching for a Gale property.";
                return;
            }

            string search = (searchBox.Text ?? "").Trim();
            var properties = Database.Table(
                @"SELECT DISTINCT pd.PropertyId,pd.OtaGaleNo,i.PtnNumber,c.FullName
                  FROM dbo.PropertyDetails pd
                  INNER JOIN dbo.Markets m ON m.MarketId=pd.MarketId AND m.IsActive=1
                  LEFT JOIN dbo.Mandai i ON i.CustomerId=pd.CustomerId
                    AND i.RecordType='CustomerIdentity' AND i.IsActive=1
                  LEFT JOIN dbo.Customers c ON c.CustomerId=pd.CustomerId
                  WHERE pd.MarketId=@MarketId
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1
                             FROM dbo.GaleOtaCustomerMaster gm
                             WHERE gm.IsActive=1 AND gm.SourceType='Gale'
                               AND gm.PTNNumber=i.PtnNumber
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))
                    AND (@Search=N'' OR pd.OtaGaleNo LIKE @Like OR i.PtnNumber LIKE @Like)
                  ORDER BY pd.OtaGaleNo,i.PtnNumber",
                new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId },
                new SqlParameter("@Search", SqlDbType.NVarChar, 50) { Value = search },
                new SqlParameter("@Like", SqlDbType.NVarChar, 102) { Value = "%" + search + "%" });
            grid.DataSource = properties;
            grid.DataBind();
            lblMessage.CssClass = "muted";
            lblMessage.Text = properties.Rows.Count == 0
                ? "No linked Gale properties were found. Existing owner details are not altered."
                : properties.Rows.Count + " Gale property record(s) found.";
        }

        protected void gvGaleProperties_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectGaleProperty" || !IsMasterDataAdministrator())
                return;
            int propertyId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out propertyId))
                return;
            int marketId;
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            if (!int.TryParse(marketList.SelectedValue, out marketId))
                return;

            DataTable record = LoadGalePropertyRecord(propertyId, marketId);
            if (record.Rows.Count != 1)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "The selected Gale property is no longer available in this market.";
                return;
            }
            FillGalePropertyEditor(record.Rows[0]);
            lblMessage.CssClass = "success";
            lblMessage.Text = "Gale property loaded. Restricted bank details are visible only to the System Administrator.";
        }

        protected void btnSaveGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;

            int propertyId;
            int marketId;
            if (!int.TryParse(((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value, out propertyId) ||
                !int.TryParse(((DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket")).SelectedValue, out marketId))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Find and select a Gale property before saving.";
                return;
            }

            string gstStatus = ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue;
            bool? gstRegistered = gstStatus == "Yes" ? (bool?)true :
                gstStatus == "No" ? (bool?)false : null;
            string gstin = ((TextBox)pnlCustomers.FindControl("txtGaleGSTIN")).Text.Trim().ToUpperInvariant();
            string ownerMobile = ((TextBox)pnlCustomers.FindControl("txtOwnerMobileNumber")).Text.Trim();
            bool canManageSensitiveFields = Security.CanManageSensitivePropertyDetails();
            bool canViewSensitiveFields = Security.CanViewSensitivePropertyDetails();
            string accountNumber = canManageSensitiveFields
                ? ((TextBox)pnlCustomers.FindControl("txtGaleBankAccount")).Text.Trim() : "";
            string ifsc = canManageSensitiveFields
                ? ((TextBox)pnlCustomers.FindControl("txtGaleIFSC")).Text.Trim().ToUpperInvariant() : "";
            string rentType = ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue;
            string rentText = ((TextBox)pnlCustomers.FindControl("txtGaleRentAmount")).Text.Trim();
            decimal rentAmount = 0m;
            bool hasRentAmount = !string.IsNullOrWhiteSpace(rentText);

            var lengthLimits = new Dictionary<string, int>
            {
                { "txtGaleLocation", 200 }, { "txtGaleOwner", 150 },
                { "txtGaleOwnerAddress", 500 }, { "txtGaleAccountHolder", 150 },
                { "txtGaleBranch", 150 }, { "txtGaleOwnerPermanentLocation", 500 }
            };
            foreach (var limit in lengthLimits)
            {
                if (((TextBox)pnlCustomers.FindControl(limit.Key)).Text.Trim().Length > limit.Value)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "One or more Gale property fields exceed the supported length.";
                    return;
                }
            }
            if (!GalePropertyValidation.IsValidMobile(ownerMobile))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a valid 10-digit mobile number, or leave it blank.";
                return;
            }
            if ((gstRegistered == true && !GalePropertyValidation.IsValidGstin(gstin)) ||
                (gstRegistered != true && !string.IsNullOrWhiteSpace(gstin)))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = gstRegistered == true
                    ? "Enter a valid 15-character GSTIN for a GST-registered Gale owner."
                    : "GSTIN can be stored only when GST Registered is Yes.";
                return;
            }
            if (canManageSensitiveFields && !GalePropertyValidation.IsValidIfsc(ifsc))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a valid 11-character IFSC code, or leave it blank.";
                return;
            }
            if (canManageSensitiveFields && !GalePropertyValidation.IsValidBankAccountNumber(accountNumber))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a 6-18 digit bank account number, or leave it blank.";
                return;
            }
            if ((rentType != "" && rentType != "Monthly" && rentType != "Yearly") ||
                (rentType == "" && hasRentAmount) ||
                (rentType != "" && (!hasRentAmount ||
                 !decimal.TryParse(rentText, NumberStyles.Number, CultureInfo.InvariantCulture, out rentAmount) ||
                 rentAmount < 0m || rentAmount > 9999999999.99m ||
                 decimal.Round(rentAmount, 2) != rentAmount)))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select Monthly or Yearly rent and enter a non-negative amount, or leave both blank.";
                return;
            }
            if (rentType == "" && !hasRentAmount)
                rentAmount = 0m;

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                bool committed = false;
                try
                {
                    if (!IsGalePropertyInMarket(connection, transaction, propertyId, marketId))
                        throw new InvalidOperationException("The selected Gale property is no longer available in this market.");

                    var before = ReadAuditRow(connection, transaction,
                        @"SELECT PropertyId,MarketId,OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,
                                 OwnerMobileNumber,GSTRegistered,
                                 CASE WHEN GSTIN IS NULL THEN 0 ELSE 1 END AS GSTINConfigured,
                                 RentType,RentAmount,
                                 CASE WHEN BankAccountNumber IS NULL THEN 0 ELSE 1 END AS BankAccountConfigured,
                                 CASE WHEN IFSCCode IS NULL THEN 0 ELSE 1 END AS IFSCConfigured
                          FROM dbo.PropertyDetails WHERE PropertyId=@Id", propertyId);
                    string sensitiveAssignments = canManageSensitiveFields
                        ? @"BankAccountNumber=@BankAccount,AccountHolderName=@AccountHolder,
                              IFSCCode=@IFSC,Branch=@Branch,OwnerPermanentLocation=@PermanentLocation,"
                        : "";
                    using (var update = new SqlCommand(
                        @"UPDATE dbo.PropertyDetails
                          SET GaleLocation=@GaleLocation,GaleOwner=@GaleOwner,OwnerAddress=@OwnerAddress,
                              OwnerMobileNumber=@Mobile,GSTRegistered=@GSTRegistered,GSTIN=@GSTIN,
                              " + sensitiveAssignments + @"RentType=@RentType,RentAmount=@RentAmount
                          WHERE PropertyId=@PropertyId AND MarketId=@MarketId",
                        connection, transaction))
                    {
                        update.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                        update.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                        AddTextParameter(update, "@GaleLocation",
                            ((TextBox)pnlCustomers.FindControl("txtGaleLocation")).Text, 200);
                        AddTextParameter(update, "@GaleOwner",
                            ((TextBox)pnlCustomers.FindControl("txtGaleOwner")).Text, 150);
                        AddTextParameter(update, "@OwnerAddress",
                            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerAddress")).Text, 500);
                        AddTextParameter(update, "@Mobile", ownerMobile, 10, SqlDbType.VarChar);
                        update.Parameters.Add("@GSTRegistered", SqlDbType.Bit).Value =
                            gstRegistered.HasValue ? (object)gstRegistered.Value : DBNull.Value;
                        AddTextParameter(update, "@GSTIN",
                            gstin, 15, SqlDbType.VarChar);
                        if (canManageSensitiveFields)
                        {
                            AddTextParameter(update, "@BankAccount",
                                accountNumber, 18, SqlDbType.VarChar);
                            AddTextParameter(update, "@AccountHolder",
                                ((TextBox)pnlCustomers.FindControl("txtGaleAccountHolder")).Text, 150);
                            AddTextParameter(update, "@IFSC", ifsc, 11, SqlDbType.VarChar);
                            AddTextParameter(update, "@Branch",
                                ((TextBox)pnlCustomers.FindControl("txtGaleBranch")).Text, 150);
                            AddTextParameter(update, "@PermanentLocation",
                                ((TextBox)pnlCustomers.FindControl("txtGaleOwnerPermanentLocation")).Text, 500);
                        }
                        AddTextParameter(update, "@RentType",
                            rentType, 10, SqlDbType.VarChar);
                        var rentParameter = update.Parameters.Add("@RentAmount", SqlDbType.Decimal);
                        rentParameter.Precision = 12;
                        rentParameter.Scale = 2;
                        rentParameter.Value = rentType == ""
                            ? (object)DBNull.Value : rentAmount;
                        if (update.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The Gale property was not updated.");
                    }
                    var after = ReadAuditRow(connection, transaction,
                        @"SELECT PropertyId,MarketId,OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,
                                 OwnerMobileNumber,GSTRegistered,
                                 CASE WHEN GSTIN IS NULL THEN 0 ELSE 1 END AS GSTINConfigured,
                                 RentType,RentAmount,
                                 CASE WHEN BankAccountNumber IS NULL THEN 0 ELSE 1 END AS BankAccountConfigured,
                                 CASE WHEN IFSCCode IS NULL THEN 0 ELSE 1 END AS IFSCConfigured
                          FROM dbo.PropertyDetails WHERE PropertyId=@Id", propertyId);
                    AuditLogger.Write(connection, transaction, Context, "UPDATE", "GaleProperty",
                        propertyId.ToString(CultureInfo.InvariantCulture),
                        canManageSensitiveFields
                            ? "Updated Gale owner, contact, GST, rent, and restricted bank master information."
                            : "Updated Gale owner, contact, GST, and rent master information; restricted bank data was unchanged.",
                        before, after, true, null);
                    transaction.Commit();
                    committed = true;
                }
                catch (Exception ex)
                {
                    if (!committed)
                        transaction.Rollback();
                    AuditLogger.Write(Context, "UPDATE_FAILED", "GaleProperty",
                        propertyId.ToString(CultureInfo.InvariantCulture),
                        "Gale property master update failed.", null, null, false,
                        "The property update transaction did not complete.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = ex.Message;
                    return;
                }
            }
            DataTable savedRecord = LoadGalePropertyRecord(propertyId, marketId);
            if (savedRecord.Rows.Count == 1)
                FillGalePropertyEditor(savedRecord.Rows[0]);
            BindGaleProperties();
            lblMessage.CssClass = "success";
            lblMessage.Text = "Gale property information saved.";
        }

        protected void btnClearGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;
            ClearGalePropertyEditor();
            lblMessage.CssClass = "muted";
            lblMessage.Text = "Property edit form cleared.";
        }

        bool IsMasterDataAdministrator()
        {
            bool permitted = Security.CanManageMasterData();
            if (!permitted)
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "GaleProperty", null,
                    "Unauthorized attempt to manage Gale property information.",
                    null, null, false, "MasterData.Manage is required.");
                Response.StatusCode = 403;
                return false;
            }
            return true;
        }

        DataTable LoadGalePropertyRecord(int propertyId, int marketId)
        {
            return Database.Table(
                @"SELECT pd.PropertyId,pd.MarketId,pd.OtaGaleNo,pd.GaleLocation,pd.GaleOwner,
                         pd.OwnerAddress,pd.OwnerMobileNumber,pd.GSTRegistered,pd.GSTIN,
                         pd.BankAccountNumber,pd.AccountHolderName,pd.IFSCCode,pd.Branch,
                         pd.OwnerPermanentLocation,pd.RentType,pd.RentAmount
                  FROM dbo.PropertyDetails pd
                  INNER JOIN dbo.Markets m ON m.MarketId=pd.MarketId AND m.IsActive=1
                  WHERE pd.PropertyId=@PropertyId AND pd.MarketId=@MarketId
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1 FROM dbo.Mandai i
                             INNER JOIN dbo.GaleOtaCustomerMaster gm
                               ON gm.PTNNumber=i.PtnNumber AND gm.IsActive=1 AND gm.SourceType='Gale'
                             WHERE i.CustomerId=pd.CustomerId AND i.RecordType='CustomerIdentity'
                               AND i.IsActive=1
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))",
                new SqlParameter("@PropertyId", SqlDbType.Int) { Value = propertyId },
                new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId });
        }

        bool IsGalePropertyInMarket(SqlConnection connection, SqlTransaction transaction,
            int propertyId, int marketId)
        {
            using (var command = new SqlCommand(
                @"SELECT COUNT(*) FROM dbo.PropertyDetails pd WITH (UPDLOCK,HOLDLOCK)
                  WHERE pd.PropertyId=@PropertyId AND pd.MarketId=@MarketId
                    AND EXISTS (SELECT 1 FROM dbo.Markets m
                                WHERE m.MarketId=pd.MarketId AND m.IsActive=1)
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1 FROM dbo.Mandai i
                             INNER JOIN dbo.GaleOtaCustomerMaster gm
                               ON gm.PTNNumber=i.PtnNumber AND gm.IsActive=1 AND gm.SourceType='Gale'
                             WHERE i.CustomerId=pd.CustomerId AND i.RecordType='CustomerIdentity'
                               AND i.IsActive=1
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))",
                connection, transaction))
            {
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        void FillGalePropertyEditor(DataRow row)
        {
            ((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value =
                Convert.ToString(row["PropertyId"], CultureInfo.InvariantCulture);
            ((TextBox)pnlCustomers.FindControl("txtGaleLocation")).Text = Convert.ToString(row["GaleLocation"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleOwner")).Text = Convert.ToString(row["GaleOwner"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerAddress")).Text = Convert.ToString(row["OwnerAddress"]);
            ((TextBox)pnlCustomers.FindControl("txtOwnerMobileNumber")).Text = Convert.ToString(row["OwnerMobileNumber"]);
            ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue =
                row["GSTRegistered"] == DBNull.Value ? "" :
                Convert.ToBoolean(row["GSTRegistered"]) ? "Yes" : "No";
            ((TextBox)pnlCustomers.FindControl("txtGaleGSTIN")).Text = Convert.ToString(row["GSTIN"]);
            bool canViewSensitiveFields = Security.CanViewSensitivePropertyDetails();
            ((TextBox)pnlCustomers.FindControl("txtGaleBankAccount")).Text = canViewSensitiveFields
                ? Convert.ToString(row["BankAccountNumber"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleAccountHolder")).Text = canViewSensitiveFields
                ? Convert.ToString(row["AccountHolderName"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleIFSC")).Text = canViewSensitiveFields
                ? Convert.ToString(row["IFSCCode"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleBranch")).Text = canViewSensitiveFields
                ? Convert.ToString(row["Branch"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerPermanentLocation")).Text = canViewSensitiveFields
                ? Convert.ToString(row["OwnerPermanentLocation"]) : "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue =
                row["RentType"] == DBNull.Value ? "" : Convert.ToString(row["RentType"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleRentAmount")).Text =
                row["RentAmount"] == DBNull.Value ? "" :
                Convert.ToDecimal(row["RentAmount"]).ToString("0.00", CultureInfo.InvariantCulture);
        }

        void ClearGalePropertyEditor()
        {
            ((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value = "";
            foreach (string id in new[]
            {
                "txtGaleLocation","txtGaleOwner","txtGaleOwnerAddress","txtOwnerMobileNumber",
                "txtGaleGSTIN","txtGaleBankAccount","txtGaleAccountHolder","txtGaleIFSC",
                "txtGaleBranch","txtGaleOwnerPermanentLocation","txtGaleRentAmount"
            })
                ((TextBox)pnlCustomers.FindControl(id)).Text = "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue = "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue = "";
        }

        static void AddTextParameter(SqlCommand command, string name, string value,
            int size, SqlDbType type = SqlDbType.NVarChar)
        {
            command.Parameters.Add(name, type, size).Value =
                string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }

        protected void btnPreviewPeth_Click(object sender, EventArgs e)
        {
            ClearPethPreview();
            if (!fuPeth.HasFile)
            {
                lblMessage.Text = "Select a Peth .xlsx file.";
                return;
            }
            if (!HasXlsxExtension(fuPeth.PostedFile.FileName) || fuPeth.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewPeth(fuPeth.PostedFile.FileName, fuPeth.PostedFile.InputStream);
        }

        protected void btnImportInitialPeth_Click(object sender, EventArgs e)
        {
            ClearPethPreview();
            string path = Server.MapPath("~/Peth.xlsx");
            if (!File.Exists(path))
            {
                lblMessage.Text = "The supplied Peth.xlsx file is not available in the application folder.";
                return;
            }
            using (var stream = File.OpenRead(path))
                PreviewPeth("Peth.xlsx", stream);
        }

        void PreviewPeth(string fileName, Stream stream)
        {
            try
            {
                var preview = ExcelMasterService.PreviewPeth(stream);
                Session[PethPreviewSession] = preview;
                Session[PethPreviewFileNameSession] = Path.GetFileName(fileName);
                gvPethPreview.DataSource = preview.Rows;
                gvPethPreview.DataBind();
                lblPethPreview.CssClass = "success";
                lblPethPreview.Text = "Total: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Duplicates: " + preview.DuplicateCount +
                    " | Additions: " + preview.AddedCount +
                    " | Modifications: " + preview.ModifiedCount +
                    " | Unchanged: " + preview.UnchangedCount;
                btnCommitPeth.Visible = preview.ValidCount > 0;
                btnCancelPeth.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", "Peth", null,
                    "Peth Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Peth.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearPethPreview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", "Peth", null,
                    "Peth Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Peth.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read Peth Excel: " + ex.Message;
            }
        }

        void ClearPethPreview()
        {
            Session.Remove(PethPreviewSession);
            Session.Remove(PethPreviewFileNameSession);
            gvPethPreview.DataSource = null;
            gvPethPreview.DataBind();
            lblPethPreview.Text = "";
            btnCommitPeth.Visible = false;
            btnCancelPeth.Visible = false;
        }

        protected void btnCommitPeth_Click(object sender, EventArgs e)
        {
            var preview = Session[PethPreviewSession] as ExcelMasterService.PethPreview;
            if (preview == null)
            {
                lblMessage.Text = "Preview the Peth workbook again.";
                return;
            }

            int inserted = 0, updated = 0, unchanged = 0;
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var row in preview.Rows.Where(r => r.Valid))
                    {
                        var before = ReadPethAudit(connection, transaction, row.ExternalId.Value);
                        using (var command = new SqlCommand(
                            @"IF EXISTS (SELECT 1 FROM dbo.PethMaster WHERE ExternalPethId=@ExternalId)
                              BEGIN
                                  UPDATE dbo.PethMaster
                                  SET PethName=@En,PethNameMr=@Mr,PethNameEn=@En,UpdatedAt=SYSUTCDATETIME()
                                  WHERE ExternalPethId=@ExternalId;
                              END
                              ELSE
                              BEGIN
                                  INSERT INTO dbo.PethMaster(MarketId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive)
                                  VALUES(NULL,@ExternalId,@En,@Mr,@En,1);
                              END",
                            connection, transaction))
                        {
                            command.Parameters.Add("@ExternalId", SqlDbType.Int).Value = row.ExternalId.Value;
                            command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value = row.MarathiName;
                            command.Parameters.Add("@En", SqlDbType.NVarChar, 150).Value = row.EnglishName;
                            command.ExecuteNonQuery();
                        }

                        var after = ReadPethAudit(connection, transaction, row.ExternalId.Value);
                        if (before == null) inserted++;
                        else if (SameDictionary(before, after)) unchanged++;
                        else updated++;
                        AuditLogger.Write(connection, transaction, Context,
                            before == null ? "IMPORT_CREATE" : "IMPORT_UPDATE",
                            "Peth", row.ExternalId.Value.ToString(),
                            "Peth Excel import record applied.", before, after, true, null);
                    }

                    var report = new Dictionary<string, object>
                    {
                        { "masterType", "Peth" },
                        { "inserted", inserted },
                        { "updated", updated },
                        { "unchanged", unchanged },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    };
                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson)
                          VALUES('Peth',@FileName,@UserId,@Total,@Valid,@Invalid,@Duplicate,
                                 @Inserted,@Updated,@Unchanged,'Committed',@Report)",
                        connection, transaction))
                    {
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value =
                            SafeImportFileName(Convert.ToString(Session[PethPreviewFileNameSession]), "Peth.xlsx");
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Duplicate", SqlDbType.Int).Value = preview.DuplicateCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = inserted;
                        history.Parameters.Add("@Updated", SqlDbType.Int).Value = updated;
                        history.Parameters.Add("@Unchanged", SqlDbType.Int).Value = unchanged;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(report);
                        history.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                Session.Remove(PethPreviewSession);
                Session.Remove(PethPreviewFileNameSession);
                btnCommitPeth.Visible = false;
                btnCancelPeth.Visible = false;
                lblPethPreview.CssClass = "success";
                lblPethPreview.Text = "Imported. Added: " + inserted + ", updated: " + updated + ", unchanged: " + unchanged + ".";
                lblMessage.CssClass = "success";
                lblMessage.Text = "Peth master import completed.";
                LoadPeth();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "IMPORT_FAILED", "Peth", null,
                    "Peth Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(
                            Convert.ToString(Session[PethPreviewFileNameSession]), "Peth.xlsx") }
                    }, false, "Import transaction did not complete.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Peth import failed: " + ex.Message;
            }
        }

        protected void btnCancelPeth_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", "Peth", null,
                "Peth Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[PethPreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            Session.Remove(PethPreviewSession);
            Session.Remove(PethPreviewFileNameSession);
            gvPethPreview.DataSource = null;
            gvPethPreview.DataBind();
            lblPethPreview.Text = "";
            btnCommitPeth.Visible = false;
            btnCancelPeth.Visible = false;
        }

        protected void btnSavePeth_Click(object sender, EventArgs e)
        {
            int externalId;
            if (!int.TryParse(txtPethId.Text.Trim(), out externalId) || externalId <= 0 ||
                string.IsNullOrWhiteSpace(txtPethMr.Text) || string.IsNullOrWhiteSpace(txtPethEn.Text))
            {
                lblMessage.Text = "Enter a positive source ID and both Peth names.";
                return;
            }
            int pethId = string.IsNullOrEmpty(hfPethId.Value) ? 0 : Convert.ToInt32(hfPethId.Value);
            bool isNew = pethId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = pethId == 0 ? null : ReadPethAudit(connection, transaction, null, pethId);
                using (var check = new SqlCommand(
                    @"SELECT COUNT(*) FROM dbo.PethMaster
                      WHERE ExternalPethId=@ExternalId AND (@PethId=0 OR PethId<>@PethId)",
                    connection, transaction))
                {
                    check.Parameters.Add("@ExternalId", SqlDbType.Int).Value = externalId;
                    check.Parameters.Add("@PethId", SqlDbType.Int).Value = pethId;
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "That Peth source ID is already in use.";
                        return;
                    }
                }
                using (var command = new SqlCommand(
                    pethId == 0
                        ? @"INSERT INTO dbo.PethMaster(MarketId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive)
                            VALUES(NULL,@ExternalId,@En,@Mr,@En,1); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.PethMaster
                            SET ExternalPethId=@ExternalId,PethName=@En,PethNameMr=@Mr,PethNameEn=@En,
                                UpdatedAt=SYSUTCDATETIME()
                            WHERE PethId=@PethId",
                    connection, transaction))
                {
                    command.Parameters.Add("@ExternalId", SqlDbType.Int).Value = externalId;
                    command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value = txtPethMr.Text.Trim();
                    command.Parameters.Add("@En", SqlDbType.NVarChar, 150).Value = txtPethEn.Text.Trim();
                    if (pethId == 0) pethId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@PethId", SqlDbType.Int).Value = pethId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadPethAudit(connection, transaction, null, pethId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    "Peth", pethId.ToString(), "Peth master record saved.", before, after, true, null);
                transaction.Commit();
            }
            hfPethId.Value = "";
            txtPethId.Text = "";
            txtPethMr.Text = "";
            txtPethEn.Text = "";
            lblMessage.CssClass = "success";
            lblMessage.Text = "Peth saved.";
            LoadPeth();
        }

        protected void btnSearchPeth_Click(object sender, EventArgs e) { LoadPeth(); }
        protected void ddlPethStatus_SelectedIndexChanged(object sender, EventArgs e) { LoadPeth(); }

        void LoadPeth()
        {
            string statusFilter = "";
            if (ddlPethStatus.SelectedValue == "Active") statusFilter = " AND IsActive=1";
            if (ddlPethStatus.SelectedValue == "Inactive") statusFilter = " AND IsActive=0";
            string search = txtPethSearch.Text.Trim();
            string sql = "SELECT PethId,ExternalPethId,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE 1=1" + statusFilter;
            var parameters = new List<SqlParameter>();
            if (!string.IsNullOrEmpty(search))
            {
                sql += " AND (PethNameMr LIKE @Search OR PethNameEn LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY ExternalPethId";
            BindPagedGrid(gvPeth, lblPethPageInfo, Database.Table(sql, parameters.ToArray()));
        }

        protected void gvPeth_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvPeth.PageIndex = e.NewPageIndex;
            LoadPeth();
        }

        protected void gvPeth_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditPeth" && e.CommandName != "TogglePeth") return;
            int pethId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditPeth")
            {
                var row = Database.Table(
                    "SELECT PethId,ExternalPethId,PethNameMr,PethNameEn FROM dbo.PethMaster WHERE PethId=@Id",
                    new SqlParameter("@Id", pethId)).Rows[0];
                hfPethId.Value = Convert.ToString(row["PethId"]);
                txtPethId.Text = Convert.ToString(row["ExternalPethId"]);
                txtPethMr.Text = Convert.ToString(row["PethNameMr"]);
                txtPethEn.Text = Convert.ToString(row["PethNameEn"]);
            }
            if (e.CommandName == "TogglePeth")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadPethAudit(connection, transaction, null, pethId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.PethMaster SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,
                          UpdatedAt=SYSUTCDATETIME() WHERE PethId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = pethId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadPethAudit(connection, transaction, null, pethId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Peth",
                        pethId.ToString(), "Peth active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadPeth();
            }
        }

        protected void btnExportPeth_Click(object sender, EventArgs e)
        {
            var provider = new PethDataProvider(Database.Table(
                "SELECT ExternalPethId,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster ORDER BY ExternalPethId"));
            byte[] data = ExcelMasterService.ExportPeth(provider);
            AuditLogger.Write(Context, "EXPORT", "Peth", null,
                "Peth master Excel export completed.", null,
                new Dictionary<string, object> { { "fileName", "Peth-Master.xlsx" } }, true, null);
            Download(data, "Peth-Master.xlsx");
        }

        protected void btnPreviewCustomer_Click(object sender, EventArgs e)
        {
            ClearCustomerPreview();
            if (!fuCustomer.HasFile)
            {
                lblMessage.Text = "Select a customer .xlsx file.";
                return;
            }
            if (!HasXlsxExtension(fuCustomer.PostedFile.FileName) || fuCustomer.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewCustomer(fuCustomer.PostedFile.FileName, fuCustomer.PostedFile.InputStream);
        }

        void PreviewCustomer(string fileName, Stream stream)
        {
            try
            {
                var preview = ExcelMasterService.PreviewCustomers(stream, ddlSection.SelectedValue);
                Session[CustomerPreviewSession] = preview;
                Session[CustomerPreviewFileNameSession] = Path.GetFileName(fileName);
                gvCustomerPreview.DataSource = preview.Rows;
                gvCustomerPreview.DataBind();
                lblCustomerPreview.Text = "Total: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Duplicates: " + preview.DuplicateCount +
                    " | Review: " + preview.ReviewCount;
                btnCommitCustomer.Visible = preview.ValidCount > 0;
                btnCancelCustomer.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", ddlSection.SelectedValue, null,
                    ddlSection.SelectedValue + " customer Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Customer-Master.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearCustomerPreview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", ddlSection.SelectedValue, null,
                    ddlSection.SelectedValue + " customer Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Customer-Master.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read customer Excel: " + ex.Message;
            }
        }

        void ClearCustomerPreview()
        {
            Session.Remove(CustomerPreviewSession);
            Session.Remove(CustomerPreviewFileNameSession);
            gvCustomerPreview.DataSource = null;
            gvCustomerPreview.DataBind();
            lblCustomerPreview.Text = "";
            btnCommitCustomer.Visible = false;
            btnCancelCustomer.Visible = false;
        }

        protected void btnPreviewMarket2_Click(object sender, EventArgs e)
        {
            ClearMarket2Preview();
            if (!fuMarket2.HasFile)
            {
                string bundledPath = Server.MapPath("~/Market-2-04-11-2025.xlsx");
                if (!File.Exists(bundledPath))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Select a Market-2 .xlsx workbook. The bundled Market-2 workbook is not available.";
                    return;
                }
                using (var stream = File.OpenRead(bundledPath))
                    PreviewMarket2("Market-2-04-11-2025.xlsx", stream);
                return;
            }
            if (!HasXlsxExtension(fuMarket2.PostedFile.FileName) || fuMarket2.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewMarket2(fuMarket2.PostedFile.FileName, fuMarket2.PostedFile.InputStream);
        }

        void PreviewMarket2(string fileName, Stream stream)
        {
            try
            {
                byte[] sourceHash;
                using (var sha256 = SHA256.Create())
                    sourceHash = sha256.ComputeHash(stream);
                if (stream.CanSeek) stream.Position = 0;

                var preview = ExcelMasterService.PreviewMarket2(stream);
                EnrichMarket2Preview(preview);
                Session[Market2PreviewSession] = preview;
                Session[Market2PreviewFileNameSession] = Path.GetFileName(fileName);
                Session[Market2SourceHashSession] = sourceHash;

                var previewRows = preview.Rows
                    .Where(row => !string.IsNullOrWhiteSpace(row.Warnings))
                    .Concat(preview.Rows.Where(row => string.IsNullOrWhiteSpace(row.Warnings)).Take(20))
                    .GroupBy(row => row.SourceSheet + ":" + row.ExcelRow)
                    .Select(group => group.First())
                    .ToList();
                gvMarket2Preview.DataSource = previewRows;
                gvMarket2Preview.DataBind();
                lblMarket2Preview.CssClass = "success";
                lblMarket2Preview.Text = "Workbook hash: " + BitConverter.ToString(sourceHash).Replace("-", "") +
                    " | Total records: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Typed Gale/Ota/Khulijaga: " + preview.TypedCount +
                    " | Raw/legacy rows: " + preview.RawCount +
                    " | Rows with review notes: " + preview.WarningCount +
                    " | Missing PTNs: " + preview.MissingPtnCount +
                    " | Missing source numbers: " + preview.MissingIdentifierCount +
                    " | Duplicate PTNs: " + preview.DuplicatePtnCount +
                    " | Missing Mandai Codes: " + preview.MissingMandaiCodeCount +
                    " | Verified market mappings: " + preview.VerifiedMarketMappingCount +
                    " | Unmapped market rows: " + preview.UnmappedMarketCodeCount +
                    " | Exact Mandai customer matches: " + preview.MandaiMatchedCount +
                    " | Ambiguous Mandai matches: " + preview.MandaiAmbiguousCount +
                    ". Preview shows rows with warnings plus up to 20 other records. Repeated identifiers are retained by source sheet and Excel row; they are not merged.";
                btnCommitMarket2.Visible = preview.ValidCount > 0;
                btnCancelMarket2.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", "Market2", null,
                    "Market-2 Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Market-2-04-11-2025.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "typed", preview.TypedCount },
                        { "raw", preview.RawCount },
                        { "warnings", preview.WarningCount },
                        { "sourceHash", BitConverter.ToString(sourceHash).Replace("-", "") }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearMarket2Preview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", "Market2", null,
                    "Market-2 Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Market-2-04-11-2025.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read Market-2 Excel: " + ex.Message;
            }
        }

        static void EnrichMarket2Preview(ExcelMasterService.Market2Preview preview)
        {
            var activeMarkets = Database.Table(
                    "SELECT MarketId,MarketCode,MarketName FROM dbo.Markets WHERE IsActive=1")
                .Rows.Cast<DataRow>()
                .ToDictionary(row => Convert.ToInt32(row["MarketId"]),
                    row => Convert.ToString(row["MarketName"]) + " (" +
                        Convert.ToString(row["MarketCode"]) + ")");
            var sourceMarketMappings = Market2MappingService.ReadLatestMappings();
            var customers = Database.Table(
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,
                         FirstNameMr,MiddleNameMr,LastNameMr,BusinessType
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType IN ('Gale','Ota')");
            var customerGroups = customers.Rows.Cast<DataRow>()
                .Where(row => !string.IsNullOrWhiteSpace(Convert.ToString(row["PTNNumber"])))
                .Where(row => Convert.ToString(row["SourceType"]) != "Ota" ||
                              !string.IsNullOrWhiteSpace(Convert.ToString(row["GaleOtaNumber"])))
                .GroupBy(row => Market2MatchKey(
                    Convert.ToString(row["SourceType"]),
                    Convert.ToString(row["PTNNumber"]),
                    Convert.ToString(row["GaleOtaNumber"])),
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.ToList(),
                    StringComparer.OrdinalIgnoreCase);

            foreach (var record in preview.Rows)
            {
                bool isTypedRecord = record.RecordKind == "Gale" ||
                    record.RecordKind == "Ota" || record.RecordKind == "Khulijaga";
                if (!isTypedRecord)
                {
                    record.MandaiMatchStatus = "Not applicable";
                    record.MarketMappingStatus = "Not applicable";
                    continue;
                }
                string normalizedSourceCode =
                    Market2MappingService.NormalizeSourceCode(record.MandaiCode);
                int mappedMarketId;
                if (normalizedSourceCode.Length == 0)
                {
                    record.MarketMappingStatus = "No source code; select market at receipt time";
                }
                else if (sourceMarketMappings.TryGetValue(normalizedSourceCode, out mappedMarketId) &&
                    activeMarkets.ContainsKey(mappedMarketId))
                {
                    record.MarketMappingStatus =
                        "Verified: " + activeMarkets[mappedMarketId];
                }
                else if (sourceMarketMappings.ContainsKey(normalizedSourceCode))
                {
                    record.MarketMappingStatus = "Mapped market is inactive";
                }
                else
                {
                    record.MarketMappingStatus = "Unmapped; select market at receipt time";
                }

                string marketWarning = record.MarketMappingStatus == "No source code; select market at receipt time"
                    ? "No source Mandai_Code is present; receipt operators must choose an authorized market."
                    : record.MarketMappingStatus == "Unmapped; select market at receipt time"
                        ? "No verified source-code mapping exists; receipt operators must choose an authorized market."
                        : record.MarketMappingStatus == "Mapped market is inactive"
                            ? "The previous market mapping is inactive; an authorized market must be chosen at receipt time."
                            : null;
                if (!string.IsNullOrWhiteSpace(marketWarning))
                    record.Warnings = string.IsNullOrWhiteSpace(record.Warnings)
                        ? marketWarning
                        : record.Warnings + "; " + marketWarning;

                if (record.RecordKind == "Khulijaga")
                {
                    record.MandaiMatchStatus = "Not applicable";
                    continue;
                }
                if (string.IsNullOrWhiteSpace(record.PTNNumber))
                {
                    record.MandaiMatchStatus = "Missing PTN";
                    continue;
                }
                if (record.RecordKind == "Ota" && string.IsNullOrWhiteSpace(record.GalaOteNumber))
                {
                    record.MandaiMatchStatus = "Missing Ota number";
                    continue;
                }

                List<DataRow> matches;
                string key = Market2MatchKey(record.RecordKind, record.PTNNumber, record.GalaOteNumber);
                if (!customerGroups.TryGetValue(key, out matches))
                {
                    record.MandaiMatchStatus = "No exact match";
                    continue;
                }
                if (matches.Count != 1)
                {
                    record.MandaiMatchStatus = "Ambiguous match";
                    continue;
                }

                DataRow customer = matches[0];
                record.MatchedCustomerMasterId = Convert.ToInt32(customer["CustomerMasterId"]);
                record.MatchedFirstNameMr = Convert.ToString(customer["FirstNameMr"]);
                record.MatchedMiddleNameMr = Convert.ToString(customer["MiddleNameMr"]);
                record.MatchedLastNameMr = Convert.ToString(customer["LastNameMr"]);
                record.MatchedBusinessType = Convert.ToString(customer["BusinessType"]);
                record.MandaiMatchStatus = "Matched";
            }
        }

        static string Market2MatchKey(string sourceType, string ptnNumber, string galaOteNumber)
        {
            return sourceType + "\u001f" + (ptnNumber ?? "").Trim() + "\u001f" +
                (sourceType == "Ota" ? (galaOteNumber ?? "").Trim() : "");
        }

        void LoadMarket2Mappings()
        {
            var panel = (Panel)pnlMarket2.FindControl("pnlMarket2MappingAdmin");
            var grid = (GridView)pnlMarket2.FindControl("gvMarket2Mappings");
            var reportLabel = (Label)pnlMarket2.FindControl("lblMarket2Reconciliation");
            var accessLabel = (Label)pnlMarket2.FindControl("lblMarket2MappingAccess");
            bool isSystemAdministrator = IsCurrentMappingAdministrator();
            panel.Visible = true;
            grid.Visible = isSystemAdministrator;
            accessLabel.Visible = !isSystemAdministrator;
            accessLabel.Text = isSystemAdministrator
                ? ""
                : "Source-code mappings can be changed only by an active System Administrator.";

            market2ActiveMarkets = Database.Table(
                "SELECT MarketId,MarketCode,MarketName FROM dbo.Markets WHERE IsActive=1 ORDER BY MarketName");
            var report = BuildMarket2ReconciliationReport();
            reportLabel.Text = string.Format(CultureInfo.InvariantCulture,
                "Reconciliation: {0} total source rows; {1} have a verified market and active receipt type; " +
                "{2} PTN/property rows are data-ready for lookup (unmapped rows require an authorized market choice at receipt time); " +
                "{3} exact duplicate records; " +
                "{4} repeated PTNs across {5} source rows; {6} missing PTNs; " +
                "{7} rows without an optional active-market preselection (not a receipt blocker); {8} missing receipt-type mappings; " +
                "{9} remaining unresolved rows; Khulijaga GST/fee configuration gaps: {12}/{13}. " +
                "Raw rows: {10}; legacy receipt rows not imported: {11}.",
                report["totalSourceRecords"], report["successfullyMappedRecords"],
                report["successfullyReprocessedRecords"], report["duplicateRecords"],
                report["duplicatePtnValues"], report["duplicatePtnRows"],
                report["missingPtnRecords"], report["missingMarketMappings"],
                report["missingReceiptTypeMappings"], report["remainingUnresolvedRecords"],
                report["rawRecords"], report["legacyReceiptRecords"],
                report["khulijagaTaxConfigurationGaps"],
                report["khulijagaFeeConfigurationGaps"]);

            if (!isSystemAdministrator)
                return;

            var sourceRows = Database.Table(
                @";WITH LatestMarket2Batch AS
                  (
                      SELECT TOP 1 h.BatchId
                      FROM dbo.MasterImportHistory h
                      INNER JOIN dbo.ExcelImportBatch b ON b.BatchId=h.BatchId
                      WHERE h.MasterType='Market2' AND h.Status='Committed'
                        AND b.Status='Imported'
                      ORDER BY h.ImportId DESC
                  )
                  SELECT JSON_VALUE(s.RecordJson,'$.MandaiCode') AS SourceCode,
                         JSON_VALUE(s.RecordJson,'$.RecordKind') AS RecordKind
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN LatestMarket2Batch b ON b.BatchId=s.BatchId
                  WHERE s.IsValid=1 AND s.IsImported=1
                    AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Gale','Ota','Khulijaga')");
            var sourceMarketMappings = Market2MappingService.ReadLatestMappings();
            var marketNames = market2ActiveMarkets.Rows.Cast<DataRow>()
                .ToDictionary(row => Convert.ToInt32(row["MarketId"]),
                    row => Convert.ToString(row["MarketName"]) + " (" +
                        Convert.ToString(row["MarketCode"]) + ")");
            var mappingRows = new DataTable();
            mappingRows.Columns.Add("SourceCodeKey", typeof(string));
            mappingRows.Columns.Add("SourceCode", typeof(string));
            mappingRows.Columns.Add("RecordCount", typeof(int));
            mappingRows.Columns.Add("RecordKinds", typeof(string));
            mappingRows.Columns.Add("CurrentMarket", typeof(string));
            mappingRows.Columns.Add("CurrentMarketId", typeof(int));

            var groups = sourceRows.Rows.Cast<DataRow>()
                .Select(row => new
                {
                    SourceCode = Convert.ToString(row["SourceCode"]),
                    RecordKind = Convert.ToString(row["RecordKind"])
                })
                .Where(row => Market2MappingService.NormalizeSourceCode(row.SourceCode).Length > 0)
                .GroupBy(row => Market2MappingService.NormalizeSourceCode(row.SourceCode),
                    StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal);
            foreach (var group in groups)
            {
                int mappedMarketId;
                bool mapped = sourceMarketMappings.TryGetValue(group.Key, out mappedMarketId);
                string currentMarket = "";
                int? activeMarketId = null;
                if (mapped && marketNames.ContainsKey(mappedMarketId))
                {
                    activeMarketId = mappedMarketId;
                    currentMarket = marketNames[mappedMarketId];
                }
                else if (mapped)
                {
                    currentMarket = "Market ID " + mappedMarketId +
                        " (inactive; select an authorized market at receipt time)";
                }
                var kinds = group.Select(row => row.RecordKind)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(kind => kind, StringComparer.OrdinalIgnoreCase);
                mappingRows.Rows.Add(group.Key, group.First().SourceCode.Trim(),
                    group.Count(), string.Join(", ", kinds), currentMarket,
                    activeMarketId.HasValue ? (object)activeMarketId.Value : DBNull.Value);
            }
            grid.DataSource = mappingRows;
            grid.DataBind();
        }

        bool IsCurrentMappingAdministrator()
        {
            return Security.CurrentRole() == "SuperAdmin" &&
                Convert.ToInt32(Database.Scalar(
                    @"SELECT COUNT(*)
                      FROM dbo.Users u
                      INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                      WHERE u.UserId=@UserId AND u.IsActive=1
                        AND r.IsActive=1 AND r.RoleName='SuperAdmin'",
                    new SqlParameter("@UserId", Security.CurrentUserId()))) == 1;
        }

        protected void gvMarket2Mappings_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            var marketDropDown = (DropDownList)e.Row.FindControl("ddlMarketMapping");
            marketDropDown.Items.Clear();
            marketDropDown.Items.Add(new ListItem("Unmapped - block lookup", ""));
            if (market2ActiveMarkets != null)
            {
                foreach (DataRow market in market2ActiveMarkets.Rows)
                    marketDropDown.Items.Add(new ListItem(
                        Convert.ToString(market["MarketName"]) + " (" +
                        Convert.ToString(market["MarketCode"]) + ")",
                        Convert.ToString(market["MarketId"], CultureInfo.InvariantCulture)));
            }

            var data = e.Row.DataItem as DataRowView;
            if (data != null && data["CurrentMarketId"] != DBNull.Value)
                marketDropDown.SelectedValue =
                    Convert.ToString(data["CurrentMarketId"], CultureInfo.InvariantCulture);
        }

        protected void gvMarket2Mappings_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SaveMarketMapping")
                return;
            if (!IsCurrentMappingAdministrator())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Market2SourceMapping", null,
                    "Unauthorized attempt to change a source-code market mapping.",
                    null, null, false, "An active SuperAdmin account is required.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Only an active System Administrator can change source-code mappings.";
                return;
            }

            string sourceCode = Market2MappingService.NormalizeSourceCode(
                Convert.ToString(e.CommandArgument));
            var row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
            var marketDropDown = (DropDownList)row.FindControl("ddlMarketMapping");
            int selectedMarketId;
            int? marketId = null;
            if (!string.IsNullOrWhiteSpace(marketDropDown.SelectedValue))
            {
                if (!int.TryParse(marketDropDown.SelectedValue, out selectedMarketId) ||
                    Convert.ToInt32(Database.Scalar(
                        "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@Id AND IsActive=1",
                        new SqlParameter("@Id", selectedMarketId))) != 1)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Select an existing active market.";
                    return;
                }
                marketId = selectedMarketId;
            }
            if (sourceCode.Length == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "A source code is required; rows with a missing Mandai_Code cannot be mapped.";
                return;
            }

            int reprocessedRows = 0;
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    long importId;
                    string reportJson;
                    using (var latest = new SqlCommand(
                        @"SELECT TOP 1 h.ImportId,h.ReportJson
                          FROM dbo.MasterImportHistory h WITH (UPDLOCK,HOLDLOCK)
                          INNER JOIN dbo.ExcelImportBatch b ON b.BatchId=h.BatchId
                          WHERE h.MasterType='Market2' AND h.Status='Committed'
                            AND b.Status='Imported'
                          ORDER BY h.ImportId DESC",
                        connection, transaction))
                    using (var reader = latest.ExecuteReader(CommandBehavior.SingleRow))
                    {
                        if (!reader.Read())
                            throw new InvalidOperationException("No committed Market-2 import is available to map.");
                        importId = Convert.ToInt64(reader["ImportId"]);
                        reportJson = Convert.ToString(reader["ReportJson"]);
                    }

                    using (var sourceCheck = new SqlCommand(
                        @"SELECT COUNT(*)
                          FROM dbo.ExcelImportStaging s
                          INNER JOIN dbo.MasterImportHistory h
                            ON h.BatchId=s.BatchId AND h.ImportId=@ImportId
                          WHERE UPPER(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.MandaiCode'))))=@SourceCode
                            AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Gale','Ota','Khulijaga')",
                        connection, transaction))
                    {
                        sourceCheck.Parameters.Add("@ImportId", SqlDbType.BigInt).Value = importId;
                        sourceCheck.Parameters.Add("@SourceCode", SqlDbType.NVarChar, 100).Value = sourceCode;
                        if (Convert.ToInt32(sourceCheck.ExecuteScalar()) == 0)
                            throw new InvalidOperationException("The selected source code is not present in the latest imported workbook.");
                    }

                    var mappings = Market2MappingService.ReadMappingsFromReport(reportJson);
                    int previousMarketId;
                    bool hadPreviousMapping = mappings.TryGetValue(sourceCode, out previousMarketId);
                    if (marketId.HasValue)
                        mappings[sourceCode] = marketId.Value;
                    else
                        mappings.Remove(sourceCode);

                    if ((marketId.HasValue && hadPreviousMapping &&
                         previousMarketId == marketId.Value) ||
                        (!marketId.HasValue && !hadPreviousMapping))
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "success";
                        lblMessage.Text = "No mapping change was required for source code " +
                            System.Web.HttpUtility.HtmlEncode(sourceCode) + ".";
                        return;
                    }

                    reportJson = Market2MappingService.WriteMappingsToReport(reportJson, mappings);
                    using (var updateReport = new SqlCommand(
                        "UPDATE dbo.MasterImportHistory SET ReportJson=@Report WHERE ImportId=@ImportId",
                        connection, transaction))
                    {
                        updateReport.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value = reportJson;
                        updateReport.Parameters.Add("@ImportId", SqlDbType.BigInt).Value = importId;
                        if (updateReport.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The current import mapping could not be saved.");
                    }

                    reprocessedRows = Market2MappingService.ApplyMappingToCommittedRows(
                        connection, transaction, sourceCode, marketId, Security.CurrentUserId());
                    var reconciliation = BuildMarket2ReconciliationReport(connection, transaction);
                    var report = new System.Web.Script.Serialization.JavaScriptSerializer()
                        .Deserialize<Dictionary<string, object>>(reportJson);
                    report["reconciliationReport"] = reconciliation;
                    reportJson = new System.Web.Script.Serialization.JavaScriptSerializer()
                        .Serialize(report);
                    using (var updateReport = new SqlCommand(
                        "UPDATE dbo.MasterImportHistory SET ReportJson=@Report WHERE ImportId=@ImportId",
                        connection, transaction))
                    {
                        updateReport.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value = reportJson;
                        updateReport.Parameters.Add("@ImportId", SqlDbType.BigInt).Value = importId;
                        updateReport.ExecuteNonQuery();
                    }

                    AuditLogger.Write(connection, transaction, Context, "UPDATE",
                        "Market2SourceMapping", sourceCode,
                        "Verified source-code to active-market mapping changed and staged rows reprocessed.",
                        new Dictionary<string, object>
                        {
                            { "sourceCode", sourceCode },
                            { "marketId", hadPreviousMapping ? (object)previousMarketId : null }
                        },
                        new Dictionary<string, object>
                        {
                            { "sourceCode", sourceCode },
                            { "marketId", marketId },
                            { "reprocessedRows", reprocessedRows }
                        }, true, null);
                    transaction.Commit();
                }

                lblMessage.CssClass = "success";
                lblMessage.Text = marketId.HasValue
                    ? "Source code " + System.Web.HttpUtility.HtmlEncode(sourceCode) +
                      " mapped to the selected active market; " + reprocessedRows +
                      " staged rows reprocessed."
                    : "Source code " + System.Web.HttpUtility.HtmlEncode(sourceCode) +
                      " was unmapped; " + reprocessedRows +
                      " staged rows are blocked until an active market is selected.";
                LoadMarket2Mappings();
                LoadMarket2Records();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "UPDATE_FAILED", "Market2SourceMapping", sourceCode,
                    "Source-code market mapping update failed.", null, null, false,
                    "The mapping transaction was rolled back.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not save the market mapping: " + ex.Message;
            }
        }

        Dictionary<string, object> BuildMarket2ReconciliationReport(
            SqlConnection connection = null, SqlTransaction transaction = null)
        {
            bool ownsConnection = connection == null;
            if (ownsConnection)
                connection = Database.OpenConnection();
            try
            {
                var sourceRows = new List<Market2ReconciliationRow>();
                using (var command = new SqlCommand(
                    @";WITH LatestMarket2Batch AS
                      (
                          SELECT TOP 1 h.BatchId
                          FROM dbo.MasterImportHistory h
                          INNER JOIN dbo.ExcelImportBatch b ON b.BatchId=h.BatchId
                          WHERE h.MasterType='Market2' AND h.Status='Committed'
                            AND b.Status='Imported'
                          ORDER BY h.ImportId DESC
                      )
                      SELECT s.WorksheetName,s.WorksheetRow,s.RecordJson
                      FROM dbo.ExcelImportStaging s
                      INNER JOIN LatestMarket2Batch b ON b.BatchId=s.BatchId
                      WHERE s.IsValid=1 AND s.IsImported=1",
                    connection, transaction))
                using (var reader = command.ExecuteReader())
                {
                    var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                    while (reader.Read())
                    {
                        var record = serializer.Deserialize<Dictionary<string, object>>(
                            Convert.ToString(reader["RecordJson"]));
                        sourceRows.Add(new Market2ReconciliationRow
                        {
                            SourceSheet = Convert.ToString(reader["WorksheetName"]),
                            ExcelRow = Convert.ToInt32(reader["WorksheetRow"]),
                            RecordKind = JsonText(record, "RecordKind"),
                            MandaiCode = JsonText(record, "MandaiCode"),
                            PTNNumber = JsonText(record, "PTNNumber"),
                            GalaOteNumber = JsonText(record, "GalaOteNumber"),
                            ResolvedMarketId = JsonInt(record, "ResolvedMarketId"),
                            CurrentRent = JsonDecimal(record, "CurrentRent"),
                            CurrentCst = JsonDecimal(record, "CurrentCst"),
                            CurrentGst = JsonDecimal(record, "CurrentGst"),
                            CurrentParvanaFee = JsonDecimal(record, "CurrentParvanaFee")
                        });
                    }
                }

                var activeMarketIds = new HashSet<int>();
                using (var command = new SqlCommand(
                    "SELECT MarketId FROM dbo.Markets WHERE IsActive=1",
                    connection, transaction))
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        activeMarketIds.Add(reader.GetInt32(0));

                var activeReceiptTypes = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);
                using (var command = new SqlCommand(
                    "SELECT TypeName FROM dbo.ReceiptTypes WHERE IsActive=1",
                    connection, transaction))
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        activeReceiptTypes.Add(Convert.ToString(reader["TypeName"]).Trim());

                var khulijagaTaxConfiguredMarkets = new HashSet<int>();
                var khulijagaFeeConfiguredMarkets = new HashSet<int>();
                var seenKhulijagaConfigMarkets = new HashSet<int>();
                using (var command = new SqlCommand(
                    @"SELECT g.MarketId,g.CGSTPercent,g.SGSTPercent,g.ParvanaFeeAmount
                      FROM dbo.GSTConfiguration g
                      INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=g.ReceiptTypeId
                      WHERE rt.IsActive=1 AND LOWER(LTRIM(RTRIM(rt.TypeName)))='khulijaga'
                        AND g.MarketId IS NOT NULL
                        AND g.EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (g.EffectiveTo IS NULL OR g.EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY g.MarketId,g.EffectiveFrom DESC",
                    connection, transaction))
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                    {
                        int marketId = Convert.ToInt32(reader["MarketId"]);
                        if (!seenKhulijagaConfigMarkets.Add(marketId))
                            continue;
                        decimal cgst = Convert.ToDecimal(reader["CGSTPercent"]);
                        decimal sgst = Convert.ToDecimal(reader["SGSTPercent"]);
                        decimal fee = Convert.ToDecimal(reader["ParvanaFeeAmount"]);
                        if (cgst >= 0m && sgst >= 0m)
                            khulijagaTaxConfiguredMarkets.Add(marketId);
                        if (fee >= 0m)
                            khulijagaFeeConfiguredMarkets.Add(marketId);
                    }

                var typedRows = sourceRows.Where(IsTypedMarket2Row).ToList();
                var duplicateGroups = typedRows
                    .Where(row => !string.IsNullOrWhiteSpace(row.PTNNumber))
                    .GroupBy(row => Market2MatchKey(row.RecordKind, row.PTNNumber, row.GalaOteNumber),
                        StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1)
                    .ToList();
                int duplicateRecords = duplicateGroups.Sum(group => group.Count());
                var repeatedPtnGroups = typedRows
                    .Where(row => !string.IsNullOrWhiteSpace(row.PTNNumber))
                    .GroupBy(row => row.PTNNumber.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1)
                    .ToList();
                int repeatedPtnRows = repeatedPtnGroups.Sum(group => group.Count());
                var repeatedPtnKeys = new HashSet<string>(
                    repeatedPtnGroups.Select(group => group.Key),
                    StringComparer.OrdinalIgnoreCase);
                int missingPtn = typedRows.Count(row => string.IsNullOrWhiteSpace(row.PTNNumber));
                int missingMarket = typedRows.Count(row =>
                    !row.ResolvedMarketId.HasValue ||
                    !activeMarketIds.Contains(row.ResolvedMarketId.Value));
                int missingReceiptType = typedRows.Count(row =>
                    !activeReceiptTypes.Contains(row.RecordKind ?? ""));
                int missingOtaNumber = typedRows.Count(row =>
                    string.Equals(row.RecordKind, "Ota", StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(row.GalaOteNumber));
                int mapped = typedRows.Count(row =>
                    row.ResolvedMarketId.HasValue &&
                    activeMarketIds.Contains(row.ResolvedMarketId.Value) &&
                    activeReceiptTypes.Contains(row.RecordKind ?? ""));
                int reprocessed = typedRows.Count(row =>
                {
                    if (!activeReceiptTypes.Contains(row.RecordKind ?? "") ||
                        string.IsNullOrWhiteSpace(row.PTNNumber))
                        return false;
                    if (string.Equals(row.RecordKind, "Ota", StringComparison.OrdinalIgnoreCase) &&
                        string.IsNullOrWhiteSpace(row.GalaOteNumber))
                        return false;
                    if (repeatedPtnKeys.Contains(row.PTNNumber.Trim()))
                        return false;
                    if (string.Equals(row.RecordKind, "Khulijaga",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        bool hasSourceTaxRates = row.CurrentRent.HasValue &&
                            row.CurrentRent.Value > 0m &&
                            row.CurrentCst.HasValue && row.CurrentCst.Value >= 0m &&
                            row.CurrentGst.HasValue && row.CurrentGst.Value >= 0m;
                        bool hasSourceFee = row.CurrentParvanaFee.HasValue &&
                            row.CurrentParvanaFee.Value >= 0m;
                        bool hasMarketTaxConfiguration = row.ResolvedMarketId.HasValue &&
                            activeMarketIds.Contains(row.ResolvedMarketId.Value) &&
                            khulijagaTaxConfiguredMarkets.Contains(row.ResolvedMarketId.Value);
                        bool hasMarketFeeConfiguration = row.ResolvedMarketId.HasValue &&
                            activeMarketIds.Contains(row.ResolvedMarketId.Value) &&
                            khulijagaFeeConfiguredMarkets.Contains(row.ResolvedMarketId.Value);
                        if ((!hasSourceTaxRates && !hasMarketTaxConfiguration) ||
                            (!hasSourceFee && !hasMarketFeeConfiguration))
                            return false;
                    }
                    return true;
                });
                int financialGaps = typedRows.Count(row =>
                    !row.CurrentRent.HasValue || row.CurrentRent.Value <= 0m ||
                    !row.CurrentCst.HasValue || row.CurrentCst.Value < 0m ||
                    !row.CurrentGst.HasValue || row.CurrentGst.Value < 0m ||
                    !row.CurrentParvanaFee.HasValue || row.CurrentParvanaFee.Value < 0m);
                int legacyRows = sourceRows.Count(row =>
                    string.Equals(row.RecordKind, "LegacyReceipt", StringComparison.OrdinalIgnoreCase));
                int rawRows = sourceRows.Count(row =>
                    string.Equals(row.RecordKind, "Raw", StringComparison.OrdinalIgnoreCase));
                int khulijagaTaxConfigurationGaps = typedRows.Count(row =>
                    string.Equals(row.RecordKind, "Khulijaga", StringComparison.OrdinalIgnoreCase) &&
                    !(row.CurrentRent.HasValue && row.CurrentRent.Value > 0m &&
                      row.CurrentCst.HasValue && row.CurrentCst.Value >= 0m &&
                      row.CurrentGst.HasValue && row.CurrentGst.Value >= 0m) &&
                    (!row.ResolvedMarketId.HasValue ||
                     !khulijagaTaxConfiguredMarkets.Contains(row.ResolvedMarketId.Value)));
                int khulijagaFeeConfigurationGaps = typedRows.Count(row =>
                    string.Equals(row.RecordKind, "Khulijaga", StringComparison.OrdinalIgnoreCase) &&
                    (!row.CurrentParvanaFee.HasValue || row.CurrentParvanaFee.Value < 0m) &&
                    (!row.ResolvedMarketId.HasValue ||
                     !khulijagaFeeConfiguredMarkets.Contains(row.ResolvedMarketId.Value)));
                int remaining = sourceRows.Count - reprocessed;

                var unresolvedReasons = new Dictionary<string, int>
                {
                    { "Missing PTN", missingPtn },
                    { "Missing active receipt type", missingReceiptType },
                    { "Missing OTA identifier", missingOtaNumber },
                    { "Duplicate PTN/property rows", duplicateRecords },
                    { "Repeated PTN values make lookup ambiguous", repeatedPtnRows },
                    { "Missing Market-2 financial fields", financialGaps },
                    { "Khulijaga GST unavailable from source and market/type configuration", khulijagaTaxConfigurationGaps },
                    { "Khulijaga fee unavailable from source and market/type configuration", khulijagaFeeConfigurationGaps },
                    { "Legacy receipt rows without category/market/payment status", legacyRows },
                    { "Unclassified raw worksheet rows", rawRows }
                };
                return new Dictionary<string, object>
                {
                    { "totalSourceRecords", sourceRows.Count },
                    { "successfullyMappedRecords", mapped },
                    { "successfullyReprocessedRecords", reprocessed },
                    { "duplicateRecords", duplicateRecords },
                    { "duplicatePtnValues", repeatedPtnGroups.Count },
                    { "duplicatePtnRows", repeatedPtnRows },
                    { "missingPtnRecords", missingPtn },
                    { "missingMarketMappings", missingMarket },
                    { "missingReceiptTypeMappings", missingReceiptType },
                    { "remainingUnresolvedRecords", remaining },
                    { "missingOtaNumbers", missingOtaNumber },
                    { "financialSourceGaps", financialGaps },
                    { "khulijagaTaxConfigurationGaps", khulijagaTaxConfigurationGaps },
                    { "khulijagaFeeConfigurationGaps", khulijagaFeeConfigurationGaps },
                    { "legacyReceiptRecords", legacyRows },
                    { "rawRecords", rawRows },
                    { "unresolvedReasons", unresolvedReasons }
                };
            }
            finally
            {
                if (ownsConnection)
                    connection.Dispose();
            }
        }

        static bool IsTypedMarket2Row(Market2ReconciliationRow row)
        {
            return string.Equals(row.RecordKind, "Gale", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(row.RecordKind, "Ota", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(row.RecordKind, "Khulijaga", StringComparison.OrdinalIgnoreCase);
        }

        static string JsonText(Dictionary<string, object> values, string key)
        {
            object value;
            return values != null && values.TryGetValue(key, out value) && value != null
                ? Convert.ToString(value, CultureInfo.InvariantCulture)
                : "";
        }

        static int? JsonInt(Dictionary<string, object> values, string key)
        {
            int parsed;
            return int.TryParse(JsonText(values, key), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out parsed) ? (int?)parsed : null;
        }

        static decimal? JsonDecimal(Dictionary<string, object> values, string key)
        {
            decimal parsed;
            return decimal.TryParse(JsonText(values, key), NumberStyles.Number,
                CultureInfo.InvariantCulture, out parsed) ? (decimal?)parsed : null;
        }

        void ClearMarket2Preview()
        {
            Session.Remove(Market2PreviewSession);
            Session.Remove(Market2PreviewFileNameSession);
            Session.Remove(Market2SourceHashSession);
            gvMarket2Preview.DataSource = null;
            gvMarket2Preview.DataBind();
            lblMarket2Preview.Text = "";
            btnCommitMarket2.Visible = false;
            btnCancelMarket2.Visible = false;
        }

        protected void btnCommitMarket2_Click(object sender, EventArgs e)
        {
            var preview = Session[Market2PreviewSession] as ExcelMasterService.Market2Preview;
            var sourceHash = Session[Market2SourceHashSession] as byte[];
            if (preview == null || sourceHash == null || sourceHash.Length != 32 || preview.ValidCount == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Preview the Market-2 workbook again before importing.";
                return;
            }

            long importId = 0;
            bool importCommitted = false;
            Guid batchId = Guid.NewGuid();
            string fileName = SafeImportFileName(
                Convert.ToString(Session[Market2PreviewFileNameSession]), "Market-2-04-11-2025.xlsx");
            string sourceHashHex = BitConverter.ToString(sourceHash).Replace("-", "");
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    var approvedMarketMappings =
                        Market2MappingService.ReadLatestMappings(connection, transaction);
                    using (var duplicateCheck = new SqlCommand(
                        @"SELECT COUNT(*) FROM dbo.MasterImportHistory
                          WHERE MasterType='Market2' AND Status='Committed' AND SourceHash=@Hash",
                        connection, transaction))
                    {
                        duplicateCheck.Parameters.Add("@Hash", SqlDbType.Binary, 32).Value = sourceHash;
                        if (Convert.ToInt32(duplicateCheck.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("This exact workbook has already been imported.");
                    }

                    using (var batch = new SqlCommand(
                        @"INSERT INTO dbo.ExcelImportBatch
                          (BatchId,FileName,ImportedBy,Status,TotalRows,ValidRows,InvalidRows,ImportedRows,CompletedAt)
                          VALUES(@BatchId,@FileName,@UserId,'Imported',@Total,@Valid,@Invalid,@Imported,SYSUTCDATETIME())",
                        connection, transaction))
                    {
                        batch.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                        batch.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value = fileName;
                        batch.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        batch.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        batch.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        batch.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        batch.Parameters.Add("@Imported", SqlDbType.Int).Value = preview.ValidCount;
                        batch.ExecuteNonQuery();
                    }

                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson,SourceHash,BatchId)
                          VALUES('Market2',@FileName,@UserId,@Total,@Valid,@Invalid,0,
                                 @Inserted,0,0,'Committed',@Report,@Hash,@BatchId);
                          SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                        connection, transaction))
                    {
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value = fileName;
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(
                                new Dictionary<string, object>
                                {
                                    { "masterType", "Market2" },
                                    { "typedRecords", preview.TypedCount },
                                    { "rawRecords", preview.RawCount },
                                    { "warningRecords", preview.WarningCount },
                                    { "missingPtnRecords", preview.MissingPtnCount },
                                    { "missingSourceNumberRecords", preview.MissingIdentifierCount },
                                    { "duplicatePtnValues", preview.DuplicatePtnCount },
                                    { "missingMandaiCodeRecords", preview.MissingMandaiCodeCount },
                                    { "verifiedMarketMappingRows", preview.VerifiedMarketMappingCount },
                                    { "unmappedMarketCodeRows", preview.UnmappedMarketCodeCount },
                                    { "sourceMarketMappings", approvedMarketMappings },
                                    { "sourceHash", sourceHashHex }
                                });
                        history.Parameters.Add("@Hash", SqlDbType.Binary, 32).Value = sourceHash;
                        history.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                        importId = Convert.ToInt64(history.ExecuteScalar());
                    }

                    using (var bulkCopy = new SqlBulkCopy(
                        connection, SqlBulkCopyOptions.CheckConstraints, transaction))
                    using (var records = BuildMarket2StagingDataTable(batchId, preview.Rows))
                    {
                        bulkCopy.DestinationTableName = "dbo.ExcelImportStaging";
                        foreach (DataColumn column in records.Columns)
                            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                        bulkCopy.WriteToServer(records);
                    }

                    Market2MappingService.ApplyMappingsToBatch(connection, transaction,
                        batchId, approvedMarketMappings, Security.CurrentUserId());
                    string reconciliationJson =
                        new System.Web.Script.Serialization.JavaScriptSerializer()
                            .Serialize(BuildMarket2ReconciliationReport(connection, transaction));
                    using (var saveReconciliation = new SqlCommand(
                        @"UPDATE dbo.MasterImportHistory
                          SET ReportJson=JSON_MODIFY(ReportJson,'$.reconciliationReport',
                              JSON_QUERY(@Reconciliation))
                          WHERE ImportId=@ImportId",
                        connection, transaction))
                    {
                        saveReconciliation.Parameters.Add("@Reconciliation",
                            SqlDbType.NVarChar, -1).Value = reconciliationJson;
                        saveReconciliation.Parameters.Add("@ImportId",
                            SqlDbType.BigInt).Value = importId;
                        if (saveReconciliation.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException(
                                "The import reconciliation report could not be saved.");
                    }

                    AuditLogger.Write(connection, transaction, Context, "IMPORT_CREATE",
                        "Market2", importId.ToString(),
                        "Market-2 Excel source records imported without changing receipt calculations.",
                        null,
                        new Dictionary<string, object>
                        {
                            { "importId", importId },
                            { "fileName", fileName },
                            { "recordCount", preview.ValidCount },
                            { "sourceHash", sourceHashHex }
                        }, true, null);
                    transaction.Commit();
                    importCommitted = true;
                }

                ClearMarket2Preview();
                lblMarket2Preview.CssClass = "success";
                lblMarket2Preview.Text = "Imported " + preview.ValidCount + " source rows (Import ID " +
                    importId + "). Existing imports and receipt calculations were not changed.";
                lblMessage.CssClass = "success";
                lblMessage.Text = "Market-2 backend data import completed.";
                gvMarket2Records.PageIndex = 0;
                LoadMarket2Records();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, importCommitted ? "IMPORT_REFRESH_FAILED" : "IMPORT_FAILED",
                    "Market2", importId == 0 ? null : importId.ToString(),
                    importCommitted
                        ? "Market-2 workbook was imported, but the post-import list refresh failed."
                        : "Market-2 Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", fileName },
                        { "sourceHash", sourceHashHex }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = importCommitted
                    ? "Market-2 import completed (Import ID " + importId +
                      "), but the list could not refresh: " + ex.Message
                    : "Market-2 import failed: " + ex.Message;
            }
        }

        static DataTable BuildMarket2StagingDataTable(Guid batchId,
            IEnumerable<ExcelMasterService.Market2PreviewRow> rows)
        {
            var table = new DataTable();
            table.Columns.Add("BatchId", typeof(Guid));
            table.Columns.Add("WorksheetName", typeof(string));
            table.Columns.Add("WorksheetRow", typeof(int));
            table.Columns.Add("RecordJson", typeof(string));
            table.Columns.Add("IsValid", typeof(bool));
            table.Columns.Add("IsImported", typeof(bool));
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();

            foreach (var row in rows)
            {
                object rawData = string.IsNullOrWhiteSpace(row.RawDataJson)
                    ? null
                    : serializer.DeserializeObject(row.RawDataJson);
                var record = new Dictionary<string, object>
                {
                    { "RecordKind", row.RecordKind },
                    { "SourceId", row.SourceId },
                    { "SrNo", row.SrNo },
                    { "MandaiCode", row.MandaiCode },
                    { "GalaOteNumber", row.GalaOteNumber },
                    { "PTNNumber", row.PTNNumber },
                    { "FirstNameMr", row.FirstNameMr },
                    { "MiddleNameMr", row.MiddleNameMr },
                    { "LastNameMr", row.LastNameMr },
                    { "BusinessType", row.BusinessType },
                    { "MonthlyRent", row.MonthlyRent },
                    { "PreviousRent", row.PreviousRent },
                    { "PreviousCst", row.PreviousCst },
                    { "PreviousGst", row.PreviousGst },
                    { "PreviousParvanaFee", row.PreviousParvanaFee },
                    { "PreviousSevakar", row.PreviousSevakar },
                    { "PreviousTotal", row.PreviousTotal },
                    { "CurrentRent", row.CurrentRent },
                    { "CurrentCst", row.CurrentCst },
                    { "CurrentGst", row.CurrentGst },
                    { "CurrentParvanaFee", row.CurrentParvanaFee },
                    { "CurrentSevakar", row.CurrentSevakar },
                    { "CurrentTotal", row.CurrentTotal },
                    { "GalaArea", row.GalaArea },
                    { "GalaAreaUnit", row.GalaAreaUnit },
                    { "RawDataJson", rawData },
                    { "Warnings", row.Warnings }
                };
                table.Rows.Add(
                    batchId, row.SourceSheet, row.ExcelRow, serializer.Serialize(record),
                    row.Valid, row.Valid);
            }
            return table;
        }

        static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        protected void btnCancelMarket2_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", "Market2", null,
                "Market-2 Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[Market2PreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            ClearMarket2Preview();
        }

        protected void btnCommitCustomer_Click(object sender, EventArgs e)
        {
            var preview = Session[CustomerPreviewSession] as ExcelMasterService.CustomerPreview;
            if (preview == null)
            {
                lblMessage.Text = "Preview the customer workbook again.";
                return;
            }
            int inserted = 0, updated = 0, unchanged = 0;
            string sourceType = preview.Rows.Count == 0
                ? ddlSection.SelectedValue
                : preview.Rows[0].SourceType;
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var row in preview.Rows.Where(r => r.Valid))
                    {
                        int customerId = 0;
                        using (var find = new SqlCommand(
                            @"SELECT TOP 1 CustomerMasterId
                              FROM dbo.GaleOtaCustomerMaster
                              WHERE SourceType=@Source AND
                                ((@Source='Ota' AND @GalaNo IS NOT NULL AND GaleOtaNumber=@GalaNo)
                                 OR (@Source='Gale' AND @PTN IS NOT NULL AND PTNNumber=@PTN))
                              ORDER BY CustomerMasterId",
                            connection, transaction))
                        {
                            find.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = sourceType;
                            find.Parameters.Add("@GalaNo", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.GaleOtaNumber) ?? DBNull.Value;
                            find.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.PTNNumber) ?? DBNull.Value;
                            object found = find.ExecuteScalar();
                            if (found != null) customerId = Convert.ToInt32(found);
                        }

                        var before = customerId == 0 ? null : ReadCustomerAudit(connection, transaction, customerId);
                        using (var command = new SqlCommand(
                            customerId == 0
                                ? @"INSERT INTO dbo.GaleOtaCustomerMaster
                                   (SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive)
                                   VALUES(@Source,@PTN,@Gala,@First,@Middle,@Last,@Business,1);
                                   SELECT CAST(SCOPE_IDENTITY() AS INT);"
                                : @"UPDATE dbo.GaleOtaCustomerMaster
                                   SET PTNNumber=@PTN,GaleOtaNumber=@Gala,FirstNameMr=@First,
                                       MiddleNameMr=@Middle,LastNameMr=@Last,BusinessType=@Business,
                                       UpdatedAt=SYSUTCDATETIME()
                                   WHERE CustomerMasterId=@Id",
                            connection, transaction))
                        {
                            command.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = sourceType;
                            command.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.PTNNumber) ?? DBNull.Value;
                            command.Parameters.Add("@Gala", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.GaleOtaNumber) ?? DBNull.Value;
                            command.Parameters.Add("@First", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.FirstNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Middle", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.MiddleNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Last", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.LastNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Business", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.BusinessType) ?? DBNull.Value;
                            if (customerId == 0) customerId = Convert.ToInt32(command.ExecuteScalar());
                            else
                            {
                                command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                                command.ExecuteNonQuery();
                            }
                        }

                        var after = ReadCustomerAudit(connection, transaction, customerId);
                        if (before == null) inserted++;
                        else if (SameDictionary(before, after)) unchanged++;
                        else updated++;
                        AuditLogger.Write(connection, transaction, Context,
                            before == null ? "IMPORT_CREATE" : "IMPORT_UPDATE",
                            sourceType + "Customer", customerId.ToString(),
                            sourceType + " customer Excel import record applied.", before, after, true, null);
                    }

                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson)
                          VALUES(@MasterType,@FileName,@UserId,@Total,@Valid,@Invalid,@Duplicate,
                                 @Inserted,@Updated,@Unchanged,'Committed',@Report)",
                        connection, transaction))
                    {
                        history.Parameters.Add("@MasterType", SqlDbType.VarChar, 20).Value = sourceType;
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value =
                            SafeImportFileName(Convert.ToString(Session[CustomerPreviewFileNameSession]),
                                "Customer-Master.xlsx");
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Duplicate", SqlDbType.Int).Value = preview.DuplicateCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = inserted;
                        history.Parameters.Add("@Updated", SqlDbType.Int).Value = updated;
                        history.Parameters.Add("@Unchanged", SqlDbType.Int).Value = unchanged;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(
                                new Dictionary<string, object>
                                {
                                    { "masterType", sourceType },
                                    { "inserted", inserted },
                                    { "updated", updated },
                                    { "unchanged", unchanged },
                                    { "invalid", preview.InvalidCount },
                                    { "duplicate", preview.DuplicateCount },
                                    { "review", preview.ReviewCount }
                                });
                        history.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                ClearCustomerPreview();
                lblCustomerPreview.Text = "Imported " + sourceType + ". Added: " + inserted +
                    ", updated: " + updated + ", unchanged: " + unchanged + ".";
                lblMessage.CssClass = "success";
                lblMessage.Text = sourceType + " customer master import completed.";
                LoadCustomers();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "IMPORT_FAILED", sourceType + "Customer", null,
                    sourceType + " customer Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(
                            Convert.ToString(Session[CustomerPreviewFileNameSession]),
                            "Customer-Master.xlsx") }
                    }, false,
                    "Import transaction did not complete.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Customer import failed: " + ex.Message;
            }
        }

        protected void btnCancelCustomer_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", ddlSection.SelectedValue + "Customer", null,
                "Customer Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[CustomerPreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            ClearCustomerPreview();
        }

        protected void btnSaveCustomer_Click(object sender, EventArgs e)
        {
            string source = ddlSection.SelectedValue;
            if ((source != "Gale" && source != "Ota") ||
                new[] { txtCustomerPtn.Text,
                    source == "Ota" ? txtCustomerGalaNo.Text : "",
                    txtCustomerFirst.Text,
                    txtCustomerMiddle.Text, txtCustomerLast.Text, txtCustomerBusiness.Text }
                    .All(string.IsNullOrWhiteSpace))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter at least one customer master value.";
                return;
            }
            int customerId = string.IsNullOrEmpty(hfCustomerId.Value) ? 0 : Convert.ToInt32(hfCustomerId.Value);
            bool isNew = customerId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = customerId == 0 ? null : ReadCustomerAudit(connection, transaction, customerId);
                if (customerId != 0 &&
                    (before == null || !string.Equals(
                        Convert.ToString(before["SourceType"]), source, StringComparison.OrdinalIgnoreCase)))
                {
                    transaction.Rollback();
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Reload the customer from its matching Gale or Ota master before editing.";
                    return;
                }
                string identifier = source == "Ota" ? DbText(txtCustomerGalaNo.Text) : DbText(txtCustomerPtn.Text);
                if (identifier != null)
                {
                    string identifierColumn = source == "Ota" ? "GaleOtaNumber" : "PTNNumber";
                    using (var check = new SqlCommand(
                        @"SELECT COUNT(*) FROM dbo.GaleOtaCustomerMaster
                          WHERE SourceType=@Source AND " + identifierColumn + @"=@Identifier
                            AND (@Id=0 OR CustomerMasterId<>@Id)",
                        connection, transaction))
                    {
                        check.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = source;
                        check.Parameters.Add("@Identifier", SqlDbType.NVarChar, 30).Value = identifier;
                        check.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        {
                            transaction.Rollback();
                            lblMessage.CssClass = "error";
                            lblMessage.Text = "That customer identification number is already in use.";
                            return;
                        }
                    }
                }
                using (var command = new SqlCommand(
                    customerId == 0
                        ? @"INSERT INTO dbo.GaleOtaCustomerMaster
                           (SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive)
                           VALUES(@Source,@PTN,@Gala,@First,@Middle,@Last,@Business,1);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.GaleOtaCustomerMaster
                           SET PTNNumber=@PTN,GaleOtaNumber=@Gala,FirstNameMr=@First,
                               MiddleNameMr=@Middle,LastNameMr=@Last,BusinessType=@Business,
                               UpdatedAt=SYSUTCDATETIME() WHERE CustomerMasterId=@Id",
                    connection, transaction))
                {
                    command.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = source;
                    command.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                        (object)DbText(txtCustomerPtn.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Gala", SqlDbType.NVarChar, 30).Value =
                        source == "Ota" ? (object)DbText(txtCustomerGalaNo.Text) ?? DBNull.Value : DBNull.Value;
                    command.Parameters.Add("@First", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerFirst.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Middle", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerMiddle.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Last", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerLast.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Business", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerBusiness.Text) ?? DBNull.Value;
                    if (customerId == 0) customerId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadCustomerAudit(connection, transaction, customerId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    source + "Customer", customerId.ToString(), source + " customer master record saved.",
                    before, after, true, null);
                transaction.Commit();
            }
            ClearCustomerFields();
            lblMessage.CssClass = "success";
            lblMessage.Text = "Customer saved.";
            LoadCustomers();
        }

        protected void btnSearchCustomer_Click(object sender, EventArgs e)
        {
            gvCustomers.PageIndex = 0;
            LoadCustomers();
        }

        protected void ddlCustomerStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            gvCustomers.PageIndex = 0;
            LoadCustomers();
        }

        void LoadCustomers()
        {
            string source = ddlSection.SelectedValue;
            if (source != "Gale" && source != "Ota") source = "Gale";
            string sql =
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,
                         BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType=@Source";
            var parameters = new List<SqlParameter>();
            parameters.Add(new SqlParameter("@Source", source));
            if (ddlCustomerStatus.SelectedValue == "Active") sql += " AND IsActive=1";
            if (ddlCustomerStatus.SelectedValue == "Inactive") sql += " AND IsActive=0";
            string search = txtCustomerSearch.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += @" AND (PTNNumber LIKE @Search OR GaleOtaNumber LIKE @Search
                              OR FirstNameMr LIKE @Search OR MiddleNameMr LIKE @Search
                              OR LastNameMr LIKE @Search OR BusinessType LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY CustomerMasterId";
            BindPagedGrid(gvCustomers, lblCustomerPageInfo, Database.Table(sql, parameters.ToArray()));
        }

        protected void gvCustomers_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCustomers.PageIndex = e.NewPageIndex;
            LoadCustomers();
        }

        protected void gvCustomers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditCustomer" && e.CommandName != "ToggleCustomer") return;
            int customerId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditCustomer")
            {
                var row = Database.Table(
                    @"SELECT * FROM dbo.GaleOtaCustomerMaster WHERE CustomerMasterId=@Id",
                    new SqlParameter("@Id", customerId)).Rows[0];
                hfCustomerId.Value = Convert.ToString(row["CustomerMasterId"]);
                txtCustomerPtn.Text = Convert.ToString(row["PTNNumber"]);
                txtCustomerGalaNo.Text = Convert.ToString(row["GaleOtaNumber"]);
                txtCustomerFirst.Text = Convert.ToString(row["FirstNameMr"]);
                txtCustomerMiddle.Text = Convert.ToString(row["MiddleNameMr"]);
                txtCustomerLast.Text = Convert.ToString(row["LastNameMr"]);
                txtCustomerBusiness.Text = Convert.ToString(row["BusinessType"]);
            }
            if (e.CommandName == "ToggleCustomer")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadCustomerAudit(connection, transaction, customerId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.GaleOtaCustomerMaster
                          SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,UpdatedAt=SYSUTCDATETIME()
                          WHERE CustomerMasterId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadCustomerAudit(connection, transaction, customerId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE",
                        ddlSection.SelectedValue + "Customer", customerId.ToString(),
                        "Customer active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadCustomers();
            }
        }

        protected void btnExportCustomer_Click(object sender, EventArgs e)
        {
            string source = ddlSection.SelectedValue;
            var table = Database.Table(
                @"SELECT PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType=@Source ORDER BY CustomerMasterId",
                new SqlParameter("@Source", source));
            var provider = new CustomerDataProvider(table);
            byte[] data = ExcelMasterService.ExportCustomers(provider, source);
            string fileName = source + "-Customer-Master.xlsx";
            AuditLogger.Write(Context, "EXPORT", source + "Customer", null,
                source + " customer master Excel export completed.", null,
                new Dictionary<string, object> { { "fileName", fileName } }, true, null);
            Download(data, fileName);
        }

        protected void btnSearchMarket2_Click(object sender, EventArgs e)
        {
            gvMarket2Records.PageIndex = 0;
            LoadMarket2Records();
        }

        protected void gvMarket2Records_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMarket2Records.PageIndex = e.NewPageIndex;
            LoadMarket2Records();
        }

        static string Market2SearchClause()
        {
            return @" WHERE (LOWER(r.SourceSheet) LIKE LOWER(@Search) OR LOWER(r.RecordKind) LIKE LOWER(@Search)
                         OR LOWER(r.MandaiCode) LIKE LOWER(@Search) OR LOWER(r.GalaOteNumber) LIKE LOWER(@Search)
                         OR LOWER(r.PTNNumber) LIKE LOWER(@Search) OR LOWER(r.FirstNameMr) LIKE LOWER(@Search)
                         OR LOWER(r.MiddleNameMr) LIKE LOWER(@Search) OR LOWER(r.LastNameMr) LIKE LOWER(@Search)
                         OR LOWER(r.BusinessType) LIKE LOWER(@Search) OR LOWER(r.MobileNumber) LIKE LOWER(@Search)
                         OR LOWER(r.RawDataJson) LIKE LOWER(@Search)
                         OR LOWER(mandai.FirstNameMr) LIKE LOWER(@Search)
                         OR LOWER(mandai.MiddleNameMr) LIKE LOWER(@Search)
                         OR LOWER(mandai.LastNameMr) LIKE LOWER(@Search)
                         OR LOWER(mandai.BusinessType) LIKE LOWER(@Search))";
        }

        void LoadMarket2Records()
        {
            string sql = Market2RowsCte +
                @"SELECT r.StagingId,r.SourceSheet,r.ExcelRowNumber,r.RecordKind,r.MandaiCode,r.GalaOteNumber,
                         r.PTNNumber,r.FirstNameMr,r.BusinessType,r.MobileNumber,r.PreviousTotal,r.CurrentTotal,r.GalaArea,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota','Khulijaga') THEN 'Not applicable'
                              WHEN NULLIF(r.MandaiCode,'') IS NULL THEN 'No source code; select market at receipt time'
                              WHEN mappedMarket.MarketId IS NULL THEN 'Unmapped; select market at receipt time'
                              ELSE 'Verified: ' + mappedMarket.MarketName END AS MarketMappingStatus,
                         CASE WHEN r.RecordKind='LegacyReceipt'
                                  THEN 'Legacy receipt lacks market/category and amount-received/payment-status mapping; not imported.'
                              WHEN r.RecordKind='Raw'
                                  THEN 'Raw worksheet row has no supported receipt classification; not imported.'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN.'
                              WHEN typeMap.ReceiptTypeId IS NULL THEN 'No active receipt-type mapping.'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota identifier.'
                              WHEN r.PTNMatchCount>1 THEN 'PTN occurs in multiple source rows; property/category resolution required.'
                              WHEN r.RecordKind='Khulijaga' AND
                                   ((NOT (COALESCE(r.CurrentRent,0)>0
                                         AND COALESCE(r.CurrentCst,-1)>=0
                                         AND COALESCE(r.CurrentGst,-1)>=0)
                                     AND khulijagaConfig.ConfigId IS NULL)
                                    OR (COALESCE(r.CurrentParvanaFee,-1)<0
                                        AND khulijagaConfig.ConfigId IS NULL))
                                  THEN 'Khulijaga financial values are incomplete; configure verified market-specific rates/fee.'
                              ELSE 'PTN lookup is available; select an authorized market at receipt time if no mapping exists.'
                         END AS ResolutionStatus,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota','Khulijaga') THEN 'Not applicable'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota number'
                              WHEN r.PTNMatchCount>1 THEN 'Ambiguous PTN'
                              WHEN r.MandaiMatchCount=0 THEN 'No exact match'
                              WHEN r.MandaiMatchCount=1 THEN 'Matched'
                              ELSE 'Ambiguous match' END AS MandaiMatchStatus,
                         mandai.FirstNameMr AS MatchedFirstNameMr,
                         mandai.BusinessType AS MatchedBusinessType
                  FROM Market2RowsWithCustomerMatches r
                  LEFT JOIN dbo.GaleOtaCustomerMaster mandai
                    ON mandai.CustomerMasterId=r.MatchedCustomerMasterId
                   AND r.MandaiMatchCount=1
                  LEFT JOIN dbo.Markets mappedMarket
                    ON mappedMarket.MarketId=r.ResolvedMarketId AND mappedMarket.IsActive=1
                  OUTER APPLY (
                      SELECT TOP 1 g.ConfigId
                      FROM dbo.GSTConfiguration g
                      INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=g.ReceiptTypeId
                      WHERE rt.IsActive=1 AND LOWER(LTRIM(RTRIM(rt.TypeName)))='khulijaga'
                        AND g.MarketId=mappedMarket.MarketId
                        AND g.CGSTPercent>=0 AND g.SGSTPercent>=0 AND g.ParvanaFeeAmount>=0
                        AND g.EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (g.EffectiveTo IS NULL OR g.EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY g.EffectiveFrom DESC
                  ) khulijagaConfig
                  LEFT JOIN dbo.ReceiptTypes typeMap
                    ON typeMap.IsActive=1
                   AND LOWER(LTRIM(RTRIM(typeMap.TypeName)))=LOWER(LTRIM(RTRIM(r.RecordKind)))
                  ";
            var parameters = new List<SqlParameter>();
            string search = txtMarket2Search.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += Market2SearchClause();
                parameters.Add(new SqlParameter("@Search", SqlDbType.NVarChar, 202)
                {
                    Value = "%" + search + "%"
                });
            }
            sql += " ORDER BY r.SourceSheet,r.ExcelRowNumber";
            BindPagedGrid(gvMarket2Records, lblMarket2PageInfo,
                Database.Table(sql, parameters.ToArray()));
        }

        protected void btnClearMarket2Search_Click(object sender, EventArgs e)
        {
            txtMarket2Search.Text = "";
            gvMarket2Records.PageIndex = 0;
            LoadMarket2Records();
        }

        protected void btnAddMarket2Record_Click(object sender, EventArgs e)
        {
            ClearMarket2RecordForm();
            ltMarket2RecordFormTitle.Text = "Add backend record";
            pnlMarket2RecordEdit.Visible = true;
        }

        protected void btnCancelMarket2Record_Click(object sender, EventArgs e)
        {
            ClearMarket2RecordForm();
            pnlMarket2RecordEdit.Visible = false;
        }

        protected void gvMarket2Records_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditMarket2Record" &&
                e.CommandName != "DeleteMarket2Record")
                return;

            int stagingId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out stagingId) || stagingId <= 0)
                throw new InvalidOperationException("The selected Market-2 row has an invalid identifier.");

            if (e.CommandName == "DeleteMarket2Record")
            {
                DeleteMarket2Record(stagingId);
                return;
            }

            DataTable record = LoadMarket2Record(stagingId);
            if (record.Rows.Count != 1)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "That backend record is no longer active. Refresh the list and try again.";
                LoadMarket2Records();
                return;
            }
            var values = new System.Web.Script.Serialization.JavaScriptSerializer()
                .Deserialize<Dictionary<string, object>>(
                    Convert.ToString(record.Rows[0]["RecordJson"], CultureInfo.InvariantCulture));
            if (values == null)
                throw new InvalidOperationException("The selected Market-2 record does not contain a JSON object.");

            hfMarket2StagingId.Value = stagingId.ToString(CultureInfo.InvariantCulture);
            FillMarket2RecordForm(values);
            ltMarket2RecordFormTitle.Text = "Edit backend record";
            pnlMarket2RecordEdit.Visible = true;
        }

        DataTable LoadMarket2Record(int stagingId)
        {
            return Database.Table(
                @"SELECT s.StagingId,s.BatchId,s.WorksheetName,s.WorksheetRow,s.RecordJson
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN dbo.ExcelImportBatch b
                    ON b.BatchId=s.BatchId AND b.Status='Imported'
                  INNER JOIN (
                      SELECT TOP 1 BatchId
                      FROM dbo.MasterImportHistory
                      WHERE MasterType='Market2' AND Status='Committed'
                      ORDER BY ImportId DESC
                  ) latest ON latest.BatchId=s.BatchId
                  WHERE s.StagingId=@Id AND s.IsValid=1 AND s.IsImported=1",
                new SqlParameter("@Id", SqlDbType.Int) { Value = stagingId });
        }

        static object Market2JsonValue(IDictionary<string, object> values, string key)
        {
            object value;
            return values.TryGetValue(key, out value) && value != null ? value : "";
        }

        void FillMarket2RecordForm(IDictionary<string, object> values)
        {
            string recordKind = Convert.ToString(Market2JsonValue(values, "RecordKind"),
                CultureInfo.InvariantCulture);
            ddlManagedMarket2Type.ClearSelection();
            ListItem typeItem = ddlManagedMarket2Type.Items.FindByValue(recordKind);
            if (typeItem != null) typeItem.Selected = true;
            txtManagedMarket2Code.Text = Convert.ToString(Market2JsonValue(values, "MandaiCode"), CultureInfo.InvariantCulture);
            txtManagedMarket2Ptn.Text = Convert.ToString(Market2JsonValue(values, "PTNNumber"), CultureInfo.InvariantCulture);
            txtManagedMarket2Number.Text = Convert.ToString(Market2JsonValue(values, "GalaOteNumber"), CultureInfo.InvariantCulture);
            txtManagedMarket2FirstName.Text = Convert.ToString(Market2JsonValue(values, "FirstNameMr"), CultureInfo.InvariantCulture);
            txtManagedMarket2MiddleName.Text = Convert.ToString(Market2JsonValue(values, "MiddleNameMr"), CultureInfo.InvariantCulture);
            txtManagedMarket2LastName.Text = Convert.ToString(Market2JsonValue(values, "LastNameMr"), CultureInfo.InvariantCulture);
            txtManagedMarket2BusinessType.Text = Convert.ToString(Market2JsonValue(values, "BusinessType"), CultureInfo.InvariantCulture);
            txtManagedMarket2Mobile.Text = Convert.ToString(Market2JsonValue(values, "MobileNumber"), CultureInfo.InvariantCulture);
            txtManagedMarket2MonthlyRent.Text = Convert.ToString(Market2JsonValue(values, "MonthlyRent"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousRent.Text = Convert.ToString(Market2JsonValue(values, "PreviousRent"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousCst.Text = Convert.ToString(Market2JsonValue(values, "PreviousCst"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousGst.Text = Convert.ToString(Market2JsonValue(values, "PreviousGst"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousFee.Text = Convert.ToString(Market2JsonValue(values, "PreviousParvanaFee"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousSevakar.Text = Convert.ToString(Market2JsonValue(values, "PreviousSevakar"), CultureInfo.InvariantCulture);
            txtManagedMarket2PreviousTotal.Text = Convert.ToString(Market2JsonValue(values, "PreviousTotal"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentRent.Text = Convert.ToString(Market2JsonValue(values, "CurrentRent"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentCst.Text = Convert.ToString(Market2JsonValue(values, "CurrentCst"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentGst.Text = Convert.ToString(Market2JsonValue(values, "CurrentGst"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentFee.Text = Convert.ToString(Market2JsonValue(values, "CurrentParvanaFee"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentSevakar.Text = Convert.ToString(Market2JsonValue(values, "CurrentSevakar"), CultureInfo.InvariantCulture);
            txtManagedMarket2CurrentTotal.Text = Convert.ToString(Market2JsonValue(values, "CurrentTotal"), CultureInfo.InvariantCulture);
            txtManagedMarket2Area.Text = Convert.ToString(Market2JsonValue(values, "GalaArea"), CultureInfo.InvariantCulture);
            txtManagedMarket2AreaUnit.Text = Convert.ToString(Market2JsonValue(values, "GalaAreaUnit"), CultureInfo.InvariantCulture);
        }

        static bool TryParseMarket2Amount(TextBox input, string label, out decimal? value, out string error)
        {
            value = null;
            error = null;
            if (string.IsNullOrWhiteSpace(input.Text)) return true;
            decimal parsed;
            if (!decimal.TryParse(input.Text.Trim(), NumberStyles.Number,
                CultureInfo.InvariantCulture, out parsed) || parsed < 0 ||
                parsed > (label == "Gala Area" ? 99999999999999.9999M : 9999999999999999.99M))
            {
                error = label + " must be a non-negative number.";
                return false;
            }
            value = parsed;
            return true;
        }

        protected void btnSaveMarket2Record_Click(object sender, EventArgs e)
        {
            string recordKind = ddlManagedMarket2Type.SelectedValue;
            if (recordKind != "Gale" && recordKind != "Ota" && recordKind != "Khulijaga")
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a supported receipt type.";
                return;
            }
            string ptn = DbText(txtManagedMarket2Ptn.Text);
            if (string.IsNullOrWhiteSpace(ptn))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "PTN Number is required for a managed receipt record.";
                return;
            }
            if (recordKind == "Ota" && string.IsNullOrWhiteSpace(txtManagedMarket2Number.Text))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Gale/Ota Number is required for an Ota record.";
                return;
            }
            if (ptn.Length > 30 || (txtManagedMarket2Number.Text ?? "").Trim().Length > 30 ||
                (txtManagedMarket2FirstName.Text ?? "").Trim().Length > 150 ||
                (txtManagedMarket2MiddleName.Text ?? "").Trim().Length > 150 ||
                (txtManagedMarket2LastName.Text ?? "").Trim().Length > 150 ||
                (txtManagedMarket2BusinessType.Text ?? "").Trim().Length > 150 ||
                (txtManagedMarket2AreaUnit.Text ?? "").Trim().Length > 40)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "One or more text fields exceed their allowed length.";
                return;
            }
            string mobile = DbText(txtManagedMarket2Mobile.Text);
            if (!string.IsNullOrEmpty(mobile) &&
                (mobile.Length < 7 || mobile.Length > 15 || mobile.Any(c => !char.IsDigit(c))))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Mobile Number must contain 7 to 15 digits.";
                return;
            }

            var amounts = new Dictionary<string, decimal?>();
            TextBox[] amountInputs =
            {
                txtManagedMarket2MonthlyRent, txtManagedMarket2PreviousRent,
                txtManagedMarket2PreviousCst, txtManagedMarket2PreviousGst,
                txtManagedMarket2PreviousFee, txtManagedMarket2PreviousSevakar,
                txtManagedMarket2PreviousTotal, txtManagedMarket2CurrentRent,
                txtManagedMarket2CurrentCst, txtManagedMarket2CurrentGst,
                txtManagedMarket2CurrentFee, txtManagedMarket2CurrentSevakar,
                txtManagedMarket2CurrentTotal, txtManagedMarket2Area
            };
            string[] amountNames =
            {
                "Monthly Rent", "Previous Rent", "Previous CST", "Previous GST",
                "Previous Parvana Fee", "Previous Sevakar", "Previous Total",
                "Current Rent", "Current CST", "Current GST", "Current Parvana Fee",
                "Current Sevakar", "Current Total", "Gala Area"
            };
            for (int i = 0; i < amountInputs.Length; i++)
            {
                decimal? parsed;
                string error;
                if (!TryParseMarket2Amount(amountInputs[i], amountNames[i], out parsed, out error))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = error;
                    return;
                }
                amounts[amountNames[i]] = parsed;
            }

            int stagingId = 0;
            if (!string.IsNullOrWhiteSpace(hfMarket2StagingId.Value) &&
                (!int.TryParse(hfMarket2StagingId.Value, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out stagingId) || stagingId <= 0))
                throw new InvalidOperationException("The selected Market-2 row has an invalid identifier.");

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                Guid batchId;
                using (var command = new SqlCommand(
                    @"SELECT TOP 1 b.BatchId
                      FROM dbo.MasterImportHistory h
                      INNER JOIN dbo.ExcelImportBatch b ON b.BatchId=h.BatchId AND b.Status='Imported'
                      WHERE h.MasterType='Market2' AND h.Status='Committed'
                      ORDER BY h.ImportId DESC",
                    connection, transaction))
                {
                    object result = command.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                    {
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "Import the Market-2 workbook before managing backend records.";
                        return;
                    }
                    batchId = (Guid)result;
                }

                string sourceSheet = "Manual";
                int worksheetRow = 0;
                string sourceId = "MANUAL-" + Guid.NewGuid().ToString("N");
                Dictionary<string, object> values;
                Dictionary<string, object> before = null;
                if (stagingId > 0)
                {
                    DataTable existing = LoadMarket2RecordForUpdate(
                        connection, transaction, stagingId, batchId);
                    if (existing.Rows.Count != 1)
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "That backend record is no longer active. Refresh the list and try again.";
                        LoadMarket2Records();
                        return;
                    }

                    DataRow existingRow = existing.Rows[0];
                    sourceSheet = Convert.ToString(existingRow["WorksheetName"], CultureInfo.InvariantCulture);
                    worksheetRow = Convert.ToInt32(existingRow["WorksheetRow"], CultureInfo.InvariantCulture);
                    string oldJson = Convert.ToString(existingRow["RecordJson"], CultureInfo.InvariantCulture);
                    values = new System.Web.Script.Serialization.JavaScriptSerializer()
                        .Deserialize<Dictionary<string, object>>(oldJson);
                    if (values == null)
                        throw new InvalidOperationException("The selected Market-2 record does not contain a JSON object.");
                    sourceId = Convert.ToString(Market2JsonValue(values, "SourceId"),
                        CultureInfo.InvariantCulture);
                    before = new Dictionary<string, object>
                    {
                        { "WorksheetName", sourceSheet }, { "WorksheetRow", worksheetRow },
                        { "IsValid", existingRow["IsValid"] }, { "IsImported", existingRow["IsImported"] },
                        { "RecordJson", oldJson }
                    };
                }
                else
                {
                    using (var command = new SqlCommand(
                        @"SELECT ISNULL(MAX(WorksheetRow),0)+1
                          FROM dbo.ExcelImportStaging WITH (UPDLOCK,HOLDLOCK)
                          WHERE BatchId=@BatchId AND WorksheetName=@Sheet",
                        connection, transaction))
                    {
                        command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                        command.Parameters.Add("@Sheet", SqlDbType.NVarChar, 128).Value = sourceSheet;
                        worksheetRow = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                    values = new Dictionary<string, object>
                    {
                        { "SourceId", sourceId },
                        { "SrNo", worksheetRow.ToString(CultureInfo.InvariantCulture) }
                    };
                }

                values["RecordKind"] = recordKind;
                values["PTNNumber"] = ptn;
                values["GalaOteNumber"] = DbText(txtManagedMarket2Number.Text);
                values["FirstNameMr"] = DbText(txtManagedMarket2FirstName.Text);
                values["MiddleNameMr"] = DbText(txtManagedMarket2MiddleName.Text);
                values["LastNameMr"] = DbText(txtManagedMarket2LastName.Text);
                values["BusinessType"] = DbText(txtManagedMarket2BusinessType.Text);
                values["MobileNumber"] = mobile;
                values["MonthlyRent"] = amounts["Monthly Rent"];
                values["PreviousRent"] = amounts["Previous Rent"];
                values["PreviousCst"] = amounts["Previous CST"];
                values["PreviousGst"] = amounts["Previous GST"];
                values["PreviousParvanaFee"] = amounts["Previous Parvana Fee"];
                values["PreviousSevakar"] = amounts["Previous Sevakar"];
                values["PreviousTotal"] = amounts["Previous Total"];
                values["CurrentRent"] = amounts["Current Rent"];
                values["CurrentCst"] = amounts["Current CST"];
                values["CurrentGst"] = amounts["Current GST"];
                values["CurrentParvanaFee"] = amounts["Current Parvana Fee"];
                values["CurrentSevakar"] = amounts["Current Sevakar"];
                values["CurrentTotal"] = amounts["Current Total"];
                values["GalaArea"] = amounts["Gala Area"];
                values["GalaAreaUnit"] = DbText(txtManagedMarket2AreaUnit.Text);
                string recordJson = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(values);

                using (var command = new SqlCommand(stagingId > 0
                    ? @"UPDATE dbo.ExcelImportStaging
                        SET RecordJson=@Json,IsValid=1,IsImported=1
                        WHERE StagingId=@Id AND BatchId=@BatchId AND IsValid=1 AND IsImported=1"
                    : @"INSERT INTO dbo.ExcelImportStaging
                            (BatchId,WorksheetName,WorksheetRow,RecordJson,IsValid,IsImported)
                        VALUES(@BatchId,@Sheet,@Row,@Json,1,1);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    connection, transaction))
                {
                    command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                    command.Parameters.Add("@Json", SqlDbType.NVarChar, -1).Value = recordJson;
                    if (stagingId > 0)
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = stagingId;
                        if (command.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The Market-2 record was changed by another user.");
                    }
                    else
                    {
                        command.Parameters.Add("@Sheet", SqlDbType.NVarChar, 128).Value = sourceSheet;
                        command.Parameters.Add("@Row", SqlDbType.Int).Value = worksheetRow;
                        stagingId = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                }

                var after = new Dictionary<string, object>
                {
                    { "StagingId", stagingId }, { "WorksheetName", sourceSheet },
                    { "WorksheetRow", worksheetRow }, { "IsValid", true },
                    { "IsImported", true }, { "RecordJson", recordJson }
                };
                AuditLogger.Write(connection, transaction, Context,
                    before == null ? "CREATE" : "UPDATE", "Market2Record",
                    stagingId.ToString(CultureInfo.InvariantCulture),
                    before == null
                        ? "Manually added a managed Market-2 receipt record."
                        : "Updated a managed Market-2 receipt record while preserving its source row and raw data.",
                    before, after, true, null);
                transaction.Commit();
            }

            ClearMarket2RecordForm();
            pnlMarket2RecordEdit.Visible = false;
            gvMarket2Records.PageIndex = 0;
            lblMessage.CssClass = "success";
            lblMessage.Text = "Market-2 backend record saved.";
            LoadMarket2Records();
        }

        DataTable LoadMarket2RecordForUpdate(SqlConnection connection, SqlTransaction transaction,
            int stagingId, Guid batchId)
        {
            using (var command = new SqlCommand(
                @"SELECT StagingId,BatchId,WorksheetName,WorksheetRow,RecordJson,IsValid,IsImported
                  FROM dbo.ExcelImportStaging WITH (UPDLOCK,HOLDLOCK)
                  WHERE StagingId=@Id AND BatchId=@BatchId AND IsValid=1 AND IsImported=1",
                connection, transaction))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = stagingId;
                command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                return table;
            }
        }

        void DeleteMarket2Record(int stagingId)
        {
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                var before = ReadAuditRow(connection, transaction,
                    @"SELECT s.StagingId,s.WorksheetName,s.WorksheetRow,s.IsValid,s.IsImported,s.RecordJson
                      FROM dbo.ExcelImportStaging s WITH (UPDLOCK,HOLDLOCK)
                      INNER JOIN (
                          SELECT TOP 1 BatchId FROM dbo.MasterImportHistory
                          WHERE MasterType='Market2' AND Status='Committed'
                          ORDER BY ImportId DESC
                      ) latest ON latest.BatchId=s.BatchId
                      WHERE s.StagingId=@Id AND s.IsValid=1 AND s.IsImported=1",
                    stagingId);
                if (before == null)
                {
                    transaction.Rollback();
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "That backend record is no longer active. Refresh the list and try again.";
                    LoadMarket2Records();
                    return;
                }
                using (var command = new SqlCommand(
                    @"UPDATE dbo.ExcelImportStaging
                      SET IsValid=0,IsImported=0
                      WHERE StagingId=@Id AND IsValid=1 AND IsImported=1",
                    connection, transaction))
                {
                    command.Parameters.Add("@Id", SqlDbType.Int).Value = stagingId;
                    if (command.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("The Market-2 record was changed by another user.");
                }
                var after = new Dictionary<string, object>(before);
                after["IsValid"] = false;
                after["IsImported"] = false;
                AuditLogger.Write(connection, transaction, Context, "DELETE",
                    "Market2Record", stagingId.ToString(CultureInfo.InvariantCulture),
                    "Soft-deleted a managed Market-2 record; source data and audit history were retained.",
                    before, after, true, null);
                transaction.Commit();
            }
            lblMessage.CssClass = "success";
            lblMessage.Text = "Market-2 record removed from active backend and receipt searches.";
            LoadMarket2Records();
        }

        void ClearMarket2RecordForm()
        {
            hfMarket2StagingId.Value = "";
            ddlManagedMarket2Type.ClearSelection();
            ddlManagedMarket2Type.Items[0].Selected = true;
            ddlManagedMarket2Type.Enabled = true;
            txtManagedMarket2Code.Text = "";
            txtManagedMarket2Ptn.Text = "";
            txtManagedMarket2Number.Text = "";
            txtManagedMarket2FirstName.Text = "";
            txtManagedMarket2MiddleName.Text = "";
            txtManagedMarket2LastName.Text = "";
            txtManagedMarket2BusinessType.Text = "";
            txtManagedMarket2Mobile.Text = "";
            txtManagedMarket2MonthlyRent.Text = "";
            txtManagedMarket2PreviousRent.Text = "";
            txtManagedMarket2PreviousCst.Text = "";
            txtManagedMarket2PreviousGst.Text = "";
            txtManagedMarket2PreviousFee.Text = "";
            txtManagedMarket2PreviousSevakar.Text = "";
            txtManagedMarket2PreviousTotal.Text = "";
            txtManagedMarket2CurrentRent.Text = "";
            txtManagedMarket2CurrentCst.Text = "";
            txtManagedMarket2CurrentGst.Text = "";
            txtManagedMarket2CurrentFee.Text = "";
            txtManagedMarket2CurrentSevakar.Text = "";
            txtManagedMarket2CurrentTotal.Text = "";
            txtManagedMarket2Area.Text = "";
            txtManagedMarket2AreaUnit.Text = "";
        }

        protected void btnExportMarket2_Click(object sender, EventArgs e)
        {
            var table = LoadMarket2ExportData();
            byte[] data = ExcelMasterService.WriteWorkbook("Market2",
                new[]
                {
                    "Import ID", "Source Sheet", "Excel Row", "Source Type", "Source ID", "Serial Number",
                    "Mandai Code", "Gala/Ota Number", "PTN Number", "First Name (Marathi)",
                    "Middle Name (Marathi)", "Last Name (Marathi)", "Business Type", "Mobile Number",
                    "Monthly Rent", "Previous Rent", "Previous CST", "Previous GST", "Previous Parvana Fee",
                    "Previous Sevakar", "Previous Total", "Current Rent", "Current CST", "Current GST",
                    "Current Parvana Fee", "Current Sevakar", "Current Total", "Gala Area",
                    "Gala Area Unit", "Raw Source Data (JSON)", "Resolved Market ID",
                    "Market Mapping Status", "Resolution / Unresolved Reason", "Mandai Match Status",
                    "Matched Customer Master ID", "Matched PTN", "Matched First Name (Marathi)",
                    "Matched Middle Name (Marathi)", "Matched Last Name (Marathi)",
                    "Matched Business Type"
                },
                new Market2DataProvider(table).GetRows());
            const string fileName = "Market-2-Backend-Data.xlsx";
            AuditLogger.Write(Context, "EXPORT", "Market2", null,
                "Market-2 backend data Excel export completed.", null,
                new Dictionary<string, object>
                {
                    { "fileName", fileName }, { "recordCount", table.Rows.Count },
                    { "searchApplied", !string.IsNullOrWhiteSpace(txtMarket2Search.Text) }
                }, true, null);
            Download(data, fileName);
        }

        DataTable LoadMarket2ExportData()
        {
            string sql = Market2RowsCte +
                @"SELECT r.ImportId,r.SourceSheet,r.ExcelRowNumber,r.RecordKind,r.SourceId,r.SrNo,r.MandaiCode,
                         r.GalaOteNumber,r.PTNNumber,r.FirstNameMr,r.MiddleNameMr,r.LastNameMr,r.BusinessType,
                         r.MobileNumber,
                         r.MonthlyRent,r.PreviousRent,r.PreviousCst,r.PreviousGst,r.PreviousParvanaFee,
                         r.PreviousSevakar,r.PreviousTotal,r.CurrentRent,r.CurrentCst,r.CurrentGst,
                         r.CurrentParvanaFee,r.CurrentSevakar,r.CurrentTotal,r.GalaArea,r.GalaAreaUnit,r.RawDataJson,
                         r.ResolvedMarketId,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota','Khulijaga') THEN 'Not applicable'
                              WHEN NULLIF(r.MandaiCode,'') IS NULL THEN 'No source code; select market at receipt time'
                              WHEN mappedMarket.MarketId IS NULL THEN 'Unmapped; select market at receipt time'
                              ELSE 'Verified: ' + mappedMarket.MarketName END AS MarketMappingStatus,
                         CASE WHEN r.RecordKind='LegacyReceipt'
                                  THEN 'Legacy receipt lacks market/category and amount-received/payment-status mapping; not imported.'
                              WHEN r.RecordKind='Raw'
                                  THEN 'Raw worksheet row has no supported receipt classification; not imported.'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN.'
                              WHEN typeMap.ReceiptTypeId IS NULL THEN 'No active receipt-type mapping.'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota identifier.'
                              WHEN r.PTNMatchCount>1 THEN 'PTN occurs in multiple source rows; property/category resolution required.'
                              WHEN r.RecordKind='Khulijaga' AND
                                   ((NOT (COALESCE(r.CurrentRent,0)>0
                                         AND COALESCE(r.CurrentCst,-1)>=0
                                         AND COALESCE(r.CurrentGst,-1)>=0)
                                     AND khulijagaConfig.ConfigId IS NULL)
                                    OR (COALESCE(r.CurrentParvanaFee,-1)<0
                                        AND khulijagaConfig.ConfigId IS NULL))
                                  THEN 'Khulijaga financial values are incomplete; configure verified market-specific rates/fee.'
                              ELSE 'PTN lookup is available; select an authorized market at receipt time when no mapping exists.'
                         END AS ResolutionStatus,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota','Khulijaga') THEN 'Not applicable'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota number'
                              WHEN r.PTNMatchCount>1 THEN 'Ambiguous PTN'
                              WHEN r.MandaiMatchCount=0 THEN 'No exact match'
                              WHEN r.MandaiMatchCount=1 THEN 'Matched'
                              ELSE 'Ambiguous match' END AS MandaiMatchStatus,
                         mandai.CustomerMasterId AS MatchedCustomerMasterId,
                         mandai.PTNNumber AS MatchedPTNNumber,
                         mandai.FirstNameMr AS MatchedFirstNameMr,
                         mandai.MiddleNameMr AS MatchedMiddleNameMr,
                         mandai.LastNameMr AS MatchedLastNameMr,
                         mandai.BusinessType AS MatchedBusinessType
                  FROM Market2RowsWithCustomerMatches r
                  LEFT JOIN dbo.GaleOtaCustomerMaster mandai
                    ON mandai.CustomerMasterId=r.MatchedCustomerMasterId
                   AND r.MandaiMatchCount=1
                  LEFT JOIN dbo.Markets mappedMarket
                    ON mappedMarket.MarketId=r.ResolvedMarketId AND mappedMarket.IsActive=1
                  OUTER APPLY (
                      SELECT TOP 1 g.ConfigId
                      FROM dbo.GSTConfiguration g
                      INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=g.ReceiptTypeId
                      WHERE rt.IsActive=1 AND LOWER(LTRIM(RTRIM(rt.TypeName)))='khulijaga'
                        AND g.MarketId=mappedMarket.MarketId
                        AND g.CGSTPercent>=0 AND g.SGSTPercent>=0 AND g.ParvanaFeeAmount>=0
                        AND g.EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (g.EffectiveTo IS NULL OR g.EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY g.EffectiveFrom DESC
                  ) khulijagaConfig
                  LEFT JOIN dbo.ReceiptTypes typeMap
                    ON typeMap.IsActive=1
                   AND LOWER(LTRIM(RTRIM(typeMap.TypeName)))=LOWER(LTRIM(RTRIM(r.RecordKind)))";
            var parameters = new List<SqlParameter>();
            string search = txtMarket2Search.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += Market2SearchClause();
                parameters.Add(new SqlParameter("@Search", SqlDbType.NVarChar, 202)
                {
                    Value = "%" + search + "%"
                });
            }
            sql += " ORDER BY r.SourceSheet,r.ExcelRowNumber";
            return Database.Table(sql, parameters.ToArray());
        }

        protected void btnExportMarket2Pdf_Click(object sender, EventArgs e)
        {
            if (!Security.CanManageMasterData())
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to export Market-2 data.";
                return;
            }
            var table = LoadMarket2ExportData();
            byte[] pdf = ReceiptPdfGenerator.GenerateMarket2Report(
                table, txtMarket2Search.Text.Trim());
            const string fileName = "Market-2-Backend-Data.pdf";
            AuditLogger.Write(Context, "EXPORT", "Market2", null,
                "Market-2 backend data PDF export completed.", null,
                new Dictionary<string, object>
                {
                    { "fileName", fileName }, { "recordCount", table.Rows.Count },
                    { "searchApplied", !string.IsNullOrWhiteSpace(txtMarket2Search.Text) }
                }, true, null);
            Download(pdf, fileName);
        }

        protected void btnSearchZone_Click(object sender, EventArgs e)
        {
            gvZones.PageIndex = 0;
            LoadZones();
        }

        protected void gvZones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvZones.PageIndex = e.NewPageIndex;
            LoadZones();
        }

        protected void btnSaveZone_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtZoneName.Text))
            {
                lblMessage.Text = "Enter a zone name.";
                return;
            }
            int zoneId = string.IsNullOrEmpty(hfZoneId.Value) ? 0 : Convert.ToInt32(hfZoneId.Value);
            bool isNew = zoneId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = zoneId == 0 ? null : ReadAuditRow(connection, transaction,
                    "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                using (var command = new SqlCommand(
                    zoneId == 0
                        ? @"INSERT INTO dbo.ZoneMaster(ZoneCode,ZoneName,ZoneNameMr,IsActive)
                            VALUES(@Code,@Name,@Mr,1); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.ZoneMaster SET ZoneCode=@Code,ZoneName=@Name,ZoneNameMr=@Mr,
                            UpdatedAt=SYSUTCDATETIME() WHERE ZoneId=@Id",
                    connection, transaction))
                {
                    command.Parameters.Add("@Code", SqlDbType.VarChar, 30).Value =
                        (object)DbText(txtZoneCode.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtZoneName.Text.Trim();
                    command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtZoneMr.Text) ?? DBNull.Value;
                    if (zoneId == 0) zoneId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = zoneId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadAuditRow(connection, transaction,
                    "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    "Zone", zoneId.ToString(), "Zone master record saved.", before, after, true, null);
                transaction.Commit();
            }
            hfZoneId.Value = "";
            txtZoneCode.Text = "";
            txtZoneName.Text = "";
            txtZoneMr.Text = "";
            lblMessage.CssClass = "success";
            lblMessage.Text = "Zone saved.";
            LoadZones();
        }

        protected void gvZones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditZone" && e.CommandName != "ToggleZone") return;
            int zoneId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditZone")
            {
                var row = Database.Table(
                    "SELECT ZoneId,ZoneCode,ZoneName,ZoneNameMr FROM dbo.ZoneMaster WHERE ZoneId=@Id",
                    new SqlParameter("@Id", zoneId)).Rows[0];
                hfZoneId.Value = Convert.ToString(row["ZoneId"]);
                txtZoneCode.Text = Convert.ToString(row["ZoneCode"]);
                txtZoneName.Text = Convert.ToString(row["ZoneName"]);
                txtZoneMr.Text = Convert.ToString(row["ZoneNameMr"]);
            }
            if (e.CommandName == "ToggleZone")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadAuditRow(connection, transaction,
                        "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.ZoneMaster SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,
                          UpdatedAt=SYSUTCDATETIME() WHERE ZoneId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = zoneId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadAuditRow(connection, transaction,
                        "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Zone",
                        zoneId.ToString(), "Zone active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadZones();
            }
        }

        void LoadZones()
        {
            string sql = "SELECT ZoneId,ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster";
            var parameters = new List<SqlParameter>();
            string search = txtZoneSearch.Text.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " WHERE ZoneCode LIKE @Search OR ZoneName LIKE @Search OR ZoneNameMr LIKE @Search";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY ZoneName";
            BindPagedGrid(gvZones, lblZonePageInfo, Database.Table(sql, parameters.ToArray()));
        }

        static void BindPagedGrid(GridView grid, Label summary, DataTable data)
        {
            int pageCount = Math.Max(1, (int)Math.Ceiling((double)data.Rows.Count / grid.PageSize));
            if (grid.PageIndex >= pageCount) grid.PageIndex = pageCount - 1;
            grid.DataSource = data;
            grid.DataBind();
            summary.Text = data.Rows.Count == 0
                ? "No records found."
                : "Page " + (grid.PageIndex + 1) + " of " + pageCount + " | " +
                  data.Rows.Count + " total records";
        }

        void ClearCustomerFields()
        {
            hfCustomerId.Value = "";
            txtCustomerGalaNo.Text = "";
            txtCustomerPtn.Text = "";
            txtCustomerFirst.Text = "";
            txtCustomerMiddle.Text = "";
            txtCustomerLast.Text = "";
            txtCustomerBusiness.Text = "";
        }

        Dictionary<string, object> ReadPethAudit(SqlConnection connection, SqlTransaction transaction,
            int? externalId, int pethId = 0)
        {
            string sql = pethId > 0
                ? "SELECT PethId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE PethId=@Id"
                : "SELECT PethId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE ExternalPethId=@Id";
            return ReadAuditRow(connection, transaction, sql,
                pethId > 0 ? pethId : externalId.GetValueOrDefault());
        }

        Dictionary<string, object> ReadCustomerAudit(SqlConnection connection, SqlTransaction transaction, int customerId)
        {
            return ReadAuditRow(connection, transaction,
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,
                         LastNameMr,BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE CustomerMasterId=@Id",
                customerId);
        }

        Dictionary<string, object> ReadAuditRow(SqlConnection connection, SqlTransaction transaction,
            string sql, int id)
        {
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    var values = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                        values[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    return values;
                }
            }
        }

        static bool SameDictionary(Dictionary<string, object> left, Dictionary<string, object> right)
        {
            if (left == null || right == null || left.Count != right.Count) return false;
            foreach (var pair in left)
            {
                object other;
                if (!right.TryGetValue(pair.Key, out other)) return false;
                if (!object.Equals(pair.Value, other)) return false;
            }
            return true;
        }

        static string DbText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        static bool HasXlsxExtension(string fileName)
        {
            return string.Equals(Path.GetExtension(fileName), ".xlsx", StringComparison.OrdinalIgnoreCase);
        }

        static string SafeImportFileName(string fileName, string fallback)
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrWhiteSpace(safeName)) safeName = fallback;
            return safeName.Length > 260 ? safeName.Substring(0, 260) : safeName;
        }

        void Download(byte[] data, string fileName)
        {
            Response.Clear();
            Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.BinaryWrite(data);
            Response.End();
        }

        sealed class PethDataProvider : ExcelMasterService.IDataRowProvider
        {
            readonly DataTable table;
            public PethDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetPethRows()
            {
                foreach (DataRow row in table.Rows)
                    yield return new object[] {
                        Convert.ToString(row["ExternalPethId"]),
                        Convert.ToString(row["PethNameMr"]),
                        Convert.ToString(row["PethNameEn"]),
                        Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                    };
            }
            public IEnumerable<IList<object>> GetCustomerRows(string sourceType)
            {
                yield break;
            }
        }

        sealed class CustomerDataProvider : ExcelMasterService.IDataRowProvider
        {
            readonly DataTable table;
            public CustomerDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetPethRows()
            {
                yield break;
            }
            public IEnumerable<IList<object>> GetCustomerRows(string sourceType)
            {
                foreach (DataRow row in table.Rows)
                {
                    if (sourceType == "Ota")
                        yield return new object[] {
                            Convert.ToString(row["GaleOtaNumber"]),
                            Convert.ToString(row["PTNNumber"]),
                            Convert.ToString(row["FirstNameMr"]),
                            Convert.ToString(row["MiddleNameMr"]),
                            Convert.ToString(row["LastNameMr"]),
                            Convert.ToString(row["BusinessType"]),
                            sourceType,
                            Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                        };
                    else
                        yield return new object[] {
                            Convert.ToString(row["PTNNumber"]),
                            Convert.ToString(row["FirstNameMr"]),
                            Convert.ToString(row["MiddleNameMr"]),
                            Convert.ToString(row["LastNameMr"]),
                            Convert.ToString(row["BusinessType"]),
                            sourceType,
                            Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                        };
                }
            }
        }

        sealed class Market2DataProvider
        {
            readonly DataTable table;
            public Market2DataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetRows()
            {
                foreach (DataRow row in table.Rows)
                {
                        var values = new object[table.Columns.Count];
                        for (int i = 0; i < table.Columns.Count; i++)
                            values[i] = row.IsNull(i) ? "" : row[i];
                        yield return values;
                }
            }
        }
    }
}
