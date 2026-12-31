import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import '../core/config/api_config.dart';
import '../core/network/api_client.dart';
import '../core/storage/token_storage.dart';
import '../features/auth/data/auth_repository.dart';
import '../features/customers/data/customer_repository.dart';
import '../features/dashboard/data/dashboard_repository.dart';
import '../features/employees/data/employee_repository.dart';
import '../features/markets/data/market_repository.dart';
import '../features/payments/data/payment_repository.dart';
import '../features/receipts/data/receipt_repository.dart';
import '../features/receipts/data/receipt_master_repository.dart';
import '../features/receipts/data/receipt_field_configuration_repository.dart';
import '../features/receipts/data/receipt_type_repository.dart';

final apiConfigProvider = Provider<ApiConfig>((ref) => const ApiConfig());

final tokenStorageProvider = Provider<TokenStorage>(
  (ref) => TokenStorage(const FlutterSecureStorage()),
);

final apiClientProvider = Provider<ApiClient>((ref) {
  final client = ApiClient(
    config: ref.watch(apiConfigProvider),
    tokenStorage: ref.watch(tokenStorageProvider),
    onSessionExpired: () =>
        ref.read(sessionExpiryProvider.notifier).notifyExpired(),
  );
  ref.onDispose(client.close);
  return client;
});

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => AuthRepository(
    apiClient: ref.watch(apiClientProvider),
    tokenStorage: ref.watch(tokenStorageProvider),
  ),
);

final dashboardRepositoryProvider = Provider<DashboardRepository>(
  (ref) => DashboardRepository(ref.watch(apiClientProvider)),
);

final marketRepositoryProvider = Provider<MarketRepository>(
  (ref) => MarketRepository(ref.watch(apiClientProvider)),
);

final employeeRepositoryProvider = Provider<EmployeeRepository>(
  (ref) => EmployeeRepository(ref.watch(apiClientProvider)),
);

final customerRepositoryProvider = Provider<CustomerRepository>(
  (ref) => CustomerRepository(ref.watch(apiClientProvider)),
);

final receiptRepositoryProvider = Provider<ReceiptRepository>(
  (ref) => ReceiptRepository(ref.watch(apiClientProvider)),
);

final receiptTypeRepositoryProvider = Provider<ReceiptTypeRepository>(
  (ref) => ReceiptTypeRepository(ref.watch(apiClientProvider)),
);

final receiptMasterRepositoryProvider = Provider<ReceiptMasterRepository>(
  (ref) => ReceiptMasterRepository(ref.watch(apiClientProvider)),
);

final receiptFieldConfigurationRepositoryProvider =
    Provider<ReceiptFieldConfigurationRepository>(
      (ref) =>
          ReceiptFieldConfigurationRepository(ref.watch(apiClientProvider)),
    );

final paymentRepositoryProvider = Provider<PaymentRepository>(
  (ref) => PaymentRepository(ref.watch(apiClientProvider)),
);

final sessionExpiryProvider = NotifierProvider<SessionExpiryController, int>(
  SessionExpiryController.new,
);

class SessionExpiryController extends Notifier<int> {
  @override
  int build() => 0;

  void notifyExpired() => state++;
}

final localeProvider = NotifierProvider<LocaleController, String>(
  LocaleController.new,
);

class LocaleController extends Notifier<String> {
  static const _localeKey = 'mandai.locale';
  static const _localeVersionKey = 'mandai.locale.version';
  static const _localeVersion = '1';
  bool _localeChangedDuringRestore = false;

  @override
  String build() {
    _restore();
    return 'en';
  }

  Future<void> _restore() async {
    final storage = ref.read(tokenStorageProvider);
    final version = await storage.readValue(_localeVersionKey);
    if (_localeChangedDuringRestore) return;
    if (version != _localeVersion) {
      await storage.writeValue(_localeKey, 'en');
      if (_localeChangedDuringRestore) {
        await storage.writeValue(_localeKey, state);
        return;
      }
      await storage.writeValue(_localeVersionKey, _localeVersion);
      if (_localeChangedDuringRestore) {
        await storage.writeValue(_localeKey, state);
        return;
      }
      state = 'en';
      return;
    }

    final locale = await storage.readValue(_localeKey);
    if (_localeChangedDuringRestore) return;
    if (locale != null && (locale == 'en' || locale == 'mr')) {
      state = locale;
    }
  }

  Future<void> setLocale(String locale) async {
    if (locale != 'en' && locale != 'mr') {
      throw ArgumentError.value(locale, 'locale', 'Expected en or mr.');
    }
    _localeChangedDuringRestore = true;
    await ref.read(tokenStorageProvider).writeValue(_localeKey, locale);
    await ref
        .read(tokenStorageProvider)
        .writeValue(_localeVersionKey, _localeVersion);
    state = locale;
  }
}
