import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../markets/application/market_providers.dart';
import '../../markets/data/market_repository.dart';
import '../../employees/application/employee_providers.dart';
import '../application/report_providers.dart';
import '../data/report_repository.dart';

class ReportsScreen extends ConsumerStatefulWidget {
  const ReportsScreen({super.key});

  @override
  ConsumerState<ReportsScreen> createState() => _ReportsScreenState();
}

class _ReportsScreenState extends ConsumerState<ReportsScreen> {
  late ReportQuery _query;

  @override
  void initState() {
    super.initState();
    final now = DateTime.now();
    _query = ReportQuery(
      type: MandaiReportType.collection,
      groupBy: MandaiReportGroup.date,
      fromDate: DateTime(now.year, now.month, 1),
      toDate: DateTime(now.year, now.month, now.day),
    );
  }

  void _update({
    MandaiReportType? type,
    MandaiReportGroup? groupBy,
    DateTime? fromDate,
    DateTime? toDate,
    int? marketId,
    String? roleName,
    bool clearRole = false,
    bool clearMarket = false,
    int? page,
  }) {
    setState(
      () => _query = ReportQuery(
        type: type ?? _query.type,
        groupBy: groupBy ?? _query.groupBy,
        fromDate: fromDate ?? _query.fromDate,
        toDate: toDate ?? _query.toDate,
        marketId: clearMarket ? null : marketId ?? _query.marketId,
        roleName: clearRole ? null : roleName ?? _query.roleName,
        page: page ?? 1,
        pageSize: _query.pageSize,
      ),
    );
  }

  Future<void> _selectDateRange() async {
    final now = DateTime.now();
    final selected = await showDateRangePicker(
      context: context,
      firstDate: DateTime(now.year - 10),
      lastDate: DateTime(now.year + 1),
      initialDateRange: DateTimeRange(
        start: _query.fromDate,
        end: _query.toDate,
      ),
    );
    if (selected != null) {
      _update(fromDate: selected.start, toDate: selected.end);
    }
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final report = ref.watch(reportProvider(_query));
    final markets = ref.watch(marketListProvider);
    final roles = ref.watch(employeeRolesProvider);
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.reports),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(reportProvider(_query)),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(16),
            child: LayoutBuilder(
              builder: (context, constraints) {
                final filters = Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    SizedBox(
                      width: 220,
                      child: DropdownButtonFormField<MandaiReportType>(
                        initialValue: _query.type,
                        isExpanded: true,
                        decoration: const InputDecoration(labelText: 'Report'),
                        items: MandaiReportType.values
                            .map(
                              (type) => DropdownMenuItem(
                                value: type,
                                child: Text(
                                  type.label,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            )
                            .toList(),
                        onChanged: (value) {
                          if (value != null) _update(type: value);
                        },
                      ),
                    ),
                    SizedBox(
                      width: 190,
                      child: DropdownButtonFormField<MandaiReportGroup>(
                        initialValue: _query.groupBy,
                        isExpanded: true,
                        decoration: const InputDecoration(
                          labelText: 'Group by',
                        ),
                        items: MandaiReportGroup.values
                            .map(
                              (group) => DropdownMenuItem(
                                value: group,
                                child: Text(
                                  group.label,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            )
                            .toList(),
                        onChanged: (value) {
                          if (value != null) _update(groupBy: value);
                        },
                      ),
                    ),
                    markets.when(
                      loading: () => const SizedBox(
                        width: 28,
                        height: 28,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      ),
                      error: (error, stackTrace) => const SizedBox.shrink(),
                      data: (items) => SizedBox(
                        width: 190,
                        child: DropdownButtonFormField<int?>(
                          initialValue: _query.marketId,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Market',
                          ),
                          items: [
                            const DropdownMenuItem<int?>(
                              value: null,
                              child: Text('All Market Names'),
                            ),
                            for (final Market market in items)
                              DropdownMenuItem<int?>(
                                value: market.marketId,
                                child: Text(
                                  market.marketName,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                          ],
                          onChanged: (value) => _update(
                            marketId: value,
                            clearMarket: value == null,
                          ),
                        ),
                      ),
                    ),
                    roles.when(
                      loading: () => const SizedBox(
                        width: 28,
                        height: 28,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      ),
                      error: (error, stackTrace) => const SizedBox.shrink(),
                      data: (items) => SizedBox(
                        width: 190,
                        child: DropdownButtonFormField<String?>(
                          initialValue: _query.roleName,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Employee role',
                          ),
                          items: [
                            const DropdownMenuItem<String?>(
                              value: null,
                              child: Text('All employee roles'),
                            ),
                            for (final role in items.where(
                              (item) => item.isActive,
                            ))
                              DropdownMenuItem<String?>(
                                value: role.roleName,
                                child: Text(
                                  role.roleName,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                          ],
                          onChanged: (value) => _update(
                            roleName: value,
                            clearRole: value == null,
                          ),
                        ),
                      ),
                    ),
                    OutlinedButton.icon(
                      onPressed: _selectDateRange,
                      icon: const Icon(Icons.date_range),
                      label: Text(
                        '${DateFormat.yMd().format(_query.fromDate)} - '
                        '${DateFormat.yMd().format(_query.toDate)}',
                      ),
                    ),
                  ],
                );
                return constraints.maxWidth >= 900
                    ? Align(alignment: Alignment.centerLeft, child: filters)
                    : filters;
              },
            ),
          ),
          Expanded(
            child: report.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (error, stackTrace) => _ReportError(
                message: error is ApiException
                    ? error.message
                    : 'Could not load this report.',
                onRetry: () => ref.invalidate(reportProvider(_query)),
              ),
              data: (result) {
                final currency = NumberFormat.currency(
                  locale: Localizations.localeOf(context).toLanguageTag(),
                  symbol: '₹',
                );
                if (result.records.isEmpty) {
                  return Center(child: Text(strings.noData));
                }
                return Column(
                  children: [
                    Card(
                      margin: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                      child: ListTile(
                        title: Text(
                          '${_query.type.label} · ${_query.groupBy.label}',
                        ),
                        subtitle: Text(
                          '${result.totalCount} groups · ${result.receiptCount} receipts\n'
                          'Base ${currency.format(result.baseAmount)} · '
                          'CGST ${currency.format(result.cgstAmount)} · '
                          'SGST ${currency.format(result.sgstAmount)} · '
                          'Parvana ${currency.format(result.parvanaFeeAmount)}',
                        ),
                        trailing: Text(
                          currency.format(result.totalAmount),
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                      ),
                    ),
                    Expanded(
                      child: LayoutBuilder(
                        builder: (context, constraints) {
                          if (constraints.maxWidth >= 800) {
                            return SingleChildScrollView(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 16,
                              ),
                              scrollDirection: Axis.horizontal,
                              child: DataTable(
                                columns: const [
                                  DataColumn(label: Text('Record')),
                                  DataColumn(label: Text('Market')),
                                  DataColumn(label: Text('Employee')),
                                  DataColumn(label: Text('Payment')),
                                  DataColumn(label: Text('Status')),
                                  DataColumn(label: Text('Receipts')),
                                  DataColumn(label: Text('Base')),
                                  DataColumn(label: Text('Total')),
                                  DataColumn(label: Text('CGST')),
                                  DataColumn(label: Text('SGST')),
                                  DataColumn(label: Text('Parvana')),
                                ],
                                rows: [
                                  for (final record in result.records)
                                    DataRow(
                                      cells: [
                                        DataCell(
                                          SizedBox(
                                            width: 170,
                                            child: Text(
                                              record.label,
                                              overflow: TextOverflow.ellipsis,
                                            ),
                                          ),
                                        ),
                                        DataCell(
                                          Text(record.marketName ?? '—'),
                                        ),
                                        DataCell(
                                          Text(record.employeeName ?? '—'),
                                        ),
                                        DataCell(
                                          Text(record.paymentMode ?? '—'),
                                        ),
                                        DataCell(Text(record.status ?? '—')),
                                        DataCell(
                                          Text(
                                            record.receiptCount?.toString() ??
                                                '—',
                                          ),
                                        ),
                                        DataCell(
                                          Text(
                                            record.baseAmount == null
                                                ? '—'
                                                : currency.format(
                                                    record.baseAmount,
                                                  ),
                                          ),
                                        ),
                                        DataCell(
                                          Text(
                                            currency.format(record.totalAmount),
                                          ),
                                        ),
                                        DataCell(
                                          Text(
                                            record.cgstAmount == null
                                                ? '—'
                                                : currency.format(
                                                    record.cgstAmount,
                                                  ),
                                          ),
                                        ),
                                        DataCell(
                                          Text(
                                            record.sgstAmount == null
                                                ? '—'
                                                : currency.format(
                                                    record.sgstAmount,
                                                  ),
                                          ),
                                        ),
                                        DataCell(
                                          Text(
                                            record.parvanaFeeAmount == null
                                                ? '—'
                                                : currency.format(
                                                    record.parvanaFeeAmount,
                                                  ),
                                          ),
                                        ),
                                      ],
                                    ),
                                ],
                              ),
                            );
                          }
                          return ListView.builder(
                            padding: const EdgeInsets.symmetric(horizontal: 12),
                            itemCount: result.records.length,
                            itemBuilder: (context, index) {
                              final record = result.records[index];
                              return Card(
                                child: ListTile(
                                  title: Text(record.label),
                                  subtitle: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        [
                                          if (record.secondaryLabel != null)
                                            record.secondaryLabel!,
                                          if (record.marketName != null)
                                            record.marketName!,
                                          if (record.employeeName != null)
                                            record.employeeName!,
                                          if (record.paymentMode != null)
                                            record.paymentMode!,
                                          if (record.status != null)
                                            record.status!,
                                          if (record.receiptCount != null)
                                            '${record.receiptCount} receipts',
                                        ].join(' · '),
                                      ),
                                      Text(
                                        'Base ${currency.format(record.baseAmount ?? 0)} · '
                                        'CGST ${currency.format(record.cgstAmount ?? 0)} · '
                                        'SGST ${currency.format(record.sgstAmount ?? 0)} · '
                                        'Parvana ${currency.format(record.parvanaFeeAmount ?? 0)}',
                                      ),
                                    ],
                                  ),
                                  trailing: Text(
                                    currency.format(record.totalAmount),
                                  ),
                                ),
                              );
                            },
                          );
                        },
                      ),
                    ),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        IconButton(
                          onPressed: _query.page <= 1
                              ? null
                              : () => _update(page: _query.page - 1),
                          icon: const Icon(Icons.chevron_left),
                        ),
                        Text('Page ${result.page}'),
                        IconButton(
                          onPressed:
                              result.page * result.pageSize >= result.totalCount
                              ? null
                              : () => _update(page: _query.page + 1),
                          icon: const Icon(Icons.chevron_right),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                  ],
                );
              },
            ),
          ),
        ],
      ),
    );
  }
}

class _ReportError extends StatelessWidget {
  const _ReportError({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) => Center(
    child: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(message, textAlign: TextAlign.center),
          const SizedBox(height: 12),
          OutlinedButton(
            onPressed: onRetry,
            child: Text(AppLocalizations.of(context)!.retry),
          ),
        ],
      ),
    ),
  );
}
