import '../../../core/network/api_client.dart';
import '../../../shared/models/paged_result.dart';

class AuditLogQuery {
  const AuditLogQuery({
    this.employee,
    this.module,
    this.action,
    this.fromDate,
    this.toDate,
    this.page = 1,
    this.pageSize = 25,
  });

  final String? employee;
  final String? module;
  final String? action;
  final DateTime? fromDate;
  final DateTime? toDate;
  final int page;
  final int pageSize;

  @override
  bool operator ==(Object other) =>
      other is AuditLogQuery &&
      other.employee == employee &&
      other.module == module &&
      other.action == action &&
      other.fromDate == fromDate &&
      other.toDate == toDate &&
      other.page == page &&
      other.pageSize == pageSize;

  @override
  int get hashCode =>
      Object.hash(employee, module, action, fromDate, toDate, page, pageSize);
}

class AuditLogItem {
  const AuditLogItem({
    required this.auditLogId,
    required this.createdAt,
    required this.employeeName,
    required this.userRole,
    required this.module,
    required this.action,
    required this.entityType,
    required this.recordId,
    required this.details,
    required this.success,
    required this.failureReason,
  });

  final int auditLogId;
  final DateTime createdAt;
  final String? employeeName;
  final String? userRole;
  final String module;
  final String action;
  final String entityType;
  final String? recordId;
  final String? details;
  final bool success;
  final String? failureReason;

  factory AuditLogItem.fromJson(Map<String, dynamic> json) => AuditLogItem(
    auditLogId: _requiredInt(json, 'auditLogId'),
    createdAt: _requiredDate(json, 'timestamp'),
    employeeName: _optionalString(json, 'userName'),
    userRole: _optionalString(json, 'userRole'),
    module: _requiredString(json, 'moduleName'),
    action: _requiredString(json, 'action'),
    entityType: _requiredString(json, 'entityType'),
    recordId: _optionalString(json, 'entityId'),
    details: _optionalString(json, 'description'),
    success: _requiredBool(json, 'success'),
    failureReason: _optionalString(json, 'failureReason'),
  );
}

class AuditLogRepository {
  const AuditLogRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<PagedResult<AuditLogItem>> search(AuditLogQuery query) async {
    final parameters = <String, dynamic>{
      'page': query.page,
      'pageSize': query.pageSize,
    };
    if (query.employee?.trim().isNotEmpty == true) {
      parameters['employee'] = query.employee!.trim();
    }
    if (query.module?.trim().isNotEmpty == true) {
      parameters['module'] = query.module!.trim();
    }
    if (query.action?.trim().isNotEmpty == true) {
      parameters['action'] = query.action!.trim();
    }
    if (query.fromDate != null) {
      parameters['from'] = _dateOnly(query.fromDate!);
    }
    if (query.toDate != null) {
      parameters['to'] = _dateOnly(query.toDate!);
    }
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/audit-logs',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The audit log response was empty.');
    }
    return PagedResult.fromJson(data, AuditLogItem.fromJson);
  }
}

String _dateOnly(DateTime value) =>
    '${value.year.toString().padLeft(4, '0')}-'
    '${value.month.toString().padLeft(2, '0')}-'
    '${value.day.toString().padLeft(2, '0')}';

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int && value > 0) return value;
  throw FormatException('The audit log response is missing $key.');
}

DateTime _requiredDate(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return DateTime.parse(value);
  throw FormatException('The audit log response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The audit log response is missing $key.');
}

bool _requiredBool(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is bool) return value;
  throw FormatException('The audit log response is missing $key.');
}

String? _optionalString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return value;
  throw FormatException('The audit log response has an invalid $key.');
}
