import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../markets/application/market_providers.dart';
import '../application/receipt_providers.dart';
import '../data/receipt_type_repository.dart';

class ReceiptListScreen extends ConsumerStatefulWidget {
  const ReceiptListScreen({this.initialDashboardMetric, super.key});

  final String? initialDashboardMetric;

  @override
  ConsumerState<ReceiptListScreen> createState() => _ReceiptListScreenState();
}

class _ReceiptListScreenState extends ConsumerState<ReceiptListScreen> {
  final _searchController = TextEditingController();
  var _query = const ReceiptQuery();

  @override
  void initState() {
    super.initState();
    const supportedMetrics = {
      'today',
      'month',
      'cash',
      'online',
      'paid',
      'pending',
    };
    final metric = widget.initialDashboardMetric;
    if (supportedMetrics.contains(metric)) {
      _query = ReceiptQuery(
        dashboardMetric: metric,
        status: metric == 'pending' ? 'Pending' : 'Paid',
        paymentMode: switch (metric) {
          'cash' => 'Cash',
          'online' => 'Online',
          _ => null,
        },
      );
    }
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void _updateQuery(ReceiptQuery query) => setState(() => _query = query);

  Future<void> _selectDateRange() async {
    final now = DateTime.now();
    final selected = await showDateRangePicker(
      context: context,
      firstDate: DateTime(now.year - 10),
      lastDate: DateTime(now.year + 1),
      initialDateRange: _query.fromDate != null && _query.toDate != null
          ? DateTimeRange(start: _query.fromDate!, end: _query.toDate!)
          : null,
    );
    if (selected == null) return;
    _updateQuery(
      ReceiptQuery(
        search: _query.search,
        marketId: _query.marketId,
        receiptTypeId: _query.receiptTypeId,
        status: _query.status,
        paymentMode: _query.paymentMode,
        fromDate: selected.start,
        toDate: selected.end,
        dashboardMetric: _query.dashboardMetric,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final receipts = ref.watch(receiptListProvider(_query));
    final markets = ref.watch(marketListProvider);
    final types = ref.watch(receiptTypeListProvider);
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.receipts),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(receiptListProvider(_query)),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => context.push('/receipts/new'),
        icon: const Icon(Icons.add),
        label: const Text('New receipt'),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 8, 16, 4),
            child: LayoutBuilder(
              builder: (context, constraints) {
                final search = TextField(
                  controller: _searchController,
                  textInputAction: TextInputAction.search,
                  onSubmitted: (value) => _updateQuery(
                    ReceiptQuery(
                      search: value.trim(),
                      marketId: _query.marketId,
                      receiptTypeId: _query.receiptTypeId,
                      status: _query.status,
                      paymentMode: _query.paymentMode,
                      fromDate: _query.fromDate,
                      toDate: _query.toDate,
                      dashboardMetric: _query.dashboardMetric,
                    ),
                  ),
                  decoration: InputDecoration(
                    labelText: 'Receipt number or customer',
                    prefixIcon: const Icon(Icons.search),
                    suffixIcon: IconButton(
                      tooltip: 'Search',
                      onPressed: () => _updateQuery(
                        ReceiptQuery(
                          search: _searchController.text.trim(),
                          marketId: _query.marketId,
                          receiptTypeId: _query.receiptTypeId,
                          status: _query.status,
                          paymentMode: _query.paymentMode,
                          fromDate: _query.fromDate,
                          toDate: _query.toDate,
                          dashboardMetric: _query.dashboardMetric,
                        ),
                      ),
                      icon: const Icon(Icons.arrow_forward),
                    ),
                  ),
                );
                final filters = Wrap(
                  spacing: 8,
                  runSpacing: 4,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (_query.dashboardMetric case final metric?)
                      Chip(
                        avatar: const Icon(Icons.filter_alt_outlined, size: 18),
                        label: Text(_dashboardMetricLabel(strings, metric)),
                      ),
                    markets.when(
                      loading: () => const SizedBox(
                        width: 28,
                        height: 28,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      ),
                      error: (error, stackTrace) => const SizedBox.shrink(),
                      data: (items) => SizedBox(
                        width: 180,
                        child: DropdownButtonFormField<int?>(
                          initialValue: _query.marketId,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Market',
                          ),
                          items: [
                            const DropdownMenuItem<int?>(
                              value: null,
                              child: Text('All markets'),
                            ),
                            for (final market in items)
                              DropdownMenuItem<int?>(
                                value: market.marketId,
                                child: Text(
                                  market.marketName,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                          ],
                          onChanged: (value) => _updateQuery(
                            ReceiptQuery(
                              search: _query.search,
                              marketId: value,
                              receiptTypeId: _query.receiptTypeId,
                              status: _query.status,
                              paymentMode: _query.paymentMode,
                              fromDate: _query.fromDate,
                              toDate: _query.toDate,
                              dashboardMetric: _query.dashboardMetric,
                            ),
                          ),
                        ),
                      ),
                    ),
                    types.when(
                      loading: () => const SizedBox.shrink(),
                      error: (error, stackTrace) => const SizedBox.shrink(),
                      data: (items) => SizedBox(
                        width: 180,
                        child: DropdownButtonFormField<int?>(
                          initialValue: _query.receiptTypeId,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Receipt type',
                          ),
                          items: [
                            const DropdownMenuItem<int?>(
                              value: null,
                              child: Text('All types'),
                            ),
                            for (final ReceiptType type in items)
                              DropdownMenuItem<int?>(
                                value: type.receiptTypeId,
                                child: Text(
                                  type.typeName,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                          ],
                          onChanged: (value) => _updateQuery(
                            ReceiptQuery(
                              search: _query.search,
                              marketId: _query.marketId,
                              receiptTypeId: value,
                              status: _query.status,
                              paymentMode: _query.paymentMode,
                              fromDate: _query.fromDate,
                              toDate: _query.toDate,
                              dashboardMetric: _query.dashboardMetric,
                            ),
                          ),
                        ),
                      ),
                    ),
                    SizedBox(
                      width: 155,
                      child: DropdownButtonFormField<String?>(
                        initialValue: _query.status,
                        decoration: const InputDecoration(labelText: 'Status'),
                        items: const [
                          DropdownMenuItem<String?>(
                            value: null,
                            child: Text('All statuses'),
                          ),
                          DropdownMenuItem<String?>(
                            value: 'Paid',
                            child: Text('Paid'),
                          ),
                          DropdownMenuItem<String?>(
                            value: 'Pending',
                            child: Text('Pending'),
                          ),
                          DropdownMenuItem<String?>(
                            value: 'Void',
                            child: Text('Void'),
                          ),
                        ],
                        onChanged: (value) => _updateQuery(
                          ReceiptQuery(
                            search: _query.search,
                            marketId: _query.marketId,
                            receiptTypeId: _query.receiptTypeId,
                            status: value,
                            paymentMode: _query.paymentMode,
                            fromDate: _query.fromDate,
                            toDate: _query.toDate,
                            dashboardMetric: _query.dashboardMetric,
                          ),
                        ),
                      ),
                    ),
                    SizedBox(
                      width: 150,
                      child: DropdownButtonFormField<String?>(
                        initialValue: _query.paymentMode,
                        decoration: const InputDecoration(labelText: 'Payment'),
                        items: const [
                          DropdownMenuItem<String?>(
                            value: null,
                            child: Text('All methods'),
                          ),
                          DropdownMenuItem<String?>(
                            value: 'Cash',
                            child: Text('Cash'),
                          ),
                          DropdownMenuItem<String?>(
                            value: 'Online',
                            child: Text('Online'),
                          ),
                        ],
                        onChanged: (value) => _updateQuery(
                          ReceiptQuery(
                            search: _query.search,
                            marketId: _query.marketId,
                            receiptTypeId: _query.receiptTypeId,
                            status: _query.status,
                            paymentMode: value,
                            fromDate: _query.fromDate,
                            toDate: _query.toDate,
                            dashboardMetric: _query.dashboardMetric,
                          ),
                        ),
                      ),
                    ),
                    OutlinedButton.icon(
                      onPressed: _selectDateRange,
                      icon: const Icon(Icons.date_range),
                      label: Text(
                        _query.fromDate != null && _query.toDate != null
                            ? '${DateFormat.Md().format(_query.fromDate!)} - '
                                  '${DateFormat.Md().format(_query.toDate!)}'
                            : 'Date range',
                      ),
                    ),
                    if (_query.fromDate != null ||
                        _query.dashboardMetric != null)
                      IconButton(
                        tooltip: 'Clear filters',
                        onPressed: () {
                          _searchController.clear();
                          _updateQuery(const ReceiptQuery());
                        },
                        icon: const Icon(Icons.filter_alt_off),
                      ),
                  ],
                );
                if (constraints.maxWidth >= 900) {
                  return Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Expanded(flex: 2, child: search),
                      const SizedBox(width: 12),
                      Expanded(flex: 5, child: filters),
                    ],
                  );
                }
                return Column(
                  children: [
                    search,
                    const SizedBox(height: 8),
                    Align(alignment: Alignment.centerLeft, child: filters),
                  ],
                );
              },
            ),
          ),
          Expanded(
            child: receipts.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (error, stackTrace) => _ReceiptListError(
                message: error is ApiException
                    ? error.message
                    : 'Could not load receipts.',
                onRetry: () => ref.invalidate(receiptListProvider(_query)),
              ),
              data: (result) {
                if (result.items.isEmpty) {
                  return Center(child: Text(strings.noData));
                }
                return Column(
                  children: [
                    Expanded(
                      child: ListView.builder(
                        padding: const EdgeInsets.fromLTRB(12, 4, 12, 8),
                        itemCount: result.items.length,
                        itemBuilder: (context, index) {
                          final item = result.items[index];
                          return Card(
                            child: ListTile(
                              title: Text(item.receiptNumber),
                              subtitle: Text(
                                '${item.customerName} · ${item.marketName}\n'
                                '${item.receiptType} · '
                                '${DateFormat.yMd().format(item.issueDate)} · '
                                '${item.paymentMode}',
                              ),
                              isThreeLine: true,
                              trailing: Column(
                                mainAxisAlignment: MainAxisAlignment.center,
                                crossAxisAlignment: CrossAxisAlignment.end,
                                children: [
                                  Text(
                                    NumberFormat.currency(
                                      locale: Localizations.localeOf(context)
                                          .toLanguageTag(),
                                      symbol: '₹',
                                    ).format(item.totalAmount),
                                    style: Theme.of(context)
                                        .textTheme
                                        .titleSmall,
                                  ),
                                  Text(item.status),
                                ],
                              ),
                              onTap: () =>
                                  context.push('/receipts/${item.receiptId}'),
                            ),
                          );
                        },
                      ),
                    ),
                    Padding(
                      padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                      child: Row(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          IconButton(
                            tooltip: 'Previous page',
                            onPressed: _query.page <= 1
                                ? null
                                : () => _updateQuery(
                                    _query.withPage(_query.page - 1),
                                  ),
                            icon: const Icon(Icons.chevron_left),
                          ),
                          Text(
                            'Page ${result.page} · ${result.totalCount} records',
                          ),
                          IconButton(
                            tooltip: 'Next page',
                            onPressed:
                                result.page * result.pageSize >=
                                    result.totalCount
                                ? null
                                : () => _updateQuery(
                                    _query.withPage(_query.page + 1),
                                  ),
                            icon: const Icon(Icons.chevron_right),
                          ),
                        ],
                      ),
                    ),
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

String _dashboardMetricLabel(AppLocalizations strings, String metric) =>
    switch (metric) {
      'today' => strings.todayCollection,
      'month' => strings.monthCollection,
      'cash' => strings.cashCollection,
      'online' => strings.onlineCollection,
      'paid' => strings.totalReceipts,
      'pending' => strings.pendingReceipts,
      _ => strings.receipts,
    };

extension on ReceiptQuery {
  ReceiptQuery withPage(int page) => ReceiptQuery(
    search: search,
    marketId: marketId,
    receiptTypeId: receiptTypeId,
    status: status,
    paymentMode: paymentMode,
    fromDate: fromDate,
    toDate: toDate,
    dashboardMetric: dashboardMetric,
    page: page,
    pageSize: pageSize,
  );
}

class _ReceiptListError extends StatelessWidget {
  const _ReceiptListError({required this.message, required this.onRetry});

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
