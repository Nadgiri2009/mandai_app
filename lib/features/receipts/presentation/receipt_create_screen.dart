import 'dart:async';
import 'dart:convert';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:razorpay_flutter/razorpay_flutter.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/idempotency_key.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../markets/application/market_providers.dart';
import '../../markets/data/market_repository.dart';
import '../application/receipt_providers.dart';
import '../data/receipt_repository.dart';
import '../data/receipt_type_repository.dart';
import 'receipt_amount_section.dart';

const _defaultPheriBaseAmount = 4100.0;
const _pheriBusinessTypes = [
  'Vegetables',
  'Fruits',
  'Food grains',
  'Other goods',
];

DateTime _financialYearStart(DateTime date) =>
    DateTime(date.month >= 4 ? date.year : date.year - 1, 4, 1);

DateTime _financialYearEnd(DateTime start) => DateTime(start.year + 1, 3, 31);

class ReceiptCreateScreen extends ConsumerStatefulWidget {
  const ReceiptCreateScreen({super.key});

  @override
  ConsumerState<ReceiptCreateScreen> createState() =>
      _ReceiptCreateScreenState();
}

class _ReceiptCreateScreenState extends ConsumerState<ReceiptCreateScreen> {
  final _formKey = GlobalKey<FormState>();
  final _customerName = TextEditingController();
  final _customerMobile = TextEditingController();
  final _propertyNumber = TextEditingController();
  final _baseAmount = TextEditingController();
  final _address = TextEditingController();
  final _particulars = TextEditingController(text: 'Feri Parvana Fee');
  late final Razorpay _razorpay;
  Timer? _quoteDebounce;
  int? _marketId;
  int? _receiptTypeId;
  String? _businessType;
  DateTime? _licenseValidFrom;
  ReceiptQuote? _quote;
  var _quoteLoading = false;
  String? _quoteError;
  var _canEnterBaseAmount = false;
  var _requiresManualAmount = false;
  double? _liveParvanaFeeAmount;
  var _quoteRequestId = 0;
  ReceiptDraft? _pendingDraft;
  var _busy = false;
  String? _errorMessage;
  String? _cashRequestFingerprint;
  String? _cashIdempotencyKey;
  String? _paymentOrderRequestFingerprint;
  String? _paymentOrderIdempotencyKey;

  @override
  void initState() {
    super.initState();
    _razorpay = Razorpay();
    _razorpay.on(Razorpay.EVENT_PAYMENT_SUCCESS, _onPaymentSuccess);
    _razorpay.on(Razorpay.EVENT_PAYMENT_ERROR, _onPaymentFailure);
    _razorpay.on(Razorpay.EVENT_EXTERNAL_WALLET, _onExternalWallet);
  }

  @override
  void dispose() {
    _razorpay.clear();
    _customerName.dispose();
    _customerMobile.dispose();
    _propertyNumber.dispose();
    _baseAmount.dispose();
    _address.dispose();
    _particulars.dispose();
    _quoteDebounce?.cancel();
    super.dispose();
  }

  ReceiptType? _selectedType(List<ReceiptType> types) {
    for (final type in types) {
      if (type.receiptTypeId == _receiptTypeId) return type;
    }
    return null;
  }

  ReceiptDraft? _validatedDraft(List<Market> markets, List<ReceiptType> types) {
    if (!_formKey.currentState!.validate()) return null;
    if (_marketId == null ||
        !markets.any((market) => market.marketId == _marketId)) {
      setState(() => _errorMessage = 'Select an Market Name.');
      return null;
    }
    final type = _selectedType(types);
    if (type == null) {
      setState(() => _errorMessage = 'Select an available receipt type.');
      return null;
    }
    if (type.isPheriParvana && _licenseValidFrom == null) {
      setState(
        () => _errorMessage = 'Select the license start date for this receipt.',
      );
      return null;
    }
    return ReceiptDraft(
      marketId: _marketId!,
      receiptTypeId: type.receiptTypeId,
      customerMobile: _customerMobile.text.trim(),
      customerName: _customerName.text.trim(),
      propertyNumber: type.isOtaGale ? _propertyNumber.text.trim() : null,
      applicantAddress: _address.text.trim().isEmpty
          ? null
          : _address.text.trim(),
      businessType: _businessType,
      licenseValidFrom: _licenseValidFrom,
      particulars: type.isPheriParvana && _particulars.text.trim().isNotEmpty
          ? _particulars.text.trim()
          : null,
      baseAmount: double.parse(_baseAmount.text.trim()),
    );
  }

  String _idempotencyKeyFor(ReceiptDraft draft, {required bool paymentOrder}) {
    final fingerprint = jsonEncode(draft.toJson());
    if (paymentOrder) {
      if (_paymentOrderRequestFingerprint != fingerprint) {
        _paymentOrderRequestFingerprint = fingerprint;
        _paymentOrderIdempotencyKey = createIdempotencyKey();
      }
      return _paymentOrderIdempotencyKey!;
    }

    if (_cashRequestFingerprint != fingerprint) {
      _cashRequestFingerprint = fingerprint;
      _cashIdempotencyKey = createIdempotencyKey();
    }
    return _cashIdempotencyKey!;
  }

  ReceiptDraft? _quoteDraft(List<ReceiptType> types) {
    final marketId = _marketId;
    final type = _selectedType(types);
    if (marketId == null || type == null) return null;
    if (type.isPheriParvana &&
        (_address.text.trim().isEmpty ||
            _businessType == null ||
            _particulars.text.trim().isEmpty ||
            _licenseValidFrom == null)) {
      return null;
    }

    return ReceiptDraft(
      marketId: marketId,
      receiptTypeId: type.receiptTypeId,
      customerMobile: _customerMobile.text.trim(),
      customerName: _customerName.text.trim(),
      propertyNumber: type.isOtaGale ? _propertyNumber.text.trim() : null,
      applicantAddress: type.isPheriParvana ? _address.text.trim() : null,
      businessType: type.isPheriParvana ? _businessType : null,
      licenseValidFrom: type.isPheriParvana ? _licenseValidFrom : null,
      particulars: type.isPheriParvana ? _particulars.text.trim() : null,
      baseAmount: double.tryParse(_baseAmount.text.trim()),
    );
  }

  Future<void> _loadQuote(List<ReceiptType> types) async {
    _quoteDebounce?.cancel();
    final requestId = ++_quoteRequestId;
    final userCanManuallyPrice = _userCanManuallyPrice;
    final draft = _quoteDraft(types);
    if (draft == null) {
      if (!mounted) return;
      setState(() {
        _quote = null;
        _quoteLoading = false;
        _quoteError = null;
        _canEnterBaseAmount = false;
        _requiresManualAmount = false;
        _liveParvanaFeeAmount = null;
      });
      return;
    }

    setState(() {
      _quote = null;
      _quoteLoading = true;
      _quoteError = null;
    });
    try {
      final quote = await ref.read(receiptRepositoryProvider).quote(draft);
      if (!mounted || requestId != _quoteRequestId) return;
      setState(() {
        _quote = quote;
        _quoteLoading = false;
        _canEnterBaseAmount = quote.canEnterBaseAmount;
        _requiresManualAmount = quote.requiresManualAmount;
        _liveParvanaFeeAmount = quote.parvanaFeeAmount;
        if (_baseAmount.text.trim().isEmpty && quote.baseAmount != null) {
          _baseAmount.text = quote.baseAmount!.toStringAsFixed(2);
        }
      });
    } catch (error) {
      if (!mounted || requestId != _quoteRequestId) return;
      final manualRateUnavailable =
          error is ApiException &&
          error.code == 'rate_not_configured' &&
          userCanManuallyPrice;
      setState(() {
        _quote = null;
        _quoteLoading = false;
        if (manualRateUnavailable) {
          _canEnterBaseAmount = true;
          _requiresManualAmount = true;
        }
        if (error is ApiException && error.statusCode == 403) {
          _canEnterBaseAmount = false;
          _requiresManualAmount = false;
          _liveParvanaFeeAmount = null;
        }
        _quoteError = manualRateUnavailable
            ? draft.baseAmount == null
                  ? null
                  : AppLocalizations.of(context)!.receiptManualQuoteUnavailable
            : error is ApiException
            ? switch (error.code) {
                'rate_not_configured' => AppLocalizations.of(
                  context,
                )!.receiptRateNotConfigured,
                'manual_pricing_forbidden' => AppLocalizations.of(
                  context,
                )!.receiptManualPricingForbidden,
                _ => error.message,
              }
            : 'Could not load the configured amount.';
      });
    }
  }

  void _scheduleQuoteRefresh(List<ReceiptType> types) {
    _quoteDebounce?.cancel();
    _quoteRequestId++;
    setState(() {
      _quote = null;
      _quoteLoading = false;
      _quoteError = null;
    });
    final amount = double.tryParse(_baseAmount.text.trim());
    if (amount == null || amount <= 0) return;
    _quoteDebounce = Timer(
      const Duration(milliseconds: 200),
      () => _loadQuote(types),
    );
  }

  void _onMarketChanged(int? marketId, List<ReceiptType> types) {
    _quoteDebounce?.cancel();
    _quoteRequestId++;
    final selectedType = _selectedType(types);
    setState(() {
      _marketId = marketId;
      _propertyNumber.clear();
      _baseAmount.text = selectedType?.isPheriParvana == true
          ? (selectedType!.fixedBaseAmount ?? _defaultPheriBaseAmount)
                .toStringAsFixed(2)
          : '';
      _quote = null;
      _quoteLoading = false;
      _quoteError = null;
      _canEnterBaseAmount = false;
      _requiresManualAmount = false;
      _liveParvanaFeeAmount = null;
    });
    _loadQuote(types);
  }

  void _onReceiptTypeChanged(int? receiptTypeId, List<ReceiptType> types) {
    _quoteDebounce?.cancel();
    _quoteRequestId++;
    ReceiptType? type;
    for (final item in types) {
      if (item.receiptTypeId == receiptTypeId) {
        type = item;
        break;
      }
    }
    setState(() {
      _receiptTypeId = receiptTypeId;
      _propertyNumber.clear();
      _baseAmount.text = type?.isPheriParvana == true
          ? (type!.fixedBaseAmount ?? _defaultPheriBaseAmount).toStringAsFixed(
              2,
            )
          : '';
      _address.clear();
      _businessType = null;
      _particulars.text = type?.isPheriParvana == true
          ? 'Feri Parvana Fee'
          : '';
      _licenseValidFrom = type?.isPheriParvana == true
          ? _financialYearStart(DateTime.now())
          : null;
      _quote = null;
      _quoteLoading = false;
      _quoteError = null;
    });
    _loadQuote(types);
  }

  Future<void> _previewAndChoosePayment(
    List<Market> markets,
    List<ReceiptType> types,
  ) async {
    if (_busy) return;
    final draft = _validatedDraft(markets, types);
    if (draft == null) return;
    setState(() {
      _busy = true;
      _errorMessage = null;
    });
    try {
      final quote = await ref.read(receiptRepositoryProvider).quote(draft);
      if (!mounted) return;
      if (!quote.hasCompleteBreakdown) {
        throw ApiException('The server did not return a complete price quote.');
      }
      setState(() => _busy = false);
      final selectedType = _selectedType(types)!;
      final method = await showModalBottomSheet<String>(
        context: context,
        isScrollControlled: true,
        builder: (context) => _QuoteSheet(
          quote: quote,
          primaryAmountLabel: selectedType.isPheriParvana
              ? AppLocalizations.of(context)!.receiptPheriMainAmount
              : selectedType.isOtaGale
              ? selectedType.typeName.trim().toLowerCase() == 'ota'
                    ? AppLocalizations.of(context)!.receiptOtaAmount
                    : AppLocalizations.of(context)!.receiptGaleAmount
              : AppLocalizations.of(context)!.receiptBaseAmount,
          showParvanaFee: !selectedType.isPheriParvana,
        ),
      );
      if (method == null || !mounted) return;
      setState(() {
        _busy = true;
        _pendingDraft = draft;
      });
      if (method == 'Cash') {
        final idempotencyKey = _idempotencyKeyFor(draft, paymentOrder: false);
        final created = await ref
            .read(receiptRepositoryProvider)
            .createCash(draft, idempotencyKey: idempotencyKey);
        if (mounted) context.go('/receipts/${created.receiptId}');
      } else {
        final idempotencyKey = _idempotencyKeyFor(draft, paymentOrder: true);
        final order = await ref
            .read(paymentRepositoryProvider)
            .createOrder(draft, idempotencyKey: idempotencyKey);
        if (!mounted) return;
        _openRazorpayCheckout({
          'key': order.keyId,
          'amount': order.amountInPaise,
          'currency': order.currency,
          'order_id': order.orderId,
          'name': 'Mandai Management',
          'description': 'Receipt payment',
          'prefill': {
            'contact': draft.customerMobile,
            'name': draft.customerName,
          },
        });
      }
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _busy = false;
        _errorMessage = error is ApiException
            ? error.message
            : 'Could not continue with this receipt.';
      });
    }
  }

  Future<void> _onPaymentSuccess(PaymentSuccessResponse response) async {
    if (_busy && _pendingDraft == null) return;
    final orderId = response.orderId;
    final paymentId = response.paymentId;
    final signature = response.signature;
    if (orderId == null ||
        paymentId == null ||
        signature == null ||
        signature.isEmpty) {
      _setPaymentError(
        'Payment response was incomplete; the server must verify it.',
      );
      return;
    }
    setState(() => _busy = true);
    try {
      final receipt = await ref
          .read(paymentRepositoryProvider)
          .verifyPayment(
            orderId: orderId,
            paymentId: paymentId,
            signature: signature,
          );
      if (mounted) context.go('/receipts/${receipt.receiptId}');
    } catch (error) {
      _setPaymentError(
        error is ApiException ? error.message : 'Payment verification is pending. Do not retry the payment until its status is confirmed.',
      );
    }
  }

  void _onPaymentFailure(PaymentFailureResponse response) {
    final details = response.message?.trim();
    _setPaymentError(
      details == null || details.isEmpty
          ? 'Payment was not completed. No receipt is marked paid.'
          : 'Payment was not completed: $details',
    );
  }

  void _onExternalWallet(ExternalWalletResponse response) {
    _setPaymentError(
      'External wallet selected: ${response.walletName ?? 'unknown'}. '
      'Complete verification with the server before a receipt is issued.',
    );
  }

  void _setPaymentError(String message) {
    if (!mounted) return;
    setState(() {
      _busy = false;
      _errorMessage = message;
    });
  }

  void _openRazorpayCheckout(Map<String, dynamic> options) {
    runZonedGuarded<void>(() => _razorpay.open(options), (error, stackTrace) {
      debugPrint('Razorpay checkout launch failed: $error\n$stackTrace');
      _setPaymentError(
        'Razorpay checkout could not open. The order is pending; '
        'verify its status before trying again.',
      );
    });
  }

  bool get _userCanManuallyPrice {
    final role = ref.read(authControllerProvider).asData?.value?.user.role;
    return role == 'Admin' || role == 'SuperAdmin' || role == 'Market Officer';
  }

  @override
  Widget build(BuildContext context) {
    final marketState = ref.watch(marketListProvider);
    final receiptTypeState = ref.watch(receiptTypeListProvider);
    final session = ref.watch(authControllerProvider).asData?.value;

    return Scaffold(
      appBar: AppBar(title: const Text('Create receipt')),
      body: SafeArea(
        child: marketState.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (error, stackTrace) => _LoadError(
            message: error is ApiException
                ? error.message
                : 'Could not load Market Names.',
            retry: () => ref.invalidate(marketListProvider),
          ),
          data: (marketPage) => receiptTypeState.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (error, stackTrace) => _LoadError(
              message: error is ApiException
                  ? error.message
                  : 'Could not load available receipt types.',
              retry: () => ref.invalidate(receiptTypeListProvider),
            ),
            data: (types) {
              final markets = marketPage;
              final availableMarkets = markets
                  .where((market) => market.isActive)
                  .toList(growable: false);
              final availableTypes = types;
              final currentType = _selectedType(availableTypes);
              final isPheri = currentType?.isPheriParvana ?? false;
              final assignedMarketIds =
                  session?.user.assignedMarkets
                      .map((e) => e.marketId)
                      .toSet() ??
                  const <int>{};
              final requiresMarketAssignment =
                  session?.user.role == 'Market Officer';
              final userCanChooseAnyMarket =
                  session?.user.role == 'SuperAdmin' ||
                  session?.user.role == 'Admin';
              final visibleMarkets = requiresMarketAssignment
                  ? availableMarkets
                        .where(
                          (market) =>
                              assignedMarketIds.contains(market.marketId),
                        )
                        .toList(growable: false)
                  : availableMarkets;
              if (_marketId != null &&
                  !visibleMarkets.any(
                    (market) => market.marketId == _marketId,
                  )) {
                _marketId = null;
              }
              if (_receiptTypeId != null &&
                  !availableTypes.any(
                    (type) => type.receiptTypeId == _receiptTypeId,
                  )) {
                _receiptTypeId = null;
              }
              final requiresQuote = currentType?.isOtaGale == true || isPheri;
              final enteredAmount = double.tryParse(_baseAmount.text.trim());
              final quotedAmount = _quote?.baseAmount;
              final quoteMatchesAmount =
                  quotedAmount != null &&
                  _quote?.totalAmount != null &&
                  enteredAmount != null &&
                  enteredAmount == quotedAmount;

              return LayoutBuilder(
                builder: (context, constraints) {
                  final content = Form(
                    key: _formKey,
                    child: ListView(
                      keyboardDismissBehavior:
                          ScrollViewKeyboardDismissBehavior.onDrag,
                      padding: const EdgeInsets.all(16),
                      children: [
                        DropdownButtonFormField<int>(
                          key: const Key('receipt-market-dropdown'),
                          initialValue: _marketId,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Market Name *',
                          ),
                          items: visibleMarkets
                              .map(
                                (market) => DropdownMenuItem(
                                  value: market.marketId,
                                  child: Text(
                                    market.marketName,
                                    overflow: TextOverflow.ellipsis,
                                  ),
                                ),
                              )
                              .toList(),
                          validator: (value) =>
                              value == null ? 'Select a market.' : null,
                          onChanged: _busy
                              ? null
                              : (value) =>
                                    _onMarketChanged(value, availableTypes),
                        ),
                        const SizedBox(height: 12),
                        DropdownButtonFormField<int>(
                          key: const Key('receipt-type-dropdown'),
                          initialValue: _receiptTypeId,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Receipt type *',
                          ),
                          items: availableTypes
                              .map(
                                (type) => DropdownMenuItem(
                                  value: type.receiptTypeId,
                                  child: Text(
                                    type.typeName,
                                    overflow: TextOverflow.ellipsis,
                                  ),
                                ),
                              )
                              .toList(),
                          validator: (value) =>
                              value == null ? 'Select a receipt type.' : null,
                          onChanged: _busy
                              ? null
                              : (value) => _onReceiptTypeChanged(
                                  value,
                                  availableTypes,
                                ),
                        ),
                        const SizedBox(height: 12),
                        if (currentType != null &&
                            (currentType.isOtaGale ||
                                currentType.isPheriParvana))
                          ReceiptAmountSection(
                            type: currentType,
                            controller: _baseAmount,
                            quote: _quote,
                            isLoading: _quoteLoading,
                            errorMessage: _quoteError,
                            baseAmountEditable: currentType.isOtaGale
                                ? _canEnterBaseAmount || userCanChooseAnyMarket
                                : userCanChooseAnyMarket,
                            canEnterBaseAmount:
                                _canEnterBaseAmount || userCanChooseAnyMarket,
                            requiresManualAmount:
                                _requiresManualAmount ||
                                (userCanChooseAnyMarket &&
                                    _quoteError == null &&
                                    _quote == null),
                            configuredParvanaFeeAmount: _liveParvanaFeeAmount,
                            onAmountChanged: (_) =>
                                _scheduleQuoteRefresh(availableTypes),
                            onRetry: () => _loadQuote(availableTypes),
                          ),
                        if (currentType?.isOtaGale == true)
                          TextFormField(
                            key: const Key('receipt-property-number'),
                            controller: _propertyNumber,
                            maxLength: 30,
                            textCapitalization: TextCapitalization.characters,
                            decoration: InputDecoration(
                              labelText:
                                  '${currentType!.typeName.trim().toLowerCase() == 'ota' ? 'OTA' : 'Gale'} identification number *',
                            ),
                            validator: (value) => value?.trim().isEmpty ?? true
                                ? 'Enter the OTA or Gale identification number.'
                                : null,
                          ),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _customerName,
                          textCapitalization: TextCapitalization.words,
                          maxLength: 100,
                          decoration: const InputDecoration(
                            labelText: 'Customer name *',
                          ),
                          validator: (value) {
                            final name = value?.trim() ?? '';
                            if (name.length < 2) {
                              return 'Enter the customer name.';
                            }
                            return null;
                          },
                        ),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _customerMobile,
                          keyboardType: TextInputType.phone,
                          maxLength: 10,
                          decoration: const InputDecoration(
                            labelText: 'Registered mobile number *',
                          ),
                          validator: (value) {
                            if (!RegExp(r'^[6-9]\d{9}$')
                                .hasMatch(value?.trim() ?? '')) {
                              return 'Enter a valid 10-digit mobile number.';
                            }
                            return null;
                          },
                        ),
                        const SizedBox(height: 12),
                        if (isPheri) ...[
                          TextFormField(
                            key: const Key('receipt-applicant-address'),
                            controller: _address,
                            maxLength: 250,
                            maxLines: 2,
                            decoration: const InputDecoration(
                              labelText: 'Applicant address *',
                            ),
                            validator: (value) =>
                                isPheri && (value?.trim().isEmpty ?? true)
                                ? 'Enter the applicant address.'
                                : null,
                            onChanged: (_) =>
                                _scheduleQuoteRefresh(availableTypes),
                          ),
                          const SizedBox(height: 12),
                          DropdownButtonFormField<String>(
                            key: const Key('receipt-business-type-dropdown'),
                            initialValue: _businessType,
                            isExpanded: true,
                            decoration: const InputDecoration(
                              labelText: 'Business / goods type *',
                            ),
                            items: _pheriBusinessTypes
                                .map(
                                  (type) => DropdownMenuItem(
                                    value: type,
                                    child: Text(type),
                                  ),
                                )
                                .toList(),
                            validator: (value) => value == null
                                ? 'Select the business or goods type.'
                                : null,
                            onChanged: _busy
                                ? null
                                : (value) {
                                    setState(() => _businessType = value);
                                    _scheduleQuoteRefresh(availableTypes);
                                  },
                          ),
                          const SizedBox(height: 12),
                          TextFormField(
                            key: const Key('receipt-particulars'),
                            controller: _particulars,
                            maxLength: 300,
                            decoration: const InputDecoration(
                              labelText: 'Particulars *',
                            ),
                            validator: (value) => value?.trim().isEmpty ?? true
                                ? 'Enter the receipt particulars.'
                                : null,
                            onChanged: (_) =>
                                _scheduleQuoteRefresh(availableTypes),
                          ),
                          const SizedBox(height: 12),
                          TextFormField(
                            key: const Key('receipt-license-valid-from'),
                            initialValue: _licenseValidFrom == null
                                ? ''
                                : MaterialLocalizations.of(context)
                                      .formatMediumDate(_licenseValidFrom!),
                            readOnly: true,
                            decoration: const InputDecoration(
                              labelText: 'License valid from',
                            ),
                          ),
                          const SizedBox(height: 12),
                          TextFormField(
                            key: const Key('receipt-license-valid-to'),
                            initialValue: _licenseValidFrom == null
                                ? ''
                                : MaterialLocalizations.of(context)
                                      .formatMediumDate(
                                        _financialYearEnd(_licenseValidFrom!),
                                      ),
                            readOnly: true,
                            decoration: const InputDecoration(
                              labelText: 'License valid to',
                            ),
                          ),
                        ],
                        const SizedBox(height: 12),
                        if (_errorMessage != null) ...[
                          const SizedBox(height: 8),
                          Text(
                            _errorMessage!,
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.error,
                            ),
                          ),
                        ],
                        const SizedBox(height: 16),
                        FilledButton.icon(
                          onPressed:
                              _busy || (requiresQuote && !quoteMatchesAmount)
                              ? null
                              : () => _previewAndChoosePayment(
                                  visibleMarkets,
                                  availableTypes,
                                ),
                          icon: _busy
                              ? const SizedBox(
                                  width: 18,
                                  height: 18,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                  ),
                                )
                              : const Icon(Icons.receipt_long),
                          label: Text(_busy ? 'Please wait…' : 'Make Payment'),
                        ),
                      ],
                    ),
                  );
                  if (constraints.maxWidth >= 820) {
                    return Center(
                      child: ConstrainedBox(
                        constraints: const BoxConstraints(maxWidth: 760),
                        child: content,
                      ),
                    );
                  }
                  return content;
                },
              );
            },
          ),
        ),
      ),
    );
  }
}

class _QuoteSheet extends StatelessWidget {
  const _QuoteSheet({
    required this.quote,
    required this.primaryAmountLabel,
    required this.showParvanaFee,
  });

  final ReceiptQuote quote;
  final String primaryAmountLabel;
  final bool showParvanaFee;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String money(double value) => '₹${value.toStringAsFixed(2)}';
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(20, 20, 20, 24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              l10n.receiptServerCalculatedAmount,
              style: Theme.of(context).textTheme.titleLarge,
            ),
            const SizedBox(height: 12),
            _QuoteLine(
              label: primaryAmountLabel,
              value: money(quote.baseAmount!),
            ),
            _QuoteLine(
              label: l10n.receiptCgst,
              value: money(quote.cgstAmount!),
            ),
            _QuoteLine(
              label: l10n.receiptSgst,
              value: money(quote.sgstAmount!),
            ),
            if (showParvanaFee)
              _QuoteLine(
                label: l10n.receiptParvanaFee,
                value: money(quote.parvanaFeeAmount),
              ),
            const Divider(height: 24),
            _QuoteLine(
              label: l10n.receiptTotalAmount,
              value: money(quote.totalAmount!),
              bold: true,
            ),
            const SizedBox(height: 4),
            Text(l10n.receiptFinancialYear(quote.financialYear)),
            const SizedBox(height: 16),
            FilledButton.icon(
              onPressed: () => Navigator.pop(context, 'Cash'),
              icon: const Icon(Icons.payments_outlined),
              label: const Text('Record cash payment'),
            ),
            const SizedBox(height: 8),
            OutlinedButton.icon(
              onPressed: () => Navigator.pop(context, 'Online'),
              icon: const Icon(Icons.credit_card),
              label: const Text('Pay online'),
            ),
          ],
        ),
      ),
    );
  }
}

class _QuoteLine extends StatelessWidget {
  const _QuoteLine({
    required this.label,
    required this.value,
    this.bold = false,
  });

  final String label;
  final String value;
  final bool bold;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 4),
    child: Row(
      children: [
        Expanded(
          child: Text(
            label,
            style: TextStyle(fontWeight: bold ? FontWeight.w700 : null),
          ),
        ),
        Text(
          value,
          style: TextStyle(fontWeight: bold ? FontWeight.w700 : null),
        ),
      ],
    ),
  );
}

class _LoadError extends StatelessWidget {
  const _LoadError({required this.message, required this.retry});

  final String message;
  final VoidCallback retry;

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
            onPressed: retry,
            child: Text(AppLocalizations.of(context)!.retry),
          ),
        ],
      ),
    ),
  );
}
