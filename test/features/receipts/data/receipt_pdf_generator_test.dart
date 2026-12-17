import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/features/receipts/data/receipt_pdf_generator.dart';
import 'package:mandai/features/receipts/data/receipt_repository.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('Pheri receipt details expose particulars and generate a PDF', () async {
    final receipt = ReceiptDetails.fromJson(_receiptJson());

    expect(receipt.primaryAmountLabel, 'Main Pheri Parvana');
    expect(receipt.particulars, 'Feri Parvana Fee');

    final bytes = await ReceiptPdfGenerator.generate(receipt);
    final pdfContent = latin1.decode(bytes, allowInvalid: true);

    expect(ascii.decode(bytes.take(5).toList()), '%PDF-');
    expect(pdfContent, contains('/XObject<</I'));
    expect(bytes.length, greaterThan(500));
  });

  test('OTA and Gale details use the configured base amount label', () {
    final receipt = ReceiptDetails.fromJson(
      _receiptJson()
        ..['typeName'] = 'Gale'
        ..['particulars'] = null,
    );

    expect(receipt.primaryAmountLabel, 'OTA/Gale amount');
  });

  test('unpaid receipts cannot be exported as receipt PDFs', () async {
    final receipt = ReceiptDetails.fromJson(
      _receiptJson()
        ..['status'] = 'Pending'
        ..['particulars'] = null,
    );

    await expectLater(ReceiptPdfGenerator.generate(receipt), throwsStateError);
  });
}

Map<String, dynamic> _receiptJson() => {
  'receiptId': 12,
  'receiptNumber': '2026-27-0012',
  'issueDate': '2026-05-01T10:00:00',
  'customerName': 'Sample applicant',
  'customerMobile': '9876543210',
  'marketName': 'Central market',
  'typeName': 'Pheri Parvana',
  'employeeName': 'Demo employee',
  'totalAmount': 1180,
  'paymentMode': 'Cash',
  'status': 'Paid',
  'propertyNumber': null,
  'baseAmount': 1000,
  'cgstAmount': 90,
  'sgstAmount': 90,
  'parvanaFeeAmount': 0,
  'amountInWords': 'One thousand one hundred eighty rupees only',
  'applicantAddress': 'Main Road',
  'businessType': 'Vegetables',
  'licenseValidFrom': '2026-04-01',
  'licenseValidTo': '2027-03-31',
  'particulars': 'Feri Parvana Fee',
};
