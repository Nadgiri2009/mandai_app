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
    final canViewReports = user?.permissions.contains('Report.View') == true;

    return Scaffold(
      appBar: AppBar(title: const Text('More')),
      body: ListView(
        padding: const EdgeInsets.all(12),
        children: [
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
