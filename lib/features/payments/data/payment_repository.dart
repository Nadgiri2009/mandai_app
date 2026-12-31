import 'package:dio/dio.dart';

import '../../../core/network/api_client.dart';
import '../../receipts/data/receipt_repository.dart';

class PaymentOrder {
  const PaymentOrder({
    required this.orderId,
    required this.amountInPaise,
    required this.currency,
    required this.keyId,
  });

  final String orderId;
  final int amountInPaise;
  final String currency;
  final String keyId;

  factory PaymentOrder.fromJson(Map<String, dynamic> json) => PaymentOrder(
    orderId: _requiredString(json, 'orderId'),
    amountInPaise: _requiredInt(json, 'amountInPaise'),
    currency: _requiredString(json, 'currency'),
    keyId: _requiredString(json, 'keyId'),
  );
}

class PaymentRepository {
  const PaymentRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<PaymentOrder> createOrder(
    ReceiptDraft draft, {
    required String idempotencyKey,
  }) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/payments/orders',
      data: draft.toJson(),
      options: Options(headers: {'Idempotency-Key': idempotencyKey}),
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The payment order response was empty.');
    }
    return PaymentOrder.fromJson(data);
  }

  Future<ReceiptCreated> verifyPayment({
    required String orderId,
    required String paymentId,
    required String signature,
  }) async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/payments/verify',
      data: {
        'orderId': orderId,
        'paymentId': paymentId,
        'signature': signature,
      },
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException(
        'The payment verification response was empty.',
      );
    }
    return ReceiptCreated.fromJson(data);
  }

  Future<ReceiptCreated> recoverCapturedPayment() async {
    final response = await _apiClient.post<Map<String, dynamic>>(
      '/api/v1/payments/recover-captured',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The payment recovery response was empty.');
    }
    return ReceiptCreated.fromJson(data);
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int && value > 0) return value;
  throw FormatException('The payment response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String && value.isNotEmpty) return value;
  throw FormatException('The payment response is missing $key.');
}
