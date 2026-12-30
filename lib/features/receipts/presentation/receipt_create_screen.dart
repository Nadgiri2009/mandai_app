import 'dart:async';
import 'dart:convert';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';
import 'package:razorpay_flutter/razorpay_flutter.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/idempotency_key.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../markets/application/market_providers.dart';
import '../../markets/data/market_repository.dart';
import '../../customers/data/customer_repository.dart';
import '../data/receipt_master_repository.dart';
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
  final _ptnNumber = TextEditingController();
  final _customerName = TextEditingController();
  final _customerMobile = TextEditingController();
  final _propertyNumber = TextEditingController();
  final _galeNumber = TextEditingController();
  final _mappedBusinessType = TextEditingController();
  final _baseAmount = TextEditingController();
  final _address = TextEditingController();
  final _particulars = TextEditingController(text: 'Feri Parvana Fee');
  final _gstin = TextEditingController();
  final _bankAccountNumber = TextEditingController();
  final _accountHolderName = TextEditingController();
  final _ifscCode = TextEditingController();
  final _branch = TextEditingController();
  final _galeLocation = TextEditingController();
  final _galeOwner = TextEditingController();
  final _ownerAddress = TextEditingController();
  final _ownerMobileNumber = TextEditingController();
  final _ownerPermanentLocation = TextEditingController();
  final _rentType = TextEditingController();
  final _rentAmount = TextEditingController();
  late final Razorpay _razorpay;
  Timer? _quoteDebounce;
  Timer? _customerLookupDebounce;
  int? _marketId;
  int? _receiptTypeId;
  int? _pethId;
  int? _zoneId;
  String _pethQuery = '';
  String? _businessType;
  String? _gstRegistered;
  DateTime? _licenseValidFrom;
  ReceiptQuote? _quote;
  var _quoteLoading = false;
  String? _quoteError;
  var _canEnterBaseAmount = false;
  var _requiresManualAmount = false;
  double? _liveParvanaFeeAmount;
  var _quoteRequestId = 0;
  var _customerLookupRequestId = 0;
  var _customerLookupLoading = false;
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
    _ptnNumber.dispose();
    _customerName.dispose();
    _customerMobile.dispose();
    _propertyNumber.dispose();
    _galeNumber.dispose();
    _mappedBusinessType.dispose();
    _baseAmount.dispose();
    _address.dispose();
    _particulars.dispose();
    _gstin.dispose();
    _bankAccountNumber.dispose();
    _accountHolderName.dispose();
    _ifscCode.dispose();
    _branch.dispose();
    _galeLocation.dispose();
    _galeOwner.dispose();
    _ownerAddress.dispose();
    _ownerMobileNumber.dispose();
    _ownerPermanentLocation.dispose();
    _rentType.dispose();
    _rentAmount.dispose();
    _quoteDebounce?.cancel();
    _customerLookupDebounce?.cancel();
    super.dispose();
  }

  ReceiptType? _selectedType(List<ReceiptType> types) {
    for (final type in types) {
      if (type.receiptTypeId == _receiptTypeId) return type;
    }
    return null;
  }

  ReceiptDraft? _validatedDraft(
    List<Market> markets,
    List<ReceiptType> types,
    List<Peth> peths,
    List<Zone> zones,
  ) {
    if (!_formKey.currentState!.validate()) return null;
    final strings = AppLocalizations.of(context)!;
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
    if (_pethId == null || !peths.any((peth) => peth.pethId == _pethId)) {
      setState(() => _errorMessage = strings.receiptPethRequired);
      return null;
    }
    if (_zoneId != null && !zones.any((zone) => zone.zoneId == _zoneId)) {
      setState(() => _errorMessage = strings.receiptZoneInvalid);
      return null;
    }
    return ReceiptDraft(
      marketId: _marketId!,
      receiptTypeId: type.receiptTypeId,
      customerMobile: _customerMobile.text.trim(),
      customerName: _customerName.text.trim(),
      propertyNumber: type.isOtaGale ? _propertyNumber.text.trim() : null,
      pethId: _pethId,
      zoneId: _zoneId,
      applicantAddress: _address.text.trim().isEmpty
          ? null
          : _address.text.trim(),
      businessType: _businessType,
      licenseValidFrom: _licenseValidFrom,
      particulars: type.isPheriParvana && _particulars.text.trim().isNotEmpty
          ? _particulars.text.trim()
          : null,
      baseAmount: double.parse(_baseAmount.text.trim()),
      ptnNumber: _ptnNumber.text.trim().isEmpty ? null : _ptnNumber.text.trim(),
      gstRegistered: _gstRegistered == null ? null : _gstRegistered == 'Yes',
      gstin: _gstin.text.trim(),
      bankAccountNumber: _bankAccountNumber.text.trim(),
      accountHolderName: _accountHolderName.text.trim(),
      ifscCode: _ifscCode.text.trim(),
      branch: _branch.text.trim(),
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
    if (marketId == null || type == null || _pethId == null) return null;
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
      pethId: _pethId,
      zoneId: _zoneId,
      applicantAddress: type.isPheriParvana ? _address.text.trim() : null,
      businessType: type.isPheriParvana ? _businessType : null,
      licenseValidFrom: type.isPheriParvana ? _licenseValidFrom : null,
      particulars: type.isPheriParvana ? _particulars.text.trim() : null,
      baseAmount: double.tryParse(_baseAmount.text.trim()),
      ptnNumber: _ptnNumber.text.trim().isEmpty ? null : _ptnNumber.text.trim(),
    );
  }

  void _scheduleCustomerLookup(List<ReceiptType> types) {
    _customerLookupDebounce?.cancel();
    final ptn = _ptnNumber.text.trim();
    ++_customerLookupRequestId;
    if (_customerLookupLoading) {
      setState(() => _customerLookupLoading = false);
    }
    if (ptn.length < 3) return;
    _customerLookupDebounce = Timer(
      const Duration(milliseconds: 450),
      () => _lookupCustomer(types),
    );
  }

  Future<void> _lookupCustomer(List<ReceiptType> types) async {
    final ptn = _ptnNumber.text.trim();
    final marketId = _marketId;
    if (ptn.length < 3) return;
    final requestId = ++_customerLookupRequestId;
    setState(() {
      _customerLookupLoading = true;
      _errorMessage = null;
    });
    try {
      final matches = await ref
          .read(customerRepositoryProvider)
          .lookupByPtn(ptn, marketId: marketId);
      if (!mounted || requestId != _customerLookupRequestId) return;
      final selectedType = _selectedType(types);
      final sourceType = selectedType?.typeName.trim().toLowerCase();
      String? nonEmpty(String? value) {
        final normalized = value?.trim();
        return normalized == null || normalized.isEmpty ? null : normalized;
      }

      if (matches.isEmpty) {
        setState(() {
          _customerLookupLoading = false;
          _errorMessage = AppLocalizations.of(context)!
              .receiptCustomerLookupNotFound;
        });
        return;
      }
      if (matches.any(
        (entry) =>
            entry.isAmbiguous ||
            entry.propertyMatchCount > 1 ||
            entry.identityMatchCount > 1,
      )) {
        setState(() {
          _customerLookupLoading = false;
          _errorMessage = AppLocalizations.of(context)!
              .receiptCustomerLookupAmbiguous;
        });
        return;
      }

      var candidates = matches;
      if (sourceType != null) {
        candidates = matches
            .where(
              (entry) => entry.sourceType.trim().toLowerCase() == sourceType,
            )
            .toList();
        if (candidates.isEmpty) {
          setState(() {
            _customerLookupLoading = false;
            _errorMessage = AppLocalizations.of(context)!
                .receiptCustomerSourceMismatch;
          });
          return;
        }
      }
      if (marketId != null) {
        final marketCandidates = candidates
            .where((entry) => entry.marketId == marketId)
            .toList();
        if (marketCandidates.isNotEmpty) {
          candidates = marketCandidates;
        } else if (candidates.any((entry) => entry.marketId != null)) {
          setState(() {
            _customerLookupLoading = false;
            _errorMessage = AppLocalizations.of(context)!
                .receiptCustomerMarketMismatch;
          });
          return;
        }
      }
      final mappings = candidates
          .map(
            (entry) =>
                '${entry.customerId ?? ''}|${entry.propertyId ?? ''}|'
                '${entry.propertyNumber ?? ''}|${entry.marketId ?? ''}',
          )
          .toSet();
      if (mappings.length > 1) {
        setState(() {
          _customerLookupLoading = false;
          _errorMessage = AppLocalizations.of(context)!
              .receiptCustomerLookupAmbiguous;
        });
        return;
      }
      int lookupScore(CustomerLookup entry) {
        final hasReceiptNumber = sourceType == 'ota'
            ? nonEmpty(entry.otaNumber) != null
            : sourceType == 'gale'
            ? nonEmpty(entry.galeNumber) != null
            : false;
        return (entry.customerId == null ? 0 : 4) +
            (entry.propertyId == null ? 0 : 8) +
            (nonEmpty(entry.mobileNumber) == null ? 0 : 1) +
            (nonEmpty(entry.businessType) == null ? 0 : 1) +
            (nonEmpty(entry.marathiName) == null ? 0 : 1) +
            (hasReceiptNumber ? 2 : 0);
      }

      final customer = candidates.reduce(
        (best, candidate) =>
            lookupScore(candidate) > lookupScore(best) ? candidate : best,
      );
      final propertyNumber =
          nonEmpty(customer.propertyNumber) ??
          (sourceType == 'ota'
              ? nonEmpty(customer.otaNumber)
              : sourceType == 'gale'
              ? nonEmpty(customer.galeNumber)
              : null);
      final businessType = nonEmpty(customer.businessType);
      setState(() {
        _customerLookupLoading = false;
        if (customer.marathiName?.trim().isNotEmpty == true) {
          _customerName.text = customer.marathiName!.trim();
        }
        if (customer.mobileNumber?.trim().isNotEmpty == true) {
          _customerMobile.text = customer.mobileNumber!.trim();
        }
        if (propertyNumber != null) {
          _propertyNumber.text = propertyNumber;
        }
        _businessType = businessType;
        _galeNumber.text = customer.galeNumber?.trim() ?? '';
        _mappedBusinessType.text = businessType ?? '';
      });
      try {
        if (customer.propertyId == null && marketId == null) {
          _loadQuote(types);
          return;
        }
        final details = await ref
            .read(customerRepositoryProvider)
            .propertyDetails(
              propertyId: customer.propertyId,
              marketId: marketId,
              sourceNumber: propertyNumber,
            );
        if (!mounted || requestId != _customerLookupRequestId) return;
        setState(() {
          _gstRegistered = details.gstRegistered == null
              ? null
              : details.gstRegistered!
              ? 'Yes'
              : 'No';
          _gstin.text = details.gstin?.trim() ?? '';
          _bankAccountNumber.text = details.bankAccountNumber?.trim() ?? '';
          _accountHolderName.text = details.accountHolderName?.trim() ?? '';
          _ifscCode.text = details.ifscCode?.trim() ?? '';
          _branch.text = details.branch?.trim() ?? '';
          _galeLocation.text = details.galeLocation?.trim() ?? '';
          _galeOwner.text = details.galeOwner?.trim() ?? '';
          _ownerAddress.text = details.ownerAddress?.trim() ?? '';
          _ownerMobileNumber.text = details.ownerMobileNumber?.trim() ?? '';
          _ownerPermanentLocation.text =
              details.ownerPermanentLocation?.trim() ?? '';
          _rentType.text = details.rentType?.trim() ?? '';
          _rentAmount.text = details.rentAmount == null
              ? ''
              : details.rentAmount!.toStringAsFixed(2);
          _galeLocation.text = details.galeLocation?.trim() ?? '';
          _galeOwner.text = details.galeOwner?.trim() ?? '';
          _ownerAddress.text = details.ownerAddress?.trim() ?? '';
          _ownerMobileNumber.text = details.ownerMobileNumber?.trim() ?? '';
          _ownerPermanentLocation.text =
              details.ownerPermanentLocation?.trim() ?? '';
          _rentType.text = details.rentType?.trim() ?? '';
          _rentAmount.text = details.rentAmount == null
              ? ''
              : details.rentAmount!.toStringAsFixed(2);
          _galeLocation.text = details.galeLocation?.trim() ?? '';
          _galeOwner.text = details.galeOwner?.trim() ?? '';
          _ownerAddress.text = details.ownerAddress?.trim() ?? '';
          _ownerMobileNumber.text = details.ownerMobileNumber?.trim() ?? '';
          _ownerPermanentLocation.text =
              details.ownerPermanentLocation?.trim() ?? '';
          _rentType.text = details.rentType?.trim() ?? '';
          _rentAmount.text = details.rentAmount == null
              ? ''
              : details.rentAmount!.toStringAsFixed(2);
        });
      } on ApiException catch (error) {
        if (error.code != 'property_details_not_found') rethrow;
      }
      _loadQuote(types);
    } catch (error) {
      if (!mounted || requestId != _customerLookupRequestId) return;
      setState(() {
        _customerLookupLoading = false;
        _errorMessage = error is ApiException
            ? error.message
            : 'Could not load customer details for this PTN Number.';
      });
    }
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
      _galeNumber.clear();
      _mappedBusinessType.clear();
      _gstRegistered = null;
      _gstin.clear();
      _bankAccountNumber.clear();
      _accountHolderName.clear();
      _ifscCode.clear();
      _branch.clear();
      _galeLocation.clear();
      _galeOwner.clear();
      _ownerAddress.clear();
      _ownerMobileNumber.clear();
      _ownerPermanentLocation.clear();
      _rentType.clear();
      _rentAmount.clear();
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
    _scheduleCustomerLookup(types);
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
      _galeNumber.clear();
      _mappedBusinessType.clear();
      _gstRegistered = null;
      _gstin.clear();
      _bankAccountNumber.clear();
      _accountHolderName.clear();
      _ifscCode.clear();
      _branch.clear();
      _galeLocation.clear();
      _galeOwner.clear();
      _ownerAddress.clear();
      _ownerMobileNumber.clear();
      _ownerPermanentLocation.clear();
      _rentType.clear();
      _rentAmount.clear();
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
    _scheduleCustomerLookup(types);
  }

  Future<void> _previewAndChoosePayment(
    List<Market> markets,
    List<ReceiptType> types,
    List<Peth> peths,
    List<Zone> zones,
  ) async {
    if (_busy) return;
    final draft = _validatedDraft(markets, types, peths, zones);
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
      final choice = await showModalBottomSheet<_ReceiptPaymentChoice>(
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
      if (choice == null || !mounted) return;
      final paymentDraft = draft.withAmountReceived(choice.amountReceived);
      setState(() {
        _busy = true;
        _pendingDraft = paymentDraft;
      });
      if (choice.paymentMode == 'Cash') {
        final idempotencyKey = _idempotencyKeyFor(
          paymentDraft,
          paymentOrder: false,
        );
        final created = await ref
            .read(receiptRepositoryProvider)
            .createCash(paymentDraft, idempotencyKey: idempotencyKey);
        if (mounted) context.go('/receipts/${created.receiptId}');
      } else {
        final idempotencyKey = _idempotencyKeyFor(
          paymentDraft,
          paymentOrder: true,
        );
        final order = await ref
            .read(paymentRepositoryProvider)
            .createOrder(paymentDraft, idempotencyKey: idempotencyKey);
        if (!mounted) return;
        _openRazorpayCheckout({
          'key': order.keyId,
          'amount': order.amountInPaise,
          'currency': order.currency,
          'order_id': order.orderId,
          'name': 'Mandai Management',
          'description': 'Receipt payment',
          'prefill': {
            'contact': paymentDraft.customerMobile,
            'name': paymentDraft.customerName,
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
    final strings = AppLocalizations.of(context)!;
    final marketState = ref.watch(marketListProvider);
    final receiptTypeState = ref.watch(receiptTypeListProvider);
    final pethState = ref.watch(pethListProvider);
    final zoneState = ref.watch(zoneListProvider);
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
              final peths = pethState.asData?.value;
              final zones = zoneState.asData?.value;
              if (peths == null || zones == null) {
                if (pethState.hasError || zoneState.hasError) {
                  return _LoadError(
                    message: pethState.hasError
                        ? 'Could not load Peth master data.'
                        : 'Could not load Zone master data.',
                    retry: () {
                      ref.invalidate(pethListProvider);
                      ref.invalidate(zoneListProvider);
                    },
                  );
                }
                return const Center(child: CircularProgressIndicator());
              }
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
                    child: SingleChildScrollView(
                      keyboardDismissBehavior:
                          ScrollViewKeyboardDismissBehavior.onDrag,
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          TextFormField(
                            key: const Key('receipt-ptn-number'),
                            controller: _ptnNumber,
                            maxLength: 30,
                            textCapitalization: TextCapitalization.characters,
                            decoration: InputDecoration(
                              labelText: strings.receiptPtnNumber,
                              suffixIcon: _customerLookupLoading
                                  ? const Padding(
                                      padding: EdgeInsets.all(14),
                                      child: SizedBox(
                                        width: 18,
                                        height: 18,
                                        child: CircularProgressIndicator(
                                          strokeWidth: 2,
                                        ),
                                      ),
                                    )
                                  : IconButton(
                                      tooltip: strings.receiptLookupCustomer,
                                      onPressed: _busy
                                          ? null
                                          : () =>
                                                _lookupCustomer(availableTypes),
                                      icon: const Icon(Icons.search),
                                    ),
                            ),
                            onChanged: (_) {
                              setState(() {
                                _customerName.clear();
                                _customerMobile.clear();
                                _propertyNumber.clear();
                                _galeNumber.clear();
                                _mappedBusinessType.clear();
                                _gstRegistered = null;
                                _gstin.clear();
                                _bankAccountNumber.clear();
                                _accountHolderName.clear();
                                _ifscCode.clear();
                                _branch.clear();
                                _galeLocation.clear();
                                _galeOwner.clear();
                                _ownerAddress.clear();
                                _ownerMobileNumber.clear();
                                _ownerPermanentLocation.clear();
                                _rentType.clear();
                                _rentAmount.clear();
                                _businessType = null;
                                _quote = null;
                                _quoteLoading = false;
                                _quoteError = null;
                              });
                              _scheduleCustomerLookup(availableTypes);
                            },
                            onFieldSubmitted: (_) =>
                                _lookupCustomer(availableTypes),
                          ),
                          if (_customerLookupLoading)
                            const LinearProgressIndicator(),
                          if (_customerLookupLoading)
                            Text(strings.receiptCustomerLookupLoading),
                          const SizedBox(height: 12),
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
                                : (value) {
                                    _onReceiptTypeChanged(
                                      value,
                                      availableTypes,
                                    );
                                  },
                          ),
                          const SizedBox(height: 12),
                          TextField(
                            key: const Key('receipt-peth-search'),
                            decoration: InputDecoration(
                              labelText: strings.receiptFindPeth,
                              prefixIcon: Icon(Icons.search),
                            ),
                            onChanged: (value) =>
                                setState(() => _pethQuery = value.trim()),
                          ),
                          const SizedBox(height: 8),
                          DropdownButtonFormField<int>(
                            key: const Key('receipt-peth-dropdown'),
                            initialValue: _pethId,
                            isExpanded: true,
                            decoration: InputDecoration(
                              labelText: strings.receiptPeth,
                            ),
                            items: peths
                                .where(
                                  (peth) =>
                                      _pethQuery.isEmpty ||
                                      peth.nameMr.toLowerCase().contains(
                                        _pethQuery.toLowerCase(),
                                      ) ||
                                      peth.nameEn.toLowerCase().contains(
                                        _pethQuery.toLowerCase(),
                                      ),
                                )
                                .map(
                                  (peth) => DropdownMenuItem(
                                    value: peth.pethId,
                                    child: Text(
                                      '${peth.nameMr} (${peth.nameEn})',
                                      overflow: TextOverflow.ellipsis,
                                    ),
                                  ),
                                )
                                .toList(),
                            validator: (value) => value == null
                                ? strings.receiptPethRequired
                                : null,
                            onChanged: _busy
                                ? null
                                : (value) {
                                    setState(() => _pethId = value);
                                    _loadQuote(availableTypes);
                                  },
                          ),
                          const SizedBox(height: 12),
                          DropdownButtonFormField<int>(
                            key: const Key('receipt-zone-dropdown'),
                            initialValue: _zoneId,
                            isExpanded: true,
                            decoration: InputDecoration(
                              labelText: strings.receiptZoneOptional,
                            ),
                            items: [
                              DropdownMenuItem<int>(
                                value: null,
                                child: Text(strings.receiptNoZone),
                              ),
                              ...zones.map(
                                (zone) => DropdownMenuItem(
                                  value: zone.zoneId,
                                  child: Text(
                                    zone.nameMr?.trim().isNotEmpty == true
                                        ? '${zone.nameMr} / ${zone.name}'
                                        : zone.name,
                                    overflow: TextOverflow.ellipsis,
                                  ),
                                ),
                              ),
                            ],
                            onChanged: _busy
                                ? null
                                : (value) => setState(() => _zoneId = value),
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
                                  ? _canEnterBaseAmount ||
                                        userCanChooseAnyMarket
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
                              key: const Key('receipt-gale-number'),
                              controller: _galeNumber,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Gale Number (where mapped)',
                              ),
                            ),
                          if (currentType?.isOtaGale == true)
                            const SizedBox(height: 12),
                          if (currentType?.isOtaGale == true) ...[
                            const Text(
                              'Property Details',
                              style: TextStyle(fontWeight: FontWeight.w700),
                            ),
                            const SizedBox(height: 8),
                            TextFormField(
                              controller: _galeLocation,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Gale Location',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _galeOwner,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Gale Owner',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerAddress,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Owner Address',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerMobileNumber,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Owner Mobile Number',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerPermanentLocation,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Owner Permanent Location',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _rentType,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Rent Type',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _rentAmount,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Applicable Rent',
                              ),
                            ),
                            const SizedBox(height: 12),
                          ],
                          if (currentType?.isOtaGale == true) ...[
                            const Text(
                              'Property Details',
                              style: TextStyle(fontWeight: FontWeight.w700),
                            ),
                            const SizedBox(height: 8),
                            TextFormField(
                              controller: _galeLocation,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Gale Location',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _galeOwner,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Gale Owner',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerAddress,
                              readOnly: true,
                              maxLines: 2,
                              decoration: const InputDecoration(
                                labelText: 'Owner Address',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerMobileNumber,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Owner Mobile Number',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _ownerPermanentLocation,
                              readOnly: true,
                              maxLines: 2,
                              decoration: const InputDecoration(
                                labelText: 'Owner Permanent Location',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _rentType,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Rent Type',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: _rentAmount,
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Applicable Rent',
                              ),
                            ),
                            const SizedBox(height: 12),
                            const Text(
                              'GST & Bank Details',
                              style: TextStyle(fontWeight: FontWeight.w700),
                            ),
                            const SizedBox(height: 8),
                            DropdownButtonFormField<String>(
                              key: const Key('receipt-gst-registered'),
                              initialValue: _gstRegistered,
                              decoration: const InputDecoration(
                                labelText: 'GST Registered',
                              ),
                              items: const [
                                DropdownMenuItem<String>(
                                  value: null,
                                  child: Text('Select...'),
                                ),
                                DropdownMenuItem<String>(
                                  value: 'Yes',
                                  child: Text('Yes'),
                                ),
                                DropdownMenuItem<String>(
                                  value: 'No',
                                  child: Text('No'),
                                ),
                              ],
                              onChanged:
                                  _busy ||
                                      !(session?.user.permissions.contains(
                                            'Property.Sensitive.Manage',
                                          ) ??
                                          false)
                                  ? null
                                  : (value) =>
                                        setState(() => _gstRegistered = value),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              key: const Key('receipt-gstin'),
                              controller: _gstin,
                              readOnly:
                                  _busy ||
                                  !(session?.user.permissions.contains(
                                        'Property.Sensitive.Manage',
                                      ) ??
                                      false),
                              decoration: const InputDecoration(
                                labelText: 'GSTIN',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              key: const Key('receipt-bank-account'),
                              controller: _bankAccountNumber,
                              readOnly:
                                  _busy ||
                                  !(session?.user.permissions.contains(
                                        'Property.Sensitive.Manage',
                                      ) ??
                                      false),
                              decoration: const InputDecoration(
                                labelText: 'Bank Account Number',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              key: const Key('receipt-account-holder'),
                              controller: _accountHolderName,
                              readOnly:
                                  _busy ||
                                  !(session?.user.permissions.contains(
                                        'Property.Sensitive.Manage',
                                      ) ??
                                      false),
                              decoration: const InputDecoration(
                                labelText: 'Account Holder Name',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              key: const Key('receipt-ifsc-code'),
                              controller: _ifscCode,
                              readOnly:
                                  _busy ||
                                  !(session?.user.permissions.contains(
                                        'Property.Sensitive.Manage',
                                      ) ??
                                      false),
                              decoration: const InputDecoration(
                                labelText: 'IFSC Code',
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              key: const Key('receipt-branch'),
                              controller: _branch,
                              readOnly:
                                  _busy ||
                                  !(session?.user.permissions.contains(
                                        'Property.Sensitive.Manage',
                                      ) ??
                                      false),
                              decoration: const InputDecoration(
                                labelText: 'Branch',
                              ),
                            ),
                          ],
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
                              onChanged: (_) => _loadQuote(availableTypes),
                              validator: (value) =>
                                  value?.trim().isEmpty ?? true
                                  ? 'Enter the OTA or Gale identification number.'
                                  : null,
                            ),
                          if (currentType?.isOtaGale == true)
                            TextFormField(
                              key: const Key('receipt-employee-name'),
                              initialValue: session?.user.fullName ?? '',
                              readOnly: true,
                              decoration: const InputDecoration(
                                labelText: 'Employee Name',
                              ),
                            ),
                          const SizedBox(height: 12),
                          TextFormField(
                            key: const Key('receipt-customer-name'),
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
                            key: const Key('receipt-customer-mobile'),
                            controller: _customerMobile,
                            keyboardType: TextInputType.phone,
                            maxLength: 10,
                            decoration: const InputDecoration(
                              labelText: 'Registered mobile number *',
                            ),
                            onChanged: (_) => _loadQuote(availableTypes),
                            validator: (value) {
                              if (!RegExp(r'^[6-9]\d{9}$')
                                  .hasMatch(value?.trim() ?? '')) {
                                return 'Enter a valid 10-digit mobile number.';
                              }
                              return null;
                            },
                          ),
                          if (currentType?.isOtaGale == true)
                            TextFormField(
                              key: const Key('receipt-mapped-business-type'),
                              controller: _mappedBusinessType,
                              readOnly: true,
                              decoration: InputDecoration(
                                labelText: strings.receiptBusinessType,
                              ),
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
                              validator: (value) =>
                                  value?.trim().isEmpty ?? true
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
                          Card(
                            key: const Key('receipt-financial-summary'),
                            child: Padding(
                              padding: const EdgeInsets.all(16),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    strings.receiptFinancialSummaryTitle,
                                    style: Theme.of(context)
                                        .textTheme
                                        .titleMedium,
                                  ),
                                  const SizedBox(height: 8),
                                  _FinancialLine(
                                    label: strings.receiptPreviousAmount,
                                    amount: _quote?.previousAmount ?? 0,
                                  ),
                                  _FinancialLine(
                                    label: strings.receiptPreviousAmountPaid,
                                    amount: _quote?.previousAmountPaid ?? 0,
                                  ),
                                  _FinancialLine(
                                    label: strings.receiptPreviousOutstanding,
                                    amount:
                                        _quote?.previousOutstandingBalance ?? 0,
                                  ),
                                  _FinancialLine(
                                    label: strings.receiptCurrentAmount,
                                    amount:
                                        _quote?.currentAmount ??
                                        _quote?.totalAmount ??
                                        0,
                                  ),
                                  _FinancialLine(
                                    label: strings.receiptTotalPayable,
                                    amount:
                                        _quote?.totalPayableAmount ??
                                        _quote?.totalAmount ??
                                        0,
                                    bold: true,
                                  ),
                                ],
                              ),
                            ),
                          ),
                          const SizedBox(height: 16),
                          FilledButton.icon(
                            onPressed:
                                _busy ||
                                    (requiresQuote &&
                                        !quoteMatchesAmount &&
                                        _pethId != null)
                                ? null
                                : () => _previewAndChoosePayment(
                                    visibleMarkets,
                                    availableTypes,
                                    peths,
                                    zones,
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
                            label: Text(
                              _busy ? 'Please wait…' : 'Make Payment',
                            ),
                          ),
                        ],
                      ),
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

class _ReceiptPaymentChoice {
  const _ReceiptPaymentChoice(this.paymentMode, this.amountReceived);

  final String paymentMode;
  final double amountReceived;
}

class _QuoteSheet extends StatefulWidget {
  const _QuoteSheet({
    required this.quote,
    required this.primaryAmountLabel,
    required this.showParvanaFee,
  });

  final ReceiptQuote quote;
  final String primaryAmountLabel;
  final bool showParvanaFee;

  @override
  State<_QuoteSheet> createState() => _QuoteSheetState();
}

class _QuoteSheetState extends State<_QuoteSheet> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _amountReceived;

  double get _totalPayable =>
      widget.quote.totalPayableAmount ?? widget.quote.totalAmount!;

  @override
  void initState() {
    super.initState();
    _amountReceived = TextEditingController(
      text: _totalPayable.toStringAsFixed(2),
    );
  }

  @override
  void dispose() {
    _amountReceived.dispose();
    super.dispose();
  }

  void _selectPaymentMode(String paymentMode) {
    if (!_formKey.currentState!.validate()) return;
    Navigator.pop(
      context,
      _ReceiptPaymentChoice(
        paymentMode,
        double.parse(_amountReceived.text.trim()),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    String money(double value) => NumberFormat.currency(
      locale: 'en_IN',
      symbol: '₹',
      decimalDigits: 2,
    ).format(value);
    return SafeArea(
      child: Padding(
        padding: EdgeInsets.fromLTRB(
          20,
          20,
          20,
          24 + MediaQuery.viewInsetsOf(context).bottom,
        ),
        child: SingleChildScrollView(
          child: Form(
            key: _formKey,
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
                  label: widget.primaryAmountLabel,
                  value: money(widget.quote.baseAmount!),
                ),
                _QuoteLine(
                  label: l10n.receiptCgst,
                  value: money(widget.quote.cgstAmount!),
                ),
                _QuoteLine(
                  label: l10n.receiptSgst,
                  value: money(widget.quote.sgstAmount!),
                ),
                if (widget.showParvanaFee)
                  _QuoteLine(
                    label: l10n.receiptParvanaFee,
                    value: money(widget.quote.parvanaFeeAmount),
                  ),
                const Divider(height: 24),
                _QuoteLine(
                  label: l10n.receiptPreviousAmount,
                  value: money(widget.quote.previousAmount),
                ),
                _QuoteLine(
                  label: l10n.receiptPreviousAmountPaid,
                  value: money(widget.quote.previousAmountPaid),
                ),
                _QuoteLine(
                  label: l10n.receiptPreviousOutstanding,
                  value: money(widget.quote.previousOutstandingBalance),
                ),
                _QuoteLine(
                  label: l10n.receiptCurrentAmount,
                  value: money(
                    widget.quote.currentAmount ?? widget.quote.totalAmount!,
                  ),
                ),
                _QuoteLine(
                  label: l10n.receiptTotalPayable,
                  value: money(_totalPayable),
                  bold: true,
                ),
                const SizedBox(height: 12),
                TextFormField(
                  key: const Key('receipt-amount-received'),
                  controller: _amountReceived,
                  keyboardType: const TextInputType.numberWithOptions(
                    decimal: true,
                  ),
                  decoration: InputDecoration(
                    labelText: l10n.receiptAmountReceived,
                    prefixText: '₹ ',
                  ),
                  validator: (value) {
                    final amount = double.tryParse(value?.trim() ?? '');
                    if (amount == null ||
                        amount <= 0 ||
                        amount > _totalPayable ||
                        (amount * 100 - (amount * 100).round()).abs() > 0.001) {
                      return l10n.receiptAmountReceivedInvalid;
                    }
                    return null;
                  },
                  onChanged: (_) => setState(() {}),
                ),
                _QuoteLine(
                  label: l10n.receiptRemainingBalance,
                  value: money(
                    (_totalPayable -
                            (double.tryParse(_amountReceived.text.trim()) ?? 0))
                        .clamp(0, _totalPayable)
                        .toDouble(),
                  ),
                ),
                const SizedBox(height: 4),
                Text(l10n.receiptFinancialYear(widget.quote.financialYear)),
                const SizedBox(height: 16),
                FilledButton.icon(
                  onPressed: () => _selectPaymentMode('Cash'),
                  icon: const Icon(Icons.payments_outlined),
                  label: const Text('Record cash payment'),
                ),
                const SizedBox(height: 8),
                OutlinedButton.icon(
                  onPressed: () => _selectPaymentMode('Online'),
                  icon: const Icon(Icons.credit_card),
                  label: const Text('Pay online'),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _FinancialLine extends StatelessWidget {
  const _FinancialLine({
    required this.label,
    required this.amount,
    this.bold = false,
  });

  final String label;
  final double amount;
  final bool bold;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 3),
    child: Row(
      children: [
        Expanded(
          child: Text(
            label,
            style: TextStyle(fontWeight: bold ? FontWeight.w700 : null),
          ),
        ),
        Text(
          NumberFormat.currency(
            locale: 'en_IN',
            symbol: '₹',
            decimalDigits: 2,
          ).format(amount),
          style: TextStyle(fontWeight: bold ? FontWeight.w700 : null),
        ),
      ],
    ),
  );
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
