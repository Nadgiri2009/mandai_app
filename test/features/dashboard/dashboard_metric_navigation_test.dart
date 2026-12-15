import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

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

    final todayCard = find.ancestor(
      of: find.byIcon(Icons.today_outlined),
      matching: find.byType(InkWell),
    );
    await tester.tap(todayCard.first);
    await tester.pumpAndSettle();

    expect(find.text('Metric detail: today'), findsOneWidget);
  });
}
