import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'package:mandai/app/providers.dart';
import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/employees/data/employee_repository.dart';
import 'package:mandai/features/employees/presentation/employee_management_screen.dart';
import 'package:mandai/features/markets/application/market_providers.dart';
import 'package:mandai/features/markets/data/market_repository.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';
import 'package:mandai/shared/models/paged_result.dart';

void main() {
  testWidgets('empty search loads all employees and can be run again', (
    tester,
  ) async {
    final repository = _FakeEmployeeRepository();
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
          employeeRepositoryProvider.overrideWithValue(repository),
        ],
        child: const MaterialApp(
          home: EmployeeManagementScreen(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(repository.queries, ['']);
    expect(find.text('Sample Employee'), findsOneWidget);

    final strings = AppLocalizations.of(
      tester.element(find.byType(EmployeeManagementScreen)),
    )!;
    await tester.tap(
      find.widgetWithText(FilledButton, strings.searchEmployees),
    );
    await tester.pumpAndSettle();

    expect(repository.queries, ['', '']);
    expect(find.text('Sample Employee'), findsOneWidget);
  });

  testWidgets('admin can assign an active market as primary', (tester) async {
    final repository = _FakeEmployeeRepository();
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
          employeeRepositoryProvider.overrideWithValue(repository),
          marketManagementListProvider.overrideWith(
            (ref) async => const [
              Market(
                marketId: 4,
                marketCode: 'MKT4',
                marketName: 'Central Market',
                marketNameMr: null,
                address: null,
                ward: null,
                isActive: true,
              ),
            ],
          ),
        ],
        child: const MaterialApp(
          home: EmployeeManagementScreen(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();
    await tester.tap(find.byType(PopupMenuButton<String>));
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(EmployeeManagementScreen)),
    )!;
    await tester.tap(find.text(strings.manageEmployeeMarkets));
    await tester.pumpAndSettle();
    await tester.tap(find.byType(Checkbox));
    await tester.tap(find.widgetWithText(FilledButton, strings.save));
    await tester.pumpAndSettle();

    expect(repository.updatedAssignments, hasLength(1));
    expect(repository.updatedAssignments!.single.marketId, 4);
    expect(repository.updatedAssignments!.single.isPrimary, isTrue);
  });
}

class _FakeEmployeeRepository implements EmployeeRepository {
  final List<String> queries = [];
  List<EmployeeMarketAssignmentInput>? updatedAssignments;

  @override
  Future<PagedResult<Employee>> search(
    String query, {
    int page = 1,
    int pageSize = 50,
  }) async {
    queries.add(query);
    return PagedResult(
      items: const [
        Employee(
          userId: 12,
          employeeSerialNo: 31,
          fullName: 'Sample Employee',
          mobileNumber: '9876543210',
          email: null,
          roleId: 2,
          roleName: 'Employee',
          isActive: true,
        ),
      ],
      totalCount: 1,
      page: page,
      pageSize: pageSize,
    );
  }

  @override
  Future<List<EmployeeRole>> roles() async => const [];

  @override
  Future<void> create(Map<String, dynamic> values) async {}

  @override
  Future<void> update(int userId, Map<String, dynamic> values) async {}

  @override
  Future<void> setActive(int userId, bool isActive) async {}

  @override
  Future<List<EmployeeMarketAssignment>> marketAssignments(int userId) async =>
      const [];

  @override
  Future<void> updateMarketAssignments(
    int userId,
    List<EmployeeMarketAssignmentInput> assignments,
  ) async {
    updatedAssignments = assignments;
  }
}

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession session;

  @override
  Future<AuthSession?> build() async => session;
}
