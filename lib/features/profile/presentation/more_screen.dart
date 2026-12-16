import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';

class MoreScreen extends ConsumerWidget {
  const MoreScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final user = ref.watch(authControllerProvider).asData?.value?.user;
    final role = user?.role;
    final canViewAudit = role == 'SuperAdmin' || role == 'Admin';
    final canManageMarkets = role == 'SuperAdmin' || role == 'Admin';
    final canManageEmployees = role == 'SuperAdmin' || role == 'Admin';
    final canManageCustomers = role == 'SuperAdmin' || role == 'Admin';
    final canViewReports = user?.permissions.contains('Report.View') == true;

    return Scaffold(
      appBar: AppBar(title: const Text('More')),
      body: ListView(
        padding: const EdgeInsets.all(12),
        children: [
          _MoreLink(
            icon: Icons.storefront_outlined,
            title: strings.markets,
            subtitle: 'Browse authorized markets',
            onTap: () => context.go('/markets'),
          ),
          if (canManageMarkets)
            _MoreLink(
              icon: Icons.store_mall_directory_outlined,
              title: strings.manageMarkets,
              subtitle: strings.manageMarketsSubtitle,
              onTap: () => context.go('/markets/manage'),
            ),
          if (canManageEmployees)
            _MoreLink(
              icon: Icons.badge_outlined,
              title: strings.manageEmployees,
              subtitle: strings.manageEmployeesSubtitle,
              onTap: () => context.go('/employees/manage'),
            ),
          _MoreLink(
            icon: Icons.people_outline,
            title: strings.customers,
            subtitle: 'Search customers and receipt history',
            onTap: () => context.go('/customers'),
          ),
          if (canManageCustomers)
            _MoreLink(
              icon: Icons.manage_accounts_outlined,
              title: strings.manageCustomers,
              subtitle: strings.manageCustomersSubtitle,
              onTap: () => context.go('/customers/manage'),
            ),
          if (canViewReports)
            _MoreLink(
              icon: Icons.analytics_outlined,
              title: strings.reports,
              subtitle: 'Collection, GST and parvana reports',
              onTap: () => context.go('/reports'),
            ),
          if (canViewAudit)
            _MoreLink(
              icon: Icons.history_outlined,
              title: strings.auditLogs,
              subtitle: 'Review authorized audit history',
              onTap: () => context.go('/audit'),
            ),
          _MoreLink(
            icon: Icons.person_outline,
            title: strings.profile,
            subtitle: 'Employee details, permissions and language',
            onTap: () => context.go('/profile'),
          ),
        ],
      ),
    );
  }
}

class _MoreLink extends StatelessWidget {
  const _MoreLink({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Card(
    child: ListTile(
      leading: Icon(icon),
      title: Text(title),
      subtitle: Text(subtitle),
      trailing: const Icon(Icons.chevron_right),
      onTap: onTap,
    ),
  );
}
