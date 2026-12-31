import '../../../core/network/api_client.dart';

class ReceiptFieldConfiguration {
  const ReceiptFieldConfiguration({
    required this.fieldKey,
    required this.fieldLabel,
    required this.fieldType,
    required this.isVisible,
    required this.isRequired,
    required this.displayOrder,
    required this.isSystemRequired,
    required this.configVersion,
    this.conditionFieldKey,
    this.conditionValue,
  });

  final String fieldKey;
  final String fieldLabel;
  final String fieldType;
  final bool isVisible;
  final bool isRequired;
  final int displayOrder;
  final String? conditionFieldKey;
  final String? conditionValue;
  final bool isSystemRequired;
  final int configVersion;

  bool get effectiveRequired =>
      !fieldKey.equalsIgnoreCase('PTNNumber') &&
      (isSystemRequired || isRequired);

  bool isVisibleFor(String receiptType) {
    if (!isSystemRequired && !isVisible) return false;
    final field = conditionFieldKey?.trim();
    final value = conditionValue?.trim();
    if (field == null || field.isEmpty || value == null || value.isEmpty) {
      return true;
    }
    if (!field.equalsIgnoreCase('ReceiptType')) return false;
    final selectedType = receiptType.trim().toLowerCase();
    return value.split('|').any((condition) {
      final expected = condition.trim().toLowerCase();
      return expected == selectedType ||
          (expected == 'feri' &&
              const {
                'receipt',
                'pheri parvana',
                'feri parvana',
              }.contains(selectedType));
    });
  }

  factory ReceiptFieldConfiguration.fromJson(Map<String, dynamic> json) {
    final fieldKey = _requiredString(json, 'fieldKey');
    final fieldLabel = _requiredString(json, 'fieldLabel');
    final fieldType = _requiredString(json, 'fieldType');
    final conditionFieldKey = _optionalString(json, 'conditionFieldKey');
    final conditionValue = _optionalString(json, 'conditionValue');
    return ReceiptFieldConfiguration(
      fieldKey: fieldKey,
      fieldLabel: fieldLabel,
      fieldType: fieldType,
      isVisible: _requiredBool(json, 'isVisible'),
      isRequired: _requiredBool(json, 'isRequired'),
      displayOrder: _requiredInt(json, 'displayOrder'),
      conditionFieldKey: conditionFieldKey,
      conditionValue: conditionValue,
      isSystemRequired: _requiredBool(json, 'isSystemRequired'),
      configVersion: _requiredInt(json, 'configVersion'),
    );
  }
}

class ReceiptFieldConfigurationRepository {
  const ReceiptFieldConfigurationRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<ReceiptFieldConfiguration>> list() async {
    final response = await _apiClient.get<List<dynamic>>(
      '/api/v1/receipt-field-configuration',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException(
        'The receipt field configuration response was empty.',
      );
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException(
              'The receipt field configuration response was invalid.',
            );
          }
          return ReceiptFieldConfiguration.fromJson(item);
        })
        .toList(growable: false);
  }
}

extension on String {
  bool equalsIgnoreCase(String other) => toLowerCase() == other.toLowerCase();
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String && value.trim().isNotEmpty) return value;
  throw FormatException('The receipt field configuration is missing $key.');
}

String? _optionalString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return value;
  throw FormatException('The receipt field configuration $key is invalid.');
}

bool _requiredBool(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is bool) return value;
  throw FormatException('The receipt field configuration is missing $key.');
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The receipt field configuration is missing $key.');
}
