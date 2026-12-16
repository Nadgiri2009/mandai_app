import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/profile/presentation/more_screen.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';

void main() {
  testWidgets('More exposes the existing Markets and Customers routes', (
    tester,
  ) async {
    final user = AuthUser(
      userId: 7,
      employeeSerialNo: 7,
      fullName: 'Test Employee',
      mobileNumber: '9876543210',
      role: 'Employee',
      permissions: const {},
      assignedMarkets: const [],
    );
    final router = GoRouter(
      initialLocation: '/more',
      routes: [
        GoRoute(path: '/more', builder: (context, state) => const MoreScreen()),
        GoRoute(
          path: '/markets',
          builder: (context, state) => const Text('Markets route'),
        ),
        GoRoute(
          path: '/customers',
          builder: (context, state) => const Text('Customers route'),
        ),
        GoRoute(
          path: '/employees/manage',
          builder: (context, state) => const Text('Employee management route'),
        ),
      ],
    );
    addTearDown(router.dispose);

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
        ],
        child: MaterialApp.router(
          routerConfig: router,
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(MoreScreen)),
    )!;
    expect(find.text(strings.markets), findsOneWidget);
    expect(find.text(strings.customers), findsOneWidget);
    expect(find.text(strings.manageMarkets), findsNothing);
    expect(find.text(strings.manageEmployees), findsNothing);
    await tester.tap(find.widgetWithText(ListTile, strings.markets));
    await tester.pumpAndSettle();
    expect(find.text('Markets route'), findsOneWidget);
  });

  testWidgets('More exposes market management to administrators', (
    tester,
  ) async {
    final user = AuthUser(
      userId: 7,
      employeeSerialNo: 7,
      fullName: 'Test Administrator',
      mobileNumber: '9876543210',
      role: 'Admin',
      permissions: const {},
      assignedMarkets: const [],
    );
    final router = GoRouter(
      initialLocation: '/more',
      routes: [
        GoRoute(path: '/more', builder: (context, state) => const MoreScreen()),
        GoRoute(
          path: '/markets/manage',
          builder: (context, state) => const Text('Market management route'),
        ),
        GoRoute(
          path: '/employees/manage',
          builder: (context, state) => const Text('Employee management route'),
        ),
      ],
    );
    addTearDown(router.dispose);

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
        ],
        child: MaterialApp.router(
          routerConfig: router,
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
        ),
      ),
    );
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(MoreScreen)),
    )!;
    await tester.tap(find.widgetWithText(ListTile, strings.manageEmployees));
    await tester.pumpAndSettle();
    expect(find.text('Employee management route'), findsOneWidget);
    router.go('/more');
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(ListTile, strings.manageMarkets));
    await tester.pumpAndSettle();
    expect(find.text('Market management route'), findsOneWidget);
  });
}

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession session;

  @override
  Future<AuthSession?> build() async => session;
}
