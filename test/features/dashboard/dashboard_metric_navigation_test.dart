import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/dashboard/application/dashboard_providers.dart';
import 'package:mandai/features/dashboard/data/dashboard_repository.dart';
import 'package:mandai/features/dashboard/presentation/dashboard_screen.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';

void main() {
  testWidgets('dashboard metric cards open matching receipt data', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(320, 800);
    addTearDown(tester.view.resetDevicePixelRatio);
    addTearDown(tester.view.resetPhysicalSize);

    final router = GoRouter(
      initialLocation: '/dashboard',
      routes: [
        GoRoute(
          path: '/dashboard',
          builder: (context, state) => const DashboardScreen(),
        ),
        GoRoute(
          path: '/receipts',
          builder: (context, state) =>
              Text('Metric detail: ${state.uri.queryParameters['metric']}'),
        ),
      ],
    );
    addTearDown(router.dispose);

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(_DashboardAuthController.new),
          dashboardProvider.overrideWith(
            (ref, dateRange) async => const DashboardSummary(
              todayTotal: 125,
              monthTotal: 500,
              cashTotal: 300,
              onlineTotal: 200,
              paidReceiptCount: 4,
              pendingReceiptCount: 2,
              markets: [],
              employees: [],
            ),
          ),
        ],
        child: MaterialApp.router(
          routerConfig: router,
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
    expect(
      find.text('Senior Market Officer with a Long Display Name'),
      findsOneWidget,
    );
    expect(find.text('Market Officer'), findsOneWidget);
    expect(
      tester.getTopLeft(find.byKey(const Key('dashboard-identity-header'))).dx,
      20,
    );

    final todayCard = find.ancestor(
      of: find.byIcon(Icons.today_outlined),
      matching: find.byType(InkWell),
    );
    await tester.tap(todayCard.first);
    await tester.pumpAndSettle();

    expect(find.text('Metric detail: today'), findsOneWidget);
  });
}

class _DashboardAuthController extends AuthController {
  @override
  Future<AuthSession?> build() async => AuthSession(
    accessToken: 'access',
    refreshToken: 'refresh',
    user: const AuthUser(
      userId: 7,
      employeeSerialNo: 7,
      fullName: 'Senior Market Officer with a Long Display Name',
      mobileNumber: '9000000000',
      role: 'Market Officer',
      permissions: {},
      assignedMarkets: [],
    ),
  );
}
