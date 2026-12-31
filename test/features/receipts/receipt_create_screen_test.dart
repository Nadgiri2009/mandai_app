import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:mandai/app/providers.dart';
import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/markets/application/market_providers.dart';
import 'package:mandai/features/markets/data/market_repository.dart';
import 'package:mandai/features/customers/data/customer_repository.dart';
import 'package:mandai/features/receipts/application/receipt_providers.dart';
import 'package:mandai/features/receipts/data/receipt_repository.dart';
import 'package:mandai/features/receipts/data/receipt_master_repository.dart';
import 'package:mandai/features/receipts/data/receipt_field_configuration_repository.dart';
import 'package:mandai/features/receipts/data/receipt_type_repository.dart';
import 'package:mandai/features/payments/data/payment_repository.dart';
import 'package:mandai/features/receipts/presentation/receipt_create_screen.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';
import 'package:mandai/core/network/api_exception.dart';

void main() {
  testWidgets('receipt form offers recovery without creating a new payment', (
    tester,
  ) async {
    await _mountScreen(tester, role: 'Admin');

    expect(find.byKey(const Key('recover-captured-payment')), findsOneWidget);
  });

  test('receipt draft includes PTN and selected receipt masters', () {
    final draft = ReceiptDraft(
      marketId: 1,
      receiptTypeId: 2,
      customerName: 'ग्राहक',
      customerMobile: '9876543210',
      pethId: 4,
      zoneId: 3,
      ptnNumber: 'PTN-17',
      amountReceived: 25,
    );

    expect(draft.toJson(), containsPair('pethId', 4));
    expect(draft.toJson(), containsPair('zoneId', 3));
    expect(draft.toJson(), containsPair('ptnNumber', 'PTN-17'));
    expect(draft.toJson(), containsPair('amountReceived', 25));
  });

  testWidgets('PTN lookup fills Marathi customer and mapped details', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 1200);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final customerRepository = _FakeCustomerRepository(
      matches: const [
        CustomerLookup(
          sourceType: 'Gale',
          ptnNumber: 'PTN-17',
          marathiName: 'राम गणेश पाटील',
          mobileNumber: '9876543210',
          galeNumber: 'GALE-17',
          otaNumber: 'OTA-17',
          propertyNumber: 'MAPPED-22',
          businessType: 'Vegetables',
          customerId: 17,
          propertyId: 22,
        ),
      ],
    );
    await _mountScreen(
      tester,
      role: 'Admin',
      customerRepository: customerRepository,
    );
    await _selectMarketAndType(tester);

    await tester.enterText(
      find.byKey(const Key('receipt-ptn-number')),
      'PTN-17',
    );
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pumpAndSettle();

    expect(customerRepository.lookupCalls, 1);
    expect(find.text('राम गणेश पाटील'), findsOneWidget);
    expect(find.text('MAPPED-22'), findsOneWidget);
    expect(find.text('Vegetables'), findsOneWidget);
    expect(
      tester
          .widget<TextFormField>(find.byKey(const Key('receipt-gale-number')))
          .controller!
          .text,
      'GALE-17',
    );
    expect(
      tester
          .widget<TextFormField>(
            find.byKey(const Key('receipt-mapped-business-type')),
          )
          .controller!
          .text,
      'Vegetables',
    );
    expect(
      tester
          .widget<TextFormField>(find.byKey(const Key('receipt-employee-name')))
          .initialValue,
      'Test User',
    );
    expect(
      tester
          .widget<TextFormField>(
            find.byKey(const Key('receipt-property-number')),
          )
          .controller!
          .text,
      'MAPPED-22',
    );
  });

  testWidgets(
    'PTN lookup runs before market selection and refreshes afterward',
    (tester) async {
      tester.view.physicalSize = const Size(390, 1200);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);

      final customerRepository = _FakeCustomerRepository(
        matches: const [
          CustomerLookup(
            sourceType: 'Ota',
            ptnNumber: '4300100631',
            marathiName: 'सुर्यकांत हरिबा गवते',
            mobileNumber: null,
            galeNumber: null,
            otaNumber: '4300100631',
            propertyNumber: null,
            businessType: 'मच्छी',
            customerId: null,
            propertyId: null,
          ),
        ],
      );
      await _mountScreen(
        tester,
        role: 'Admin',
        customerRepository: customerRepository,
      );
      await tester.enterText(
        find.byKey(const Key('receipt-ptn-number')),
        '4300100631.0',
      );
      await tester.pump(const Duration(milliseconds: 500));
      await tester.pumpAndSettle();

      expect(customerRepository.lookupCalls, 1);
      expect(customerRepository.marketIds, [null]);
      expect(find.text('सुर्यकांत हरिबा गवते'), findsOneWidget);

      final fields = find.byType(DropdownButtonFormField<int>);
      await tester.tap(fields.at(0));
      await tester.pumpAndSettle();
      await tester.tap(find.text('DAV College').last);
      await tester.pumpAndSettle();
      await tester.pump(const Duration(milliseconds: 500));
      await tester.pumpAndSettle();

      expect(customerRepository.lookupCalls, 2);
      expect(customerRepository.marketIds, [null, 1]);
    },
  );

  testWidgets('ambiguous PTN mappings do not autofill a customer', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 1200);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final customerRepository = _FakeCustomerRepository(
      matches: const [
        CustomerLookup(
          sourceType: 'Gale',
          ptnNumber: 'PTN-17',
          marathiName: 'राम गणेश पाटील',
          mobileNumber: '9876543210',
          galeNumber: 'GALE-17',
          otaNumber: null,
          propertyNumber: 'GALE-17',
          businessType: 'Vegetables',
          customerId: 17,
          propertyId: 22,
        ),
        CustomerLookup(
          sourceType: 'Gale',
          ptnNumber: 'PTN-17',
          marathiName: 'राम गणेश पाटील',
          mobileNumber: '9876543210',
          galeNumber: 'GALE-18',
          otaNumber: null,
          propertyNumber: 'GALE-18',
          businessType: 'Vegetables',
          customerId: 17,
          propertyId: 23,
        ),
      ],
    );
    await _mountScreen(
      tester,
      role: 'Admin',
      customerRepository: customerRepository,
    );
    await _selectMarketAndType(tester);

    await tester.enterText(
      find.byKey(const Key('receipt-ptn-number')),
      'PTN-17',
    );
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(ReceiptCreateScreen)),
    )!;
    expect(find.text(strings.receiptCustomerLookupAmbiguous), findsOneWidget);
    expect(
      tester
          .widget<TextFormField>(find.byKey(const Key('receipt-customer-name')))
          .controller!
          .text,
      isEmpty,
    );
  });

  testWidgets('receipt form requires a Peth but leaves Zone optional', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 1200);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Admin', selectPeth: false);
    await _selectMarketAndType(tester);
    await _enterPtn(tester);
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.enterText(
      find.byKey(const Key('receipt-property-number')),
      'GALE-1',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-name')),
      'Test Customer',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-mobile')),
      '9876543210',
    );
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();

    await _ensureVisible(tester, find.text('Make Payment'));
    await tester.tap(find.text('Make Payment'));
    await tester.pumpAndSettle();

    final strings = AppLocalizations.of(
      tester.element(find.byType(ReceiptCreateScreen)),
    )!;
    expect(find.text(strings.receiptPethRequired), findsOneWidget);
    expect(find.text(strings.receiptZoneInvalid), findsNothing);
  });

  testWidgets('partial payment amount is validated and sent with the receipt', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 1200);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final repository = _FakeReceiptRepository(role: 'Admin');
    await _mountScreen(tester, role: 'Admin', repository: repository);
    await _selectMarketAndType(tester);
    await _enterPtn(tester);
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const Key('receipt-property-number')),
      'GALE-1',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-name')),
      'ग्राहक',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-mobile')),
      '9876543210',
    );
    await tester.pumpAndSettle();

    await _ensureVisible(tester, find.text('Make Payment'));
    await tester.tap(find.text('Make Payment'));
    await tester.pumpAndSettle();

    final amountField = find.byKey(const Key('receipt-amount-received'));
    expect(
      tester.widget<TextFormField>(amountField).controller!.text,
      '130.34',
    );
    await tester.enterText(amountField, '200');
    await tester.ensureVisible(find.text('Record cash payment'));
    await tester.tap(find.text('Record cash payment'));
    await tester.pumpAndSettle();
    expect(repository.createdDraft, isNull);

    await tester.enterText(amountField, '50.25');
    await tester.ensureVisible(find.text('Record cash payment'));
    await tester.tap(find.text('Record cash payment'));
    await tester.pumpAndSettle();
    expect(repository.createdDraft?.amountReceived, 50.25);
  });

  testWidgets('manual OTA/Gale form stays usable at required widths', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetDevicePixelRatio);
    addTearDown(tester.view.resetPhysicalSize);

    for (final width in [320, 360, 390, 430, 600, 768, 1024]) {
      tester.view.physicalSize = Size(width.toDouble(), 900);
      await _mountScreen(tester, role: 'Admin');
      await _selectMarketAndType(tester);
      await _enterPtn(tester);

      final amountField = tester.widget<EditableText>(
        find.descendant(
          of: find.byKey(const Key('receipt-base-amount')),
          matching: find.byType(EditableText),
        ),
      );
      expect(amountField.readOnly, isFalse, reason: 'width $width');
      expect(
        find.textContaining('No fixed amount or active rate card'),
        findsNothing,
      );
      expect(
        find.byKey(const Key('receipt-amount-breakdown')),
        findsOneWidget,
        reason: 'the source quote should load at width $width',
      );
      expect(tester.takeException(), isNull, reason: 'width $width');
      await tester.pumpWidget(const SizedBox.shrink());
    }
  });

  testWidgets(
    'checkout launch errors clear busy state and warn about pending order',
    (tester) async {
      tester.view.physicalSize = const Size(390, 1000);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);

      const channel = MethodChannel('razorpay_flutter');
      tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(channel, (
        call,
      ) async {
        if (call.method == 'open') {
          throw PlatformException(
            code: 'checkout_unavailable',
            message: 'Test checkout launch failure',
          );
        }
        return null;
      });
      addTearDown(
        () => tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
          channel,
          null,
        ),
      );

      await _mountScreen(
        tester,
        role: 'Admin',
        paymentRepository: _FakePaymentRepository(),
      );
      await _selectMarketAndType(tester);
      await _enterPtn(tester);
      await tester.enterText(
        find.byKey(const Key('receipt-base-amount')),
        '100',
      );
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();
      await tester.enterText(
        find.byKey(const Key('receipt-property-number')),
        'GALE-1',
      );
      await tester.enterText(
        find.byKey(const Key('receipt-customer-name')),
        'Test Customer',
      );
      await tester.enterText(
        find.byKey(const Key('receipt-customer-mobile')),
        '9876543210',
      );
      await tester.pumpAndSettle();

      await _ensureVisible(tester, find.text('Make Payment'));
      await tester.tap(find.text('Make Payment'));
      await tester.pumpAndSettle();
      await _ensureVisible(tester, find.text('Pay online'));
      await tester.tap(find.text('Pay online'));
      await tester.pump();
      await tester.pumpAndSettle();

      expect(
        find.text(
          'Razorpay checkout could not open. The order is pending; '
          'verify its status before trying again.',
        ),
        findsOneWidget,
      );
      expect(find.text('Make Payment'), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );

  testWidgets('Market-2 source amount is editable for employees', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(360, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Employee');
    await _selectMarketAndType(tester);
    await _enterPtn(tester);

    final amountField = tester.widget<EditableText>(
      find.descendant(
        of: find.byKey(const Key('receipt-base-amount')),
        matching: find.byType(EditableText),
      ),
    );
    expect(amountField.readOnly, isFalse);
    expect(find.text('₹9.00'), findsNWidgets(2));
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
      isNotNull,
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets('Hawker quote keeps the fixed 25-rupee amount', (tester) async {
    tester.view.physicalSize = const Size(390, 1000);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(
      tester,
      role: 'Admin',
      receiptTypes: const [_ota, _gale, _hawker],
    );
    final fields = find.byType(DropdownButtonFormField<int>);
    await tester.tap(fields.at(0));
    await tester.pumpAndSettle();
    await tester.tap(find.text('DAV College').last);
    await tester.pumpAndSettle();
    await tester.tap(fields.at(1));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Hawker').last);
    await tester.pumpAndSettle();

    expect(
      tester
          .widget<TextFormField>(find.byKey(const Key('receipt-base-amount')))
          .controller!
          .text,
      '25.00',
    );
    expect(
      tester
          .widget<EditableText>(
            find.descendant(
              of: find.byKey(const Key('receipt-base-amount')),
              matching: find.byType(EditableText),
            ),
          )
          .readOnly,
      isTrue,
    );
    expect(find.text('₹25.00'), findsWidgets);
    expect(tester.takeException(), isNull);
  });

  testWidgets('Market Officer can edit the matched Market-2 amount', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Market Officer');
    await _selectMarketAndType(tester);
    await _enterPtn(tester);

    final amountField = tester.widget<EditableText>(
      find.descendant(
        of: find.byKey(const Key('receipt-base-amount')),
        matching: find.byType(EditableText),
      ),
    );
    expect(amountField.readOnly, isFalse);
    expect(find.text('₹9.00'), findsNWidgets(2));

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();

    expect(find.text('₹130.34'), findsWidgets);
    expect(tester.takeException(), isNull);
  });

  testWidgets(
    'Pheri employee sees markets, financial-year dates, dropdown choices, and breakdown',
    (tester) async {
      tester.view.physicalSize = const Size(390, 1400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);

      await _mountScreen(
        tester,
        role: 'Employee',
        assignedMarkets: const [],
        receiptTypes: const [_ota, _gale, _pheri],
      );

      await tester.tap(find.byKey(const Key('receipt-market-dropdown')));
      await tester.pumpAndSettle();
      expect(find.text('DAV College').last, findsOneWidget);
      expect(find.text('Second Market').last, findsOneWidget);
      await tester.tap(find.text('DAV College').last);
      await tester.pumpAndSettle();

      await tester.tap(find.byKey(const Key('receipt-type-dropdown')));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Pheri Parvana').last);
      await tester.pumpAndSettle();

      final fromDate = _financialYearStart(DateTime.now());
      final toDate = DateTime(fromDate.year + 1, 3, 31);
      final localizations = MaterialLocalizations.of(
        tester.element(find.byType(ReceiptCreateScreen)),
      );
      String fieldText(Key key) => tester
          .widget<EditableText>(
            find.descendant(
              of: find.byKey(key),
              matching: find.byType(EditableText),
            ),
          )
          .controller
          .text;

      expect(fieldText(const Key('receipt-base-amount')), '4100.00');
      expect(
        tester
            .widget<EditableText>(
              find.descendant(
                of: find.byKey(const Key('receipt-base-amount')),
                matching: find.byType(EditableText),
              ),
            )
            .readOnly,
        isTrue,
      );
      expect(
        fieldText(const Key('receipt-license-valid-from')),
        localizations.formatMediumDate(fromDate),
      );
      expect(
        fieldText(const Key('receipt-license-valid-to')),
        localizations.formatMediumDate(toDate),
      );

      final typeRect = tester.getRect(
        find.byKey(const Key('receipt-type-dropdown')),
      );
      final amountRect = tester.getRect(
        find.byKey(const Key('receipt-base-amount')),
      );
      expect(amountRect.top - typeRect.bottom, greaterThanOrEqualTo(8));

      await tester.tap(find.byKey(const Key('receipt-business-type-dropdown')));
      await tester.pumpAndSettle();
      for (final option in [
        'Vegetables',
        'Fruits',
        'Food grains',
        'Other goods',
      ]) {
        expect(find.text(option).last, findsOneWidget);
      }
      await tester.tap(find.text('Vegetables').last);
      await tester.enterText(
        find.byKey(const Key('receipt-applicant-address')),
        'Market address',
      );
      await tester.enterText(
        find.byKey(const Key('receipt-particulars')),
        'Feri Parvana Fee',
      );
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();

      expect(find.byKey(const Key('receipt-amount-breakdown')), findsOneWidget);
      expect(find.text('₹4100.00'), findsOneWidget);
      expect(find.text('₹450.00'), findsNWidgets(2));
      expect(find.text('₹5000.00'), findsOneWidget);

      await tester.tap(find.byKey(const Key('receipt-market-dropdown')));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Second Market').last);
      await tester.pumpAndSettle();
      expect(fieldText(const Key('receipt-base-amount')), '4100.00');
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();
      expect(find.byKey(const Key('receipt-amount-breakdown')), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );

  testWidgets('manual amount refreshes the server quote and breakdown', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final repository = _FakeReceiptRepository(role: 'Admin');
    await _mountScreen(tester, role: 'Admin', repository: repository);
    await _selectMarketAndType(tester);
    await _enterPtn(tester);

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '1');
    await tester.pump();
    expect(
      tester
          .widget<EditableText>(
            find.descendant(
              of: find.byKey(const Key('receipt-base-amount')),
              matching: find.byType(EditableText),
            ),
          )
          .readOnly,
      isFalse,
    );

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(find.text('₹130.34'), findsNWidgets(3));
    expect(find.text('₹9.00'), findsNWidgets(2));
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
      isNotNull,
    );

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '250');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(find.text('₹308.34'), findsNWidgets(3));
    expect(find.text('₹23.00'), findsNWidgets(2));
    expect(find.text('₹130.34'), findsNothing);

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '0');
    await tester.pump();
    expect(
      find.text(
        AppLocalizations.of(tester.element(find.byType(ReceiptCreateScreen)))!
            .receiptPositiveAmountRequired,
      ),
      findsOneWidget,
    );
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '');
    await tester.pump();
    expect(
      find.text(
        AppLocalizations.of(tester.element(find.byType(ReceiptCreateScreen)))!
            .receiptPositiveAmountRequired,
      ),
      findsOneWidget,
    );
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '-1');
    await tester.pump();
    expect(
      tester
          .widget<EditableText>(
            find.descendant(
              of: find.byKey(const Key('receipt-base-amount')),
              matching: find.byType(EditableText),
            ),
          )
          .controller
          .text,
      isEmpty,
    );
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
      isNull,
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets(
    'manual pricing keeps taxes in the total without displaying separate lines',
    (tester) async {
      tester.view.physicalSize = const Size(390, 900);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);

      final repository = _FakeReceiptRepository(
        role: 'Admin',
        failManualQuoteForAdmin: true,
      );
      await _mountScreen(tester, role: 'Admin', repository: repository);
      await _selectMarketAndType(tester);
      await _enterPtn(tester);
      await tester.enterText(
        find.byKey(const Key('receipt-base-amount')),
        '100',
      );
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();

      final strings = AppLocalizations.of(
        tester.element(find.byType(ReceiptCreateScreen)),
      )!;
      expect(find.text('₹100.00'), findsNothing);
      expect(find.text('CGST'), findsNothing);
      expect(find.text('SGST'), findsNothing);
      expect(find.text('₹12.34'), findsNothing);
      expect(find.text('₹130.34'), findsNothing);
      expect(find.text(strings.receiptRateNotConfigured), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );

  testWidgets(
    'admin can enter an amount when the initial quote has no configured rate',
    (tester) async {
      tester.view.physicalSize = const Size(390, 900);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);

      final repository = _FakeReceiptRepository(
        role: 'Admin',
        failInitialQuoteForAdmin: true,
      );
      await _mountScreen(tester, role: 'Admin', repository: repository);
      await _selectMarketAndType(tester);
      await _enterPtn(tester);

      final strings = AppLocalizations.of(
        tester.element(find.byType(ReceiptCreateScreen)),
      )!;
      expect(find.text(strings.receiptRateNotConfigured), findsOneWidget);
      expect(
        tester
            .widget<EditableText>(
              find.descendant(
                of: find.byKey(const Key('receipt-base-amount')),
                matching: find.byType(EditableText),
              ),
            )
            .readOnly,
        isFalse,
      );

      await tester.enterText(
        find.byKey(const Key('receipt-base-amount')),
        '100',
      );
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();

      expect(find.text('₹9.00'), findsNothing);
      expect(find.text('₹130.34'), findsNothing);
      expect(find.text(strings.receiptRateNotConfigured), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );

  testWidgets('double-tapping review starts only one quote request', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final repository = _FakeReceiptRepository(role: 'Admin');
    await _mountScreen(tester, role: 'Admin', repository: repository);
    await _selectMarketAndType(tester);
    await _enterPtn(tester);
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const Key('receipt-property-number')),
      'GALE-1',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-name')),
      'Test Customer',
    );
    await tester.enterText(
      find.byKey(const Key('receipt-customer-mobile')),
      '9876543210',
    );
    await tester.pumpAndSettle();

    final quoteCallsBeforeReview = repository.quoteCalls;
    await _ensureVisible(tester, find.text('Make Payment'));
    await tester.tap(find.text('Make Payment'));
    await tester.tap(find.text('Make Payment'), warnIfMissed: false);
    await tester.pumpAndSettle();

    expect(repository.quoteCalls, quoteCallsBeforeReview + 1);
    expect(tester.takeException(), isNull);
  });

  testWidgets('market and type changes clear the previous quote and amount', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Admin');
    await _selectMarketAndType(tester);
    await _enterPtn(tester);
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(find.text('₹130.34'), findsNWidgets(3));

    final fields = find.byType(DropdownButtonFormField<int>);
    await tester.ensureVisible(fields.at(0));
    await tester.tap(fields.at(0));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Second Market').last);
    await tester.pumpAndSettle();
    expect(find.text('₹130.34'), findsNothing);
    expect(
      tester
          .widget<EditableText>(
            find.descendant(
              of: find.byKey(const Key('receipt-base-amount')),
              matching: find.byType(EditableText),
            ),
          )
          .controller
          .text,
      isEmpty,
    );

    await tester.ensureVisible(fields.at(1));
    await tester.tap(fields.at(1));
    await tester.pumpAndSettle();
    await tester.tap(find.text('OTA').last);
    await tester.pumpAndSettle();
    expect(find.text('Base / Rent Amount (INR) *'), findsOneWidget);
    expect(find.text('₹130.34'), findsNothing);
    expect(tester.takeException(), isNull);
  });
}

class _FakeCustomerRepository extends Fake implements CustomerRepository {
  _FakeCustomerRepository({this.matches = const []});

  final List<CustomerLookup> matches;
  final List<int?> marketIds = [];
  var lookupCalls = 0;

  @override
  Future<List<CustomerLookup>> lookupByPtn(
    String ptnNumber, {
    int? marketId,
  }) async {
    lookupCalls++;
    marketIds.add(marketId);
    return matches;
  }
}

const _defaultReceiptFieldSettings = [
  ReceiptFieldConfiguration(
    fieldKey: 'PTNNumber',
    fieldLabel: 'PTN Number',
    fieldType: 'Text',
    isVisible: true,
    isRequired: false,
    displayOrder: 10,
    isSystemRequired: false,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'Market',
    fieldLabel: 'Market',
    fieldType: 'Select',
    isVisible: true,
    isRequired: true,
    displayOrder: 20,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'ReceiptType',
    fieldLabel: 'Receipt Type',
    fieldType: 'Select',
    isVisible: true,
    isRequired: true,
    displayOrder: 30,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'Peth',
    fieldLabel: 'Peth',
    fieldType: 'Select',
    isVisible: true,
    isRequired: true,
    displayOrder: 40,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'Zone',
    fieldLabel: 'Zone',
    fieldType: 'Select',
    isVisible: true,
    isRequired: false,
    displayOrder: 50,
    isSystemRequired: false,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'SourceNumber',
    fieldLabel: 'Property / Source Number',
    fieldType: 'Text',
    isVisible: true,
    isRequired: true,
    displayOrder: 60,
    conditionFieldKey: 'ReceiptType',
    conditionValue: 'GALE|OTA|HAWKER',
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'CustomerName',
    fieldLabel: 'Customer Name',
    fieldType: 'Text',
    isVisible: true,
    isRequired: true,
    displayOrder: 70,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'CustomerMobile',
    fieldLabel: 'Mobile Number',
    fieldType: 'Phone',
    isVisible: true,
    isRequired: true,
    displayOrder: 80,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'BusinessType',
    fieldLabel: 'Business Type',
    fieldType: 'Text',
    isVisible: true,
    isRequired: false,
    displayOrder: 90,
    isSystemRequired: false,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'PropertyAddress',
    fieldLabel: 'Address',
    fieldType: 'Multiline',
    isVisible: true,
    isRequired: false,
    displayOrder: 100,
    isSystemRequired: false,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'BaseAmount',
    fieldLabel: 'Base / Rent Amount (INR)',
    fieldType: 'Money',
    isVisible: true,
    isRequired: true,
    displayOrder: 110,
    isSystemRequired: true,
    configVersion: 1,
  ),
  ReceiptFieldConfiguration(
    fieldKey: 'PaymentMode',
    fieldLabel: 'Payment Mode',
    fieldType: 'Select',
    isVisible: true,
    isRequired: true,
    displayOrder: 120,
    isSystemRequired: true,
    configVersion: 1,
  ),
];

Future<void> _mountScreen(
  WidgetTester tester, {
  required String role,
  _FakeReceiptRepository? repository,
  CustomerRepository? customerRepository,
  PaymentRepository? paymentRepository,
  bool selectPeth = true,
  List<ReceiptType> receiptTypes = const [_ota, _gale],
  List<AssignedMarket>? assignedMarkets,
}) async {
  final user = AuthUser(
    userId: 7,
    employeeSerialNo: 7,
    fullName: 'Test User',
    mobileNumber: '9876543210',
    role: role,
    permissions: const {},
    assignedMarkets:
        assignedMarkets ??
        const [
          AssignedMarket(
            marketId: 1,
            marketName: 'DAV College',
            isPrimary: true,
          ),
        ],
  );
  await tester.pumpWidget(
    ProviderScope(
      overrides: [
        marketListProvider.overrideWith(
          (ref) async => const [_market, _secondMarket],
        ),
        receiptTypeListProvider.overrideWith((ref) async => receiptTypes),
        pethListProvider.overrideWith((ref) async => const [_peth]),
        zoneListProvider.overrideWith((ref) async => const <Zone>[]),
        receiptFieldConfigurationProvider.overrideWith(
          (ref) async => _defaultReceiptFieldSettings,
        ),
        customerRepositoryProvider.overrideWithValue(
          customerRepository ?? _FakeCustomerRepository(),
        ),
        authControllerProvider.overrideWith(
          () => _TestAuthController(
            AuthSession(
              accessToken: 'access',
              refreshToken: 'refresh',
              user: user,
            ),
          ),
        ),
        receiptRepositoryProvider.overrideWithValue(
          repository ?? _FakeReceiptRepository(role: role),
        ),
        if (paymentRepository != null)
          paymentRepositoryProvider.overrideWithValue(paymentRepository),
      ],
      child: MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: const ReceiptCreateScreen(),
      ),
    ),
  );
  await tester.pumpAndSettle();
  if (selectPeth) {
    await tester.tap(find.byKey(const Key('receipt-peth-dropdown')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('विठ्ठल पेठ (Vithal Peth)').last);
    await tester.pumpAndSettle();
  }
}

Future<void> _selectMarketAndType(WidgetTester tester) async {
  final fields = find.byType(DropdownButtonFormField<int>);
  await tester.tap(fields.at(0));
  await tester.pumpAndSettle();
  await tester.tap(find.text('DAV College').last);
  await tester.pumpAndSettle();
  await tester.tap(fields.at(1));
  await tester.pumpAndSettle();
  await tester.tap(find.text('Gale').last);
  await tester.pumpAndSettle();
}

Future<void> _enterPtn(WidgetTester tester) async {
  await tester.enterText(
    find.byKey(const Key('receipt-ptn-number')),
    'PTN-TEST',
  );
  await tester.enterText(
    find.byKey(const Key('receipt-property-number')),
    'GALE-TEST',
  );
  await tester.pump(const Duration(milliseconds: 400));
  await tester.pumpAndSettle();
}

Future<void> _ensureVisible(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
}

const _market = Market(
  marketId: 1,
  marketCode: 'DAV',
  marketName: 'DAV College',
  marketNameMr: null,
  address: null,
  ward: null,
  isActive: true,
);

const _secondMarket = Market(
  marketId: 2,
  marketCode: 'SECOND',
  marketName: 'Second Market',
  marketNameMr: null,
  address: null,
  ward: null,
  isActive: true,
);

const _ota = ReceiptType(
  receiptTypeId: 1,
  typeName: 'OTA',
  fixedBaseAmount: null,
);

const _gale = ReceiptType(
  receiptTypeId: 2,
  typeName: 'Gale',
  fixedBaseAmount: null,
);

const _pheri = ReceiptType(
  receiptTypeId: 3,
  typeName: 'Pheri Parvana',
  fixedBaseAmount: 4100,
);

const _hawker = ReceiptType(
  receiptTypeId: 4,
  typeName: 'Hawker',
  fixedBaseAmount: 25,
);

const _peth = Peth(
  pethId: 1,
  externalPethId: 1,
  nameMr: 'विठ्ठल पेठ',
  nameEn: 'Vithal Peth',
);

DateTime _financialYearStart(DateTime date) =>
    DateTime(date.month >= 4 ? date.year : date.year - 1, 4, 1);

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession? session;

  @override
  Future<AuthSession?> build() async => session;
}

class _FakeReceiptRepository extends Fake implements ReceiptRepository {
  _FakeReceiptRepository({
    required this.role,
    this.failInitialQuoteForAdmin = false,
    this.failManualQuoteForAdmin = false,
  });

  final String role;
  final bool failInitialQuoteForAdmin;
  final bool failManualQuoteForAdmin;
  var quoteCalls = 0;
  ReceiptDraft? createdDraft;

  @override
  Future<ReceiptCreated> createCash(
    ReceiptDraft draft, {
    required String idempotencyKey,
  }) async {
    createdDraft = draft;
    return const ReceiptCreated(
      receiptId: 1,
      receiptNumber: '2026-27-0001',
      status: 'Paid',
      paymentMode: 'Cash',
    );
  }

  @override
  Future<ReceiptQuote> quote(ReceiptDraft draft) async {
    quoteCalls++;
    if (draft.receiptTypeId == _hawker.receiptTypeId) {
      return const ReceiptQuote(
        baseAmount: 25,
        cgstAmount: 0,
        sgstAmount: 0,
        parvanaFeeAmount: 0,
        totalAmount: 25,
        financialYear: '2026-27',
      );
    }
    if (draft.businessType != null && draft.licenseValidFrom != null) {
      final amount = draft.baseAmount ?? 4100;
      return ReceiptQuote(
        baseAmount: amount,
        cgstAmount: 450,
        sgstAmount: 450,
        parvanaFeeAmount: 0,
        totalAmount: amount + 900,
        financialYear: '2026-27',
      );
    }

    if ((role == 'Admin' && failInitialQuoteForAdmin) ||
        (role == 'Admin' &&
            failManualQuoteForAdmin &&
            draft.baseAmount != null)) {
      throw const ApiException(
        'No active fixed amount or rate card exists for this market and receipt type.',
        code: 'rate_not_configured',
      );
    }

    final amount = draft.baseAmount ?? 100;
    final tax = (amount * 0.09).roundToDouble();
    return ReceiptQuote(
      baseAmount: amount,
      cgstAmount: tax,
      sgstAmount: tax,
      parvanaFeeAmount: 12.34,
      totalAmount: amount + tax + tax + 12.34,
      financialYear: '2026-27',
      canEnterBaseAmount: true,
      requiresManualAmount: false,
    );
  }
}

class _FakePaymentRepository extends Fake implements PaymentRepository {
  @override
  Future<PaymentOrder> createOrder(
    ReceiptDraft draft, {
    required String idempotencyKey,
  }) async => const PaymentOrder(
    orderId: 'order_test',
    amountInPaise: 13034,
    currency: 'INR',
    keyId: 'rzp_test_key',
  );
}
