import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/markets/data/market_repository.dart';
import 'package:mandai/features/markets/presentation/market_management_screen.dart';
import 'package:mandai/app/providers.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';

void main() {
  testWidgets('markets are shown as list rows with market actions', (
    tester,
  ) async {
    final repository = _FakeMarketRepository()
      ..markets = const [
        Market(
          marketId: 3,
          marketCode: 'MKT-03',
          marketName: 'Central Market',
          marketNameMr: null,
          address: 'Main Road',
          ward: 'Ward 4',
          isActive: true,
        ),
      ];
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
          marketRepositoryProvider.overrideWithValue(repository),
        ],
        child: const MaterialApp(
          home: MarketManagementScreen(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(MarketManagementScreen)),
    )!;
    expect(find.text('Central Market'), findsOneWidget);
    expect(find.text('MKT-03 · Ward 4'), findsOneWidget);
    expect(find.byType(Card), findsNothing);
    expect(find.byTooltip(strings.editMarket), findsOneWidget);
    expect(find.byTooltip(strings.deactivate), findsOneWidget);
  });

  testWidgets('market creation validates required fields and submits values', (
    tester,
  ) async {
    final repository = _FakeMarketRepository();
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
          marketRepositoryProvider.overrideWithValue(repository),
        ],
        child: const MaterialApp(
          home: MarketManagementScreen(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(MarketManagementScreen)),
    )!;
    await tester.tap(find.byType(FloatingActionButton));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, strings.save));
    await tester.pumpAndSettle();
    expect(find.text(strings.marketCodeRequired), findsOneWidget);
    expect(find.text(strings.marketNameRequired), findsOneWidget);
    expect(repository.createdValues, isNull);

    await tester.enterText(find.byType(TextFormField).at(0), 'tmp-01');
    await tester.enterText(find.byType(TextFormField).at(1), 'Test Market');
    await tester.tap(find.widgetWithText(FilledButton, strings.save));
    await tester.pumpAndSettle();

    expect(repository.createdValues, {
      'marketCode': 'TMP-01',
      'marketName': 'Test Market',
      'marketNameMr': '',
      'address': '',
      'ward': '',
    });
  });
}

class _FakeMarketRepository implements MarketRepository {
  Map<String, dynamic>? createdValues;
  List<Market> markets = const [];

  @override
  Future<void> create(Map<String, dynamic> values) async {
    createdValues = values;
  }

  @override
  Future<void> deactivate(int marketId) async {}

  @override
  Future<List<Market>> list() async => const [];

  @override
  Future<List<Market>> listForManagement() async => markets;

  @override
  Future<void> update(int marketId, Map<String, dynamic> values) async {}
}

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession session;

  @override
  Future<AuthSession?> build() async => session;
}
