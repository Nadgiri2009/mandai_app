import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/features/reports/data/report_repository.dart';

void main() {
  group('ReportResult.fromJson', () {
    test('maps aggregate breakdown and report row metadata', () {
      final result = ReportResult.fromJson({
        'items': [
          {
            'summaryKey': '2026-12-30',
            'totalAmount': 1180,
            'receiptCount': 2,
            'baseAmount': 1000,
            'cgstAmount': 90,
            'sgstAmount': 90,
            'parvanaFeeAmount': 0,
            'marketName': 'Market A',
            'employeeName': 'Officer A',
            'paymentMode': 'Cash',
            'status': 'Paid',
          },
        ],
        'totalCount': 1,
        'page': 1,
        'pageSize': 25,
        'totalAmount': 1180,
        'receiptCount': 2,
        'baseAmount': 1000,
        'cgstAmount': 90,
        'sgstAmount': 90,
        'parvanaFeeAmount': 0,
      });

      expect(result.receiptCount, 2);
      expect(result.baseAmount, 1000);
      expect(result.cgstAmount, 90);
      expect(result.sgstAmount, 90);
      expect(result.records.single.baseAmount, 1000);
      expect(result.records.single.marketName, 'Market A');
      expect(result.records.single.employeeName, 'Officer A');
      expect(result.records.single.paymentMode, 'Cash');
      expect(result.records.single.status, 'Paid');
    });

    test('accepts responses without the newer breakdown fields', () {
      final result = ReportResult.fromJson({
        'items': [
          {'summaryKey': '2026-12-30', 'totalAmount': 500, 'receiptCount': 1},
        ],
        'totalCount': 1,
        'page': 1,
        'pageSize': 25,
        'totalAmount': 500,
      });

      expect(result.baseAmount, 0);
      expect(result.parvanaFeeAmount, 0);
      expect(result.records.single.baseAmount, isNull);
      expect(result.records.single.status, isNull);
    });
  });
}
