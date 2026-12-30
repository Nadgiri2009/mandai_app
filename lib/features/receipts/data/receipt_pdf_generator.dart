import 'package:flutter/services.dart';
import 'package:intl/intl.dart';
import 'package:pdf/pdf.dart';
import 'package:pdf/widgets.dart' as pw;

import 'receipt_repository.dart';

class ReceiptPdfGenerator {
  const ReceiptPdfGenerator._();

  static Future<Uint8List> generate(ReceiptDetails receipt) async {
    if (receipt.status.toLowerCase() != 'paid') {
      throw StateError('Only paid receipts can be exported.');
    }

    final lines = <_ReceiptPdfLine>[
      const _ReceiptPdfLine(
        'SOLAPUR MUNICIPAL CORPORATION',
        bold: true,
        centered: true,
      ),
      const _ReceiptPdfLine('MANDAI RECEIPT', bold: true, centered: true),
      _ReceiptPdfLine('Receipt: ${receipt.receiptNumber}', bold: true),
      _ReceiptPdfLine(
        'Date: ${DateFormat('dd-MM-yyyy').format(receipt.issueDate)}',
      ),
      const _ReceiptPdfLine.separator(),
      _ReceiptPdfLine('Customer: ${_singleLine(receipt.customerName)}'),
      _ReceiptPdfLine('Mobile: ${receipt.customerMobile}'),
      _ReceiptPdfLine('Market: ${_singleLine(receipt.marketName)}'),
      if (receipt.pethNameMr?.isNotEmpty == true ||
          receipt.pethNameEn?.isNotEmpty == true)
        _ReceiptPdfLine(
          'Peth: ${_singleLine(receipt.pethNameMr)} / ${_singleLine(receipt.pethNameEn)}',
        ),
      if (receipt.zoneName?.isNotEmpty == true ||
          receipt.zoneNameMr?.isNotEmpty == true)
        _ReceiptPdfLine(
          'Zone: ${_singleLine(receipt.zoneNameMr)} / ${_singleLine(receipt.zoneName)}',
        ),
      _ReceiptPdfLine('Receipt type: ${_singleLine(receipt.receiptType)}'),
      if (receipt.galeLocation?.isNotEmpty == true)
        _ReceiptPdfLine('Gale location: ${_singleLine(receipt.galeLocation)}'),
      if (receipt.galeOwner?.isNotEmpty == true)
        _ReceiptPdfLine('Gale owner: ${_singleLine(receipt.galeOwner)}'),
      if (receipt.ownerAddress?.isNotEmpty == true)
        _ReceiptPdfLine('Owner address: ${_singleLine(receipt.ownerAddress)}'),
      if (receipt.ownerMobileNumber?.isNotEmpty == true)
        _ReceiptPdfLine('Owner mobile: ${receipt.ownerMobileNumber}'),
      if (receipt.ownerPermanentLocation?.isNotEmpty == true)
        _ReceiptPdfLine(
          'Owner permanent location: ${_singleLine(receipt.ownerPermanentLocation)}',
        ),
      if (receipt.rentType?.isNotEmpty == true)
        _ReceiptPdfLine('Rent type: ${_singleLine(receipt.rentType)}'),
      if (receipt.rentAmount != null)
        _ReceiptPdfLine('Applicable rent: Rs. ${_money(receipt.rentAmount!)}'),
      if (receipt.gstRegistered != null)
        _ReceiptPdfLine(
          'GST Registered: ${receipt.gstRegistered! ? 'Yes' : 'No'}',
        ),
      if (receipt.gstin?.isNotEmpty == true)
        _ReceiptPdfLine('GSTIN: ${receipt.gstin}'),
      if (receipt.bankAccountNumber?.isNotEmpty == true)
        _ReceiptPdfLine('Bank account: ${receipt.bankAccountNumber}'),
      if (receipt.accountHolderName?.isNotEmpty == true)
        _ReceiptPdfLine(
          'Account holder: ${_singleLine(receipt.accountHolderName)}',
        ),
      if (receipt.ifscCode?.isNotEmpty == true)
        _ReceiptPdfLine('IFSC code: ${receipt.ifscCode}'),
      if (receipt.branch?.isNotEmpty == true)
        _ReceiptPdfLine('Branch: ${_singleLine(receipt.branch)}'),
    ];

    if (receipt.isPheriParvana) {
      final applicantAddress = _singleLine(receipt.applicantAddress);
      if (applicantAddress.isNotEmpty) {
        lines.add(_ReceiptPdfLine('Applicant address: $applicantAddress'));
      }
      final businessType = _singleLine(receipt.businessType);
      if (businessType.isNotEmpty) {
        lines.add(_ReceiptPdfLine('Business type: $businessType'));
      }
      if (receipt.licenseValidFrom != null && receipt.licenseValidTo != null) {
        lines.add(
          _ReceiptPdfLine(
            'Valid: ${_date(receipt.licenseValidFrom!)} to ${_date(receipt.licenseValidTo!)}',
          ),
        );
      }
      final particulars = _singleLine(receipt.particulars);
      if (particulars.isNotEmpty) {
        lines.add(_ReceiptPdfLine('Particulars: $particulars'));
      }
    }

    lines
      ..add(
        _ReceiptPdfLine('Collected by: ${_singleLine(receipt.employeeName)}'),
      )
      ..add(
        _ReceiptPdfLine('Payment: ${receipt.paymentMode} (${receipt.status})'),
      )
      ..add(const _ReceiptPdfLine.separator())
      ..add(
        _ReceiptPdfLine(
          '${receipt.primaryAmountLabel}: Rs. ${_money(receipt.baseAmount)}',
        ),
      )
      ..add(_ReceiptPdfLine('CGST: Rs. ${_money(receipt.cgstAmount)}'))
      ..add(_ReceiptPdfLine('SGST: Rs. ${_money(receipt.sgstAmount)}'));
    if (receipt.parvanaFeeAmount != 0) {
      lines.add(
        _ReceiptPdfLine('Parvana fee: Rs. ${_money(receipt.parvanaFeeAmount)}'),
      );
    }
    lines
      ..add(
        _ReceiptPdfLine(
          'Previous amount: Rs. ${_money(receipt.previousAmount)}',
        ),
      )
      ..add(
        _ReceiptPdfLine(
          'Previous amount paid: Rs. ${_money(receipt.previousAmountPaid)}',
        ),
      )
      ..add(
        _ReceiptPdfLine(
          'Previous outstanding: Rs. ${_money(receipt.previousOutstandingBalance)}',
        ),
      )
      ..add(
        _ReceiptPdfLine(
          'Current amount: Rs. ${_money(receipt.currentAmount ?? receipt.totalAmount)}',
        ),
      );
    lines
      ..add(
        _ReceiptPdfLine(
          'TOTAL PAYABLE: Rs. ${_money(receipt.totalAmount)}',
          bold: true,
        ),
      )
      ..add(
        _ReceiptPdfLine(
          'Amount received: Rs. ${_money(receipt.amountReceived)}',
        ),
      )
      ..add(
        _ReceiptPdfLine(
          'Pending balance: Rs. ${_money(receipt.remainingPendingAmount)}',
        ),
      )
      ..add(const _ReceiptPdfLine.separator())
      ..add(const _ReceiptPdfLine('Amount in words:', bold: true))
      ..add(_ReceiptPdfLine(_singleLine(receipt.amountInWords)));

    if (receipt.isPheriParvana) {
      lines
        ..add(const _ReceiptPdfLine.separator())
        ..add(
          const _ReceiptPdfLine(
            'Notice: Morning 6:00 AM to 11:00 AM, Evening 4:00 PM to 10:00 PM. '
            'Apart from these hours, all handcarts must be kept at their '
            'respective residences in accordance with Section 386(2).',
          ),
        );
    }

    final logoData = await rootBundle.load('assets/brand/smc_logo.png');
    final logo = pw.MemoryImage(
      logoData.buffer.asUint8List(
        logoData.offsetInBytes,
        logoData.lengthInBytes,
      ),
    );
    final pageHeight = _estimatedPageHeight(lines) + 20 * PdfPageFormat.mm;
    final document = pw.Document();
    document.addPage(
      pw.Page(
        pageFormat: PdfPageFormat(58 * PdfPageFormat.mm, pageHeight),
        margin: pw.EdgeInsets.all(4 * PdfPageFormat.mm),
        build: (context) => pw.Column(
          crossAxisAlignment: pw.CrossAxisAlignment.stretch,
          children: [
            pw.Center(
              child: pw.Image(
                logo,
                width: 18 * PdfPageFormat.mm,
                height: 18 * PdfPageFormat.mm,
                fit: pw.BoxFit.contain,
              ),
            ),
            pw.SizedBox(height: 2 * PdfPageFormat.mm),
            for (final line in lines)
              if (line.isSeparator)
                pw.Padding(
                  padding: const pw.EdgeInsets.symmetric(vertical: 4),
                  child: pw.Divider(thickness: 0.6),
                )
              else
                pw.Padding(
                  padding: const pw.EdgeInsets.only(bottom: 3),
                  child: pw.Text(
                    line.text,
                    textAlign: line.centered
                        ? pw.TextAlign.center
                        : pw.TextAlign.left,
                    style: pw.TextStyle(
                      fontSize: line.centered ? 9 : 7,
                      fontWeight: line.bold
                          ? pw.FontWeight.bold
                          : pw.FontWeight.normal,
                    ),
                  ),
                ),
          ],
        ),
      ),
    );
    return document.save();
  }

  static double _estimatedPageHeight(List<_ReceiptPdfLine> lines) {
    var height = 32.0;
    for (final line in lines) {
      if (line.isSeparator) {
        height += 16;
      } else {
        final charsPerLine = line.centered ? 31 : 35;
        final wrappedLines = (line.text.length / charsPerLine).ceil();
        height +=
            (wrappedLines < 1 ? 1 : wrappedLines) * (line.centered ? 13 : 10) +
            3;
      }
    }
    return height + 24;
  }

  static String _singleLine(String? value) =>
      value?.replaceAll(RegExp(r'[\r\n]+'), ' ').trim() ?? '';

  static String _date(DateTime value) => DateFormat('dd-MM-yyyy').format(value);

  static String _money(double value) =>
      NumberFormat('#,##0.00', 'en_IN').format(value);
}

class _ReceiptPdfLine {
  const _ReceiptPdfLine(this.text, {this.bold = false, this.centered = false})
    : isSeparator = false;

  const _ReceiptPdfLine.separator()
    : text = '',
      bold = false,
      centered = false,
      isSeparator = true;

  final String text;
  final bool bold;
  final bool centered;
  final bool isSeparator;
}
