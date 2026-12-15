import 'package:dio/dio.dart';

import '../../../core/network/api_client.dart';
import '../../../core/storage/token_storage.dart';
import 'auth_models.dart';

class AuthRepository {
  const AuthRepository({required this._apiClient, required this._tokenStorage});

  final ApiClient _apiClient;
  final TokenStorage _tokenStorage;

  Future<String> requestOtp(String mobileNumber) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/auth/request-otp',
      data: {'mobileNumber': mobileNumber},
      options: _noAuth(),
    );
    final message = response.data?['message'];
    if (message is! String || message.isEmpty) {
      throw const FormatException('The OTP response is missing its message.');
    }
    final developmentOtp = response.data?['developmentOtp'];
    if (developmentOtp != null) {
      if (developmentOtp is! String ||
          !RegExp(r'^\d{6}$').hasMatch(developmentOtp)) {
        throw const FormatException('The development OTP response is invalid.');
      }
      return '$message Development OTP: $developmentOtp';
    }
    return message;
  }

  Future<AuthSession> verifyOtp(String mobileNumber, String otp) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/auth/verify-otp',
      data: {'mobileNumber': mobileNumber, 'otp': otp},
      options: _noAuth(),
    );
    final body = response.data;
    if (body == null) {
      throw const FormatException('The sign-in response was empty.');
    }
    final session = AuthSession.fromJson(body);
    await _tokenStorage.save(
      StoredTokens(
        accessToken: session.accessToken,
        refreshToken: session.refreshToken,
      ),
    );
    return session;
  }

  Future<AuthUser> currentUser() async {
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/users/me',
    );
    final body = response.data;
    if (body == null) {
      throw const FormatException('The profile response was empty.');
    }
    return AuthUser.fromJson(body);
  }

  Future<void> signOut() async {
    try {
      await _apiClient.post<void>('/api/v1/auth/logout');
    } finally {
      await _tokenStorage.clear();
    }
  }

  Options _noAuth() =>
      Options(extra: const {'skipAuth': true, 'skipAuthRefresh': true});
}
