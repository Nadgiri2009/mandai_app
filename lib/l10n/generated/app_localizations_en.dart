// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class AppLocalizationsEn extends AppLocalizations {
  AppLocalizationsEn([String locale = 'en']) : super(locale);

  @override
  String get appTitle => 'Mandai Management';

  @override
  String get loginTitle => 'Sign in';

  @override
  String get loginSubtitle => 'Use your registered mobile number to continue.';

  @override
  String get mobileNumber => 'Mobile number';

  @override
  String get requestOtp => 'Request OTP';

  @override
  String get otpCode => '6-digit OTP';

  @override
  String get verifyAndContinue => 'Verify and continue';

  @override
  String get dashboard => 'Dashboard';

  @override
  String get receipts => 'Receipts';

  @override
  String get customers => 'Customers';

  @override
  String get markets => 'Markets';

  @override
  String get reports => 'Reports';

  @override
  String get auditLogs => 'Audit logs';

  @override
  String get masters => 'Masters';

  @override
  String get profile => 'Profile';

  @override
  String get todayCollection => 'Today\'s collection';

  @override
  String get monthCollection => 'This month\'s collection';

  @override
  String get cashCollection => 'Cash';

  @override
  String get onlineCollection => 'Online';

  @override
  String get totalReceipts => 'Paid receipts';

  @override
  String get pendingReceipts => 'Pending receipts';

  @override
  String get refresh => 'Refresh';

  @override
  String get language => 'Language';

  @override
  String get english => 'English';

  @override
  String get marathi => 'मराठी';

  @override
  String get logout => 'Sign out';

  @override
  String get retry => 'Retry';

  @override
  String get receiptOtaAmount => 'OTA amount';

  @override
  String get receiptGaleAmount => 'Gale amount';

  @override
  String get receiptPheriMainAmount => 'Main Pheri Parvana';

  @override
  String get receiptBaseAmount => 'Base amount';

  @override
  String get receiptCgst => 'CGST';

  @override
  String get receiptSgst => 'SGST';

  @override
  String get receiptParvanaFee => 'Parvana fee';

  @override
  String get receiptTotalAmount => 'Total amount';

  @override
  String get receiptManualAmountInfo =>
      'No fixed amount or active rate card is configured. Enter the base amount manually.';

  @override
  String get receiptRateNotConfigured =>
      'No active fixed amount or rate card exists for this market and receipt type.';

  @override
  String get receiptManualPricingForbidden =>
      'Your role cannot enter a manual OTA/Gale amount.';

  @override
  String get receiptGettingAmount => 'Getting the configured amount…';

  @override
  String get receiptRefreshAmount => 'Refresh amount';

  @override
  String get receiptPositiveAmountRequired => 'Enter a positive amount.';

  @override
  String get receiptPheriDetailsPrompt =>
      'Complete the Pheri details to load the configured amount.';

  @override
  String get receiptServerCalculatedAmount => 'Server-calculated amount';

  @override
  String receiptFinancialYear(String year) {
    return 'Financial year: $year';
  }

  @override
  String get noData => 'No records found.';

  @override
  String get apiNotConfigured =>
      'The Mandai API address has not been configured.';

  @override
  String get accessDenied =>
      'You do not have permission to view this information.';
}
