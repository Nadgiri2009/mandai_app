import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/customer_providers.dart';

class CustomerDetailsScreen extends ConsumerWidget {
  const CustomerDetailsScreen({required this.customerId, super.key});

  final int customerId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final customer = ref.watch(customerDetailsProvider(customerId));
    return Scaffold(
      appBar: AppBar(title: Text(strings.customers)),
      body: customer.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stackTrace) => Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  error is ApiException
                      ? error.message
                      : 'Could not load customer details.',
                  textAlign: TextAlign.center,
                ),
                const SizedBox(height: 12),
                OutlinedButton(
                  onPressed: () =>
                      ref.invalidate(customerDetailsProvider(customerId)),
                  child: Text(strings.retry),
                ),
              ],
            ),
          ),
        ),
        data: (item) => LayoutBuilder(
          builder: (context, constraints) {
            final maxWidth = constraints.maxWidth >= 760 ? 720.0 : 600.0;
            return Center(
              child: ConstrainedBox(
                constraints: BoxConstraints(maxWidth: maxWidth),
                child: ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    Card(
                      child: Column(
                        children: [
                          ListTile(
                            leading: const CircleAvatar(
                              child: Icon(Icons.person_outline),
                            ),
                            title: Text(
                              item.fullName,
                              style: Theme.of(context).textTheme.titleLarge,
                            ),
                            subtitle: Text(item.mobileNumber),
                          ),
                          if (item.email != null)
                            ListTile(
                              leading: const Icon(Icons.email_outlined),
                              title: Text(item.email!),
                            ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 8),
                    Card(
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'Properties',
                              style: Theme.of(context).textTheme.titleMedium,
                            ),
                            const SizedBox(height: 8),
                            if (item.properties.isEmpty)
                              Text(strings.noData)
                            else
                              for (final property in item.properties)
                                ListTile(
                                  contentPadding: EdgeInsets.zero,
                                  leading: const Icon(Icons.storefront_outlined),
                                  title: Text(property.number),
                                  subtitle: Text(property.marketName),
                                ),
                          ],
                        ),
                      ),
                    ),
                    const SizedBox(height: 8),
                    Card(
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'Receipt history',
                              style: Theme.of(context).textTheme.titleMedium,
                            ),
                            const SizedBox(height: 8),
                            if (item.receiptHistory.isEmpty)
                              Text(strings.noData)
                            else
                              for (final receipt in item.receiptHistory)
                                ListTile(
                                  contentPadding: EdgeInsets.zero,
                                  title: Text(receipt.receiptNumber),
                                  subtitle: Text(
                                    '${DateFormat.yMd().format(receipt.issueDate)} · '
                                    '${receipt.status}',
                                  ),
                                  trailing: Text(
                                    NumberFormat.currency(
                                      locale: Localizations.localeOf(
                                        context,
                                      ).toLanguageTag(),
                                      symbol: '₹',
                                    ).format(receipt.totalAmount),
                                  ),
                                  onTap: () => context.push(
                                    '/receipts/${receipt.receiptId}',
                                  ),
                                ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            );
          },
        ),
      ),
    );
  }
}
