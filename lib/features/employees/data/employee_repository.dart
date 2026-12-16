import '../../../core/network/api_client.dart';
import '../../../shared/models/paged_result.dart';

class Employee {
  const Employee({
    required this.userId,
    required this.employeeSerialNo,
    required this.fullName,
    required this.mobileNumber,
    required this.email,
    required this.roleId,
    required this.roleName,
    required this.isActive,
  });

  final int userId;
  final int employeeSerialNo;
  final String fullName;
  final String mobileNumber;
  final String? email;
  final int roleId;
  final String roleName;
  final bool isActive;

  factory Employee.fromJson(Map<String, dynamic> json) => Employee(
    userId: _requiredInt(json, 'userId'),
    employeeSerialNo: _requiredInt(json, 'employeeSerialNo'),
    fullName: _requiredString(json, 'fullName'),
    mobileNumber: _requiredString(json, 'mobileNumber'),
    email: json['email'] as String?,
    roleId: _requiredInt(json, 'roleId'),
    roleName: _requiredString(json, 'roleName'),
    isActive: json['isActive'] == true,
  );
}

class EmployeeRole {
  const EmployeeRole({
    required this.roleId,
    required this.roleName,
    required this.isActive,
  });

  final int roleId;
  final String roleName;
  final bool isActive;

  factory EmployeeRole.fromJson(Map<String, dynamic> json) => EmployeeRole(
    roleId: _requiredInt(json, 'roleId'),
    roleName: _requiredString(json, 'roleName'),
    isActive: json['isActive'] == true,
  );
}

class EmployeeMarketAssignment {
  const EmployeeMarketAssignment({
    required this.marketId,
    required this.marketName,
    required this.isPrimary,
    required this.isActive,
  });

  final int marketId;
  final String marketName;
  final bool isPrimary;
  final bool isActive;

  factory EmployeeMarketAssignment.fromJson(Map<String, dynamic> json) =>
      EmployeeMarketAssignment(
        marketId: _requiredInt(json, 'marketId'),
        marketName: _requiredString(json, 'marketName'),
        isPrimary: json['isPrimary'] == true,
        isActive: json['isActive'] == true,
      );
}

class EmployeeMarketAssignmentInput {
  const EmployeeMarketAssignmentInput({
    required this.marketId,
    required this.isPrimary,
  });

  final int marketId;
  final bool isPrimary;

  Map<String, dynamic> toJson() => {
    'marketId': marketId,
    'isPrimary': isPrimary,
  };
}

class EmployeeRepository {
  const EmployeeRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<PagedResult<Employee>> search(
    String query, {
    int page = 1,
    int pageSize = 50,
  }) async {
    final parameters = <String, dynamic>{'page': page, 'pageSize': pageSize};
    if (query.trim().isNotEmpty) parameters['query'] = query.trim();
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/masters/employees/search',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The employee response was empty.');
    }
    return PagedResult.fromJson(data, Employee.fromJson);
  }

  Future<List<EmployeeRole>> roles() async {
    final response = await _apiClient.get<List<dynamic>>(
      '/api/v1/masters/roles',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The employee roles response was empty.');
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException(
              'The employee roles response is invalid.',
            );
          }
          return EmployeeRole.fromJson(item);
        })
        .toList(growable: false);
  }

  Future<void> create(Map<String, dynamic> values) async {
    await _apiClient.post<dynamic>('/api/v1/masters/employees', data: values);
  }

  Future<void> update(int userId, Map<String, dynamic> values) async {
    await _apiClient.put<dynamic>(
      '/api/v1/masters/employees/$userId',
      data: values,
    );
  }

  Future<void> setActive(int userId, bool isActive) async {
    final action = isActive ? 'activate' : 'deactivate';
    await _apiClient.post<dynamic>('/api/v1/masters/employees/$userId/$action');
  }

  Future<List<EmployeeMarketAssignment>> marketAssignments(int userId) async {
    final response = await _apiClient.get<List<dynamic>>(
      '/api/v1/masters/employees/$userId/markets',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException(
        'The employee market assignments response was empty.',
      );
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException(
              'The employee market assignments response is invalid.',
            );
          }
          return EmployeeMarketAssignment.fromJson(item);
        })
        .toList(growable: false);
  }

  Future<void> updateMarketAssignments(
    int userId,
    List<EmployeeMarketAssignmentInput> assignments,
  ) async {
    await _apiClient.put<dynamic>(
      '/api/v1/masters/employees/$userId/markets',
      data: {'assignments': assignments.map((item) => item.toJson()).toList()},
    );
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The employee response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The employee response is missing $key.');
}
