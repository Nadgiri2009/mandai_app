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

  /// No description provided for @markets.
  ///
  /// In en, this message translates to:
  /// **'Markets'**
  String get markets;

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
  /// **'No fixed amount or active rate card is configured. Enter the base amount manually.'**
  String get receiptManualAmountInfo;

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
