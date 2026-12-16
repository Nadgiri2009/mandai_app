import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../auth/application/auth_controller.dart';
import '../../dashboard/application/dashboard_providers.dart';
import '../data/dashboard_repository.dart';

class DashboardScreen extends ConsumerStatefulWidget {
  const DashboardScreen({super.key});

  @override
  ConsumerState<DashboardScreen> createState() => _DashboardScreenState();
}

class _DashboardScreenState extends ConsumerState<DashboardScreen> {
  late DateTimeRange _range;

  @override
  void initState() {
    super.initState();
    final now = DateTime.now();
    _range = DateTimeRange(
      start: DateTime(now.year, now.month, 1),
      end: DateTime(now.year, now.month, now.day),
    );
  }

  String get _rangeKey => '${_dateOnly(_range.start)}|${_dateOnly(_range.end)}';

  Future<void> _selectDates() async {
    final now = DateTime.now();
    final selected = await showDateRangePicker(
      context: context,
      firstDate: DateTime(2000),
      lastDate: DateTime(now.year + 1),
      initialDateRange: _range,
    );
    if (selected != null && mounted) setState(() => _range = selected);
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final dashboard = ref.watch(dashboardProvider(_rangeKey));
    final user = ref.watch(authControllerProvider).asData?.value?.user;

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.dashboard),
        actions: [
          IconButton(
            tooltip: 'Select date range',
            onPressed: _selectDates,
            icon: const Icon(Icons.date_range_outlined),
          ),
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(dashboardProvider(_rangeKey)),
            icon: const Icon(Icons.refresh),
          ),
          PopupMenuButton<String>(
            tooltip: strings.language,
            onSelected: (value) {
              if (value == 'logout') {
                _signOut();
              } else {
                ref.read(localeProvider.notifier).setLocale(value);
              }
            },
            itemBuilder: (context) => [
              PopupMenuItem(value: 'en', child: Text(strings.english)),
              PopupMenuItem(value: 'mr', child: Text(strings.marathi)),
              const PopupMenuDivider(),
              PopupMenuItem(value: 'logout', child: Text(strings.logout)),
            ],
            onCanceled: () {},
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: dashboard.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stackTrace) => _DashboardError(
          message: _errorMessage(error),
          onRetry: () => ref.invalidate(dashboardProvider(_rangeKey)),
        ),
        data: (summary) => _DashboardContent(
          summary: summary,
          userName: user?.fullName,
          userRole: user?.role,
          onRefresh: () async {
            ref.invalidate(dashboardProvider(_rangeKey));
          },
        ),
      ),
    );
  }

  String _errorMessage(Object error) {
    if (error is ApiException) return error.message;
    if (error is FormatException) return error.message;
    return 'Could not load dashboard. Try again.';
  }

  Future<void> _signOut() async {
    try {
      await ref.read(authControllerProvider.notifier).signOut();
    } on ApiException catch (error) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(error.message)));
      }
    } on Exception {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Signed out from this device.')),
        );
      }
    }
  }
}

class _DashboardContent extends StatelessWidget {
  const _DashboardContent({
    required this.summary,
    required this.userName,
    required this.userRole,
    required this.onRefresh,
  });

  final DashboardSummary summary;
  final String? userName;
  final String? userRole;
  final Future<void> Function() onRefresh;

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final scheme = Theme.of(context).colorScheme;
    final currency = NumberFormat.currency(
      locale: Localizations.localeOf(context).toLanguageTag(),
      symbol: '₹',
      decimalDigits: 2,
    );
    final cardColors = [
      Color.lerp(scheme.surface, scheme.primary, 0.14)!,
      Color.lerp(scheme.surface, scheme.secondary, 0.14)!,
      Color.lerp(scheme.surface, scheme.tertiary, 0.14)!,
      Color.lerp(scheme.surface, scheme.error, 0.12)!,
      Color.lerp(scheme.surface, scheme.primaryContainer, 0.34)!,
      Color.lerp(scheme.surface, scheme.secondaryContainer, 0.34)!,
    ];
    final name = userName?.trim();
    void showMetricReceipts(String metric) =>
        context.go('/receipts?metric=$metric');

    return LayoutBuilder(
      builder: (context, constraints) {
        final columns = constraints.maxWidth >= 1000
            ? 3
            : constraints.maxWidth >= 600
            ? 2
            : 1;
        return RefreshIndicator(
          onRefresh: onRefresh,
          child: ListView(
            padding: const EdgeInsets.all(20),
            children: [
              if (name != null && name.isNotEmpty) ...[
                _DashboardIdentityHeader(
                  fullName: name,
                  role: userRole?.trim() ?? '',
                ),
                const SizedBox(height: 16),
              ],
              LayoutBuilder(
                builder: (context, boxConstraints) {
                  final cardWidth =
                      (boxConstraints.maxWidth - (columns - 1) * 12) / columns;
                  return Wrap(
                    spacing: 12,
                    runSpacing: 12,
                    children: [
                      _MetricCard(
                        width: cardWidth,
                        title: strings.todayCollection,
                        value: currency.format(summary.todayTotal),
                        icon: Icons.today_outlined,
                        color: cardColors[0],
                        onTap: () => showMetricReceipts('today'),
                      ),
                      _MetricCard(
                        width: cardWidth,
                        title: strings.monthCollection,
                        value: currency.format(summary.monthTotal),
                        icon: Icons.calendar_month_outlined,
                        color: cardColors[1],
                        onTap: () => showMetricReceipts('month'),
                      ),
                      _MetricCard(
                        width: cardWidth,
                        title: strings.cashCollection,
                        value: currency.format(summary.cashTotal),
                        icon: Icons.payments_outlined,
                        color: cardColors[2],
                        onTap: () => showMetricReceipts('cash'),
                      ),
                      _MetricCard(
                        width: cardWidth,
                        title: strings.onlineCollection,
                        value: currency.format(summary.onlineTotal),
                        icon: Icons.phone_android_outlined,
                        color: cardColors[3],
                        onTap: () => showMetricReceipts('online'),
                      ),
                      _MetricCard(
                        width: cardWidth,
                        title: strings.totalReceipts,
                        value: summary.paidReceiptCount.toString(),
                        icon: Icons.receipt_long_outlined,
                        color: cardColors[4],
                        onTap: () => showMetricReceipts('paid'),
                      ),
                      _MetricCard(
                        width: cardWidth,
                        title: strings.pendingReceipts,
                        value: summary.pendingReceiptCount.toString(),
                        icon: Icons.pending_actions_outlined,
                        color: cardColors[5],
                        onTap: () => showMetricReceipts('pending'),
                      ),
                    ],
                  );
                },
              ),
              const SizedBox(height: 20),
              _BreakdownCard(
                title: strings.markets,
                rows: summary.markets,
                currency: currency,
              ),
              const SizedBox(height: 12),
              _BreakdownCard(
                title: 'Employee collection',
                rows: summary.employees,
                currency: currency,
              ),
            ],
          ),
        );
      },
    );
  }
}

class _DashboardIdentityHeader extends StatelessWidget {
  const _DashboardIdentityHeader({required this.fullName, required this.role});

  final String fullName;
  final String role;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return Card(
      key: const Key('dashboard-identity-header'),
      margin: EdgeInsets.zero,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
        child: Row(
          children: [
            CircleAvatar(
              backgroundColor: Theme.of(context).colorScheme.primaryContainer,
              child: Icon(
                Icons.person_outline,
                color: Theme.of(context).colorScheme.onPrimaryContainer,
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(
                    fullName,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: textTheme.titleMedium?.copyWith(
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  if (role.isNotEmpty) ...[
                    const SizedBox(height: 2),
                    Text(
                      role,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: textTheme.bodySmall?.copyWith(
                        color: Theme.of(context).colorScheme.onSurfaceVariant,
                      ),
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _MetricCard extends StatelessWidget {
  const _MetricCard({
    required this.width,
    required this.title,
    required this.value,
    required this.icon,
    required this.color,
    required this.onTap,
  });

  final double width;
  final String title;
  final String value;
  final IconData icon;
  final Color color;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: width,
      child: Card(
        color: color,
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.all(18),
            child: Semantics(
              button: true,
              label: '$title: $value. View matching receipts.',
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Icon(icon, color: Theme.of(context).colorScheme.primary),
                      Icon(
                        Icons.chevron_right,
                        color: Theme.of(context).colorScheme.onSurfaceVariant,
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Text(title, style: Theme.of(context).textTheme.bodyMedium),
                  const SizedBox(height: 6),
                  Text(
                    value,
                    style: Theme.of(context).textTheme.titleLarge
                        ?.copyWith(fontWeight: FontWeight.w700),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _BreakdownCard extends StatelessWidget {
  const _BreakdownCard({
    required this.title,
    required this.rows,
    required this.currency,
  });

  final String title;
  final List<CollectionBreakdown> rows;
  final NumberFormat currency;

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            if (rows.isEmpty)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Text(strings.noData),
              )
            else
              for (final row in rows)
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(row.name),
                  subtitle: Text('${row.receiptCount} receipts'),
                  trailing: Text(currency.format(row.amount)),
                ),
          ],
        ),
      ),
    );
  }
}

class _DashboardError extends StatelessWidget {
  const _DashboardError({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.cloud_off_outlined, size: 40),
            const SizedBox(height: 12),
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            OutlinedButton.icon(
              onPressed: onRetry,
              icon: const Icon(Icons.refresh),
              label: Text(strings.retry),
            ),
          ],
        ),
      ),
    );
  }
}

String _dateOnly(DateTime value) =>
    '${value.year.toString().padLeft(4, '0')}-'
    '${value.month.toString().padLeft(2, '0')}-'
    '${value.day.toString().padLeft(2, '0')}';
