import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mandai/app/providers.dart';
import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/customers/data/customer_repository.dart';
import 'package:mandai/features/customers/presentation/customer_management_screen.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';
import 'package:mandai/shared/models/paged_result.dart';

void main() {
  testWidgets('empty search loads all customers and can be repeated', (
    tester,
  ) async {
    final repository = _FakeCustomerRepository();
    final user = AuthUser(
      userId: 7,
      employeeSerialNo: 7,
      fullName: 'Test Administrator',
      mobileNumber: '9876543210',
      role: 'Admin',
      permissions: const {},
      assignedMarkets: const [],
    );

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            () => _TestAuthController(
              AuthSession(
                accessToken: 'access',
                refreshToken: 'refresh',
                user: user,
              ),
            ),
          ),
          customerRepositoryProvider.overrideWithValue(repository),
        ],
        child: const MaterialApp(
          home: CustomerManagementScreen(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(repository.queries, ['']);
    expect(find.text('Sample Customer'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Search'));
    await tester.pumpAndSettle();

    expect(repository.queries, ['', '']);
    expect(find.text('Sample Customer'), findsOneWidget);
  });
}

class _FakeCustomerRepository implements CustomerRepository {
  final List<String> queries = [];

  @override
  Future<List<CustomerLookup>> lookupByPtn(
    String ptnNumber, {
    int? marketId,
  }) async => const [];

  @override
  Future<PropertyDetailsLookup> propertyDetails({
    int? propertyId,
    int? marketId,
    String? sourceNumber,
  }) async => throw UnimplementedError();

  @override
  Future<PagedResult<Customer>> searchForManagement(
    String query, {
    int page = 1,
    int pageSize = 50,
  }) async {
    queries.add(query);
    return PagedResult(
      items: const [
        Customer(
          customerId: 12,
          fullName: 'Sample Customer',
          mobileNumber: '9876543210',
          email: null,
        ),
      ],
      totalCount: 1,
      page: page,
      pageSize: pageSize,
    );
  }

  @override
  Future<PagedResult<Customer>> search(
    String query, {
    int page = 1,
    int pageSize = 20,
  }) async => PagedResult(
    items: const [],
    totalCount: 0,
    page: page,
    pageSize: pageSize,
  );

  @override
  Future<CustomerDetails> details(int customerId) async =>
      throw UnimplementedError();

  @override
  Future<void> create(Map<String, dynamic> values) async {}

  @override
  Future<void> update(int customerId, Map<String, dynamic> values) async {}

  @override
  Future<void> delete(int customerId) async {}
}

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession session;

  @override
  Future<AuthSession?> build() async => session;
}
