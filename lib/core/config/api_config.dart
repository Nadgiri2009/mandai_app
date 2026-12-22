import 'package:flutter/foundation.dart';

class ApiConfig {
  const ApiConfig();

  String? get baseUrl {
    final value = const String.fromEnvironment('API_BASE_URL').trim();
    if (value.isNotEmpty) return value;
    if (!kDebugMode) return null;
    return switch (defaultTargetPlatform) {
      TargetPlatform.android => 'http://10.0.2.2:5045',
      _ => 'http://localhost:5045',
    };
  }

  bool get isConfigured {
    final value = baseUrl;
    if (value == null) return false;
    final uri = Uri.tryParse(value);
    if (uri == null || !uri.hasScheme || !uri.hasAuthority) return false;
    return uri.scheme == 'https' || (kDebugMode && uri.scheme == 'http');
  }

  String get configurationHint =>
      'For a USB-connected Android device run adb reverse tcp:5045 tcp:5045. '
      'Then launch with API_BASE_URL=http://127.0.0.1:5045. '
      'Android emulators use API_BASE_URL=http://10.0.2.2:5045; deployed APIs must use HTTPS.';
}
