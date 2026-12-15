import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:mandai/features/receipts/data/receipt_repository.dart';
import 'package:mandai/features/receipts/data/receipt_type_repository.dart';
import 'package:mandai/features/receipts/presentation/receipt_amount_section.dart';

void main() {
  testWidgets('receipt type selection updates the visible amount section', (
    tester,
  ) async {
    final controller = TextEditingController();
    addTearDown(controller.dispose);
    await tester.pumpWidget(
      MaterialApp(home: _ReceiptAmountHarness(controller: controller)),
    );

    expect(find.text('OTA amount *'), findsOneWidget);
    expect(find.text('CGST'), findsOneWidget);
    expect(find.text('₹18.00'), findsNWidgets(2));

    await tester.tap(find.byType(DropdownButton<ReceiptType>));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Gale').last);
    await tester.pumpAndSettle();

    expect(find.text('Gale amount *'), findsOneWidget);
    expect(find.text('OTA amount *'), findsNothing);
  });

  testWidgets('Pheri selection shows its amount and omits OTA/Gale fee', (
    tester,
  ) async {
    final controller = TextEditingController();
    addTearDown(controller.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: _ReceiptAmountHarness(
          controller: controller,
          initialType: const ReceiptType(
            receiptTypeId: 3,
            typeName: 'Receipt',
            fixedBaseAmount: 4100,
          ),
        ),
      ),
    );

    expect(find.text('Main Pheri Parvana *'), findsOneWidget);
    expect(find.text('Parvana fee'), findsNothing);
    expect(find.text('₹450.00'), findsNWidgets(2));
  });
}

class _ReceiptAmountHarness extends StatefulWidget {
  const _ReceiptAmountHarness({
    required this.controller,
    this.initialType = const ReceiptType(
      receiptTypeId: 1,
      typeName: 'OTA',
      fixedBaseAmount: 100,
    ),
  });

  final TextEditingController controller;
  final ReceiptType initialType;

  @override
  State<_ReceiptAmountHarness> createState() => _ReceiptAmountHarnessState();
}

class _ReceiptAmountHarnessState extends State<_ReceiptAmountHarness> {
  late ReceiptType _selectedType = widget.initialType;

  static const _types = [
    ReceiptType(receiptTypeId: 1, typeName: 'OTA', fixedBaseAmount: 100),
    ReceiptType(receiptTypeId: 2, typeName: 'Gale', fixedBaseAmount: 200),
    ReceiptType(receiptTypeId: 3, typeName: 'Receipt', fixedBaseAmount: 4100),
  ];

  @override
  Widget build(BuildContext context) => Scaffold(
    body: ListView(
      children: [
        DropdownButton<ReceiptType>(
          value: _selectedType,
          items: _types
              .map(
                (type) =>
                    DropdownMenuItem(value: type, child: Text(type.typeName)),
              )
              .toList(),
          onChanged: (type) {
            if (type != null) setState(() => _selectedType = type);
          },
        ),
        ReceiptAmountSection(
          type: _selectedType,
          controller: widget.controller,
          quote: ReceiptQuote(
            baseAmount: _selectedType.fixedBaseAmount ?? 100,
            cgstAmount: _selectedType.isPheriParvana ? 450 : 18,
            sgstAmount: _selectedType.isPheriParvana ? 450 : 18,
            parvanaFeeAmount: _selectedType.isPheriParvana ? 0 : 5,
            totalAmount: _selectedType.isPheriParvana ? 5000 : 141,
            financialYear: '2026-27',
          ),
          isLoading: false,
          errorMessage: null,
          baseAmountEditable: true,
          onAmountChanged: (_) {},
          onRetry: () {},
        ),
      ],
    ),
  );
}
