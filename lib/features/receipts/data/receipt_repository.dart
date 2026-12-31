import 'package:dio/dio.dart';

import '../../../core/network/api_client.dart';
import '../../../shared/models/paged_result.dart';
import 'receipt_type_repository.dart';

class ReceiptDraft {
  const ReceiptDraft({
    required this.marketId,
    required this.receiptTypeId,
    required this.customerMobile,
    required this.customerName,
    this.propertyNumber,
    this.pethId,
    this.zoneId,
    this.applicantAddress,
    this.businessType,
    this.licenseValidFrom,
    this.particulars,
    this.baseAmount,
    this.ptnNumber,
    this.amountReceived,
    this.gstRegistered,
    this.gstin,
    this.bankAccountNumber,
    this.accountHolderName,
    this.ifscCode,
    this.branch,
  });

  final int marketId;
  final int receiptTypeId;
  final String customerMobile;
  final String customerName;
  final String? propertyNumber;
  final int? pethId;
  final int? zoneId;
  final String? applicantAddress;
  final String? businessType;
  final DateTime? licenseValidFrom;
  final String? particulars;
  final double? baseAmount;
  final String? ptnNumber;
  final double? amountReceived;
  final bool? gstRegistered;
  final String? gstin;
  final String? bankAccountNumber;
  final String? accountHolderName;
  final String? ifscCode;
  final String? branch;

  ReceiptDraft withAmountReceived(double value) => ReceiptDraft(
    marketId: marketId,
    receiptTypeId: receiptTypeId,
    customerMobile: customerMobile,
    customerName: customerName,
    propertyNumber: propertyNumber,
    pethId: pethId,
    zoneId: zoneId,
    applicantAddress: applicantAddress,
    businessType: businessType,
    licenseValidFrom: licenseValidFrom,
    particulars: particulars,
    baseAmount: baseAmount,
    ptnNumber: ptnNumber,
    amountReceived: value,
    gstRegistered: gstRegistered,
    gstin: gstin,
    bankAccountNumber: bankAccountNumber,
    accountHolderName: accountHolderName,
    ifscCode: ifscCode,
    branch: branch,
  );

  Map<String, dynamic> toJson() => {
    'marketId': marketId,
    'receiptTypeId': receiptTypeId,
    'customerMobile': customerMobile,
    'customerName': customerName,
    if (propertyNumber != null) 'propertyNumber': propertyNumber,
    if (pethId != null) 'pethId': pethId,
    if (zoneId != null) 'zoneId': zoneId,
    if (applicantAddress != null) 'applicantAddress': applicantAddress,
    if (businessType != null) 'businessType': businessType,
    if (licenseValidFrom != null)
      'licenseValidFrom': _dateOnly(licenseValidFrom!),
    if (particulars != null) 'particulars': particulars,
    if (baseAmount != null) 'baseAmount': baseAmount,
    if (ptnNumber != null && ptnNumber!.trim().isNotEmpty)
      'ptnNumber': ptnNumber!.trim(),
    if (amountReceived != null) 'amountReceived': amountReceived,
    if (gstRegistered != null) 'gstRegistered': gstRegistered,
    if (gstin != null && gstin!.trim().isNotEmpty) 'gstin': gstin!.trim(),
    if (bankAccountNumber != null && bankAccountNumber!.trim().isNotEmpty)
      'bankAccountNumber': bankAccountNumber!.trim(),
    if (accountHolderName != null && accountHolderName!.trim().isNotEmpty)
      'accountHolderName': accountHolderName!.trim(),
    if (ifscCode != null && ifscCode!.trim().isNotEmpty)
      'ifscCode': ifscCode!.trim(),
    if (branch != null && branch!.trim().isNotEmpty) 'branch': branch!.trim(),
  };
}

class ReceiptQuote {
  const ReceiptQuote({
    required this.baseAmount,
    required this.cgstAmount,
    required this.sgstAmount,
    required this.parvanaFeeAmount,
    required this.totalAmount,
    required this.financialYear,
    this.previousAmount = 0,
    this.previousAmountPaid = 0,
    this.previousOutstandingBalance = 0,
    this.currentAmount,
    this.totalPayableAmount,
    this.canEnterBaseAmount = false,
    this.requiresManualAmount = false,
  });

  final double? baseAmount;
  final double? cgstAmount;
  final double? sgstAmount;
  final double parvanaFeeAmount;
  final double? totalAmount;
  final String financialYear;
  final double previousAmount;
  final double previousAmountPaid;
  final double previousOutstandingBalance;
  final double? currentAmount;
  final double? totalPayableAmount;
  final bool canEnterBaseAmount;
  final bool requiresManualAmount;

  bool get hasCompleteBreakdown =>
      baseAmount != null &&
      cgstAmount != null &&
      sgstAmount != null &&
      totalAmount != null;

  factory ReceiptQuote.fromJson(Map<String, dynamic> json) => ReceiptQuote(
    baseAmount: _optionalDouble(json, 'baseAmount'),
    cgstAmount: _optionalDouble(json, 'cgstAmount'),
    sgstAmount: _optionalDouble(json, 'sgstAmount'),
    parvanaFeeAmount: _requiredDouble(json, 'parvanaFeeAmount'),
    totalAmount: _optionalDouble(json, 'totalAmount'),
    financialYear: _requiredString(json, 'financialYear'),
    previousAmount: _optionalDouble(json, 'previousAmount') ?? 0,
    previousAmountPaid: _optionalDouble(json, 'previousAmountPaid') ?? 0,
    previousOutstandingBalance:
        _optionalDouble(json, 'previousOutstandingBalance') ?? 0,
    currentAmount: _optionalDouble(json, 'currentAmount'),
    totalPayableAmount: _optionalDouble(json, 'totalPayableAmount'),
    canEnterBaseAmount: json['canEnterBaseAmount'] == true,
    requiresManualAmount: json['requiresManualAmount'] == true,
  );
}

class ReceiptListItem {
  const ReceiptListItem({
    required this.receiptId,
    required this.receiptNumber,
    required this.issueDate,
    required this.customerName,
    required this.marketName,
    required this.employeeName,
    required this.receiptType,
    required this.totalAmount,
    required this.paymentMode,
    required this.status,
  });

  final int receiptId;
  final String receiptNumber;
  final DateTime issueDate;
  final String customerName;
  final String marketName;
  final String? employeeName;
  final String receiptType;
  final double totalAmount;
  final String paymentMode;
  final String status;

  factory ReceiptListItem.fromJson(Map<String, dynamic> json) =>
      ReceiptListItem(
        receiptId: _requiredInt(json, 'receiptId'),
        receiptNumber: _requiredString(json, 'receiptNumber'),
        issueDate: _requiredDate(json, 'issueDate'),
        customerName: _requiredString(json, 'customerName'),
        marketName: _requiredString(json, 'marketName'),
        employeeName: _optionalString(json, 'employeeName'),
        receiptType: _requiredString(json, 'typeName'),
        totalAmount: _requiredDouble(json, 'totalAmount'),
        paymentMode: _requiredString(json, 'paymentMode'),
        status: _requiredString(json, 'status'),
      );
}

class ReceiptDetails extends ReceiptListItem {
  const ReceiptDetails({
    required super.receiptId,
    required super.receiptNumber,
    required super.issueDate,
    required super.customerName,
    required super.marketName,
    required super.employeeName,
    required super.receiptType,
    required super.totalAmount,
    required super.paymentMode,
    required super.status,
    required this.customerMobile,
    required this.propertyNumber,
    required this.baseAmount,
    required this.cgstAmount,
    required this.sgstAmount,
    required this.parvanaFeeAmount,
    required this.amountInWords,
    this.applicantAddress,
    this.businessType,
    this.licenseValidFrom,
    this.licenseValidTo,
    this.particulars,
    this.pethId,
    this.pethNameMr,
    this.pethNameEn,
    this.zoneId,
    this.zoneName,
    this.zoneNameMr,
    this.previousAmount = 0,
    this.previousAmountPaid = 0,
    this.previousOutstandingBalance = 0,
    this.currentAmount,
    this.amountReceived = 0,
    this.remainingPendingAmount = 0,
    this.galeLocation,
    this.galeOwner,
    this.ownerAddress,
    this.ownerMobileNumber,
    this.ownerPermanentLocation,
    this.gstRegistered,
    this.gstin,
    this.bankAccountNumber,
    this.accountHolderName,
    this.ifscCode,
    this.branch,
    this.rentType,
    this.rentAmount,
  });

  final String customerMobile;
  final String? propertyNumber;
  final double baseAmount;
  final double cgstAmount;
  final double sgstAmount;
  final double parvanaFeeAmount;
  final String amountInWords;
  final String? applicantAddress;
  final String? businessType;
  final DateTime? licenseValidFrom;
  final DateTime? licenseValidTo;
  final String? particulars;
  final int? pethId;
  final String? pethNameMr;
  final String? pethNameEn;
  final int? zoneId;
  final String? zoneName;
  final String? zoneNameMr;
  final double previousAmount;
  final double previousAmountPaid;
  final double previousOutstandingBalance;
  final double? currentAmount;
  final double amountReceived;
  final double remainingPendingAmount;
  final String? galeLocation;
  final String? galeOwner;
  final String? ownerAddress;
  final String? ownerMobileNumber;
  final String? ownerPermanentLocation;
  final bool? gstRegistered;
  final String? gstin;
  final String? bankAccountNumber;
  final String? accountHolderName;
  final String? ifscCode;
  final String? branch;
  final String? rentType;
  final double? rentAmount;

  bool get isPheriParvana => isPheriParvanaTypeName(receiptType);

  bool get isOtaGale {
    final normalized = receiptType.trim().toLowerCase();
    return normalized == 'ota' || normalized == 'gale';
  }

  bool get isMarket2 {
    final normalized = receiptType.trim().toLowerCase();
    return normalized == 'ota' ||
        normalized == 'gale' ||
        normalized == 'khulijaga';
  }

  String get primaryAmountLabel => isPheriParvana
      ? 'Main Pheri Parvana'
      : isOtaGale
      ? 'OTA/Gale amount'
      : receiptType.trim().toLowerCase() == 'khulijaga'
      ? 'Khulijaga amount'
      : receiptType.trim().toLowerCase() == 'hawker'
      ? 'Hawker amount'
      : 'Base amount';

  factory ReceiptDetails.fromJson(Map<String, dynamic> json) => ReceiptDetails(
    receiptId: _requiredInt(json, 'receiptId'),
    receiptNumber: _requiredString(json, 'receiptNumber'),
    issueDate: _requiredDate(json, 'issueDate'),
    customerName: _requiredString(json, 'customerName'),
    marketName: _requiredString(json, 'marketName'),
    employeeName: _optionalString(json, 'employeeName'),
    receiptType: _requiredString(json, 'typeName'),
    totalAmount: _requiredDouble(json, 'totalAmount'),
    paymentMode: _requiredString(json, 'paymentMode'),
    status: _requiredString(json, 'status'),
    customerMobile: _requiredString(json, 'customerMobile'),
    propertyNumber: _optionalString(json, 'propertyNumber'),
    baseAmount: _requiredDouble(json, 'baseAmount'),
    cgstAmount: _requiredDouble(json, 'cgstAmount'),
    sgstAmount: _requiredDouble(json, 'sgstAmount'),
    parvanaFeeAmount: _requiredDouble(json, 'parvanaFeeAmount'),
    amountInWords: _requiredString(json, 'amountInWords'),
    applicantAddress: _optionalString(json, 'applicantAddress'),
    businessType: _optionalString(json, 'businessType'),
    licenseValidFrom: _optionalDate(json, 'licenseValidFrom'),
    licenseValidTo: _optionalDate(json, 'licenseValidTo'),
    particulars: _optionalString(json, 'particulars'),
    pethId: _optionalInt(json, 'pethId'),
    pethNameMr: _optionalString(json, 'pethNameMr'),
    pethNameEn: _optionalString(json, 'pethNameEn'),
    zoneId: _optionalInt(json, 'zoneId'),
    zoneName: _optionalString(json, 'zoneName'),
    zoneNameMr: _optionalString(json, 'zoneNameMr'),
    previousAmount: _optionalDouble(json, 'previousAmount') ?? 0,
    previousAmountPaid: _optionalDouble(json, 'previousAmountPaid') ?? 0,
    previousOutstandingBalance:
        _optionalDouble(json, 'previousOutstandingBalance') ?? 0,
    currentAmount: _optionalDouble(json, 'currentAmount'),
    amountReceived: _optionalDouble(json, 'amountReceived') ?? 0,
    remainingPendingAmount:
        _optionalDouble(json, 'remainingPendingAmount') ?? 0,
    galeLocation: _optionalString(json, 'galeLocation'),
    galeOwner: _optionalString(json, 'galeOwner'),
    ownerAddress: _optionalString(json, 'ownerAddress'),
    ownerMobileNumber: _optionalString(json, 'ownerMobileNumber'),
    ownerPermanentLocation: _optionalString(json, 'ownerPermanentLocation'),
    gstRegistered: json['gstRegistered'] is bool
        ? json['gstRegistered'] as bool
        : null,
    gstin: _optionalString(json, 'gstin'),
    bankAccountNumber: _optionalString(json, 'bankAccountNumber'),
    accountHolderName: _optionalString(json, 'accountHolderName'),
    ifscCode: _optionalString(json, 'ifscCode'),
    branch: _optionalString(json, 'branch'),
    rentType: _optionalString(json, 'rentType'),
    rentAmount: _optionalDouble(json, 'rentAmount'),
  );
}

class ReceiptCreated {
  const ReceiptCreated({
    required this.receiptId,
    required this.receiptNumber,
    required this.status,
    required this.paymentMode,
  });

  final int receiptId;
  final String receiptNumber;
  final String status;
  final String paymentMode;

  factory ReceiptCreated.fromJson(Map<String, dynamic> json) => ReceiptCreated(
    receiptId: _requiredInt(json, 'receiptId'),
    receiptNumber: _requiredString(json, 'receiptNumber'),
    status: _requiredString(json, 'status'),
    paymentMode: _requiredString(json, 'paymentMode'),
  );
}

class ReceiptRepository {
  const ReceiptRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<ReceiptQuote> quote(ReceiptDraft draft) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/receipts/quote',
      data: draft.toJson(),
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The fee quote response was empty.');
    }
    return ReceiptQuote.fromJson(data);
  }

  Future<ReceiptCreated> createCash(
    ReceiptDraft draft, {
    required String idempotencyKey,
  }) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/receipts',
      data: draft.toJson(),
      options: Options(headers: {'Idempotency-Key': idempotencyKey}),
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The receipt response was empty.');
    }
    return ReceiptCreated.fromJson(data);
  }

  Future<PagedResult<ReceiptListItem>> search({
    String? query,
    int? marketId,
    int? receiptTypeId,
    String? status,
    String? paymentMode,
    DateTime? fromDate,
    DateTime? toDate,
    String? dashboardMetric,
    int page = 1,
    int pageSize = 20,
  }) async {
    final queryParameters = <String, dynamic>{
      if (query != null && query.trim().isNotEmpty) 'search': query.trim(),
      'page': page,
      'pageSize': pageSize,
      'dashboardMetric': ?dashboardMetric,
    };
    if (marketId != null) queryParameters['marketId'] = marketId;
    if (receiptTypeId != null) {
      queryParameters['receiptTypeId'] = receiptTypeId;
    }
    if (status != null) queryParameters['status'] = status;
    if (paymentMode != null) queryParameters['paymentMode'] = paymentMode;
    if (fromDate != null) queryParameters['from'] = _dateOnly(fromDate);
    if (toDate != null) queryParameters['to'] = _dateOnly(toDate);
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/receipts',
      queryParameters: queryParameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The receipt list response was empty.');
    }
    return PagedResult.fromJson(data, ReceiptListItem.fromJson);
  }

  Future<ReceiptDetails> details(int receiptId) async {
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/receipts/$receiptId',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The receipt response was empty.');
    }
    return ReceiptDetails.fromJson(data);
  }

  Future<void> voidReceipt(int receiptId, String reason) async {
    await _apiClient.post<void>(
      '/api/v1/receipts/$receiptId/void',
      data: {'reason': reason},
    );
  }

  Future<void> softDelete(int receiptId) async {
    await _apiClient.delete<void>('/api/v1/receipts/$receiptId');
  }

  Future<List<int>> downloadPdf(int receiptId) async {
    final response = await _apiClient.get<List<int>>(
      '/api/v1/receipts/$receiptId/pdf',
      options: Options(responseType: ResponseType.bytes),
    );
    final bytes = response.data;
    if (bytes == null || bytes.isEmpty) {
      throw const FormatException('The receipt PDF was empty.');
    }
    return bytes;
  }

  Future<void> resendSms(int receiptId) async {
    await _apiClient.post<void>('/api/v1/receipts/$receiptId/sms/resend');
  }
}

String _dateOnly(DateTime value) =>
    '${value.year.toString().padLeft(4, '0')}-'
    '${value.month.toString().padLeft(2, '0')}-'
    '${value.day.toString().padLeft(2, '0')}';

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The receipt response is missing $key.');
}

double _requiredDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('The receipt response is missing $key.');
}

double? _optionalDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is num) return value.toDouble();
  throw FormatException('The receipt response has an invalid $key.');
}

int? _optionalInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is int) return value;
  throw FormatException('The receipt response has an invalid $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The receipt response is missing $key.');
}

String? _optionalString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return value;
  throw FormatException('The receipt response has an invalid $key.');
}

DateTime? _optionalDate(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return DateTime.parse(value);
  throw FormatException('The receipt response has an invalid $key.');
}

DateTime _requiredDate(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return DateTime.parse(value);
  throw FormatException('The receipt response is missing $key.');
}
