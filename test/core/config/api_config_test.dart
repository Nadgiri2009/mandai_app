import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/core/config/api_config.dart';

void main() {
  test('uses the local API by default in debug mode', () {
    const config = ApiConfig();

    expect(config.baseUrl, 'http://localhost:5045');
    expect(config.isConfigured, isTrue);
  });
}
