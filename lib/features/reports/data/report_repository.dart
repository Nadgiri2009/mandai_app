import '../../../core/network/api_client.dart';

enum MandaiReportType {
  collection('collection', 'Collection'),
  cash('cash', 'Cash collection'),
  online('online', 'Online collection'),
  pending('pending', 'Pending receipts'),
  gst('gst', 'GST collection'),
  parvana('parvana', 'Parvana collection');

  const MandaiReportType(this.apiName, this.label);

  final String apiName;
  final String label;
}

enum MandaiReportGroup {
  date('date', 'Date-wise'),
  month('month', 'Month-wise'),
  employee('employee', 'Employee-wise'),
  market('market', 'Market-wise'),
  receiptType('type', 'Receipt type-wise');

  const MandaiReportGroup(this.apiName, this.label);

  final String apiName;
  final String label;

  String get legacyReportType => switch (this) {
    MandaiReportGroup.date => 'date-wise',
    MandaiReportGroup.month => 'monthly-collection',
    MandaiReportGroup.employee => 'employee-wise',
    MandaiReportGroup.market => 'market-wise',
    MandaiReportGroup.receiptType => 'date-wise',
  };
}

class ReportQuery {
  const ReportQuery({
    required this.type,
    required this.groupBy,
    required this.fromDate,
    required this.toDate,
    this.marketId,
    this.employeeId,
    this.roleName,
    this.page = 1,
    this.pageSize = 25,
  });

  final MandaiReportType type;
  final MandaiReportGroup groupBy;
  final DateTime fromDate;
  final DateTime toDate;
  final int? marketId;
  final int? employeeId;
  final String? roleName;
  final int page;
  final int pageSize;

  ReportQuery withPage(int page) => ReportQuery(
    type: type,
    groupBy: groupBy,
    fromDate: fromDate,
    toDate: toDate,
    marketId: marketId,
    employeeId: employeeId,
    roleName: roleName,
    page: page,
    pageSize: pageSize,
  );

  @override
  bool operator ==(Object other) =>
      other is ReportQuery &&
      other.type == type &&
      other.groupBy == groupBy &&
      other.fromDate == fromDate &&
      other.toDate == toDate &&
      other.marketId == marketId &&
      other.employeeId == employeeId &&
      other.roleName == roleName &&
      other.page == page &&
      other.pageSize == pageSize;

  @override
  int get hashCode => Object.hash(
    type,
    groupBy,
    fromDate,
    toDate,
    marketId,
    employeeId,
    roleName,
    page,
    pageSize,
  );
}

class ReportRecord {
  const ReportRecord({
    required this.label,
    required this.secondaryLabel,
    required this.marketName,
    required this.employeeName,
    required this.paymentMode,
    required this.receiptCount,
    required this.totalAmount,
    this.baseAmount,
    required this.cgstAmount,
    required this.sgstAmount,
    this.parvanaFeeAmount,
    this.status,
  });

  final String label;
  final String? secondaryLabel;
  final String? marketName;
  final String? employeeName;
  final String? paymentMode;
  final String? status;
  final int? receiptCount;
  final double totalAmount;
  final double? baseAmount;
  final double? cgstAmount;
  final double? sgstAmount;
  final double? parvanaFeeAmount;

  factory ReportRecord.fromJson(Map<String, dynamic> json) => ReportRecord(
    label: _requiredString(json, 'summaryKey'),
    secondaryLabel:
        _optionalString(json, 'reportDate') ??
        _optionalString(json, 'receiptType'),
    marketName: _optionalString(json, 'marketName'),
    employeeName: _optionalString(json, 'employeeName'),
    paymentMode: _optionalString(json, 'paymentMode'),
    receiptCount: _optionalInt(json, 'receiptCount'),
    totalAmount: _requiredDouble(
      json,
      json.containsKey('totalAmount') ? 'totalAmount' : 'amount',
    ),
    baseAmount: _optionalDouble(json, 'baseAmount'),
    cgstAmount: _optionalDouble(json, 'cgstAmount'),
    sgstAmount: _optionalDouble(json, 'sgstAmount'),
    parvanaFeeAmount: _optionalDouble(json, 'parvanaFeeAmount'),
    status: _optionalString(json, 'status'),
  );
}

class ReportResult {
  const ReportResult({
    required this.records,
    required this.totalCount,
    required this.page,
    required this.pageSize,
    required this.totalAmount,
    this.receiptCount = 0,
    this.baseAmount = 0,
    this.cgstAmount = 0,
    this.sgstAmount = 0,
    this.parvanaFeeAmount = 0,
  });

  final List<ReportRecord> records;
  final int totalCount;
  final int page;
  final int pageSize;
  final double totalAmount;
  final int receiptCount;
  final double baseAmount;
  final double cgstAmount;
  final double sgstAmount;
  final double parvanaFeeAmount;

  factory ReportResult.fromJson(Map<String, dynamic> json) {
    final rawItems = json['items'];
    if (rawItems is! List) {
      throw const FormatException('The report response is missing items.');
    }
    return ReportResult(
      records: rawItems
          .map((item) {
            if (item is! Map<String, dynamic>) {
              throw const FormatException(
                'The report contains an invalid row.',
              );
            }
            return ReportRecord.fromJson(item);
          })
          .toList(growable: false),
      totalCount: _requiredInt(json, 'totalCount'),
      page: _requiredInt(json, 'page'),
      pageSize: _requiredInt(json, 'pageSize'),
      totalAmount: _requiredDouble(json, 'totalAmount'),
      receiptCount: _optionalInt(json, 'receiptCount') ?? 0,
      baseAmount: _optionalDouble(json, 'baseAmount') ?? 0,
      cgstAmount: _optionalDouble(json, 'cgstAmount') ?? 0,
      sgstAmount: _optionalDouble(json, 'sgstAmount') ?? 0,
      parvanaFeeAmount: _optionalDouble(json, 'parvanaFeeAmount') ?? 0,
    );
  }
}

class ReportRepository {
  const ReportRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<ReportResult> load(ReportQuery query) async {
    final parameters = <String, dynamic>{
      'reportType': query.groupBy.legacyReportType,
      'groupBy': query.groupBy.apiName,
      'reportFilter': query.type.apiName,
      'from': _dateOnly(query.fromDate),
      'to': _dateOnly(query.toDate),
      'page': query.page,
      'pageSize': query.pageSize,
    };
    if (query.marketId != null) parameters['marketId'] = query.marketId;
    if (query.employeeId != null) parameters['employeeId'] = query.employeeId;
    if (query.roleName?.trim().isNotEmpty == true) {
      parameters['roleName'] = query.roleName!.trim();
    }
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/reports',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The report response was empty.');
    }
    return ReportResult.fromJson(data);
  }
}

String _dateOnly(DateTime value) =>
    '${value.year.toString().padLeft(4, '0')}-'
    '${value.month.toString().padLeft(2, '0')}-'
    '${value.day.toString().padLeft(2, '0')}';

String? _optionalString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return value;
  throw FormatException('The report response has an invalid $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The report response is missing $key.');
}

int? _optionalInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is int) return value;
  throw FormatException('The report response has an invalid $key.');
}

double? _optionalDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is num) return value.toDouble();
  throw FormatException('The report response has an invalid $key.');
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int && value >= 0) return value;
  throw FormatException('The report response is missing $key.');
}

double _requiredDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('The report response is missing $key.');
}
