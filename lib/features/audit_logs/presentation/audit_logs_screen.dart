import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/audit_log_providers.dart';
import '../data/audit_log_repository.dart';

class AuditLogsScreen extends ConsumerStatefulWidget {
  const AuditLogsScreen({super.key});

  @override
  ConsumerState<AuditLogsScreen> createState() => _AuditLogsScreenState();
}

class _AuditLogsScreenState extends ConsumerState<AuditLogsScreen> {
  final _employee = TextEditingController();
  final _module = TextEditingController();
  final _action = TextEditingController();
  var _query = const AuditLogQuery();
  DateTime? _fromDate;
  DateTime? _toDate;

  @override
  void dispose() {
    _employee.dispose();
    _module.dispose();
    _action.dispose();
    super.dispose();
  }

  void _search() {
    setState(
      () => _query = AuditLogQuery(
        employee: _employee.text.trim(),
        module: _module.text.trim(),
        action: _action.text.trim(),
        fromDate: _fromDate,
        toDate: _toDate,
      ),
    );
  }

  Future<void> _selectDates() async {
    final now = DateTime.now();
    final range = await showDateRangePicker(
      context: context,
      firstDate: DateTime(now.year - 10),
      lastDate: DateTime(now.year + 1),
      initialDateRange: _fromDate != null && _toDate != null
          ? DateTimeRange(start: _fromDate!, end: _toDate!)
          : null,
    );
    if (range == null) return;
    setState(() {
      _fromDate = range.start;
      _toDate = range.end;
    });
    _search();
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final logs = ref.watch(auditLogProvider(_query));
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.auditLogs),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(auditLogProvider(_query)),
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
                final fields = Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    SizedBox(
                      width: 190,
                      child: TextField(
                        controller: _employee,
                        textInputAction: TextInputAction.search,
                        onSubmitted: (_) => _search(),
                        decoration: const InputDecoration(
                          labelText: 'Employee',
                        ),
                      ),
                    ),
                    SizedBox(
                      width: 150,
                      child: TextField(
                        controller: _module,
                        textInputAction: TextInputAction.search,
                        onSubmitted: (_) => _search(),
                        decoration: const InputDecoration(labelText: 'Module'),
                      ),
                    ),
                    SizedBox(
                      width: 150,
                      child: TextField(
                        controller: _action,
                        textInputAction: TextInputAction.search,
                        onSubmitted: (_) => _search(),
                        decoration: const InputDecoration(labelText: 'Action'),
                      ),
                    ),
                    OutlinedButton.icon(
                      onPressed: _selectDates,
                      icon: const Icon(Icons.date_range),
                      label: Text(
                        _fromDate == null || _toDate == null
                            ? 'Date range'
                            : '${DateFormat.Md().format(_fromDate!)} - '
                                  '${DateFormat.Md().format(_toDate!)}',
                      ),
                    ),
                    FilledButton.icon(
                      onPressed: _search,
                      icon: const Icon(Icons.search),
                      label: const Text('Search'),
                    ),
                    TextButton(
                      onPressed: () {
                        _employee.clear();
                        _module.clear();
                        _action.clear();
                        setState(() {
                          _fromDate = null;
                          _toDate = null;
                          _query = const AuditLogQuery();
                        });
                      },
                      child: const Text('Clear'),
                    ),
                  ],
                );
                return constraints.maxWidth >= 900
                    ? Align(
                        alignment: Alignment.centerLeft,
                        child: fields,
                      )
                    : fields;
              },
            ),
          ),
          Expanded(
            child: logs.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (error, stackTrace) => _AuditError(
                message: error is ApiException
                    ? error.message
                    : 'Could not load audit logs.',
                onRetry: () => ref.invalidate(auditLogProvider(_query)),
              ),
              data: (result) {
                if (result.items.isEmpty) {
                  return Center(child: Text(strings.noData));
                }
                return Column(
                  children: [
                    Expanded(
                      child: ListView.builder(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        itemCount: result.items.length,
                        itemBuilder: (context, index) {
                          final item = result.items[index];
                          return Card(
                            child: ExpansionTile(
                              title: Text('${item.module} · ${item.action}'),
                              subtitle: Text(
                                '${item.employeeName ?? '—'} · '
                                '${item.userRole ?? '—'} · '
                                '${DateFormat.yMd().add_jm().format(item.createdAt)}'
                                '${item.recordId == null ? '' : ' · ${item.recordId}'}',
                              ),
                              childrenPadding: const EdgeInsets.fromLTRB(
                                16,
                                0,
                                16,
                                16,
                              ),
                              children: [
                                Align(
                                  alignment: Alignment.centerLeft,
                                  child: SelectableText(
                                    [
                                      '${item.entityType} · ${item.success ? 'Success' : 'Failed'}',
                                      if (item.details != null) item.details!,
                                      if (item.failureReason != null)
                                        item.failureReason!,
                                    ].join('\n'),
                                  ),
                                ),
                              ],
                            ),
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
                              : () => setState(
                                  () => _query = AuditLogQuery(
                                    employee: _query.employee,
                                    module: _query.module,
                                    action: _query.action,
                                    fromDate: _query.fromDate,
                                    toDate: _query.toDate,
                                    page: _query.page - 1,
                                    pageSize: _query.pageSize,
                                  ),
                                ),
                          icon: const Icon(Icons.chevron_left),
                        ),
                        Text(
                          'Page ${result.page} · ${result.totalCount} records',
                        ),
                        IconButton(
                          onPressed:
                              result.page * result.pageSize >= result.totalCount
                              ? null
                              : () => setState(
                                  () => _query = AuditLogQuery(
                                    employee: _query.employee,
                                    module: _query.module,
                                    action: _query.action,
                                    fromDate: _query.fromDate,
                                    toDate: _query.toDate,
                                    page: _query.page + 1,
                                    pageSize: _query.pageSize,
                                  ),
                                ),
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

class _AuditError extends StatelessWidget {
  const _AuditError({required this.message, required this.onRetry});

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
