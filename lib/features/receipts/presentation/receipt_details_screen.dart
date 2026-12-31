import 'dart:typed_data';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:printing/printing.dart';
import 'package:share_plus/share_plus.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/receipt_providers.dart';
import '../data/receipt_repository.dart';

class ReceiptDetailsScreen extends ConsumerWidget {
  const ReceiptDetailsScreen({required this.receiptId, super.key});

  final int receiptId;

  Future<void> _withPdf(
    BuildContext context,
    WidgetRef ref,
    ReceiptDetails receipt, {
    required bool print,
  }) async {
    try {
      final renderObject = context.findRenderObject();
      final sharePositionOrigin = renderObject is RenderBox
          ? renderObject.localToGlobal(Offset.zero) & renderObject.size
          : null;
      final bytes = Uint8List.fromList(
        await ref
            .read(receiptRepositoryProvider)
            .downloadPdf(receipt.receiptId),
      );
      if (!context.mounted) return;
      final fileName = 'receipt-${receipt.receiptId}.pdf';
      if (print) {
        await Printing.layoutPdf(name: fileName, onLayout: (_) async => bytes);
      } else {
        await SharePlus.instance.share(
          ShareParams(
            title: 'Mandai receipt',
            subject: 'Receipt ${receipt.receiptNumber}',
            files: [
              XFile.fromData(
                bytes,
                mimeType: 'application/pdf',
                name: fileName,
              ),
            ],
            sharePositionOrigin: sharePositionOrigin,
            downloadFallbackEnabled: true,
          ),
        );
      }
    } catch (error) {
      if (!context.mounted) return;
      _showMessage(
        context,
        error is ApiException
            ? error.message
            : 'Could not create, share, or print the receipt PDF.',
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
                            _DetailRow(
                              label: 'Customer',
                              value: item.customerName,
                            ),
                            _DetailRow(
                              label: 'Mobile number',
                              value: item.customerMobile,
                            ),
                            _DetailRow(label: 'Market', value: item.marketName),
                            if (item.pethNameMr?.isNotEmpty == true ||
                                item.pethNameEn?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Peth',
                                value: [item.pethNameMr, item.pethNameEn]
                                    .whereType<String>()
                                    .where((s) => s.isNotEmpty)
                                    .join(' / '),
                              ),
                            if (item.zoneName?.isNotEmpty == true ||
                                item.zoneNameMr?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Zone',
                                value: [item.zoneNameMr, item.zoneName]
                                    .whereType<String>()
                                    .where((s) => s.isNotEmpty)
                                    .join(' / '),
                              ),
                            _DetailRow(
                              label: 'Receipt type',
                              value: item.receiptType,
                            ),
                            _DetailRow(
                              label: 'Collected by',
                              value: item.employeeName ?? '—',
                            ),
                            if (item.isPheriParvana &&
                                item.applicantAddress?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Applicant address',
                                value: item.applicantAddress!,
                              ),
                            if (item.isPheriParvana &&
                                item.businessType?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Business type',
                                value: item.businessType!,
                              ),
                            if (item.isPheriParvana &&
                                item.licenseValidFrom != null)
                              _DetailRow(
                                label: 'License valid from',
                                value: DateFormat.yMMMd().format(
                                  item.licenseValidFrom!,
                                ),
                              ),
                            if (item.isPheriParvana &&
                                item.licenseValidTo != null)
                              _DetailRow(
                                label: 'License valid to',
                                value: DateFormat.yMMMd().format(
                                  item.licenseValidTo!,
                                ),
                              ),
                            if (item.isPheriParvana &&
                                item.particulars?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Particulars',
                                value: item.particulars!,
                              ),
                            if (item.galeLocation?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Gale location',
                                value: item.galeLocation!,
                              ),
                            if (item.galeOwner?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Gale owner',
                                value: item.galeOwner!,
                              ),
                            if (item.ownerAddress?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Owner address',
                                value: item.ownerAddress!,
                              ),
                            if (item.ownerMobileNumber?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Owner mobile',
                                value: item.ownerMobileNumber!,
                              ),
                            if (item.ownerPermanentLocation?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Owner permanent location',
                                value: item.ownerPermanentLocation!,
                              ),
                            if (item.rentType?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Rent type',
                                value: item.rentType!,
                              ),
                            if (item.rentAmount != null)
                              _DetailRow(
                                label: 'Applicable rent',
                                value: _money(context, item.rentAmount!),
                              ),
                            if (item.gstRegistered != null)
                              _DetailRow(
                                label: 'GST Registered',
                                value: item.gstRegistered! ? 'Yes' : 'No',
                              ),
                            if (item.gstin?.isNotEmpty == true)
                              _DetailRow(label: 'GSTIN', value: item.gstin!),
                            if (item.bankAccountNumber?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Bank account',
                                value: item.bankAccountNumber!,
                              ),
                            if (item.accountHolderName?.isNotEmpty == true)
                              _DetailRow(
                                label: 'Account holder',
                                value: item.accountHolderName!,
                              ),
                            if (item.ifscCode?.isNotEmpty == true)
                              _DetailRow(
                                label: 'IFSC code',
                                value: item.ifscCode!,
                              ),
                            if (item.branch?.isNotEmpty == true)
                              _DetailRow(label: 'Branch', value: item.branch!),
                            const Divider(height: 28),
                            _DetailRow(
                              label: item.primaryAmountLabel,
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
                            if (item.parvanaFeeAmount != 0)
                              _DetailRow(
                                label: 'Parvana fee',
                                value: _money(context, item.parvanaFeeAmount),
                              ),
                            _DetailRow(
                              label: strings.receiptPreviousAmount,
                              value: _money(context, item.previousAmount),
                            ),
                            _DetailRow(
                              label: strings.receiptPreviousAmountPaid,
                              value: _money(context, item.previousAmountPaid),
                            ),
                            _DetailRow(
                              label: strings.receiptPreviousOutstanding,
                              value: _money(
                                context,
                                item.previousOutstandingBalance,
                              ),
                            ),
                            _DetailRow(
                              label: strings.receiptCurrentAmount,
                              value: _money(
                                context,
                                item.currentAmount ?? item.totalAmount,
                              ),
                            ),
                            _DetailRow(
                              label: strings.receiptTotalPayable,
                              value: _money(context, item.totalAmount),
                              emphasized: true,
                            ),
                            _DetailRow(
                              label: strings.receiptAmountReceived,
                              value: _money(context, item.amountReceived),
                            ),
                            _DetailRow(
                              label: strings.receiptRemainingBalance,
                              value: _money(
                                context,
                                item.remainingPendingAmount,
                              ),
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
                        Builder(
                          builder: (actionContext) => IconButton.filledTonal(
                            tooltip: 'Share or save PDF',
                            onPressed: item.status.toLowerCase() == 'paid'
                                ? () => _withPdf(
                                    actionContext,
                                    ref,
                                    item,
                                    print: false,
                                  )
                                : null,
                            icon: const Icon(Icons.share_outlined),
                          ),
                        ),
                        Builder(
                          builder: (actionContext) => IconButton.filledTonal(
                            tooltip: 'Preview or print',
                            onPressed: item.status.toLowerCase() == 'paid'
                                ? () => _withPdf(
                                    actionContext,
                                    ref,
                                    item,
                                    print: true,
                                  )
                                : null,
                            icon: const Icon(Icons.print_outlined),
                          ),
                        ),
                        if (canResendSms)
                          IconButton(
                            tooltip: 'Resend SMS',
                            onPressed: () => _resendSms(context, ref),
                            icon: const Icon(Icons.sms_outlined),
                          ),
                        if (isSuperAdmin && item.status.toLowerCase() != 'void')
                          IconButton(
                            tooltip: 'Void receipt',
                            onPressed: () => _voidReceipt(context, ref),
                            icon: const Icon(Icons.block),
                          ),
                        if (isSuperAdmin)
                          IconButton(
                            tooltip: 'Soft delete',
                            onPressed: () => _softDelete(context, ref),
                            icon: const Icon(Icons.delete_outline),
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
