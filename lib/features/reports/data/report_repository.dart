import '../../../core/network/api_client.dart';

enum MandaiReportType {
  daily('daily-collection', 'Daily collection'),
  monthly('monthly-collection', 'Monthly collection'),
  dateWise('date-wise', 'Date-wise collection'),
  marketWise('market-wise', 'Market-wise collection'),
  employeeWise('employee-wise', 'Employee-wise collection'),
  cash('cash-collection', 'Cash collection'),
  online('online-collection', 'Online collection'),
  gst('gst', 'GST report'),
  parvana('parvana-collection', 'Parvana collection');

  const MandaiReportType(this.apiName, this.label);

  final String apiName;
  final String label;
}

class ReportQuery {
  const ReportQuery({
    required this.type,
    required this.fromDate,
    required this.toDate,
    this.marketId,
    this.employeeId,
    this.roleName,
    this.page = 1,
    this.pageSize = 25,
  });

  final MandaiReportType type;
  final DateTime fromDate;
  final DateTime toDate;
  final int? marketId;
  final int? employeeId;
  final String? roleName;
  final int page;
  final int pageSize;

  ReportQuery withPage(int page) => ReportQuery(
    type: type,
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
    required this.status,
    required this.receiptCount,
    required this.totalAmount,
    required this.cgstAmount,
    required this.sgstAmount,
  });

  final String label;
  final String? secondaryLabel;
  final String? marketName;
  final String? employeeName;
  final String? paymentMode;
  final String? status;
  final int? receiptCount;
  final double totalAmount;
  final double? cgstAmount;
  final double? sgstAmount;

  factory ReportRecord.fromJson(Map<String, dynamic> json) => ReportRecord(
    label: _requiredString(json, 'summaryKey'),
    secondaryLabel:
        _optionalString(json, 'reportDate') ??
        _optionalString(json, 'receiptType'),
    marketName: _optionalString(json, 'marketName'),
    employeeName: _optionalString(json, 'employeeName'),
    paymentMode: _optionalString(json, 'paymentMode'),
    status: _optionalString(json, 'status'),
    receiptCount: _optionalInt(json, 'receiptCount'),
    totalAmount: _requiredDouble(
      json,
      json.containsKey('totalAmount') ? 'totalAmount' : 'amount',
    ),
    cgstAmount: _optionalDouble(json, 'cgstAmount'),
    sgstAmount: _optionalDouble(json, 'sgstAmount'),
  );
}

class ReportResult {
  const ReportResult({
    required this.records,
    required this.totalCount,
    required this.page,
    required this.pageSize,
    required this.totalAmount,
  });

  final List<ReportRecord> records;
  final int totalCount;
  final int page;
  final int pageSize;
  final double totalAmount;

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
    );
  }
}

class ReportRepository {
  const ReportRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<ReportResult> load(ReportQuery query) async {
    final parameters = <String, dynamic>{
      'reportType': query.type.apiName,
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
