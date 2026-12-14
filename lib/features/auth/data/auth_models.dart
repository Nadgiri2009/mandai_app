class AuthUser {
  const AuthUser({
    required this.userId,
    required this.employeeSerialNo,
    required this.fullName,
    required this.mobileNumber,
    required this.role,
    required this.permissions,
    required this.assignedMarkets,
  });

  final int userId;
  final int employeeSerialNo;
  final String fullName;
  final String mobileNumber;
  final String role;
  final Set<String> permissions;
  final List<AssignedMarket> assignedMarkets;

  factory AuthUser.fromJson(Map<String, dynamic> json) {
    final permissions = json['permissions'];
    final markets = json['assignedMarkets'];
    if (permissions is! List || markets is! List) {
      throw const FormatException('The user response is missing access data.');
    }

    return AuthUser(
      userId: _requiredInt(json, 'userId'),
      employeeSerialNo: _requiredInt(json, 'employeeSerialNo'),
      fullName: _requiredString(json, 'fullName'),
      mobileNumber: _requiredString(json, 'mobileNumber'),
      role: _requiredString(json, 'role'),
      permissions: permissions.map((value) {
        if (value is! String) {
          throw const FormatException('Invalid permission in user response.');
        }
        return value;
      }).toSet(),
      assignedMarkets: markets
          .map((value) {
            if (value is! Map<String, dynamic>) {
              throw const FormatException('Invalid assigned market response.');
            }
            return AssignedMarket.fromJson(value);
          })
          .toList(growable: false),
    );
  }
}

class AssignedMarket {
  const AssignedMarket({
    required this.marketId,
    required this.marketName,
    required this.isPrimary,
  });

  final int marketId;
  final String marketName;
  final bool isPrimary;

  factory AssignedMarket.fromJson(Map<String, dynamic> json) => AssignedMarket(
    marketId: _requiredInt(json, 'marketId'),
    marketName: _requiredString(json, 'marketName'),
    isPrimary: json['isPrimary'] == true,
  );
}

class AuthSession {
  const AuthSession({
    required this.accessToken,
    required this.refreshToken,
    required this.user,
  });

  final String accessToken;
  final String refreshToken;
  final AuthUser user;

  factory AuthSession.fromJson(Map<String, dynamic> json) {
    final user = json['user'];
    if (user is! Map<String, dynamic>) {
      throw const FormatException('The sign-in response is missing the user.');
    }
    return AuthSession(
      accessToken: _requiredString(json, 'accessToken'),
      refreshToken: _requiredString(json, 'refreshToken'),
      user: AuthUser.fromJson(user),
    );
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The user response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String && value.isNotEmpty) return value;
  throw FormatException('The user response is missing $key.');
}
