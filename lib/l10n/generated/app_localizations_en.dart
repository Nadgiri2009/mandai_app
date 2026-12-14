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
  String get noData => 'No records found.';

  @override
  String get apiNotConfigured =>
      'The Mandai API address has not been configured.';

  @override
  String get accessDenied =>
      'You do not have permission to view this information.';
}
