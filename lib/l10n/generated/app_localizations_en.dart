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
  String get manageCustomers => 'Manage customers';

  @override
  String get manageCustomersSubtitle =>
      'Create, edit and manage customer records';

  @override
  String get customerSearchHint => 'Name, mobile or email';

  @override
  String get searchCustomers => 'Search';

  @override
  String get addCustomer => 'Add customer';

  @override
  String get editCustomer => 'Edit customer';

  @override
  String get customerActions => 'Customer actions';

  @override
  String get deleteUnreferencedCustomer => 'Delete if unreferenced';

  @override
  String get customerDeleteConfirmation =>
      'Customers linked to properties or receipts cannot be deleted.';

  @override
  String get customerNameRequired => 'Enter a customer name.';

  @override
  String get customerMobileInvalid => 'Enter a valid 10-digit mobile number.';

  @override
  String get customerEmailInvalid => 'Enter a valid email address.';

  @override
  String get customerSaved => 'Customer saved.';

  @override
  String get customerDeleted => 'Customer deleted.';

  @override
  String get customerLoadFailed => 'Could not load customers.';

  @override
  String get markets => 'Markets';

  @override
  String get manageMarkets => 'Manage markets';

  @override
  String get manageMarketsSubtitle => 'Create, edit and deactivate markets';

  @override
  String get manageEmployees => 'Manage employees';

  @override
  String get manageEmployeesSubtitle =>
      'Search, add, edit and deactivate employee accounts';

  @override
  String get manageEmployeeMarkets => 'Manage market assignments';

  @override
  String get employeeMarketsSaved => 'Employee market assignments saved.';

  @override
  String get employeePrimaryMarket => 'Primary market';

  @override
  String get employeePrimaryMarketHint =>
      'Choose one selected market as primary.';

  @override
  String get employeeSelectPrimaryMarket => 'Select one primary market.';

  @override
  String get employeeNoMarkets => 'No active markets are available.';

  @override
  String get employees => 'Employees';

  @override
  String get addEmployee => 'Add employee';

  @override
  String get editEmployee => 'Edit employee';

  @override
  String get employeeName => 'Full name';

  @override
  String get employeeMobile => 'Mobile number';

  @override
  String get employeeEmail => 'Email (optional)';

  @override
  String get employeeRole => 'Role';

  @override
  String get employeeActions => 'Employee actions';

  @override
  String get employeeSearchHint => 'Search name, mobile, email, ID or role';

  @override
  String get searchEmployees => 'Search';

  @override
  String get employeeLoadFailed => 'Could not load employees.';

  @override
  String get employeeNameRequired => 'Enter the employee\'s full name.';

  @override
  String get employeeMobileRequired => 'Enter a mobile number.';

  @override
  String get employeeMobileInvalid => 'Enter a 10-digit mobile number.';

  @override
  String get employeeRoleRequired => 'Select a role.';

  @override
  String get noActiveEmployeeRoles => 'No active roles are available.';

  @override
  String get employeeSaved => 'Employee details saved.';

  @override
  String get employeeDeactivateConfirmation =>
      'Deactivate this employee? Existing receipts and audit history will be preserved.';

  @override
  String get employeeDeactivated => 'Employee deactivated.';

  @override
  String get employeeActivated => 'Employee reactivated.';

  @override
  String get activate => 'Activate';

  @override
  String get previousPage => 'Previous page';

  @override
  String get nextPage => 'Next page';

  @override
  String get marketLoadFailed => 'Could not load markets.';

  @override
  String get createMarket => 'Add market';

  @override
  String get editMarket => 'Edit market';

  @override
  String get marketCode => 'Market code';

  @override
  String get marketName => 'Market name';

  @override
  String get marketNameMarathi => 'Market name (Marathi)';

  @override
  String get address => 'Address';

  @override
  String get ward => 'Ward';

  @override
  String get save => 'Save';

  @override
  String get cancel => 'Cancel';

  @override
  String get deactivate => 'Deactivate';

  @override
  String get deactivateMarketConfirmation =>
      'Deactivate this market? Existing receipts and history will be preserved.';

  @override
  String get marketSaved => 'Market saved.';

  @override
  String get marketDeactivated => 'Market deactivated.';

  @override
  String get marketCodeRequired => 'Enter a market code.';

  @override
  String get marketNameRequired => 'Enter a market name.';

  @override
  String get inactive => 'Inactive';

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
      'Enter the base amount. The total includes applicable taxes and fees.';

  @override
  String get receiptManualEstimateInfo =>
      'Preview only; the server confirms the final amounts before payment.';

  @override
  String get receiptManualQuoteUnavailable =>
      'The server could not confirm this amount. Retry before continuing.';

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
  String get receiptPtnNumber => 'PTN Number';

  @override
  String get receiptPeth => 'Peth (Marathi / English) *';

  @override
  String get receiptFindPeth => 'Find Peth';

  @override
  String get receiptZoneOptional => 'Zone (optional)';

  @override
  String get receiptPethRequired => 'Select an active Peth.';

  @override
  String get receiptZoneInvalid => 'Select an active Zone or leave it blank.';

  @override
  String get receiptLookupCustomer => 'Look up customer';

  @override
  String get receiptCustomerLookupLoading =>
      'Loading mapped customer information…';

  @override
  String get receiptCustomerLookupAmbiguous =>
      'More than one customer mapping matches this PTN Number. Verify it and enter details manually.';

  @override
  String get receiptCustomerLookupNotFound =>
      'No customer record was found for this PTN Number.';

  @override
  String get receiptCustomerSourceMismatch =>
      'The selected receipt type does not match this PTN Number.';

  @override
  String get receiptCustomerMarketMismatch =>
      'The selected market does not match this PTN Number.';

  @override
  String get receiptFinancialSummaryTitle =>
      'Previous balance and payable amount';

  @override
  String get receiptNoZone => 'No Zone';

  @override
  String get receiptBusinessType => 'Business Type';

  @override
  String get receiptPreviousAmount => 'Previous Amount';

  @override
  String get receiptPreviousAmountPaid => 'Previous Amount Paid';

  @override
  String get receiptPreviousOutstanding => 'Previous Outstanding Balance';

  @override
  String get receiptCurrentAmount => 'Current Amount';

  @override
  String get receiptTotalPayable => 'Total Payable Amount';

  @override
  String get receiptAmountReceived => 'Amount Received';

  @override
  String get receiptRemainingBalance => 'Pending Balance';

  @override
  String get receiptAmountReceivedInvalid =>
      'Enter an amount greater than zero and no more than the total payable amount, with up to two decimal places.';

  @override
  String get noData => 'No records found.';

  @override
  String get apiNotConfigured =>
      'The Mandai API address has not been configured.';

  @override
  String get accessDenied =>
      'You do not have permission to view this information.';
}
