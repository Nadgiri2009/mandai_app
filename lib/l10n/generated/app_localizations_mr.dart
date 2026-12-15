// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Marathi (`mr`).
class AppLocalizationsMr extends AppLocalizations {
  AppLocalizationsMr([String locale = 'mr']) : super(locale);

  @override
  String get appTitle => 'मंडई व्यवस्थापन';

  @override
  String get loginTitle => 'साइन इन';

  @override
  String get loginSubtitle => 'पुढे जाण्यासाठी नोंदणीकृत मोबाइल क्रमांक वापरा.';

  @override
  String get mobileNumber => 'मोबाइल क्रमांक';

  @override
  String get requestOtp => 'OTP मागवा';

  @override
  String get otpCode => '६ अंकी OTP';

  @override
  String get verifyAndContinue => 'पडताळा आणि पुढे जा';

  @override
  String get dashboard => 'डॅशबोर्ड';

  @override
  String get receipts => 'पावत्या';

  @override
  String get customers => 'ग्राहक';

  @override
  String get markets => 'बाजार';

  @override
  String get reports => 'अहवाल';

  @override
  String get auditLogs => 'ऑडिट नोंदी';

  @override
  String get masters => 'मास्टर माहिती';

  @override
  String get profile => 'प्रोफाइल';

  @override
  String get todayCollection => 'आजची वसुली';

  @override
  String get monthCollection => 'या महिन्याची वसुली';

  @override
  String get cashCollection => 'रोख';

  @override
  String get onlineCollection => 'ऑनलाइन';

  @override
  String get totalReceipts => 'भरलेल्या पावत्या';

  @override
  String get pendingReceipts => 'प्रलंबित पावत्या';

  @override
  String get refresh => 'रीफ्रेश';

  @override
  String get language => 'भाषा';

  @override
  String get english => 'English';

  @override
  String get marathi => 'मराठी';

  @override
  String get logout => 'साइन आउट';

  @override
  String get retry => 'पुन्हा प्रयत्न करा';

  @override
  String get receiptOtaAmount => 'ओटीए रक्कम';

  @override
  String get receiptGaleAmount => 'गेल रक्कम';

  @override
  String get receiptPheriMainAmount => 'मुख्य फेरी परवाना';

  @override
  String get receiptBaseAmount => 'मूळ रक्कम';

  @override
  String get receiptCgst => 'सीजीएसटी';

  @override
  String get receiptSgst => 'एसजीएसटी';

  @override
  String get receiptParvanaFee => 'परवाना शुल्क';

  @override
  String get receiptTotalAmount => 'एकूण रक्कम';

  @override
  String get receiptManualAmountInfo =>
      'या बाजारासाठी आणि पावती प्रकारासाठी निश्चित रक्कम किंवा सक्रिय दरपत्रक उपलब्ध नाही. मूळ रक्कम स्वतः भरा.';

  @override
  String get receiptRateNotConfigured =>
      'या बाजारासाठी आणि पावती प्रकारासाठी सक्रिय निश्चित रक्कम किंवा दरपत्रक उपलब्ध नाही.';

  @override
  String get receiptManualPricingForbidden =>
      'तुमच्या भूमिकेला ओटीए/गेल रक्कम स्वतः भरण्याची परवानगी नाही.';

  @override
  String get receiptGettingAmount => 'निश्चित रक्कम मिळवत आहे…';

  @override
  String get receiptRefreshAmount => 'रक्कम पुन्हा मिळवा';

  @override
  String get receiptPositiveAmountRequired => 'धनात्मक रक्कम भरा.';

  @override
  String get receiptPheriDetailsPrompt =>
      'निश्चित रक्कम मिळवण्यासाठी फेरीची माहिती पूर्ण करा.';

  @override
  String get receiptServerCalculatedAmount => 'सर्व्हरने मोजलेली रक्कम';

  @override
  String receiptFinancialYear(String year) {
    return 'आर्थिक वर्ष: $year';
  }

  @override
  String get noData => 'नोंदी सापडल्या नाहीत.';

  @override
  String get apiNotConfigured => 'मंडई API पत्ता कॉन्फिगर केलेला नाही.';

  @override
  String get accessDenied => 'ही माहिती पाहण्याची परवानगी नाही.';
}
