import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';

import '../../../l10n/generated/app_localizations.dart';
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
    required this.canEnterBaseAmount,
    required this.requiresManualAmount,
    required this.configuredParvanaFeeAmount,
    required this.onAmountChanged,
    required this.onRetry,
    this.fieldLabel,
    this.required = true,
    super.key,
  });

  final ReceiptType type;
  final TextEditingController controller;
  final ReceiptQuote? quote;
  final bool isLoading;
  final String? errorMessage;
  final bool baseAmountEditable;
  final bool canEnterBaseAmount;
  final bool requiresManualAmount;
  final double? configuredParvanaFeeAmount;
  final ValueChanged<String> onAmountChanged;
  final VoidCallback onRetry;
  final String? fieldLabel;
  final bool required;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final title =
        fieldLabel ??
        (type.isPheriParvana
            ? l10n.receiptPheriMainAmount
            : type.isMarket2
            ? '${type.typeName} amount'
            : type.isHawker
            ? 'Hawker amount'
            : 'Base amount');
    final completeQuote =
        quote?.baseAmount != null &&
        quote?.cgstAmount != null &&
        quote?.sgstAmount != null &&
        quote?.totalAmount != null;
    final manualAmount = double.tryParse(controller.text.trim());
    final manualEstimate =
        type.isOtaGale &&
            canEnterBaseAmount &&
            requiresManualAmount &&
            manualAmount != null &&
            manualAmount > 0
        ? (baseAmount: manualAmount, taxCents: _taxCents(manualAmount))
        : null;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextFormField(
          key: const Key('receipt-base-amount'),
          controller: controller,
          readOnly: !baseAmountEditable,
          keyboardType: const TextInputType.numberWithOptions(decimal: true),
          inputFormatters: [const _CurrencyAmountFormatter()],
          autovalidateMode: AutovalidateMode.onUserInteraction,
          decoration: InputDecoration(
            labelText: required ? '$title *' : title,
            prefixText: '₹ ',
          ),
          validator: (value) {
            final amount = double.tryParse(value?.trim() ?? '');
            if ((value?.trim().isEmpty ?? true) && !required) return null;
            if (amount == null || amount <= 0 || amount > 9999999999.99) {
              return l10n.receiptPositiveAmountRequired;
            }
            return null;
          },
          onChanged: onAmountChanged,
        ),
        const SizedBox(height: 8),
        if (isLoading)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 8),
            child: Row(
              children: [
                const SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                ),
                const SizedBox(width: 10),
                Expanded(child: Text(l10n.receiptGettingAmount)),
              ],
            ),
          )
        else if (completeQuote)
          Card(
            key: const Key('receipt-amount-breakdown'),
            margin: EdgeInsets.zero,
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  _AmountLine(
                    label: type.isPheriParvana
                        ? l10n.receiptPheriMainAmount
                        : l10n.receiptBaseAmount,
                    amount: quote!.baseAmount!,
                  ),
                  _AmountLine(
                    label: l10n.receiptCgst,
                    amount: quote!.cgstAmount!,
                  ),
                  _AmountLine(
                    label: l10n.receiptSgst,
                    amount: quote!.sgstAmount!,
                  ),
                  if (!type.isPheriParvana)
                    _AmountLine(
                      label: l10n.receiptParvanaFee,
                      amount: quote!.parvanaFeeAmount,
                    ),
                  const Divider(height: 20),
                  _AmountLine(
                    label: l10n.receiptTotalAmount,
                    amount: quote!.totalAmount!,
                    isTotal: true,
                  ),
                  Align(
                    alignment: Alignment.centerRight,
                    child: TextButton.icon(
                      onPressed: isLoading ? null : onRetry,
                      icon: const Icon(Icons.refresh),
                      label: Text(l10n.receiptRefreshAmount),
                    ),
                  ),
                ],
              ),
            ),
          )
        else if (type.isOtaGale &&
            canEnterBaseAmount &&
            requiresManualAmount) ...[
          Text(
            l10n.receiptManualAmountInfo,
            style: TextStyle(color: Theme.of(context).colorScheme.secondary),
          ),
          if (manualEstimate != null) ...[
            const SizedBox(height: 8),
            Text(
              l10n.receiptManualEstimateInfo,
              style: Theme.of(context).textTheme.bodySmall,
            ),
            _AmountLine(
              label: l10n.receiptBaseAmount,
              amount: manualEstimate.baseAmount,
            ),
          ],
          if (configuredParvanaFeeAmount != null)
            _AmountLine(
              label: l10n.receiptParvanaFee,
              amount: configuredParvanaFeeAmount!,
            ),
          if (manualEstimate != null && configuredParvanaFeeAmount != null) ...[
            const Divider(height: 20),
            _AmountLine(
              label: l10n.receiptTotalAmount,
              amount:
                  manualEstimate.baseAmount +
                  (manualEstimate.taxCents * 2 / 100) +
                  configuredParvanaFeeAmount!,
              isTotal: true,
            ),
          ],
          if (errorMessage != null) ...[
            Text(
              errorMessage!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
            Align(
              alignment: AlignmentDirectional.centerEnd,
              child: TextButton.icon(
                onPressed: onRetry,
                icon: const Icon(Icons.refresh),
                label: Text(l10n.retry),
              ),
            ),
          ],
        ] else if (errorMessage != null) ...[
          Text(
            errorMessage!,
            style: TextStyle(color: Theme.of(context).colorScheme.error),
          ),
          Align(
            alignment: AlignmentDirectional.centerEnd,
            child: TextButton.icon(
              onPressed: onRetry,
              icon: const Icon(Icons.refresh),
              label: Text(l10n.retry),
            ),
          ),
        ] else if (type.isPheriParvana)
          const Padding(
            padding: EdgeInsets.symmetric(vertical: 8),
            child: _PheriDetailsPrompt(),
          ),
        const SizedBox(height: 12),
      ],
    );
  }
}

int _taxCents(double baseAmount) {
  final numerator = (baseAmount * 100).round() * 9;
  final wholeCents = numerator ~/ 100;
  final remainder = numerator % 100;
  final roundsUp = remainder > 50 || (remainder == 50 && wholeCents.isOdd);
  return wholeCents + (roundsUp ? 1 : 0);
}

class _PheriDetailsPrompt extends StatelessWidget {
  const _PheriDetailsPrompt();

  @override
  Widget build(BuildContext context) =>
      Text(AppLocalizations.of(context)!.receiptPheriDetailsPrompt);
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
