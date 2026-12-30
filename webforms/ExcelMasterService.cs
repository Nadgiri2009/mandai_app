using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using System.Web.Script.Serialization;

public static class ExcelMasterService
{
    public sealed class PethPreviewRow
    {
        public int ExcelRow { get; set; }
        public int? ExternalId { get; set; }
        public string MarathiName { get; set; }
        public string EnglishName { get; set; }
        public bool Valid { get; set; }
        public bool Duplicate { get; set; }
        public bool Existing { get; set; }
        public bool Unchanged { get; set; }
        public bool Modified { get; set; }
        public bool Added { get; set; }
        public string Warnings { get; set; }
        public string Errors { get; set; }
    }

    public sealed class CustomerPreviewRow
    {
        public int ExcelRow { get; set; }
        public string SourceType { get; set; }
        public string GaleOtaNumber { get; set; }
        public string PTNNumber { get; set; }
        public string FirstNameMr { get; set; }
        public string MiddleNameMr { get; set; }
        public string LastNameMr { get; set; }
        public string BusinessType { get; set; }
        public bool Valid { get; set; }
        public bool Duplicate { get; set; }
        public bool Existing { get; set; }
        public bool Modified { get; set; }
        public bool Added { get; set; }
        public bool NeedsReview { get; set; }
        public string Warnings { get; set; }
        public string Errors { get; set; }
    }

    public sealed class PethPreview
    {
        public List<PethPreviewRow> Rows = new List<PethPreviewRow>();
        public int TotalCount { get { return Rows.Count; } }
        public int ValidCount { get { return Rows.Count(r => r.Valid); } }
        public int InvalidCount { get { return Rows.Count(r => !r.Valid); } }
        public int DuplicateCount { get { return Rows.Count(r => r.Duplicate); } }
        public int ReviewCount { get { return Rows.Count(r => r.Duplicate); } }
        public int AddedCount { get { return Rows.Count(r => r.Valid && r.Added); } }
        public int ModifiedCount { get { return Rows.Count(r => r.Valid && r.Modified); } }
        public int UnchangedCount { get { return Rows.Count(r => r.Valid && r.Unchanged); } }
    }

    public sealed class CustomerPreview
    {
        public List<CustomerPreviewRow> Rows = new List<CustomerPreviewRow>();
        public int TotalCount { get { return Rows.Count; } }
        public int ValidCount { get { return Rows.Count(r => r.Valid); } }
        public int InvalidCount { get { return Rows.Count(r => !r.Valid); } }
        public int DuplicateCount { get { return Rows.Count(r => r.Duplicate); } }
        public int ReviewCount { get { return Rows.Count(r => r.NeedsReview || r.Duplicate); } }
    }

    public sealed class Market2PreviewRow
    {
        public string SourceSheet { get; set; }
        public string RecordKind { get; set; }
        public int ExcelRow { get; set; }
        public string SourceId { get; set; }
        public string SrNo { get; set; }
        public string MandaiCode { get; set; }
        public string GalaOteNumber { get; set; }
        public string PTNNumber { get; set; }
        public string FirstNameMr { get; set; }
        public string MiddleNameMr { get; set; }
        public string LastNameMr { get; set; }
        public string BusinessType { get; set; }
        public decimal? MonthlyRent { get; set; }
        public decimal? PreviousRent { get; set; }
        public decimal? PreviousCst { get; set; }
        public decimal? PreviousGst { get; set; }
        public decimal? PreviousParvanaFee { get; set; }
        public decimal? PreviousSevakar { get; set; }
        public decimal? PreviousTotal { get; set; }
        public decimal? CurrentRent { get; set; }
        public decimal? CurrentCst { get; set; }
        public decimal? CurrentGst { get; set; }
        public decimal? CurrentParvanaFee { get; set; }
        public decimal? CurrentSevakar { get; set; }
        public decimal? CurrentTotal { get; set; }
        public decimal? GalaArea { get; set; }
        public string GalaAreaUnit { get; set; }
        public string RawDataJson { get; set; }
        public int? MatchedCustomerMasterId { get; set; }
        public string MandaiMatchStatus { get; set; }
        public string MatchedFirstNameMr { get; set; }
        public string MatchedMiddleNameMr { get; set; }
        public string MatchedLastNameMr { get; set; }
        public string MatchedBusinessType { get; set; }
        public string MarketMappingStatus { get; set; }
        public bool Valid { get; set; }
        public string Warnings { get; set; }
    }

    public sealed class Market2Preview
    {
        public List<Market2PreviewRow> Rows = new List<Market2PreviewRow>();
        public int TotalCount { get { return Rows.Count; } }
        public int ValidCount { get { return Rows.Count(r => r.Valid); } }
        public int InvalidCount { get { return Rows.Count(r => !r.Valid); } }
        public int TypedCount { get { return Rows.Count(r => r.RecordKind != "Raw" && r.RecordKind != "LegacyReceipt"); } }
        public int RawCount { get { return Rows.Count(r => r.RecordKind == "Raw" || r.RecordKind == "LegacyReceipt"); } }
        public int WarningCount { get { return Rows.Count(r => !string.IsNullOrWhiteSpace(r.Warnings)); } }
        public int GalaCount { get { return Rows.Count(r => r.RecordKind == "Gale"); } }
        public int OtaCount { get { return Rows.Count(r => r.RecordKind == "Ota"); } }
        public int KhulijagaCount { get { return Rows.Count(r => r.RecordKind == "Khulijaga"); } }
        public int MissingPtnCount
        {
            get
            {
                return Rows.Count(r => IsTypedMarket2Record(r) &&
                    string.IsNullOrWhiteSpace(r.PTNNumber));
            }
        }
        public int MissingIdentifierCount
        {
            get
            {
                return Rows.Count(r => IsTypedMarket2Record(r) &&
                    string.IsNullOrWhiteSpace(r.GalaOteNumber));
            }
        }
        public int DuplicatePtnCount
        {
            get
            {
                return Rows.Where(r => IsTypedMarket2Record(r) &&
                        !string.IsNullOrWhiteSpace(r.PTNNumber))
                    .GroupBy(r => r.PTNNumber.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Count(group => group.Count() > 1);
            }
        }
        public int VerifiedMarketMappingCount
        {
            get
            {
                return Rows.Count(r => IsTypedMarket2Record(r) &&
                    r.MarketMappingStatus.StartsWith("Verified:", StringComparison.Ordinal));
            }
        }
        public int UnmappedMarketCodeCount
        {
            get
            {
                return Rows.Count(r => IsTypedMarket2Record(r) &&
                    (r.MarketMappingStatus == "No source code; select market at receipt time" ||
                     r.MarketMappingStatus == "Unmapped; select market at receipt time" ||
                     r.MarketMappingStatus == "Mapped market is inactive"));
            }
        }
        public int MissingMandaiCodeCount
        {
            get
            {
                return Rows.Count(r => IsTypedMarket2Record(r) &&
                    r.MarketMappingStatus == "No source code; select market at receipt time");
            }
        }
        public int MandaiMatchedCount { get { return Rows.Count(r => r.MandaiMatchStatus == "Matched"); } }
        public int MandaiAmbiguousCount { get { return Rows.Count(r => r.MandaiMatchStatus == "Ambiguous match"); } }

        static bool IsTypedMarket2Record(Market2PreviewRow row)
        {
            return row.RecordKind == "Gale" || row.RecordKind == "Ota" ||
                row.RecordKind == "Khulijaga";
        }
    }

    static readonly string[] Market2GalaHeaders =
    {
        "Id", "Sr_No", "Mandai_Code", "Gala_Ote_Number", "PTN_No",
        "First_Name_Marathi", "Middle_Name_Marathi", "Last_Name_Marathi", "Business_Type",
        "Monthly_Rent", "Magil_Rent", "Magil_CST", "Magil_GST", "Magil_Parvana_Fee",
        "MagilSevakar", "Magil_Total", "Chalu_Rent", "Chalu_CST", "Chalu_GST",
        "Chalu_Parvana_Fee", "Chalu_Sevakar", "Chalu_Total", "Gala_Area", "Gala_Area_Unit"
    };

    static readonly string[] Market2OteHeaders =
    {
        "Id", "Sr_No", "Mandai_Code", "Gala_Ote_Number", "PTN_No",
        "First_Name_Marathi", "Middle_Name_Marathi", "Last_Name_Marathi", "Business_Type",
        "Monthly_Rent", "Magil_Rent", "Magil_CST", "Magil_GST", "Magil_Parvana_Fee",
        "MagilSevakar", "Magil_Total", "Chalu_Rent", "Chalu_CST", "Chalu_GST",
        "Chalu_Parvana_Fee", "Chalu_Sevakar", "Chalu_Total"
    };

    static readonly string[] Market2KhulijagaHeaders =
    {
        "Id", "Sr_No", "Mandai_Code", "Gala_Ote_Number", "PTN_No",
        "First_Name_Marathi", "Middle_Name_Marathi", "Last_Name_Marathi",
        "Monthly_Rent", "Magil_Rent", "Magil_CST", "Magil_GST", "Magil_Parvana_Fee",
        "MagilSevakar", "Magil_Total", "Chalu_Rent", "Chalu_CST", "Chalu_GST",
        "Chalu_Parvana_Fee", "Chalu_Sevakar", "Chalu_Total"
    };

    public static Market2Preview PreviewMarket2(Stream stream)
    {
        var preview = new Market2Preview();
        var sheets = ReadWorkbook(stream);
        var gala = sheets.FirstOrDefault(s => s.Name.Equals("Gala", StringComparison.OrdinalIgnoreCase));
        var ote = sheets.FirstOrDefault(s => s.Name.Equals("Ote", StringComparison.OrdinalIgnoreCase));
        var khulijaga = sheets.FirstOrDefault(s => s.Name.Equals("Khulijaga", StringComparison.OrdinalIgnoreCase));
        var receipt = sheets.FirstOrDefault(s => s.Name.Equals("Receipt", StringComparison.OrdinalIgnoreCase));
        if (gala == null || ote == null || khulijaga == null)
            throw new InvalidDataException("Market-2 workbook must contain Gala, Ote, and Khulijaga worksheets.");

        AddMarket2Sheet(preview, gala, "Gale", Market2GalaHeaders);
        AddMarket2Sheet(preview, ote, "Ota", Market2OteHeaders);
        AddMarket2Sheet(preview, khulijaga, "Khulijaga", Market2KhulijagaHeaders);
        var receiptHeaders = receipt == null ? null : GetHeaderMap(receipt);

        foreach (var sheet in sheets)
        {
            if (sheet == gala || sheet == ote || sheet == khulijaga)
                continue;

            bool isReceiptHeader = sheet == receipt;
            bool isLegacyReceiptData = sheet.Name.Equals("Sheet2", StringComparison.OrdinalIgnoreCase) &&
                receiptHeaders != null;
            foreach (var row in sheet.Rows)
            {
                if (isReceiptHeader && row.ExcelRowIndex == 1)
                    continue;
                if (!HasMarket2CellData(row))
                    continue;

                preview.Rows.Add(new Market2PreviewRow
                {
                    SourceSheet = sheet.Name,
                    RecordKind = isReceiptHeader || isLegacyReceiptData ? "LegacyReceipt" : "Raw",
                    ExcelRow = row.ExcelRowIndex,
                    RawDataJson = SerializeRawRow(row, isLegacyReceiptData ? receiptHeaders : null),
                    Valid = true
                });
            }
        }

        foreach (var group in preview.Rows
            .Where(row => (row.RecordKind == "Gale" || row.RecordKind == "Ota" ||
                row.RecordKind == "Khulijaga") &&
                !string.IsNullOrWhiteSpace(row.PTNNumber))
            .GroupBy(row => row.PTNNumber.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1))
        {
            foreach (var row in group)
                row.Warnings = AppendWarning(row.Warnings,
                    "PTN is duplicated across source records; PTN lookup will require an authorized resolution.");
        }
        return preview;
    }

    static void AddMarket2Sheet(Market2Preview preview, SheetData sheet,
        string recordKind, string[] requiredHeaders)
    {
        var headers = GetHeaderMap(sheet);
        foreach (string required in requiredHeaders)
            if (!headers.ContainsKey(required))
                throw new InvalidDataException(sheet.Name + " worksheet is missing the " + required + " column.");

        foreach (var row in sheet.Rows.Skip(1))
        {
            if (!HasMarket2CellData(row))
                continue;

            var warnings = new List<string>();
            var item = new Market2PreviewRow
            {
                SourceSheet = sheet.Name,
                RecordKind = recordKind,
                ExcelRow = row.ExcelRowIndex,
                SourceId = Market2Text(row, headers, "Id"),
                SrNo = Market2Text(row, headers, "Sr_No"),
                MandaiCode = Market2Text(row, headers, "Mandai_Code"),
                GalaOteNumber = Market2Text(row, headers, "Gala_Ote_Number"),
                PTNNumber = Market2Text(row, headers, "PTN_No"),
                FirstNameMr = Market2Text(row, headers, "First_Name_Marathi"),
                MiddleNameMr = Market2Text(row, headers, "Middle_Name_Marathi"),
                LastNameMr = Market2Text(row, headers, "Last_Name_Marathi"),
                BusinessType = Market2Text(row, headers, "Business_Type"),
                MonthlyRent = Market2Decimal(row, headers, "Monthly_Rent", warnings),
                PreviousRent = Market2Decimal(row, headers, "Magil_Rent", warnings),
                PreviousCst = Market2Decimal(row, headers, "Magil_CST", warnings),
                PreviousGst = Market2Decimal(row, headers, "Magil_GST", warnings),
                PreviousParvanaFee = Market2Decimal(row, headers, "Magil_Parvana_Fee", warnings),
                PreviousSevakar = Market2Decimal(row, headers, "MagilSevakar", warnings),
                PreviousTotal = Market2Decimal(row, headers, "Magil_Total", warnings),
                CurrentRent = Market2Decimal(row, headers, "Chalu_Rent", warnings),
                CurrentCst = Market2Decimal(row, headers, "Chalu_CST", warnings),
                CurrentGst = Market2Decimal(row, headers, "Chalu_GST", warnings),
                CurrentParvanaFee = Market2Decimal(row, headers, "Chalu_Parvana_Fee", warnings),
                CurrentSevakar = Market2Decimal(row, headers, "Chalu_Sevakar", warnings),
                CurrentTotal = Market2Decimal(row, headers, "Chalu_Total", warnings),
                GalaArea = Market2Decimal(row, headers, "Gala_Area", warnings),
                GalaAreaUnit = Market2Text(row, headers, "Gala_Area_Unit"),
                RawDataJson = SerializeRawRow(row, headers),
                Valid = true
            };
            if (string.IsNullOrWhiteSpace(item.PTNNumber))
                warnings.Add("PTN number is missing; this record cannot be found by PTN.");
            if (string.IsNullOrWhiteSpace(item.GalaOteNumber))
                warnings.Add("Source identification number is missing.");
            item.Warnings = string.Join("; ", warnings.Distinct());
            preview.Rows.Add(item);
        }
    }

    static string AppendWarning(string current, string warning)
    {
        return string.IsNullOrWhiteSpace(current)
            ? warning
            : current + "; " + warning;
    }

    static Dictionary<string, int> GetHeaderMap(SheetData sheet)
    {
        if (sheet.Rows.Count == 0)
            throw new InvalidDataException(sheet.Name + " worksheet is empty.");
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in sheet.Rows[0].Values)
        {
            string header = Trim(cell.Value);
            if (header.Length == 0)
                continue;
            if (headers.ContainsKey(header))
                throw new InvalidDataException(sheet.Name + " worksheet contains a duplicate " + header + " column.");
            headers.Add(header, cell.Key);
        }
        return headers;
    }

    static string Market2Text(ExcelRow row, Dictionary<string, int> headers, string header)
    {
        int column;
        if (!headers.TryGetValue(header, out column))
            return null;
        string value = Trim(Get(row, column));
        if (value.Length == 0)
            return null;
        if (header == "Id" || header == "Sr_No" || header == "Mandai_Code" ||
            header == "Gala_Ote_Number" || header == "PTN_No")
            return NormalizeExcelIdentifier(value);
        return value;
    }

    static decimal? Market2Decimal(ExcelRow row, Dictionary<string, int> headers,
        string header, List<string> warnings)
    {
        int column;
        if (!headers.TryGetValue(header, out column))
            return null;
        string value = Trim(Get(row, column));
        if (value.Length == 0)
            return null;
        decimal parsed;
        if (decimal.TryParse(value, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out parsed))
            return parsed;
        warnings.Add(header + " is not numeric; the original value is preserved in source data.");
        return null;
    }

    static bool HasMarket2CellData(ExcelRow row)
    {
        return row.Values.Any(cell => !string.IsNullOrWhiteSpace(cell.Value)) ||
            row.Formulas.Any(cell => !string.IsNullOrWhiteSpace(cell.Value));
    }

    static string SerializeRawRow(ExcelRow row, Dictionary<string, int> headers)
    {
        var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        var columns = row.Values.Keys.Concat(row.Formulas.Keys).Distinct().OrderBy(column => column);
        foreach (int column in columns)
        {
            string name = ColumnName(column);
            if (headers != null)
            {
                var header = headers.FirstOrDefault(item => item.Value == column);
                if (!string.IsNullOrWhiteSpace(header.Key))
                    name = header.Key;
            }
            string value = Get(row, column);
            string formula;
            var cell = new Dictionary<string, string>();
            cell["value"] = value;
            if (row.Formulas.TryGetValue(column, out formula))
                cell["formula"] = formula;
            values[name] = cell;
        }
        return new JavaScriptSerializer().Serialize(values);
    }

    public static PethPreview PreviewPeth(Stream stream)
    {
        var preview = new PethPreview();
        var sheets = ReadWorkbook(stream);
        var sheet = sheets.FirstOrDefault(s => s.Name.Equals("Sheet1", StringComparison.OrdinalIgnoreCase));
        if (sheet == null)
            throw new InvalidDataException("Peth workbook must contain a Sheet1 worksheet.");
        ValidateHeaders(sheet, "ID", "Peth_Marathi", "Peth_English");

        var rows = sheet.Rows.Skip(1)
            .Where(r => new[] { Get(r, 1), Get(r, 2), Get(r, 3) }
                .Any(value => !string.IsNullOrWhiteSpace(value)))
            .ToList();
        var duplicateIds = rows
            .Select(r =>
            {
                int id;
                return int.TryParse(Get(r, 1), out id) ? (int?)id : null;
            })
            .Where(id => id.HasValue)
            .GroupBy(id => id.Value)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key.ToString())
            .ToList();
        var duplicateIdSet = new System.Collections.Generic.HashSet<string>(duplicateIds, StringComparer.Ordinal);

        var duplicateMarathiNames = GetDuplicateNames(rows.Select(r => Get(r, 2)));
        var duplicateEnglishNames = GetDuplicateNames(rows.Select(r => Get(r, 3)));
        DataTable existingRows = Database.Table(
            "SELECT ExternalPethId,PethNameMr,PethNameEn FROM dbo.PethMaster");

        foreach (var row in rows)
        {
            int excelRow = row.ExcelRowIndex;
            int id;
            int? externalId = int.TryParse(Get(row, 1), out id) ? (int?)id : null;
            string mr = Trim(Get(row, 2));
            string en = Trim(Get(row, 3));
            var item = new PethPreviewRow
            {
                ExcelRow = excelRow,
                ExternalId = externalId,
                MarathiName = mr,
                EnglishName = en
            };
            var errors = new List<string>();
            var warnings = new List<string>();
            if (!externalId.HasValue || externalId.Value <= 0)
                errors.Add("ID must be a positive integer.");
            if (externalId.HasValue && duplicateIdSet.Contains(externalId.Value.ToString()))
            {
                item.Duplicate = true;
                errors.Add("ID appears more than once in this workbook.");
            }
            if (string.IsNullOrWhiteSpace(mr))
                errors.Add("Marathi name is required.");
            if (string.IsNullOrWhiteSpace(en))
                errors.Add("English name is required.");
            if ((!string.IsNullOrWhiteSpace(mr) && duplicateMarathiNames.Contains(NormalizeUnicodeName(mr))) ||
                (!string.IsNullOrWhiteSpace(en) && duplicateEnglishNames.Contains(NormalizeUnicodeName(en))))
            {
                item.Duplicate = true;
                warnings.Add("A normalized Marathi or English name is duplicated; review before confirming.");
            }

            if (externalId.HasValue && !item.Duplicate)
            {
                foreach (DataRow existing in existingRows.Rows)
                {
                    if (Convert.ToInt32(existing["ExternalPethId"]) == externalId.Value)
                        continue;
                    if (NormalizeUnicodeName(Convert.ToString(existing["PethNameMr"])) == NormalizeUnicodeName(mr) ||
                        NormalizeUnicodeName(Convert.ToString(existing["PethNameEn"])) == NormalizeUnicodeName(en))
                    {
                        item.Duplicate = true;
                        warnings.Add("A normalized Marathi or English name already belongs to another Peth ID.");
                        break;
                    }
                }
            }
            item.Warnings = string.Join("; ", warnings.Distinct());
            item.Errors = errors.Count == 0 ? "" : string.Join("; ", errors);
            item.Valid = errors.Count == 0;

            if (item.Valid)
            {
                DataRow existing = null;
                foreach (DataRow existingRow in existingRows.Rows)
                {
                    if (Convert.ToInt32(existingRow["ExternalPethId"]) == externalId.Value)
                    {
                        existing = existingRow;
                        break;
                    }
                }
                if (existing != null)
                {
                    item.Existing = true;
                    item.Modified = !mr.Equals(Convert.ToString(existing["PethNameMr"]).Trim(), StringComparison.Ordinal) ||
                        !en.Equals(Convert.ToString(existing["PethNameEn"]).Trim(), StringComparison.Ordinal);
                    item.Unchanged = !item.Modified;
                }
                else item.Added = true;
            }
            preview.Rows.Add(item);
        }
        return preview;
    }

    public static CustomerPreview PreviewCustomers(Stream stream, string sourceType)
    {
        var preview = new CustomerPreview();
        var normalizedSource = sourceType.Equals("Ota", StringComparison.OrdinalIgnoreCase) ? "Ota" : "Gale";
        var sheets = ReadWorkbook(stream);
        var sheet = sheets.FirstOrDefault(s => s.Name.Equals(normalizedSource, StringComparison.OrdinalIgnoreCase));
        if (sheet == null)
            throw new InvalidDataException("Workbook must contain a " + normalizedSource + " worksheet.");
        if (normalizedSource == "Ota")
            ValidateHeaders(sheet, "Gala_Ote_Number", "PTN_No", "First_Name_Marathi",
                "Middle_Name_Marathi", "Last_Name_Marathi", "Business_Type");
        else
            ValidateHeaders(sheet, "PTN_No", "First_Name_Marathi", "Middle_Name_Marathi",
                "Last_Name_Marathi", "Business_Type");

        var dataRows = sheet.Rows.Skip(1)
            .Where(r =>
            {
                int lastColumn = normalizedSource == "Ota" ? 6 : 5;
                for (int column = 1; column <= lastColumn; column++)
                    if (!string.IsNullOrWhiteSpace(Get(r, column))) return true;
                return false;
            })
            .ToList();
        var seenOtaNumbers = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenPtnNumbers = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in dataRows)
        {
            int excelRow = row.ExcelRowIndex;
            string galaNumber = normalizedSource == "Ota" ? NormalizeExcelIdentifier(Get(row, 1)) : "";
            string ptn = normalizedSource == "Ota"
                ? NormalizeExcelIdentifier(Get(row, 2))
                : NormalizeExcelIdentifier(Get(row, 1));
            string first = Trim(Get(row, normalizedSource == "Ota" ? 3 : 2));
            string middle = Trim(Get(row, normalizedSource == "Ota" ? 4 : 3));
            string last = Trim(Get(row, normalizedSource == "Ota" ? 5 : 4));
            string business = Trim(Get(row, normalizedSource == "Ota" ? 6 : 5));

            var item = new CustomerPreviewRow
            {
                ExcelRow = excelRow,
                SourceType = normalizedSource,
                GaleOtaNumber = galaNumber,
                PTNNumber = ptn,
                FirstNameMr = first,
                MiddleNameMr = middle,
                LastNameMr = last,
                BusinessType = business
            };
            var errors = new List<string>();
            var warnings = new List<string>();
            if (string.IsNullOrWhiteSpace(ptn))
            {
                item.NeedsReview = true;
                warnings.Add("PTN number is missing; the record can be imported without it.");
            }
            if (normalizedSource == "Ota" && string.IsNullOrWhiteSpace(galaNumber))
            {
                item.NeedsReview = true;
                warnings.Add("Ota identification number is missing; this record cannot be matched by that number later.");
            }
            if (!string.IsNullOrWhiteSpace(galaNumber))
            {
                if (!seenOtaNumbers.Add(galaNumber))
                {
                    item.Duplicate = true;
                    item.NeedsReview = true;
                    errors.Add("Duplicate Gala/Ota identification number.");
                }
            }
            if (!string.IsNullOrWhiteSpace(ptn) && !seenPtnNumbers.Add(ptn))
            {
                item.Duplicate = true;
                item.NeedsReview = true;
                if (normalizedSource == "Gale")
                    errors.Add("Duplicate PTN number for a Gale record.");
                else
                    warnings.Add("PTN number is shared by multiple Ota records; review the match.");
            }
            item.Warnings = string.Join("; ", warnings);
            item.Errors = errors.Count == 0 ? "" : string.Join("; ", errors);
            item.Valid = errors.Count == 0;

            if (item.Valid)
            {
                using (var connection = Database.OpenConnection())
                using (var command = new System.Data.SqlClient.SqlCommand(
                    @"SELECT PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType
                      FROM dbo.GaleOtaCustomerMaster
                      WHERE SourceType=@SourceType AND
                        ((@SourceType='Ota' AND @GaleOtaNumber IS NOT NULL AND GaleOtaNumber=@GaleOtaNumber)
                         OR (@SourceType='Gale' AND @PTNNumber IS NOT NULL AND PTNNumber=@PTNNumber))",
                    connection))
                {
                    command.Parameters.AddWithValue("@SourceType", normalizedSource);
                    command.Parameters.AddWithValue("@GaleOtaNumber", (object)galaNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PTNNumber", (object)ptn ?? DBNull.Value);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            item.Existing = true;
                            item.Modified =
                                !StringEquals(Convert.ToString(reader["PTNNumber"]), ptn) ||
                                !StringEquals(Convert.ToString(reader["GaleOtaNumber"]), galaNumber) ||
                                !StringEquals(Convert.ToString(reader["FirstNameMr"]), first) ||
                                !StringEquals(Convert.ToString(reader["MiddleNameMr"]), middle) ||
                                !StringEquals(Convert.ToString(reader["LastNameMr"]), last) ||
                                !StringEquals(Convert.ToString(reader["BusinessType"]), business);
                        }
                        else item.Added = true;
                    }
                }
            }
            preview.Rows.Add(item);
        }
        return preview;
    }

    public static byte[] ExportPeth(IDataRowProvider rows)
    {
        return WriteWorkbook("PethMaster",
            new[] { "ID", "Peth_Marathi", "Peth_English", "Status" },
            rows.GetPethRows());
    }

    public static byte[] ExportCustomers(IDataRowProvider rows, string sourceType)
    {
        if (sourceType.Equals("Ota", StringComparison.OrdinalIgnoreCase))
            return WriteWorkbook("Ota",
                new[] { "Gala_Ote_Number", "PTN_No", "First_Name_Marathi", "Middle_Name_Marathi", "Last_Name_Marathi", "Business_Type", "Source_Type", "Status" },
                rows.GetCustomerRows(sourceType));
        return WriteWorkbook("Gale",
            new[] { "PTN_No", "First_Name_Marathi", "Middle_Name_Marathi", "Last_Name_Marathi", "Business_Type", "Source_Type", "Status" },
            rows.GetCustomerRows(sourceType));
    }

    public interface IDataRowProvider
    {
        IEnumerable<IList<object>> GetPethRows();
        IEnumerable<IList<object>> GetCustomerRows(string sourceType);
    }

    public static byte[] WriteWorkbook(string sheetName, string[] headers, IEnumerable<IList<object>> rows)
    {
        using (var output = new MemoryStream())
        {
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
            {
                WriteZipEntry(archive, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "</Types>");
                WriteZipEntry(archive, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");
                WriteZipEntry(archive, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    "<sheets><sheet name=\"" + EscapeXml(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                WriteZipEntry(archive, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                    "</Relationships>");
                WriteZipEntry(archive, "xl/styles.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                    "<numFmts count=\"2\"><numFmt numFmtId=\"164\" formatCode=\"dd-mm-yyyy\"/>" +
                    "<numFmt numFmtId=\"165\" formatCode=\"&quot;₹&quot;#,##0.00\"/></numFmts>" +
                    "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Arial\"/></font>" +
                    "<font><b/><sz val=\"11\"/><name val=\"Arial\"/></font></fonts>" +
                    "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill>" +
                    "<fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                    "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                    "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                    "<cellXfs count=\"4\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                    "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
                    "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
                    "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs>" +
                    "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
                    "</styleSheet>");

                var sheet = new StringBuilder();
                sheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                sheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><cols>");
                for (int i = 0; i < headers.Length; i++)
                {
                    string header = headers[i] ?? "";
                    int minimumWidth = header.IndexOf("summary", StringComparison.OrdinalIgnoreCase) >= 0
                        ? 30
                        : header.IndexOf("employee", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          header.IndexOf("customer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          header.IndexOf("market", StringComparison.OrdinalIgnoreCase) >= 0
                            ? 22 : 12;
                    double width = Math.Max(minimumWidth, Math.Min(42, header.Length + 5));
                    sheet.Append("<col min=\"").Append(i + 1).Append("\" max=\"").Append(i + 1)
                        .Append("\" width=\"").Append(width.ToString("0", CultureInfo.InvariantCulture))
                        .Append("\" customWidth=\"1\"/>");
                }
                sheet.Append("</cols><sheetData>");
                AppendXmlRow(sheet, 1, headers.Cast<object>().ToArray(), headers, true);
                int rowNumber = 2;
                foreach (var row in rows)
                {
                    AppendXmlRow(sheet, rowNumber++, row.ToArray(), headers, false);
                }
                sheet.Append("</sheetData></worksheet>");
                WriteZipEntry(archive, "xl/worksheets/sheet1.xml", sheet.ToString());
            }
            return output.ToArray();
        }
    }

    private sealed class SheetData
    {
        public string Name;
        public List<ExcelRow> Rows = new List<ExcelRow>();
    }

    private sealed class ExcelRow
    {
        public int ExcelRowIndex;
        public Dictionary<int, string> Values = new Dictionary<int, string>();
        public Dictionary<int, string> Formulas = new Dictionary<int, string>();
    }

    private static List<SheetData> ReadWorkbook(Stream stream)
    {
        stream.Position = 0;
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, true))
        {
            var sharedStrings = new List<string>();
            var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
            if (sharedEntry != null)
            {
                using (var reader = new StreamReader(sharedEntry.Open(), Encoding.UTF8))
                {
                    XDocument document = XDocument.Load(reader);
                    XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                    foreach (var si in document.Descendants(ns + "si"))
                        sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => (string)t)));
                }
            }

            var workbook = archive.GetEntry("xl/workbook.xml");
            var rels = archive.GetEntry("xl/_rels/workbook.xml.rels");
            if (workbook == null || rels == null)
                throw new InvalidDataException("Invalid .xlsx workbook structure.");

            var workbookDoc = XDocument.Load(workbook.Open());
            var relDoc = XDocument.Load(rels.Open());
            XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
            XNamespace pkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

            var targets = relDoc.Descendants(pkgRel + "Relationship")
                .ToDictionary(r => (string)r.Attribute("Id"), r => (string)r.Attribute("Target"),
                    StringComparer.OrdinalIgnoreCase);

            var sheets = new List<SheetData>();
            foreach (var sheetElement in workbookDoc.Descendants(main + "sheet"))
            {
                string name = (string)sheetElement.Attribute("name");
                string rid = (string)sheetElement.Attribute(rel + "id");
                string target;
                if (string.IsNullOrWhiteSpace(rid) || !targets.TryGetValue(rid, out target))
                    continue;
                target = target.TrimStart('/');
                if (!target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase))
                    target = "xl/" + target.TrimStart('/');
                var sheetEntry = archive.GetEntry(target);
                if (sheetEntry == null) continue;

                var sheetDoc = XDocument.Load(sheetEntry.Open());
                var sheetData = new SheetData { Name = name };
                foreach (var rowElement in sheetDoc.Descendants(main + "row"))
                {
                    int rowNumber;
                    int.TryParse((string)rowElement.Attribute("r"), out rowNumber);
                    if (rowNumber == 0) rowNumber = sheetData.Rows.Count + 1;
                    var excelRow = new ExcelRow { ExcelRowIndex = rowNumber };
                    foreach (var cell in rowElement.Elements(main + "c"))
                    {
                        string reference = (string)cell.Attribute("r");
                        int column = ColumnIndex(reference);
                        if (column < 0) continue;
                        var formulaElement = cell.Element(main + "f");
                        if (formulaElement != null)
                            excelRow.Formulas[column] = (string)formulaElement ?? "";
                        string type = (string)cell.Attribute("t");
                        string value;
                        if (type == "inlineStr")
                        {
                            value = string.Concat(cell.Descendants(main + "t").Select(t => (string)t));
                        }
                        else
                        {
                            var valueElement = cell.Element(main + "v");
                            value = valueElement == null ? "" : (string)valueElement;
                            if (type == "s")
                            {
                                int sharedIndex;
                                if (int.TryParse(value, out sharedIndex) &&
                                    sharedIndex >= 0 && sharedIndex < sharedStrings.Count)
                                    value = sharedStrings[sharedIndex];
                            }
                        }
                        excelRow.Values[column] = value ?? "";
                    }
                    sheetData.Rows.Add(excelRow);
                }
                sheets.Add(sheetData);
            }
            return sheets;
        }
    }

    private static int ColumnIndex(string reference)
    {
        if (string.IsNullOrEmpty(reference)) return -1;
        int index = 0;
        foreach (char c in reference)
        {
            if (char.IsDigit(c)) break;
            index = index * 26 + char.ToUpperInvariant(c) - 'A' + 1;
        }
        return index;
    }

    private static void AppendXmlRow(StringBuilder sheet, int rowNumber, object[] values,
        string[] headers, bool isHeader)
    {
        sheet.Append("<row r=\"").Append(rowNumber).Append("\">");
        for (int i = 0; i < values.Length; i++)
        {
            string reference = ColumnName(i + 1) + rowNumber;
            object value = values[i];
            if (value == null || value == DBNull.Value)
            {
                sheet.Append("<c r=\"").Append(reference).Append("\"/>");
                continue;
            }
            if (isHeader)
            {
                sheet.Append("<c r=\"").Append(reference).Append("\" s=\"1\" t=\"inlineStr\"><is><t>");
                sheet.Append(EscapeXml(Convert.ToString(value) ?? ""));
                sheet.Append("</t></is></c>");
            }
            else if (value is DateTime)
            {
                sheet.Append("<c r=\"").Append(reference).Append("\" s=\"2\"><v>")
                    .Append(((DateTime)value).ToOADate().ToString(CultureInfo.InvariantCulture))
                    .Append("</v></c>");
            }
            else if (IsNumericValue(value))
            {
                int styleIndex = i < headers.Length && IsCurrencyHeader(headers[i]) ? 3 : 0;
                sheet.Append("<c r=\"").Append(reference).Append("\"");
                if (styleIndex != 0)
                    sheet.Append(" s=\"").Append(styleIndex).Append("\"");
                sheet.Append("><v>")
                    .Append(Convert.ToString(value, CultureInfo.InvariantCulture))
                    .Append("</v></c>");
            }
            else
            {
                sheet.Append("<c r=\"").Append(reference).Append("\" t=\"inlineStr\"><is><t>");
                sheet.Append(EscapeXml(Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""));
                sheet.Append("</t></is></c>");
            }
        }
        sheet.Append("</row>");
    }

    private static bool IsNumericValue(object value)
    {
        return value is byte || value is short || value is int || value is long ||
            value is float || value is double || value is decimal;
    }

    private static bool IsCurrencyHeader(string header)
    {
        string value = (header ?? "").ToLowerInvariant();
        return value.Contains("amount") || value.Contains("collection") ||
            value.Contains("payable") || value.Contains("received") ||
            value.Contains("outstanding") || value.Contains("cgst") ||
            value.Contains("sgst") || value.Contains("fee");
    }

    private static string ColumnName(int column)
    {
        var value = "";
        while (column > 0)
        {
            int remainder = (column - 1) % 26;
            value = (char)(65 + remainder) + value;
            column = (column - 1) / 26;
        }
        return value;
    }

    private static void WriteZipEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path);
        using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            writer.Write(content);
    }

    private static string Get(ExcelRow row, int column)
    {
        string value;
        return row.Values.TryGetValue(column, out value) ? value : "";
    }

    private static string Trim(string value)
    {
        return (value ?? "").Trim();
    }

    private static string NormalizeUnicodeName(string value)
    {
        string normalized = Trim(value).Normalize(NormalizationForm.FormKC)
            .Replace("\u200d", "").Replace("\u200c", "");
        return new string(normalized.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
    }

    private static System.Collections.Generic.HashSet<string> GetDuplicateNames(IEnumerable<string> names)
    {
        return new System.Collections.Generic.HashSet<string>(
            names.Select(NormalizeUnicodeName)
                .Where(name => name.Length > 0)
                .GroupBy(name => name, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key),
            StringComparer.Ordinal);
    }

    private static string NormalizeExcelIdentifier(string value)
    {
        string normalized = Trim(value);
        if (normalized == "-" || normalized == "\u2013" || normalized == "\u2014")
            return "";
        if (normalized.EndsWith(".0", StringComparison.Ordinal) &&
            normalized.Length > 2 &&
            normalized.Substring(0, normalized.Length - 2).All(char.IsDigit))
            normalized = normalized.Substring(0, normalized.Length - 2);
        return normalized;
    }

    private static void ValidateHeaders(SheetData sheet, params string[] expectedHeaders)
    {
        if (sheet.Rows.Count == 0)
            throw new InvalidDataException("Worksheet " + sheet.Name + " is empty.");
        var header = sheet.Rows[0];
        for (int i = 0; i < expectedHeaders.Length; i++)
        {
            if (!string.Equals(Trim(Get(header, i + 1)), expectedHeaders[i],
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Worksheet " + sheet.Name +
                    " must use the approved column order: " + string.Join(", ", expectedHeaders) + ".");
        }
    }

    private static bool StringEquals(string left, string right)
    {
        return Trim(left).Equals(Trim(right), StringComparison.Ordinal);
    }

    private static string EscapeXml(string value)
    {
        return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
            .Replace("\"", "&quot;").Replace("'", "&apos;");
    }
}

public static class Market2MappingService
{
    const string MappingReportKey = "sourceMarketMappings";

    public static string NormalizeSourceCode(string sourceCode)
    {
        return (sourceCode ?? "").Trim().ToUpperInvariant();
    }

    public static Dictionary<string, int> ReadLatestMappings()
    {
        using (var connection = Database.OpenConnection())
            return ReadLatestMappings(connection, null);
    }

    public static Dictionary<string, int> ReadLatestMappings(
        SqlConnection connection, SqlTransaction transaction)
    {
        using (var command = new SqlCommand(
            @"SELECT TOP 1 h.ReportJson
              FROM dbo.MasterImportHistory h
              INNER JOIN dbo.ExcelImportBatch b ON b.BatchId=h.BatchId
              WHERE h.MasterType='Market2' AND h.Status='Committed'
                AND b.Status='Imported'
              ORDER BY h.ImportId DESC",
            connection, transaction))
        {
            return ReadMappingsFromReport(Convert.ToString(command.ExecuteScalar()));
        }
    }

    public static Dictionary<string, int> ReadMappingsFromReport(string reportJson)
    {
        var mappings = new Dictionary<string, int>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(reportJson))
            return mappings;

        var serializer = new JavaScriptSerializer();
        var report = serializer.Deserialize<Dictionary<string, object>>(reportJson);
        object value;
        if (report == null || !report.TryGetValue(MappingReportKey, out value))
            return mappings;

        var storedMappings = value as Dictionary<string, object>;
        if (storedMappings == null)
            return mappings;

        foreach (var mapping in storedMappings)
        {
            string sourceCode = NormalizeSourceCode(mapping.Key);
            int marketId;
            if (sourceCode.Length > 0 &&
                int.TryParse(Convert.ToString(mapping.Value,
                    System.Globalization.CultureInfo.InvariantCulture), out marketId))
                mappings[sourceCode] = marketId;
        }
        return mappings;
    }

    public static string WriteMappingsToReport(
        string reportJson, IDictionary<string, int> mappings)
    {
        var serializer = new JavaScriptSerializer();
        Dictionary<string, object> report = null;
        if (!string.IsNullOrWhiteSpace(reportJson))
            report = serializer.Deserialize<Dictionary<string, object>>(reportJson);
        if (report == null)
            report = new Dictionary<string, object>(StringComparer.Ordinal);

        var normalizedMappings = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var mapping in mappings)
        {
            string sourceCode = NormalizeSourceCode(mapping.Key);
            if (sourceCode.Length > 0)
                normalizedMappings[sourceCode] = mapping.Value;
        }
        report[MappingReportKey] = normalizedMappings;
        return serializer.Serialize(report);
    }

    public static int ApplyMappingToCommittedRows(
        SqlConnection connection, SqlTransaction transaction,
        string normalizedSourceCode, int? marketId, int userId)
    {
        using (var command = new SqlCommand(
            @"UPDATE s
              SET RecordJson =
                  JSON_MODIFY(
                    JSON_MODIFY(
                      JSON_MODIFY(
                        JSON_MODIFY(s.RecordJson,'$.ResolvedMarketId',@MarketId),
                        '$.MarketResolutionUpdatedAtUtc',@UpdatedAtUtc),
                      '$.MarketResolutionUpdatedBy',@UserId),
                    '$.MarketResolutionStatus',@Status)
              FROM dbo.ExcelImportStaging s
              INNER JOIN dbo.MasterImportHistory h
                ON h.BatchId=s.BatchId AND h.MasterType='Market2' AND h.Status='Committed'
              INNER JOIN dbo.ExcelImportBatch b
                ON b.BatchId=s.BatchId AND b.Status='Imported'
              WHERE UPPER(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.MandaiCode'))))=@SourceCode
                AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Gale','Ota','Khulijaga')",
            connection, transaction))
        {
            command.Parameters.Add("@MarketId", SqlDbType.Int).Value =
                marketId.HasValue ? (object)marketId.Value : DBNull.Value;
            command.Parameters.Add("@UpdatedAtUtc", SqlDbType.NVarChar, 40).Value =
                DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value =
                marketId.HasValue ? "Verified" : "Unmapped";
            command.Parameters.Add("@SourceCode", SqlDbType.NVarChar, 100).Value =
                NormalizeSourceCode(normalizedSourceCode);
            return command.ExecuteNonQuery();
        }
    }

    public static int ApplyMappingsToBatch(
        SqlConnection connection, SqlTransaction transaction,
        Guid batchId, IDictionary<string, int> mappings, int userId)
    {
        var activeMarketIds = new HashSet<int>();
        using (var command = new SqlCommand(
            "SELECT MarketId FROM dbo.Markets WHERE IsActive=1",
            connection, transaction))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                activeMarketIds.Add(reader.GetInt32(0));
        }

        int affectedRows = 0;
        foreach (var mapping in mappings)
        {
            if (!activeMarketIds.Contains(mapping.Value))
                continue;

            using (var command = new SqlCommand(
                @"UPDATE s
                  SET RecordJson =
                      JSON_MODIFY(
                        JSON_MODIFY(
                          JSON_MODIFY(
                            JSON_MODIFY(s.RecordJson,'$.ResolvedMarketId',@MarketId),
                            '$.MarketResolutionUpdatedAtUtc',@UpdatedAtUtc),
                          '$.MarketResolutionUpdatedBy',@UserId),
                        '$.MarketResolutionStatus','Verified')
                  FROM dbo.ExcelImportStaging s
                  WHERE s.BatchId=@BatchId
                    AND UPPER(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.MandaiCode'))))=@SourceCode
                    AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Gale','Ota','Khulijaga')",
                connection, transaction))
            {
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = mapping.Value;
                command.Parameters.Add("@UpdatedAtUtc", SqlDbType.NVarChar, 40).Value =
                    DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                command.Parameters.Add("@SourceCode", SqlDbType.NVarChar, 100).Value =
                    NormalizeSourceCode(mapping.Key);
                affectedRows += command.ExecuteNonQuery();
            }
        }
        return affectedRows;
    }
}
