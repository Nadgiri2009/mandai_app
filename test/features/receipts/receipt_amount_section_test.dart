import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:mandai/l10n/generated/app_localizations.dart';
import 'package:mandai/features/receipts/data/receipt_repository.dart';
import 'package:mandai/features/receipts/data/receipt_type_repository.dart';
import 'package:mandai/features/receipts/presentation/receipt_amount_section.dart';

void main() {
  test('manual quote response retains server permission and live fee', () {
    final quote = ReceiptQuote.fromJson({
      'marketId': 1,
      'receiptTypeId': 2,
      'financialYear': '2026-27',
      'baseAmount': null,
      'cgstAmount': null,
      'sgstAmount': null,
      'parvanaFeeAmount': 12.34,
      'totalAmount': null,
      'canEnterBaseAmount': true,
      'requiresManualAmount': true,
    });

    expect(quote.hasCompleteBreakdown, isFalse);
    expect(quote.canEnterBaseAmount, isTrue);
    expect(quote.requiresManualAmount, isTrue);
    expect(quote.parvanaFeeAmount, 12.34);
  });

  testWidgets('receipt type selection updates the visible amount section', (
    tester,
  ) async {
    final controller = TextEditingController();
    addTearDown(controller.dispose);
    await tester.pumpWidget(
      _testApp(home: _ReceiptAmountHarness(controller: controller)),
    );

    expect(find.text('OTA amount *'), findsOneWidget);
    expect(find.text('CGST'), findsOneWidget);
    expect(find.text('SGST'), findsOneWidget);
    expect(find.text('₹18.00'), findsNWidgets(2));
    expect(find.text('₹141.00'), findsOneWidget);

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
      _testApp(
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
    expect(find.text('CGST'), findsOneWidget);
    expect(find.text('SGST'), findsOneWidget);
    expect(find.text('Parvana fee'), findsNothing);
    expect(find.text('₹450.00'), findsNWidgets(2));
  });

  testWidgets(
    'manual OTA/Gale state allows admins and shows one info message',
    (tester) async {
      final controller = TextEditingController();
      addTearDown(controller.dispose);
      await tester.pumpWidget(
        _testApp(
          home: _ManualAmountHarness(
            controller: controller,
            canEnterBaseAmount: true,
          ),
        ),
      );

      final amountField = tester.widget<EditableText>(
        find.descendant(
          of: find.byKey(const Key('receipt-base-amount')),
          matching: find.byType(EditableText),
        ),
      );
      expect(amountField.readOnly, isFalse);
      expect(
        find.text(
          AppLocalizations.of(
            tester.element(find.byType(ReceiptAmountSection)),
          )!.receiptManualAmountInfo,
        ),
        findsOneWidget,
      );
      expect(find.text('Parvana fee'), findsOneWidget);
      expect(find.text('Total amount'), findsNothing);
    },
  );

  testWidgets('missing OTA/Gale configuration is read-only for employees', (
    tester,
  ) async {
    final controller = TextEditingController();
    addTearDown(controller.dispose);
    await tester.pumpWidget(
      _testApp(
        home: _ManualAmountHarness(
          controller: controller,
          canEnterBaseAmount: false,
          errorMessage: 'No active fixed amount or rate card exists for this market and receipt type.',
        ),
      ),
    );

    final amountField = tester.widget<EditableText>(
      find.descendant(
        of: find.byKey(const Key('receipt-base-amount')),
        matching: find.byType(EditableText),
      ),
    );
    expect(amountField.readOnly, isTrue);
    expect(
      find.text(
        'No active fixed amount or rate card exists for this market and receipt type.',
      ),
      findsOneWidget,
    );
    expect(find.byIcon(Icons.refresh), findsOneWidget);
  });
}

MaterialApp _testApp({required Widget home}) => MaterialApp(
  localizationsDelegates: AppLocalizations.localizationsDelegates,
  supportedLocales: AppLocalizations.supportedLocales,
  home: home,
);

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
          canEnterBaseAmount: true,
          requiresManualAmount: false,
          configuredParvanaFeeAmount: 5,
          onAmountChanged: (_) {},
          onRetry: () {},
        ),
      ],
    ),
  );
}

class _ManualAmountHarness extends StatelessWidget {
  const _ManualAmountHarness({
    required this.controller,
    required this.canEnterBaseAmount,
    this.errorMessage,
  });

  final TextEditingController controller;
  final bool canEnterBaseAmount;
  final String? errorMessage;

  @override
  Widget build(BuildContext context) => Scaffold(
    body: ListView(
      children: [
        ReceiptAmountSection(
          type: const ReceiptType(
            receiptTypeId: 2,
            typeName: 'Gale',
            fixedBaseAmount: null,
          ),
          controller: controller,
          quote: null,
          isLoading: false,
          errorMessage: errorMessage,
          baseAmountEditable: canEnterBaseAmount,
          canEnterBaseAmount: canEnterBaseAmount,
          requiresManualAmount: canEnterBaseAmount,
          configuredParvanaFeeAmount: canEnterBaseAmount ? 12.34 : null,
          onAmountChanged: (_) {},
          onRetry: () {},
        ),
      ],
    ),
  );
}
