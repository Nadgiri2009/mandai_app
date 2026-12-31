import '../../../core/network/api_client.dart';

class ReceiptType {
  const ReceiptType({
    required this.receiptTypeId,
    required this.typeName,
    required this.fixedBaseAmount,
  });

  final int receiptTypeId;
  final String typeName;
  final double? fixedBaseAmount;

  bool get isPheriParvana => isPheriParvanaTypeName(typeName);

  bool get isOtaGale {
    final normalized = typeName.trim().toLowerCase();
    return normalized == 'ota' || normalized == 'gale';
  }

  bool get isMarket2 {
    final normalized = typeName.trim().toLowerCase();
    return normalized == 'ota' ||
        normalized == 'gale' ||
        normalized == 'khulijaga';
  }

  bool get isHawker => typeName.trim().toLowerCase() == 'hawker';

  bool get requiresSourceNumber => !isPheriParvana;

  factory ReceiptType.fromJson(Map<String, dynamic> json) {
    final id = json['receiptTypeId'];
    final name = json['typeName'];
    if (id is! int || name is! String || name.isEmpty) {
      throw const FormatException('The receipt type response is invalid.');
    }
    return ReceiptType(
      receiptTypeId: id,
      typeName: name,
      fixedBaseAmount: json['fixedBaseAmount'] is num
          ? (json['fixedBaseAmount'] as num).toDouble()
          : null,
    );
  }
}

bool isPheriParvanaTypeName(String typeName) {
  final normalized = typeName.trim().toLowerCase();
  return normalized == 'receipt' ||
      normalized == 'pheri parvana' ||
      normalized == 'feri parvana';
}

class ReceiptTypeRepository {
  const ReceiptTypeRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<ReceiptType>> list() async {
    final response = await _apiClient.get<List<dynamic>>(
      '/api/v1/receipt-types',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The receipt type response was empty.');
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException('Invalid receipt type item.');
          }
          return ReceiptType.fromJson(item);
        })
        .toList(growable: false);
  }
}
