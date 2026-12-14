import 'package:flutter/foundation.dart';

class ApiConfig {
  const ApiConfig();

  String? get baseUrl {
    final value = const String.fromEnvironment('API_BASE_URL').trim();
    if (value.isNotEmpty) return value;
    return kDebugMode ? 'http://localhost:5045' : null;
  }

  bool get isConfigured {
    final value = baseUrl;
    if (value == null) return false;
    final uri = Uri.tryParse(value);
    if (uri == null || !uri.hasScheme || !uri.hasAuthority) return false;
    return uri.scheme == 'https' ||
        (kDebugMode &&
            uri.scheme == 'http' &&
            (uri.host == 'localhost' || uri.host == '127.0.0.1'));
  }

  String get configurationHint =>
      'For local development set API_BASE_URL=http://localhost:5045; deployed APIs must use HTTPS.';
}
