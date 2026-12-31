import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/features/receipts/data/receipt_field_configuration_repository.dart';

void main() {
  test('matches source receipt type conditions case-insensitively', () {
    final field = ReceiptFieldConfiguration.fromJson({
      'fieldKey': 'SourceNumber',
      'fieldLabel': 'Property / Source Number',
      'fieldType': 'Text',
      'isVisible': true,
      'isRequired': true,
      'displayOrder': 60,
      'conditionFieldKey': 'ReceiptType',
      'conditionValue': 'GALE|OTA|HAWKER',
      'isSystemRequired': true,
      'configVersion': 1,
    });

    expect(field.isVisibleFor('gale'), isTrue);
    expect(field.isVisibleFor('Hawker'), isTrue);
    expect(field.isVisibleFor('Khulijaga'), isFalse);
  });

  test('keeps system-required fields required and PTN optional', () {
    final peth = ReceiptFieldConfiguration.fromJson({
      'fieldKey': 'Peth',
      'fieldLabel': 'Peth',
      'fieldType': 'Select',
      'isVisible': false,
      'isRequired': false,
      'displayOrder': 40,
      'conditionFieldKey': null,
      'conditionValue': null,
      'isSystemRequired': true,
      'configVersion': 1,
    });
    final ptn = ReceiptFieldConfiguration.fromJson({
      'fieldKey': 'PTNNumber',
      'fieldLabel': 'PTN Number',
      'fieldType': 'Text',
      'isVisible': true,
      'isRequired': true,
      'displayOrder': 10,
      'conditionFieldKey': null,
      'conditionValue': null,
      'isSystemRequired': false,
      'configVersion': 1,
    });

    expect(peth.isVisibleFor('Gale'), isTrue);
    expect(peth.effectiveRequired, isTrue);
    expect(ptn.effectiveRequired, isFalse);
  });
}
