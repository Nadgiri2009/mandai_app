import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';

import '../data/receipt_repository.dart';
import '../data/receipt_type_repository.dart';

class ReceiptAmountSection extends StatelessWidget {
  const ReceiptAmountSection({
    required this.type,
    required this.controller,
    required this.quote,
    required this.isLoading,
    required this.errorMessage,
    required this.baseAmountEditable,
    required this.onAmountChanged,
    required this.onRetry,
    super.key,
  });

  final ReceiptType type;
  final TextEditingController controller;
  final ReceiptQuote? quote;
  final bool isLoading;
  final String? errorMessage;
  final bool baseAmountEditable;
  final ValueChanged<String> onAmountChanged;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final title = type.isPheriParvana
        ? 'Main Pheri Parvana'
        : type.typeName.trim().toLowerCase() == 'ota'
        ? 'OTA amount'
        : 'Gale amount';

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextFormField(
          key: const Key('receipt-base-amount'),
          controller: controller,
          readOnly: !baseAmountEditable,
          keyboardType: const TextInputType.numberWithOptions(decimal: true),
          inputFormatters: [const _CurrencyAmountFormatter()],
          decoration: InputDecoration(labelText: '$title *', prefixText: '₹ '),
          validator: (value) {
            final amount = double.tryParse(value?.trim() ?? '');
            if (amount == null || amount <= 0 || amount > 9999999999.99) {
              return 'Enter a positive amount.';
            }
            return null;
          },
          onChanged: onAmountChanged,
        ),
        const SizedBox(height: 8),
        if (isLoading)
          const Padding(
            padding: EdgeInsets.symmetric(vertical: 8),
            child: Row(
              children: [
                SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                ),
                SizedBox(width: 10),
                Expanded(child: Text('Getting the configured amount…')),
              ],
            ),
          )
        else if (errorMessage != null)
          Row(
            children: [
              Expanded(
                child: Text(
                  errorMessage!,
                  style: TextStyle(color: Theme.of(context).colorScheme.error),
                ),
              ),
              TextButton.icon(
                onPressed: onRetry,
                icon: const Icon(Icons.refresh),
                label: const Text('Retry'),
              ),
            ],
          )
        else if (quote != null) ...[
          _AmountLine(label: 'CGST', amount: quote!.cgstAmount),
          _AmountLine(label: 'SGST', amount: quote!.sgstAmount),
          if (!type.isPheriParvana && quote!.parvanaFeeAmount != 0)
            _AmountLine(label: 'Parvana fee', amount: quote!.parvanaFeeAmount),
          const Divider(height: 20),
          _AmountLine(
            label: 'Total amount',
            amount: quote!.totalAmount,
            isTotal: true,
          ),
          Align(
            alignment: Alignment.centerRight,
            child: TextButton.icon(
              onPressed: isLoading ? null : onRetry,
              icon: const Icon(Icons.refresh),
              label: const Text('Refresh amount'),
            ),
          ),
        ] else if (type.isPheriParvana)
          const Padding(
            padding: EdgeInsets.symmetric(vertical: 8),
            child: Text(
              'Complete the Pheri details to load the configured amount.',
            ),
          ),
        const SizedBox(height: 12),
      ],
    );
  }
}

class _CurrencyAmountFormatter extends TextInputFormatter {
  const _CurrencyAmountFormatter();

  static final _validAmount = RegExp(r'^\d{0,10}(?:\.\d{0,2})?$');

  @override
  TextEditingValue formatEditUpdate(
    TextEditingValue oldValue,
    TextEditingValue newValue,
  ) => _validAmount.hasMatch(newValue.text) ? newValue : oldValue;
}

class _AmountLine extends StatelessWidget {
  const _AmountLine({
    required this.label,
    required this.amount,
    this.isTotal = false,
  });

  final String label;
  final double amount;
  final bool isTotal;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 3),
    child: Row(
      children: [
        Expanded(
          child: Text(
            label,
            style: TextStyle(fontWeight: isTotal ? FontWeight.w700 : null),
          ),
        ),
        Text(
          '₹${amount.toStringAsFixed(2)}',
          style: TextStyle(fontWeight: isTotal ? FontWeight.w700 : null),
        ),
      ],
    ),
  );
}
