import 'dart:typed_data';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:printing/printing.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/receipt_providers.dart';

class ReceiptDetailsScreen extends ConsumerWidget {
  const ReceiptDetailsScreen({required this.receiptId, super.key});

  final int receiptId;

  Future<void> _withPdf(
    BuildContext context,
    WidgetRef ref, {
    required bool print,
  }) async {
    try {
      final bytes = await ref
          .read(receiptRepositoryProvider)
          .downloadPdf(receiptId);
      if (print) {
        await Printing.layoutPdf(
          name: 'receipt-$receiptId.pdf',
          onLayout: (_) async => Uint8List.fromList(bytes),
        );
      } else {
        await Printing.sharePdf(
          bytes: Uint8List.fromList(bytes),
          filename: 'receipt-$receiptId.pdf',
        );
      }
    } catch (error) {
      if (!context.mounted) return;
      _showMessage(
        context,
        error is ApiException ? error.message : 'Could not retrieve the receipt PDF.',
      );
    }
  }

  Future<void> _resendSms(BuildContext context, WidgetRef ref) async {
    try {
      await ref.read(receiptRepositoryProvider).resendSms(receiptId);
      ref.invalidate(receiptDetailsProvider(receiptId));
      if (context.mounted) _showMessage(context, 'Receipt SMS sent.');
    } catch (error) {
      if (context.mounted) {
        _showMessage(
          context,
          error is ApiException ? error.message : 'Could not send receipt SMS.',
        );
      }
    }
  }

  Future<void> _voidReceipt(BuildContext context, WidgetRef ref) async {
    final controller = TextEditingController();
    final reason = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Void receipt'),
        content: TextField(
          controller: controller,
          autofocus: true,
          maxLength: 250,
          maxLines: 3,
          decoration: const InputDecoration(
            labelText: 'Reason',
            hintText: 'Enter the reason for voiding this receipt',
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () {
              final value = controller.text.trim();
              if (value.isNotEmpty) Navigator.pop(context, value);
            },
            child: const Text('Continue'),
          ),
        ],
      ),
    );
    controller.dispose();
    if (reason == null) return;
    try {
      await ref.read(receiptRepositoryProvider).voidReceipt(receiptId, reason);
      ref.invalidate(receiptDetailsProvider(receiptId));
      ref.invalidate(receiptListProvider);
    } catch (error) {
      if (context.mounted) {
        _showMessage(
          context,
          error is ApiException ? error.message : 'Could not void receipt.',
        );
      }
    }
  }

  Future<void> _softDelete(BuildContext context, WidgetRef ref) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Remove receipt'),
        content: const Text(
          'This will soft-delete the receipt if you are authorized. Continue?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Remove'),
          ),
        ],
      ),
    );
    if (confirmed != true) return;
    try {
      await ref.read(receiptRepositoryProvider).softDelete(receiptId);
      if (context.mounted) Navigator.pop(context);
    } catch (error) {
      if (context.mounted) {
        _showMessage(
          context,
          error is ApiException ? error.message : 'Could not remove receipt.',
        );
      }
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final receipt = ref.watch(receiptDetailsProvider(receiptId));
    final session = ref.watch(authControllerProvider).asData?.value;
    final isSuperAdmin = session?.user.role == 'SuperAdmin';
    final canResendSms =
        session?.user.permissions.contains('Receipt.SmsResend') ?? false;
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.receipts),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(receiptDetailsProvider(receiptId)),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: receipt.when(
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
                      : 'Could not load receipt.',
                  textAlign: TextAlign.center,
                ),
                const SizedBox(height: 12),
                OutlinedButton(
                  onPressed: () =>
                      ref.invalidate(receiptDetailsProvider(receiptId)),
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
                      child: Padding(
                        padding: const EdgeInsets.all(20),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              item.receiptNumber,
                              style: Theme.of(context).textTheme.headlineSmall,
                            ),
                            const SizedBox(height: 8),
                            Text(
                              '${item.status} · ${item.paymentMode} · '
                              '${DateFormat.yMMMMd().format(item.issueDate)}',
                            ),
                            const Divider(height: 28),
                            _DetailRow(label: 'Customer', value: item.customerName),
                            _DetailRow(
                              label: 'Mobile number',
                              value: item.customerMobile,
                            ),
                            _DetailRow(
                              label: 'Property number',
                              value: item.propertyNumber ?? '—',
                            ),
                            _DetailRow(label: 'Market', value: item.marketName),
                            _DetailRow(
                              label: 'Receipt type',
                              value: item.receiptType,
                            ),
                            _DetailRow(
                              label: 'Collected by',
                              value: item.employeeName ?? '—',
                            ),
                            if (item.particulars != null &&
                                item.particulars!.isNotEmpty)
                              _DetailRow(
                                label: 'Particulars',
                                value: item.particulars!,
                              ),
                            const Divider(height: 28),
                            _DetailRow(
                              label: 'Base fee',
                              value: _money(context, item.baseAmount),
                            ),
                            _DetailRow(
                              label: 'CGST',
                              value: _money(context, item.cgstAmount),
                            ),
                            _DetailRow(
                              label: 'SGST',
                              value: _money(context, item.sgstAmount),
                            ),
                            _DetailRow(
                              label: 'Parvana fee',
                              value: _money(context, item.parvanaFeeAmount),
                            ),
                            _DetailRow(
                              label: 'Total',
                              value: _money(context, item.totalAmount),
                              emphasized: true,
                            ),
                            const SizedBox(height: 8),
                            Text(
                              item.amountInWords,
                              style: Theme.of(context).textTheme.bodyMedium,
                            ),
                          ],
                        ),
                      ),
                    ),
                    const SizedBox(height: 12),
                    Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: [
                        FilledButton.icon(
                          onPressed: () =>
                              _withPdf(context, ref, print: false),
                          icon: const Icon(Icons.share),
                          label: const Text('Share / save PDF'),
                        ),
                        OutlinedButton.icon(
                          onPressed: () =>
                              _withPdf(context, ref, print: true),
                          icon: const Icon(Icons.print),
                          label: const Text('Preview / print'),
                        ),
                        if (canResendSms)
                          OutlinedButton.icon(
                            onPressed: () => _resendSms(context, ref),
                            icon: const Icon(Icons.sms_outlined),
                            label: const Text('Resend SMS'),
                          ),
                        if (isSuperAdmin &&
                            item.status.toLowerCase() != 'void')
                          OutlinedButton.icon(
                            onPressed: () => _voidReceipt(context, ref),
                            icon: const Icon(Icons.block),
                            label: const Text('Void receipt'),
                          ),
                        if (isSuperAdmin)
                          TextButton.icon(
                            onPressed: () => _softDelete(context, ref),
                            icon: const Icon(Icons.delete_outline),
                            label: const Text('Soft delete'),
                          ),
                      ],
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

String _money(BuildContext context, double amount) => NumberFormat.currency(
  locale: Localizations.localeOf(context).toLanguageTag(),
  symbol: '₹',
).format(amount);

void _showMessage(BuildContext context, String message) {
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(message)));
}

class _DetailRow extends StatelessWidget {
  const _DetailRow({
    required this.label,
    required this.value,
    this.emphasized = false,
  });

  final String label;
  final String value;
  final bool emphasized;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 5),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(
          flex: 2,
          child: Text(
            label,
            style: TextStyle(
              fontWeight: emphasized ? FontWeight.w700 : FontWeight.w500,
            ),
          ),
        ),
        Expanded(
          flex: 3,
          child: Text(
            value,
            textAlign: TextAlign.end,
            style: TextStyle(
              fontWeight: emphasized ? FontWeight.w700 : FontWeight.normal,
            ),
          ),
        ),
      ],
    ),
  );
}
