import 'package:material_ui/material_ui.dart';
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
    await tester.tap(find.text('Review and continue'));
    await tester.tap(find.text('Review and continue'), warnIfMissed: false);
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
}) async {
  final user = AuthUser(
    userId: 7,
    employeeSerialNo: 7,
    fullName: 'Test User',
    mobileNumber: '9876543210',
    role: role,
    permissions: const {},
    assignedMarkets: const [
      AssignedMarket(marketId: 1, marketName: 'DAV College', isPrimary: true),
    ],
  );
  await tester.pumpWidget(
    ProviderScope(
      overrides: [
        marketListProvider.overrideWith(
          (ref) async => const [_market, _secondMarket],
        ),
        receiptTypeListProvider.overrideWith(
          (ref) async => const [_ota, _gale],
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

class _TestAuthController extends AuthController {
  _TestAuthController(this.session);

  final AuthSession? session;

  @override
  Future<AuthSession?> build() async => session;
}

class _FakeReceiptRepository extends Fake implements ReceiptRepository {
  _FakeReceiptRepository({required this.role});

  final String role;
  var quoteCalls = 0;

  @override
  Future<ReceiptQuote> quote(ReceiptDraft draft) async {
    quoteCalls++;
    if (role == 'Employee') {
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
