using System.Data;
using Mandai.Api.Models;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class CustomerPtnLookupService(SqlDatabase db)
{
    public async Task<ApiError?> ValidateReceiptAsync(
        CreateReceiptRequest request,
        string receiptType,
        bool requirePtn,
        CancellationToken cancellationToken,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null)
    {
        if (!IsMarket2SourceType(receiptType))
            return null;
        if (string.IsNullOrWhiteSpace(request.PtnNumber))
            return requirePtn
                ? new ApiError("ptn_required",
                    "Enter the PTN Number to verify its source classification and market.")
                : null;

        var rows = await FindAsync(
            request.PtnNumber, request.MarketId, cancellationToken, connection, transaction);
        if (rows.Count == 0)
            return new ApiError("customer_not_found",
                "No active customer mapping was found for this PTN Number.");

        if (rows.Any(row => row.IsAmbiguous ||
                            row.PropertyMatchCount > 1 ||
                            row.IdentityMatchCount > 1))
            return new ApiError("customer_lookup_ambiguous",
                "Multiple source or property records match this PTN. Verify the source mapping before continuing.");

        var typedRows = rows.Where(row => string.Equals(
            row.SourceType, receiptType, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (typedRows.Length == 0)
            return new ApiError("receipt_type_source_mismatch",
                "Receipt type must match the source classification detected for this PTN.");

        var mappedRows = typedRows.Where(row => row.MarketId.HasValue).ToArray();
        if (mappedRows.Length == 0)
            return new ApiError("customer_market_unmapped",
                "The PTN does not map to an active market. An administrator must resolve its Mandai Code mapping.");

        var selectedMarketRows = mappedRows
            .Where(row => row.MarketId == request.MarketId)
            .DistinctBy(row => new
            {
                row.SourceType,
                row.MarketId,
                row.CustomerId,
                row.PropertyId,
                row.PropertyNumber
            })
            .ToArray();
        if (selectedMarketRows.Length == 0)
            return new ApiError("customer_market_mismatch",
                "The selected market does not match the PTN's mapped market.");
        if (selectedMarketRows.Length > 1)
            return new ApiError("customer_lookup_ambiguous",
                "Multiple source or property records match this PTN. Verify the source mapping before continuing.");

        var mappedProperty = selectedMarketRows[0].PropertyNumber?.Trim();
        if (!string.IsNullOrWhiteSpace(mappedProperty) &&
            !string.Equals(mappedProperty, request.PropertyNumber?.Trim(),
                StringComparison.OrdinalIgnoreCase))
            return new ApiError("customer_property_mismatch",
                "The property number does not match the source record mapped to this PTN.");

        return null;
    }

    public async Task<IReadOnlyList<CustomerLookupDto>> FindAsync(
        string ptnNumber,
        int? marketId,
        CancellationToken cancellationToken,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null)
    {
        var ptn = CustomerPtnNumber.NormalizeForLookup(ptnNumber);
        Action<SqlCommand> parameters = command =>
        {
            command.Parameters.Add("@Ptn", SqlDbType.NVarChar, 64).Value = ptn;
            command.Parameters.Add("@MarketId", SqlDbType.Int).Value =
                (object?)marketId ?? DBNull.Value;
        };

        var masterRows = await db.QueryAsync<CustomerLookupDto>(
            @"SELECT TOP (20) gm.SourceType,gm.PTNNumber,
                     gm.FirstNameMr,gm.MiddleNameMr,gm.LastNameMr,
                     c.MobileNumber,gale.IdentificationNumber AS GaleNumber,
                     COALESCE(NULLIF(gm.GaleOtaNumber,N''),ota.IdentificationNumber) AS OtaNumber,
                     COALESCE(pd.OtaGaleNo,
                         CASE WHEN gm.SourceType='Ota' THEN gm.GaleOtaNumber
                              ELSE gale.IdentificationNumber END) AS PropertyNumber,
                     gm.BusinessType,COALESCE(mi.CustomerId,pd.CustomerId),pd.PropertyId,
                     pd.MarketId,CAST(NULL AS NVARCHAR(30)) AS MandaiCode,
                     CAST(0 AS BIT) AS IsMarket2,CAST(0 AS INT) AS PropertyMatchCount,
                     CAST(0 AS INT) AS IdentityMatchCount,CAST(0 AS BIT) AS IsAmbiguous
              FROM dbo.GaleOtaCustomerMaster gm
              LEFT JOIN dbo.Mandai mi
                ON mi.PtnNumber=gm.PTNNumber
               AND mi.RecordType='CustomerIdentity' AND mi.IsActive=1
              OUTER APPLY (
                  SELECT TOP (1) IdentificationNumber
                  FROM dbo.GaleOtaRecords
                  WHERE IdentityId=COALESCE(mi.LegacyIdentityId,mi.RecordId)
                    AND RecordKind='Gale' AND IsActive=1
                  ORDER BY GaleOtaRecordId DESC
              ) gale
              OUTER APPLY (
                  SELECT TOP (1) IdentificationNumber
                  FROM dbo.GaleOtaRecords
                  WHERE IdentityId=COALESCE(mi.LegacyIdentityId,mi.RecordId)
                    AND RecordKind='Ota' AND IsActive=1
                  ORDER BY GaleOtaRecordId DESC
              ) ota
              LEFT JOIN dbo.PropertyDetails pd
                ON @MarketId IS NOT NULL AND pd.MarketId=@MarketId
               AND ((gm.SourceType='Ota' AND pd.OtaGaleNo=
                         COALESCE(NULLIF(gm.GaleOtaNumber,N''),ota.IdentificationNumber))
                    OR (mi.CustomerId IS NOT NULL AND pd.CustomerId=mi.CustomerId))
              LEFT JOIN dbo.Customers c ON c.CustomerId=COALESCE(mi.CustomerId,pd.CustomerId)
              WHERE gm.IsActive=1 AND gm.PTNNumber=@Ptn
              ORDER BY gm.CustomerMasterId",
            MapCustomerLookup,
            parameters,
            connection,
            transaction,
            cancellationToken);

        var identityRows = await db.QueryAsync<CustomerLookupDto>(
            @"SELECT CASE WHEN gale.IdentificationNumber IS NOT NULL
                               AND ota.IdentificationNumber IS NOT NULL THEN 'Ambiguous'
                          WHEN gale.IdentificationNumber IS NOT NULL THEN 'Gale'
                          WHEN ota.IdentificationNumber IS NOT NULL THEN 'Ota'
                          ELSE '' END AS SourceType,
                     i.PtnNumber,i.FirstNameMarathi,i.MiddleNameMarathi,i.LastNameMarathi,
                     c.MobileNumber,gale.IdentificationNumber AS GaleNumber,
                     ota.IdentificationNumber AS OtaNumber,
                     COALESCE(pd.OtaGaleNo,ota.IdentificationNumber,
                         gale.IdentificationNumber) AS PropertyNumber,
                     i.BusinessType,COALESCE(i.CustomerId,pd.CustomerId),pd.PropertyId,
                     pd.MarketId,CAST(NULL AS NVARCHAR(30)) AS MandaiCode,
                     CAST(0 AS BIT) AS IsMarket2,
                     CASE WHEN pd.PropertyId IS NULL THEN 0 ELSE 1 END AS PropertyMatchCount,
                     1 AS IdentityMatchCount,
                     CASE WHEN gale.IdentificationNumber IS NOT NULL
                               AND ota.IdentificationNumber IS NOT NULL THEN 1 ELSE 0 END AS IsAmbiguous
              FROM dbo.Mandai i
              LEFT JOIN dbo.Customers c ON c.CustomerId=i.CustomerId
              OUTER APPLY (
                  SELECT TOP (1) IdentificationNumber
                  FROM dbo.GaleOtaRecords
                  WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId)
                    AND RecordKind='Gale' AND IsActive=1
                  ORDER BY GaleOtaRecordId DESC
              ) gale
              OUTER APPLY (
                  SELECT TOP (1) IdentificationNumber
                  FROM dbo.GaleOtaRecords
                  WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId)
                    AND RecordKind='Ota' AND IsActive=1
                  ORDER BY GaleOtaRecordId DESC
              ) ota
              LEFT JOIN dbo.PropertyDetails pd
                ON @MarketId IS NOT NULL AND pd.MarketId=@MarketId
               AND ((i.CustomerId IS NOT NULL AND pd.CustomerId=i.CustomerId)
                    OR pd.OtaGaleNo=ota.IdentificationNumber
                    OR pd.OtaGaleNo=gale.IdentificationNumber)
              WHERE i.RecordType='CustomerIdentity' AND i.IsActive=1
                AND i.PtnNumber=@Ptn
              ORDER BY i.RecordId",
            MapCustomerLookup,
            parameters,
            connection,
            transaction,
            cancellationToken);

        var market2Rows = await db.QueryAsync<CustomerLookupDto>(
            @";WITH LatestMarket2Batch AS
              (
                  SELECT TOP (1) h.BatchId
                  FROM dbo.MasterImportHistory h
                  INNER JOIN dbo.ExcelImportBatch b
                    ON b.BatchId=h.BatchId AND b.Status='Imported'
                  WHERE h.MasterType='Market2' AND h.Status='Committed'
                  ORDER BY h.ImportId DESC
              ),
              Market2Rows AS
              (
                  SELECT s.WorksheetRow,
                         JSON_VALUE(s.RecordJson,'$.RecordKind') AS SourceType,
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.MandaiCode'))),'') AS MandaiCode,
                         TRY_CONVERT(INT,JSON_VALUE(s.RecordJson,'$.ResolvedMarketId')) AS ResolvedMarketId,
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.PTNNumber'))),'') AS PTNNumber,
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.GalaOteNumber'))),'') AS GalaOteNumber,
                         NULLIF(JSON_VALUE(s.RecordJson,'$.FirstNameMr'),'') AS FirstNameMr,
                         NULLIF(JSON_VALUE(s.RecordJson,'$.MiddleNameMr'),'') AS MiddleNameMr,
                         NULLIF(JSON_VALUE(s.RecordJson,'$.LastNameMr'),'') AS LastNameMr,
                         NULLIF(JSON_VALUE(s.RecordJson,'$.BusinessType'),'') AS BusinessType
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN LatestMarket2Batch b ON b.BatchId=s.BatchId
                  WHERE s.IsValid=1 AND s.IsImported=1
                    AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Ota','Gale','Khulijaga')
              )
              SELECT TOP (20) r.SourceType,r.PTNNumber,
                     COALESCE(r.FirstNameMr,master.FirstNameMr),
                     COALESCE(r.MiddleNameMr,master.MiddleNameMr),
                     COALESCE(r.LastNameMr,master.LastNameMr),
                     c.MobileNumber,
                     CASE WHEN r.SourceType='Gale'
                          THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber) END AS GaleNumber,
                     CASE WHEN r.SourceType='Ota'
                          THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber) END AS OtaNumber,
                     CASE WHEN r.SourceType='Ota'
                          THEN COALESCE(property.OtaGaleNo,r.GalaOteNumber,master.GaleOtaNumber)
                          WHEN r.SourceType='Gale'
                          THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber)
                          WHEN r.SourceType='Khulijaga' THEN r.GalaOteNumber
                          ELSE NULL END AS PropertyNumber,
                     COALESCE(r.BusinessType,master.BusinessType),
                     CASE WHEN mapping.HasConflict=1 THEN CAST(NULL AS INT)
                          WHEN property.MatchCount=1 AND property.CustomerId IS NOT NULL
                              THEN property.CustomerId
                          WHEN identityMatch.MatchCount=1 THEN identityMatch.CustomerId
                          ELSE CAST(NULL AS INT) END AS CustomerId,
                     CASE WHEN mapping.HasConflict=0 AND property.MatchCount=1
                          THEN property.PropertyId ELSE CAST(NULL AS INT) END AS PropertyId,
                     sourceMarket.MarketId,r.MandaiCode,CAST(1 AS BIT) AS IsMarket2,
                     property.MatchCount,identityMatch.MatchCount,
                     mapping.HasConflict AS IsAmbiguous
              FROM Market2Rows r
              LEFT JOIN dbo.Markets sourceMarket
                ON sourceMarket.MarketId=r.ResolvedMarketId AND sourceMarket.IsActive=1
              OUTER APPLY
              (
                  SELECT TOP (1) gm.GaleOtaNumber,gm.FirstNameMr,gm.MiddleNameMr,
                                 gm.LastNameMr,gm.BusinessType
                  FROM dbo.GaleOtaCustomerMaster gm
                  WHERE gm.IsActive=1 AND gm.SourceType=r.SourceType
                    AND ((r.SourceType='Gale' AND gm.PTNNumber=r.PTNNumber)
                         OR (r.SourceType='Ota' AND gm.PTNNumber=r.PTNNumber
                             AND NULLIF(gm.GaleOtaNumber,N'')=r.GalaOteNumber))
                  ORDER BY gm.CustomerMasterId DESC
              ) master
              OUTER APPLY
              (
                  SELECT COUNT(*) AS MatchCount,MIN(i.CustomerId) AS CustomerId
                  FROM dbo.Mandai i
                  WHERE i.RecordType='CustomerIdentity' AND i.IsActive=1
                    AND i.PtnNumber=r.PTNNumber
              ) identityMatch
              OUTER APPLY
              (
                  SELECT COUNT(*) AS MatchCount,MIN(pd.PropertyId) AS PropertyId,
                         MIN(pd.CustomerId) AS CustomerId,MIN(pd.OtaGaleNo) AS OtaGaleNo
                  FROM dbo.PropertyDetails pd
                  WHERE sourceMarket.MarketId IS NOT NULL
                    AND pd.MarketId=sourceMarket.MarketId
                    AND ((r.SourceType='Ota' AND r.GalaOteNumber IS NOT NULL
                          AND pd.OtaGaleNo=r.GalaOteNumber)
                         OR (r.SourceType='Gale'
                             AND COALESCE(r.GalaOteNumber,master.GaleOtaNumber) IS NOT NULL
                             AND pd.OtaGaleNo=COALESCE(r.GalaOteNumber,master.GaleOtaNumber))
                         OR (identityMatch.MatchCount=1
                             AND pd.CustomerId=identityMatch.CustomerId
                             AND ((r.SourceType='Ota' AND r.GalaOteNumber IS NULL)
                                  OR (r.SourceType='Gale'
                                      AND r.GalaOteNumber IS NULL
                                      AND master.GaleOtaNumber IS NULL))))
              ) property
              CROSS APPLY
              (
                  SELECT CONVERT(BIT,CASE
                      WHEN identityMatch.MatchCount=1 AND property.MatchCount=1
                       AND identityMatch.CustomerId IS NOT NULL
                       AND property.CustomerId IS NOT NULL
                       AND identityMatch.CustomerId<>property.CustomerId
                      THEN 1 ELSE 0 END) AS HasConflict
              ) mapping
              LEFT JOIN dbo.Customers c
                ON c.CustomerId=CASE
                    WHEN mapping.HasConflict=1 THEN CAST(NULL AS INT)
                    WHEN property.MatchCount=1 AND property.CustomerId IS NOT NULL
                        THEN property.CustomerId
                    WHEN identityMatch.MatchCount=1 THEN identityMatch.CustomerId
                    ELSE CAST(NULL AS INT) END
              WHERE r.PTNNumber=@Ptn
              ORDER BY r.SourceType,r.WorksheetRow",
            MapCustomerLookup,
            parameters,
            connection,
            transaction,
            cancellationToken);

        return PreferLatestMarket2Rows(masterRows, identityRows, market2Rows);
    }

    public static IReadOnlyList<CustomerLookupDto> PreferLatestMarket2Rows(
        IReadOnlyList<CustomerLookupDto> masterRows,
        IReadOnlyList<CustomerLookupDto> identityRows,
        IReadOnlyList<CustomerLookupDto> market2Rows)
    {
        if (market2Rows.Count > 0)
        {
            return market2Rows
                .DistinctBy(row => new
                {
                    row.SourceType,
                    row.PtnNumber,
                    row.PropertyNumber,
                    row.CustomerId,
                    row.PropertyId,
                    row.MarketId,
                    row.MandaiCode
                })
                .ToArray();
        }

        return masterRows.Concat(identityRows).ToArray();
    }

    private static bool IsMarket2SourceType(string receiptType) =>
        receiptType.Equals("Ota", StringComparison.OrdinalIgnoreCase) ||
        receiptType.Equals("Gale", StringComparison.OrdinalIgnoreCase) ||
        receiptType.Equals("Khulijaga", StringComparison.OrdinalIgnoreCase);

    private static CustomerLookupDto MapCustomerLookup(SqlDataReader reader) =>
        new(
            reader.GetString(0),
            reader.GetString(1),
            string.Join(
                " ",
                new[] { NullableString(reader, 2), NullableString(reader, 3), NullableString(reader, 4) }
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value!.Trim())),
            NullableString(reader, 5),
            NullableString(reader, 6),
            NullableString(reader, 7),
            NullableString(reader, 8),
            NullableString(reader, 9),
            reader.IsDBNull(10) ? null : reader.GetInt32(10),
            reader.IsDBNull(11) ? null : reader.GetInt32(11))
        {
            MarketId = reader.IsDBNull(12) ? null : reader.GetInt32(12),
            MandaiCode = NullableString(reader, 13),
            IsMarket2 = reader.GetBoolean(14),
            PropertyMatchCount = reader.GetInt32(15),
            IdentityMatchCount = reader.GetInt32(16),
            IsAmbiguous = reader.GetBoolean(17)
        };

    private static string? NullableString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
