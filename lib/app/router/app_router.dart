import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../features/auth/application/auth_controller.dart';
import '../../features/auth/data/auth_models.dart';
import '../../features/audit_logs/presentation/audit_logs_screen.dart';
import '../../features/auth/presentation/login_screen.dart';
import '../../features/customers/presentation/customer_search_screen.dart';
import '../../features/customers/presentation/customer_details_screen.dart';
import '../../features/customers/presentation/customer_management_screen.dart';
import '../../features/dashboard/presentation/dashboard_screen.dart';
import '../../features/employees/presentation/employee_management_screen.dart';
import '../../features/markets/presentation/market_list_screen.dart';
import '../../features/markets/presentation/market_management_screen.dart';
import '../../features/profile/presentation/more_screen.dart';
import '../../features/profile/presentation/profile_screen.dart';
import '../../features/reports/presentation/reports_screen.dart';
import '../../features/receipts/presentation/receipt_create_screen.dart';
import '../../features/receipts/presentation/receipt_details_screen.dart';
import '../../features/receipts/presentation/receipt_list_screen.dart';
import '../../features/splash/presentation/splash_screen.dart';
import 'app_shell.dart';
import '../providers.dart';

final appRouterProvider = Provider<GoRouter>((ref) {
  final refresh = _RouterRefresh();
  ref.listen(authControllerProvider, (_, _) => refresh.refresh());
  ref.listen(sessionExpiryProvider, (_, _) {
    ref.invalidate(authControllerProvider);
    refresh.refresh();
  });

  final router = GoRouter(
    initialLocation: '/splash',
    refreshListenable: refresh,
    redirect: (context, state) {
      final auth = ref.read(authControllerProvider);
      final location = state.matchedLocation;
      final onSplash = location == '/splash';
      final onLogin = location == '/login';
      if (auth.isLoading) return onSplash ? null : '/splash';

      final signedIn = auth is AsyncData<AuthSession?> && auth.value != null;
      if (onSplash) return signedIn ? '/dashboard' : '/login';
      if (!signedIn && !onLogin) return '/login';
      if (signedIn && onLogin) return '/dashboard';
      return null;
    },
    routes: [
      GoRoute(
        path: '/splash',
        builder: (context, state) => const SplashScreen(),
      ),
      GoRoute(path: '/login', builder: (context, state) => const LoginScreen()),
      ShellRoute(
        builder: (context, state, child) =>
            AppShell(location: state.uri.toString(), child: child),
        routes: [
          GoRoute(
            path: '/dashboard',
            builder: (context, state) => const DashboardScreen(),
          ),
          GoRoute(
            path: '/receipts',
            builder: (context, state) => ReceiptListScreen(
              initialDashboardMetric: state.uri.queryParameters['metric'],
            ),
          ),
          GoRoute(
            path: '/receipts/new',
            builder: (context, state) => const ReceiptCreateScreen(),
          ),
          GoRoute(
            path: '/receipts/:receiptId',
            builder: (context, state) {
              final receiptId = int.tryParse(
                state.pathParameters['receiptId'] ?? '',
              );
              return receiptId == null
                  ? const _InvalidRouteScreen()
                  : ReceiptDetailsScreen(receiptId: receiptId);
            },
          ),
          GoRoute(
            path: '/markets',
            builder: (context, state) => const MarketListScreen(),
          ),
          GoRoute(
            path: '/markets/manage',
            builder: (context, state) => const MarketManagementScreen(),
          ),
          GoRoute(
            path: '/employees/manage',
            builder: (context, state) => const EmployeeManagementScreen(),
          ),
          GoRoute(
            path: '/customers',
            builder: (context, state) => const CustomerSearchScreen(),
          ),
          GoRoute(
            path: '/customers/manage',
            builder: (context, state) => const CustomerManagementScreen(),
          ),
          GoRoute(
            path: '/customers/:customerId',
            builder: (context, state) {
              final customerId = int.tryParse(
                state.pathParameters['customerId'] ?? '',
              );
              return customerId == null
                  ? const _InvalidRouteScreen()
                  : CustomerDetailsScreen(customerId: customerId);
            },
          ),
          GoRoute(
            path: '/more',
            builder: (context, state) => const MoreScreen(),
          ),
          GoRoute(
            path: '/profile',
            builder: (context, state) => const ProfileScreen(),
          ),
          GoRoute(
            path: '/reports',
            builder: (context, state) => const ReportsScreen(),
          ),
          GoRoute(
            path: '/audit',
            builder: (context, state) => const AuditLogsScreen(),
          ),
        ],
      ),
    ],
  );
  ref.onDispose(() {
    router.dispose();
    refresh.dispose();
  });
  return router;
});

class _RouterRefresh extends ChangeNotifier {
  void refresh() => notifyListeners();
}

class _InvalidRouteScreen extends StatelessWidget {
  const _InvalidRouteScreen();

  @override
  Widget build(BuildContext context) =>
      const Scaffold(body: Center(child: Text('Invalid route.')));
}
