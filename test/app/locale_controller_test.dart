import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/app/providers.dart';
import 'package:mandai/core/storage/token_storage.dart';

class _MemoryTokenStorage extends TokenStorage {
  _MemoryTokenStorage() : super(const FlutterSecureStorage());

  final Map<String, String> values = {};

  @override
  Future<String?> readValue(String key) async => values[key];

  @override
  Future<void> writeValue(String key, String value) async {
    values[key] = value;
  }
}

void main() {
  test('uses English when no app language has been selected', () async {
    final storage = _MemoryTokenStorage();
    final container = ProviderContainer(
      overrides: [tokenStorageProvider.overrideWithValue(storage)],
    );
    addTearDown(container.dispose);

    expect(container.read(localeProvider), 'en');
    await Future<void>.delayed(Duration.zero);
    expect(container.read(localeProvider), 'en');
  });

  test('resets the earlier saved language to English once', () async {
    final storage = _MemoryTokenStorage()..values['mandai.locale'] = 'mr';
    final container = ProviderContainer(
      overrides: [tokenStorageProvider.overrideWithValue(storage)],
    );
    addTearDown(container.dispose);

    expect(container.read(localeProvider), 'en');
    await Future<void>.delayed(Duration.zero);

    expect(container.read(localeProvider), 'en');
    expect(storage.values['mandai.locale'], 'en');
  });

  test('keeps Marathi selectable and persists an explicit choice', () async {
    final storage = _MemoryTokenStorage();
    final container = ProviderContainer(
      overrides: [tokenStorageProvider.overrideWithValue(storage)],
    );
    addTearDown(container.dispose);

    await container.read(localeProvider.notifier).setLocale('mr');

    expect(container.read(localeProvider), 'mr');
    expect(storage.values['mandai.locale'], 'mr');
    expect(storage.values['mandai.locale.version'], '1');
  });

  test(
    'restores a language explicitly selected after the default reset',
    () async {
      final storage = _MemoryTokenStorage()
        ..values['mandai.locale'] = 'mr'
        ..values['mandai.locale.version'] = '1';
      final container = ProviderContainer(
        overrides: [tokenStorageProvider.overrideWithValue(storage)],
      );
      addTearDown(container.dispose);

      expect(container.read(localeProvider), 'en');
      await Future<void>.delayed(Duration.zero);

      expect(container.read(localeProvider), 'mr');
    },
  );
}
