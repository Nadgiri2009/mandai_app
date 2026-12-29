import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:material_ui/material_ui.dart' show GlobalMaterialLocalizations;
import 'package:intl/intl.dart' as intl;

import 'app_localizations_en.dart';
import 'app_localizations_mr.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppLocalizations
/// returned by `AppLocalizations.of(context)`.
///
/// Applications need to include `AppLocalizations.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'generated/app_localizations.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppLocalizations.localizationsDelegates,
///   supportedLocales: AppLocalizations.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppLocalizations.supportedLocales
/// property.
abstract class AppLocalizations {
  AppLocalizations(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppLocalizations? of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations);
  }

  static const LocalizationsDelegate<AppLocalizations> delegate =
      _AppLocalizationsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegates.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        ...GlobalMaterialLocalizations.delegates,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('en'),
    Locale('mr'),
  ];

  /// No description provided for @appTitle.
  ///
  /// In en, this message translates to:
  /// **'Mandai Management'**
  String get appTitle;

  /// No description provided for @loginTitle.
  ///
  /// In en, this message translates to:
  /// **'Sign in'**
  String get loginTitle;

  /// No description provided for @loginSubtitle.
  ///
  /// In en, this message translates to:
  /// **'Use your registered mobile number to continue.'**
  String get loginSubtitle;

  /// No description provided for @mobileNumber.
  ///
  /// In en, this message translates to:
  /// **'Mobile number'**
  String get mobileNumber;

  /// No description provided for @requestOtp.
  ///
  /// In en, this message translates to:
  /// **'Request OTP'**
  String get requestOtp;

  /// No description provided for @otpCode.
  ///
  /// In en, this message translates to:
  /// **'6-digit OTP'**
  String get otpCode;

  /// No description provided for @verifyAndContinue.
  ///
  /// In en, this message translates to:
  /// **'Verify and continue'**
  String get verifyAndContinue;

  /// No description provided for @dashboard.
  ///
  /// In en, this message translates to:
  /// **'Dashboard'**
  String get dashboard;

  /// No description provided for @receipts.
  ///
  /// In en, this message translates to:
  /// **'Receipts'**
  String get receipts;

  /// No description provided for @customers.
  ///
  /// In en, this message translates to:
  /// **'Customers'**
  String get customers;

  /// No description provided for @manageCustomers.
  ///
  /// In en, this message translates to:
  /// **'Manage customers'**
  String get manageCustomers;

  /// No description provided for @manageCustomersSubtitle.
  ///
  /// In en, this message translates to:
  /// **'Create, edit and manage customer records'**
  String get manageCustomersSubtitle;

  /// No description provided for @customerSearchHint.
  ///
  /// In en, this message translates to:
  /// **'Name, mobile or email'**
  String get customerSearchHint;

  /// No description provided for @searchCustomers.
  ///
  /// In en, this message translates to:
  /// **'Search'**
  String get searchCustomers;

  /// No description provided for @addCustomer.
  ///
  /// In en, this message translates to:
  /// **'Add customer'**
  String get addCustomer;

  /// No description provided for @editCustomer.
  ///
  /// In en, this message translates to:
  /// **'Edit customer'**
  String get editCustomer;

  /// No description provided for @customerActions.
  ///
  /// In en, this message translates to:
  /// **'Customer actions'**
  String get customerActions;

  /// No description provided for @deleteUnreferencedCustomer.
  ///
  /// In en, this message translates to:
  /// **'Delete if unreferenced'**
  String get deleteUnreferencedCustomer;

  /// No description provided for @customerDeleteConfirmation.
  ///
  /// In en, this message translates to:
  /// **'Customers linked to properties or receipts cannot be deleted.'**
  String get customerDeleteConfirmation;

  /// No description provided for @customerNameRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter a customer name.'**
  String get customerNameRequired;

  /// No description provided for @customerMobileInvalid.
  ///
  /// In en, this message translates to:
  /// **'Enter a valid 10-digit mobile number.'**
  String get customerMobileInvalid;

  /// No description provided for @customerEmailInvalid.
  ///
  /// In en, this message translates to:
  /// **'Enter a valid email address.'**
  String get customerEmailInvalid;

  /// No description provided for @customerSaved.
  ///
  /// In en, this message translates to:
  /// **'Customer saved.'**
  String get customerSaved;

  /// No description provided for @customerDeleted.
  ///
  /// In en, this message translates to:
  /// **'Customer deleted.'**
  String get customerDeleted;

  /// No description provided for @customerLoadFailed.
  ///
  /// In en, this message translates to:
  /// **'Could not load customers.'**
  String get customerLoadFailed;

  /// No description provided for @markets.
  ///
  /// In en, this message translates to:
  /// **'Markets'**
  String get markets;

  /// No description provided for @manageMarkets.
  ///
  /// In en, this message translates to:
  /// **'Manage markets'**
  String get manageMarkets;

  /// No description provided for @manageMarketsSubtitle.
  ///
  /// In en, this message translates to:
  /// **'Create, edit and deactivate markets'**
  String get manageMarketsSubtitle;

  /// No description provided for @manageEmployees.
  ///
  /// In en, this message translates to:
  /// **'Manage employees'**
  String get manageEmployees;

  /// No description provided for @manageEmployeesSubtitle.
  ///
  /// In en, this message translates to:
  /// **'Search, add, edit and deactivate employee accounts'**
  String get manageEmployeesSubtitle;

  /// No description provided for @manageEmployeeMarkets.
  ///
  /// In en, this message translates to:
  /// **'Manage market assignments'**
  String get manageEmployeeMarkets;

  /// No description provided for @employeeMarketsSaved.
  ///
  /// In en, this message translates to:
  /// **'Employee market assignments saved.'**
  String get employeeMarketsSaved;

  /// No description provided for @employeePrimaryMarket.
  ///
  /// In en, this message translates to:
  /// **'Primary market'**
  String get employeePrimaryMarket;

  /// No description provided for @employeePrimaryMarketHint.
  ///
  /// In en, this message translates to:
  /// **'Choose one selected market as primary.'**
  String get employeePrimaryMarketHint;

  /// No description provided for @employeeSelectPrimaryMarket.
  ///
  /// In en, this message translates to:
  /// **'Select one primary market.'**
  String get employeeSelectPrimaryMarket;

  /// No description provided for @employeeNoMarkets.
  ///
  /// In en, this message translates to:
  /// **'No active markets are available.'**
  String get employeeNoMarkets;

  /// No description provided for @employees.
  ///
  /// In en, this message translates to:
  /// **'Employees'**
  String get employees;

  /// No description provided for @addEmployee.
  ///
  /// In en, this message translates to:
  /// **'Add employee'**
  String get addEmployee;

  /// No description provided for @editEmployee.
  ///
  /// In en, this message translates to:
  /// **'Edit employee'**
  String get editEmployee;

  /// No description provided for @employeeName.
  ///
  /// In en, this message translates to:
  /// **'Full name'**
  String get employeeName;

  /// No description provided for @employeeMobile.
  ///
  /// In en, this message translates to:
  /// **'Mobile number'**
  String get employeeMobile;

  /// No description provided for @employeeEmail.
  ///
  /// In en, this message translates to:
  /// **'Email (optional)'**
  String get employeeEmail;

  /// No description provided for @employeeRole.
  ///
  /// In en, this message translates to:
  /// **'Role'**
  String get employeeRole;

  /// No description provided for @employeeActions.
  ///
  /// In en, this message translates to:
  /// **'Employee actions'**
  String get employeeActions;

  /// No description provided for @employeeSearchHint.
  ///
  /// In en, this message translates to:
  /// **'Search name, mobile, email, ID or role'**
  String get employeeSearchHint;

  /// No description provided for @searchEmployees.
  ///
  /// In en, this message translates to:
  /// **'Search'**
  String get searchEmployees;

  /// No description provided for @employeeLoadFailed.
  ///
  /// In en, this message translates to:
  /// **'Could not load employees.'**
  String get employeeLoadFailed;

  /// No description provided for @employeeNameRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter the employee\'s full name.'**
  String get employeeNameRequired;

  /// No description provided for @employeeMobileRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter a mobile number.'**
  String get employeeMobileRequired;

  /// No description provided for @employeeMobileInvalid.
  ///
  /// In en, this message translates to:
  /// **'Enter a 10-digit mobile number.'**
  String get employeeMobileInvalid;

  /// No description provided for @employeeRoleRequired.
  ///
  /// In en, this message translates to:
  /// **'Select a role.'**
  String get employeeRoleRequired;

  /// No description provided for @noActiveEmployeeRoles.
  ///
  /// In en, this message translates to:
  /// **'No active roles are available.'**
  String get noActiveEmployeeRoles;

  /// No description provided for @employeeSaved.
  ///
  /// In en, this message translates to:
  /// **'Employee details saved.'**
  String get employeeSaved;

  /// No description provided for @employeeDeactivateConfirmation.
  ///
  /// In en, this message translates to:
  /// **'Deactivate this employee? Existing receipts and audit history will be preserved.'**
  String get employeeDeactivateConfirmation;

  /// No description provided for @employeeDeactivated.
  ///
  /// In en, this message translates to:
  /// **'Employee deactivated.'**
  String get employeeDeactivated;

  /// No description provided for @employeeActivated.
  ///
  /// In en, this message translates to:
  /// **'Employee reactivated.'**
  String get employeeActivated;

  /// No description provided for @activate.
  ///
  /// In en, this message translates to:
  /// **'Activate'**
  String get activate;

  /// No description provided for @previousPage.
  ///
  /// In en, this message translates to:
  /// **'Previous page'**
  String get previousPage;

  /// No description provided for @nextPage.
  ///
  /// In en, this message translates to:
  /// **'Next page'**
  String get nextPage;

  /// No description provided for @marketLoadFailed.
  ///
  /// In en, this message translates to:
  /// **'Could not load markets.'**
  String get marketLoadFailed;

  /// No description provided for @createMarket.
  ///
  /// In en, this message translates to:
  /// **'Add market'**
  String get createMarket;

  /// No description provided for @editMarket.
  ///
  /// In en, this message translates to:
  /// **'Edit market'**
  String get editMarket;

  /// No description provided for @marketCode.
  ///
  /// In en, this message translates to:
  /// **'Market code'**
  String get marketCode;

  /// No description provided for @marketName.
  ///
  /// In en, this message translates to:
  /// **'Market name'**
  String get marketName;

  /// No description provided for @marketNameMarathi.
  ///
  /// In en, this message translates to:
  /// **'Market name (Marathi)'**
  String get marketNameMarathi;

  /// No description provided for @address.
  ///
  /// In en, this message translates to:
  /// **'Address'**
  String get address;

  /// No description provided for @ward.
  ///
  /// In en, this message translates to:
  /// **'Ward'**
  String get ward;

  /// No description provided for @save.
  ///
  /// In en, this message translates to:
  /// **'Save'**
  String get save;

  /// No description provided for @cancel.
  ///
  /// In en, this message translates to:
  /// **'Cancel'**
  String get cancel;

  /// No description provided for @deactivate.
  ///
  /// In en, this message translates to:
  /// **'Deactivate'**
  String get deactivate;

  /// No description provided for @deactivateMarketConfirmation.
  ///
  /// In en, this message translates to:
  /// **'Deactivate this market? Existing receipts and history will be preserved.'**
  String get deactivateMarketConfirmation;

  /// No description provided for @marketSaved.
  ///
  /// In en, this message translates to:
  /// **'Market saved.'**
  String get marketSaved;

  /// No description provided for @marketDeactivated.
  ///
  /// In en, this message translates to:
  /// **'Market deactivated.'**
  String get marketDeactivated;

  /// No description provided for @marketCodeRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter a market code.'**
  String get marketCodeRequired;

  /// No description provided for @marketNameRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter a market name.'**
  String get marketNameRequired;

  /// No description provided for @inactive.
  ///
  /// In en, this message translates to:
  /// **'Inactive'**
  String get inactive;

  /// No description provided for @reports.
  ///
  /// In en, this message translates to:
  /// **'Reports'**
  String get reports;

  /// No description provided for @auditLogs.
  ///
  /// In en, this message translates to:
  /// **'Audit logs'**
  String get auditLogs;

  /// No description provided for @masters.
  ///
  /// In en, this message translates to:
  /// **'Masters'**
  String get masters;

  /// No description provided for @profile.
  ///
  /// In en, this message translates to:
  /// **'Profile'**
  String get profile;

  /// No description provided for @todayCollection.
  ///
  /// In en, this message translates to:
  /// **'Today\'s collection'**
  String get todayCollection;

  /// No description provided for @monthCollection.
  ///
  /// In en, this message translates to:
  /// **'This month\'s collection'**
  String get monthCollection;

  /// No description provided for @cashCollection.
  ///
  /// In en, this message translates to:
  /// **'Cash'**
  String get cashCollection;

  /// No description provided for @onlineCollection.
  ///
  /// In en, this message translates to:
  /// **'Online'**
  String get onlineCollection;

  /// No description provided for @totalReceipts.
  ///
  /// In en, this message translates to:
  /// **'Paid receipts'**
  String get totalReceipts;

  /// No description provided for @pendingReceipts.
  ///
  /// In en, this message translates to:
  /// **'Pending receipts'**
  String get pendingReceipts;

  /// No description provided for @refresh.
  ///
  /// In en, this message translates to:
  /// **'Refresh'**
  String get refresh;

  /// No description provided for @language.
  ///
  /// In en, this message translates to:
  /// **'Language'**
  String get language;

  /// No description provided for @english.
  ///
  /// In en, this message translates to:
  /// **'English'**
  String get english;

  /// No description provided for @marathi.
  ///
  /// In en, this message translates to:
  /// **'मराठी'**
  String get marathi;

  /// No description provided for @logout.
  ///
  /// In en, this message translates to:
  /// **'Sign out'**
  String get logout;

  /// No description provided for @retry.
  ///
  /// In en, this message translates to:
  /// **'Retry'**
  String get retry;

  /// No description provided for @receiptOtaAmount.
  ///
  /// In en, this message translates to:
  /// **'OTA amount'**
  String get receiptOtaAmount;

  /// No description provided for @receiptGaleAmount.
  ///
  /// In en, this message translates to:
  /// **'Gale amount'**
  String get receiptGaleAmount;

  /// No description provided for @receiptPheriMainAmount.
  ///
  /// In en, this message translates to:
  /// **'Main Pheri Parvana'**
  String get receiptPheriMainAmount;

  /// No description provided for @receiptBaseAmount.
  ///
  /// In en, this message translates to:
  /// **'Base amount'**
  String get receiptBaseAmount;

  /// No description provided for @receiptCgst.
  ///
  /// In en, this message translates to:
  /// **'CGST'**
  String get receiptCgst;

  /// No description provided for @receiptSgst.
  ///
  /// In en, this message translates to:
  /// **'SGST'**
  String get receiptSgst;

  /// No description provided for @receiptParvanaFee.
  ///
  /// In en, this message translates to:
  /// **'Parvana fee'**
  String get receiptParvanaFee;

  /// No description provided for @receiptTotalAmount.
  ///
  /// In en, this message translates to:
  /// **'Total amount'**
  String get receiptTotalAmount;

  /// No description provided for @receiptManualAmountInfo.
  ///
  /// In en, this message translates to:
  /// **'Enter the base amount. The total includes applicable taxes and fees.'**
  String get receiptManualAmountInfo;

  /// No description provided for @receiptManualEstimateInfo.
  ///
  /// In en, this message translates to:
  /// **'Preview only; the server confirms the final amounts before payment.'**
  String get receiptManualEstimateInfo;

  /// No description provided for @receiptManualQuoteUnavailable.
  ///
  /// In en, this message translates to:
  /// **'The server could not confirm this amount. Retry before continuing.'**
  String get receiptManualQuoteUnavailable;

  /// No description provided for @receiptRateNotConfigured.
  ///
  /// In en, this message translates to:
  /// **'No active fixed amount or rate card exists for this market and receipt type.'**
  String get receiptRateNotConfigured;

  /// No description provided for @receiptManualPricingForbidden.
  ///
  /// In en, this message translates to:
  /// **'Your role cannot enter a manual OTA/Gale amount.'**
  String get receiptManualPricingForbidden;

  /// No description provided for @receiptGettingAmount.
  ///
  /// In en, this message translates to:
  /// **'Getting the configured amount…'**
  String get receiptGettingAmount;

  /// No description provided for @receiptRefreshAmount.
  ///
  /// In en, this message translates to:
  /// **'Refresh amount'**
  String get receiptRefreshAmount;

  /// No description provided for @receiptPositiveAmountRequired.
  ///
  /// In en, this message translates to:
  /// **'Enter a positive amount.'**
  String get receiptPositiveAmountRequired;

  /// No description provided for @receiptPheriDetailsPrompt.
  ///
  /// In en, this message translates to:
  /// **'Complete the Pheri details to load the configured amount.'**
  String get receiptPheriDetailsPrompt;

  /// No description provided for @receiptServerCalculatedAmount.
  ///
  /// In en, this message translates to:
  /// **'Server-calculated amount'**
  String get receiptServerCalculatedAmount;

  /// No description provided for @receiptFinancialYear.
  ///
  /// In en, this message translates to:
  /// **'Financial year: {year}'**
  String receiptFinancialYear(String year);

  /// No description provided for @receiptPtnNumber.
  ///
  /// In en, this message translates to:
  /// **'PTN Number'**
  String get receiptPtnNumber;

  /// No description provided for @receiptPeth.
  ///
  /// In en, this message translates to:
  /// **'Peth (Marathi / English) *'**
  String get receiptPeth;

  /// No description provided for @receiptFindPeth.
  ///
  /// In en, this message translates to:
  /// **'Find Peth'**
  String get receiptFindPeth;

  /// No description provided for @receiptZoneOptional.
  ///
  /// In en, this message translates to:
  /// **'Zone (optional)'**
  String get receiptZoneOptional;

  /// No description provided for @receiptPethRequired.
  ///
  /// In en, this message translates to:
  /// **'Select an active Peth.'**
  String get receiptPethRequired;

  /// No description provided for @receiptZoneInvalid.
  ///
  /// In en, this message translates to:
  /// **'Select an active Zone or leave it blank.'**
  String get receiptZoneInvalid;

  /// No description provided for @receiptLookupCustomer.
  ///
  /// In en, this message translates to:
  /// **'Look up customer'**
  String get receiptLookupCustomer;

  /// No description provided for @receiptCustomerLookupLoading.
  ///
  /// In en, this message translates to:
  /// **'Loading mapped customer information…'**
  String get receiptCustomerLookupLoading;

  /// No description provided for @receiptCustomerLookupAmbiguous.
  ///
  /// In en, this message translates to:
  /// **'More than one customer mapping matches this PTN Number. Verify it and enter details manually.'**
  String get receiptCustomerLookupAmbiguous;

  /// No description provided for @receiptCustomerLookupNotFound.
  ///
  /// In en, this message translates to:
  /// **'No customer record was found for this PTN Number.'**
  String get receiptCustomerLookupNotFound;

  /// No description provided for @receiptCustomerSourceMismatch.
  ///
  /// In en, this message translates to:
  /// **'The selected receipt type does not match this PTN Number.'**
  String get receiptCustomerSourceMismatch;

  /// No description provided for @receiptCustomerMarketMismatch.
  ///
  /// In en, this message translates to:
  /// **'The selected market does not match this PTN Number.'**
  String get receiptCustomerMarketMismatch;

  /// No description provided for @receiptFinancialSummaryTitle.
  ///
  /// In en, this message translates to:
  /// **'Previous balance and payable amount'**
  String get receiptFinancialSummaryTitle;

  /// No description provided for @receiptNoZone.
  ///
  /// In en, this message translates to:
  /// **'No Zone'**
  String get receiptNoZone;

  /// No description provided for @receiptBusinessType.
  ///
  /// In en, this message translates to:
  /// **'Business Type'**
  String get receiptBusinessType;

  /// No description provided for @receiptPreviousAmount.
  ///
  /// In en, this message translates to:
  /// **'Previous Amount'**
  String get receiptPreviousAmount;

  /// No description provided for @receiptPreviousAmountPaid.
  ///
  /// In en, this message translates to:
  /// **'Previous Amount Paid'**
  String get receiptPreviousAmountPaid;

  /// No description provided for @receiptPreviousOutstanding.
  ///
  /// In en, this message translates to:
  /// **'Previous Outstanding Balance'**
  String get receiptPreviousOutstanding;

  /// No description provided for @receiptCurrentAmount.
  ///
  /// In en, this message translates to:
  /// **'Current Amount'**
  String get receiptCurrentAmount;

  /// No description provided for @receiptTotalPayable.
  ///
  /// In en, this message translates to:
  /// **'Total Payable Amount'**
  String get receiptTotalPayable;

  /// No description provided for @receiptAmountReceived.
  ///
  /// In en, this message translates to:
  /// **'Amount Received'**
  String get receiptAmountReceived;

  /// No description provided for @receiptRemainingBalance.
  ///
  /// In en, this message translates to:
  /// **'Pending Balance'**
  String get receiptRemainingBalance;

  /// No description provided for @receiptAmountReceivedInvalid.
  ///
  /// In en, this message translates to:
  /// **'Enter an amount greater than zero and no more than the total payable amount, with up to two decimal places.'**
  String get receiptAmountReceivedInvalid;

  /// No description provided for @noData.
  ///
  /// In en, this message translates to:
  /// **'No records found.'**
  String get noData;

  /// No description provided for @apiNotConfigured.
  ///
  /// In en, this message translates to:
  /// **'The Mandai API address has not been configured.'**
  String get apiNotConfigured;

  /// No description provided for @accessDenied.
  ///
  /// In en, this message translates to:
  /// **'You do not have permission to view this information.'**
  String get accessDenied;
}

class _AppLocalizationsDelegate
    extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['en', 'mr'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'en':
      return AppLocalizationsEn();
    case 'mr':
      return AppLocalizationsMr();
  }

  throw FlutterError(
    'AppLocalizations.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}
