import 'package:flutter/foundation.dart';

class ApiConfig {
  const ApiConfig();

  String? get baseUrl {
    final value = const String.fromEnvironment('API_BASE_URL').trim();
    if (value.isNotEmpty) return value;
    if (!kDebugMode) return null;
    return switch (defaultTargetPlatform) {
      TargetPlatform.android => 'http://127.0.0.1:5045',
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
      'For local Android testing, run scripts\\prepare-android-dev.ps1 before '
      'opening the app; it starts the API and forwards port 5045. Android '
      'emulators without forwarding can use API_BASE_URL=http://10.0.2.2:5045. '
      'Installed production apps require the API HTTPS URL at build time.';
}
