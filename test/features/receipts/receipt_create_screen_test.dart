import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:mandai/app/providers.dart';
import 'package:mandai/features/auth/application/auth_controller.dart';
import 'package:mandai/features/auth/data/auth_models.dart';
import 'package:mandai/features/markets/application/market_providers.dart';
import 'package:mandai/features/markets/data/market_repository.dart';
import 'package:mandai/features/receipts/application/receipt_providers.dart';
import 'package:mandai/features/receipts/data/receipt_repository.dart';
import 'package:mandai/features/receipts/data/receipt_type_repository.dart';
import 'package:mandai/features/payments/data/payment_repository.dart';
import 'package:mandai/features/receipts/presentation/receipt_create_screen.dart';
import 'package:mandai/l10n/generated/app_localizations.dart';
import 'package:mandai/core/network/api_exception.dart';

void main() {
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
        find.text(
          AppLocalizations.of(tester.element(find.byType(ReceiptCreateScreen)))!
              .receiptManualAmountInfo,
        ),
        findsOneWidget,
      );
      expect(
        tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
        isNull,
        reason: 'review must wait for a valid manual amount at width $width',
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
      await tester.enterText(find.byType(TextFormField).at(2), 'Test Customer');
      await tester.enterText(find.byType(TextFormField).at(3), '9876543210');
      await tester.pumpAndSettle();

      await tester.tap(find.text('Make Payment'));
      await tester.pumpAndSettle();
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

  testWidgets('employee without pricing stays read-only and cannot continue', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(360, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Employee');
    await _selectMarketAndType(tester);

    final amountField = tester.widget<EditableText>(
      find.descendant(
        of: find.byKey(const Key('receipt-base-amount')),
        matching: find.byType(EditableText),
      ),
    );
    expect(amountField.readOnly, isTrue);
    expect(
      find.text(
        AppLocalizations.of(tester.element(find.byType(ReceiptCreateScreen)))!
            .receiptRateNotConfigured,
      ),
      findsOneWidget,
    );
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
      isNull,
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets('Market Officer can enter an unconfigured OTA/Gale amount', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await _mountScreen(tester, role: 'Market Officer');
    await _selectMarketAndType(tester);

    final amountField = tester.widget<EditableText>(
      find.descendant(
        of: find.byKey(const Key('receipt-base-amount')),
        matching: find.byType(EditableText),
      ),
    );
    expect(amountField.readOnly, isFalse);
    expect(
      find.text(
        AppLocalizations.of(tester.element(find.byType(ReceiptCreateScreen)))!
            .receiptManualAmountInfo,
      ),
      findsOneWidget,
    );

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();

    expect(find.text('₹130.34'), findsOneWidget);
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
    expect(find.text('₹130.34'), findsOneWidget);
    expect(find.text('₹9.00'), findsNWidgets(2));
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton)).onPressed,
      isNotNull,
    );

    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '250');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(find.text('₹307.34'), findsOneWidget);
    expect(find.text('₹22.50'), findsNWidgets(2));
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
    'manual pricing shows separate tax lines if the quote endpoint reports no rate',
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
      await tester.enterText(
        find.byKey(const Key('receipt-base-amount')),
        '100',
      );
      await tester.pump(const Duration(milliseconds: 400));
      await tester.pumpAndSettle();

      final strings = AppLocalizations.of(
        tester.element(find.byType(ReceiptCreateScreen)),
      )!;
      expect(find.text('₹100.00'), findsOneWidget);
      expect(find.text('₹9.00'), findsNWidgets(2));
      expect(find.text('₹12.34'), findsOneWidget);
      expect(find.text('₹130.34'), findsOneWidget);
      expect(find.text(strings.receiptRateNotConfigured), findsNothing);
      expect(find.text(strings.receiptManualQuoteUnavailable), findsOneWidget);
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

      final strings = AppLocalizations.of(
        tester.element(find.byType(ReceiptCreateScreen)),
      )!;
      expect(find.text(strings.receiptManualAmountInfo), findsOneWidget);
      expect(find.text(strings.receiptRateNotConfigured), findsNothing);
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

      expect(find.text('₹9.00'), findsNWidgets(2));
      expect(find.text('₹130.34'), findsOneWidget);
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
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const Key('receipt-property-number')),
      'GALE-1',
    );
    await tester.enterText(find.byType(TextFormField).at(2), 'Test Customer');
    await tester.enterText(find.byType(TextFormField).at(3), '9876543210');
    await tester.pumpAndSettle();

    final quoteCallsBeforeReview = repository.quoteCalls;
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
    await tester.enterText(find.byKey(const Key('receipt-base-amount')), '100');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(find.text('₹130.34'), findsOneWidget);

    final fields = find.byType(DropdownButtonFormField<int>);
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

    await tester.tap(fields.at(1));
    await tester.pumpAndSettle();
    await tester.tap(find.text('OTA').last);
    await tester.pumpAndSettle();
    expect(find.text('OTA amount *'), findsOneWidget);
    expect(find.text('Gale amount *'), findsNothing);
    expect(find.text('₹130.34'), findsNothing);
    expect(tester.takeException(), isNull);
  });
}

Future<void> _mountScreen(
  WidgetTester tester, {
  required String role,
  _FakeReceiptRepository? repository,
  PaymentRepository? paymentRepository,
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
  fixedBaseAmount: null,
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

  @override
  Future<ReceiptQuote> quote(ReceiptDraft draft) async {
    quoteCalls++;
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

    if ((role == 'Employee' && draft.businessType == null) ||
        (role == 'Admin' &&
            failInitialQuoteForAdmin &&
            draft.baseAmount == null) ||
        (role == 'Admin' &&
            failManualQuoteForAdmin &&
            draft.baseAmount != null)) {
      throw const ApiException(
        'No active fixed amount or rate card exists for this market and receipt type.',
        code: 'rate_not_configured',
      );
    }

    final amount = draft.baseAmount;
    if (amount == null) {
      return const ReceiptQuote(
        baseAmount: null,
        cgstAmount: null,
        sgstAmount: null,
        parvanaFeeAmount: 12.34,
        totalAmount: null,
        financialYear: '2026-27',
        canEnterBaseAmount: true,
        requiresManualAmount: true,
      );
    }

    final tax = double.parse((amount * 0.09).toStringAsFixed(2));
    return ReceiptQuote(
      baseAmount: amount,
      cgstAmount: tax,
      sgstAmount: tax,
      parvanaFeeAmount: 12.34,
      totalAmount: amount + tax + tax + 12.34,
      financialYear: '2026-27',
      canEnterBaseAmount: true,
      requiresManualAmount: true,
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
