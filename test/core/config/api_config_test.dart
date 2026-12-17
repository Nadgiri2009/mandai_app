import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/core/config/api_config.dart';

void main() {
  test('uses the local API by default in debug mode', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.windows;
    addTearDown(() => debugDefaultTargetPlatformOverride = null);

    const config = ApiConfig();

    expect(config.baseUrl, 'http://localhost:5045');
    expect(config.isConfigured, isTrue);
  });

  test('uses the loopback host for a USB-connected Android debug device', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.android;
    addTearDown(() => debugDefaultTargetPlatformOverride = null);

    expect(const ApiConfig().baseUrl, 'http://127.0.0.1:5045');
    expect(const ApiConfig().isConfigured, isTrue);
  });
}
