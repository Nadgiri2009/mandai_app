import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/customer_providers.dart';

class CustomerSearchScreen extends ConsumerStatefulWidget {
  const CustomerSearchScreen({super.key});

  @override
  ConsumerState<CustomerSearchScreen> createState() =>
      _CustomerSearchScreenState();
}

class _CustomerSearchScreenState extends ConsumerState<CustomerSearchScreen> {
  final _searchController = TextEditingController();
  String _query = '';
  String? _validationMessage;

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void _search() {
    final query = _searchController.text.trim();
    if (query.isEmpty) {
      setState(() => _validationMessage = 'Enter a name, mobile, or property number.');
      return;
    }
    setState(() {
      _query = query;
      _validationMessage = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final customers = _query.isEmpty
        ? null
        : ref.watch(customerSearchProvider(_query));

    return Scaffold(
      appBar: AppBar(title: Text(strings.customers)),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
            child: Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _searchController,
                    textInputAction: TextInputAction.search,
                    onSubmitted: (_) => _search(),
                    decoration: InputDecoration(
                      labelText: 'Name, mobile, property or receipt number',
                      prefixIcon: const Icon(Icons.search),
                      errorText: _validationMessage,
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                FilledButton(
                  onPressed: _search,
                  child: const Icon(Icons.search),
                ),
              ],
            ),
          ),
          Expanded(
            child: customers == null
                ? Center(child: Text(strings.noData))
                : customers.when(
                    loading: () =>
                        const Center(child: CircularProgressIndicator()),
                    error: (error, stackTrace) => _CustomerError(
                      message: error is ApiException
                          ? error.message
                          : 'Could not search customers.',
                      onRetry: _search,
                    ),
                    data: (result) => result.items.isEmpty
                        ? Center(child: Text(strings.noData))
                        : ListView.builder(
                            padding: const EdgeInsets.all(16),
                            itemCount: result.items.length,
                            itemBuilder: (context, index) {
                              final customer = result.items[index];
                              return Card(
                                child: ListTile(
                                  leading: const Icon(Icons.person_outline),
                                  title: Text(customer.fullName),
                                  subtitle: Text(
                                    customer.email == null
                                        ? customer.mobileNumber
                                        : '${customer.mobileNumber}\n${customer.email}',
                                  ),
                                  isThreeLine: customer.email != null,
                                  trailing: const Icon(Icons.chevron_right),
                                  onTap: () => context.push(
                                    '/customers/${customer.customerId}',
                                  ),
                                ),
                              );
                            },
                          ),
                  ),
          ),
        ],
      ),
    );
  }
}

class _CustomerError extends StatelessWidget {
  const _CustomerError({required this.message, required this.onRetry});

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
