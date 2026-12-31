import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/auth_controller.dart';

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _mobileController = TextEditingController();
  final _otpController = TextEditingController();
  bool _otpRequested = false;
  bool _busy = false;
  String? _message;
  bool _messageIsError = false;

  @override
  void dispose() {
    _mobileController.dispose();
    _otpController.dispose();
    super.dispose();
  }

  Future<void> _requestOtp(AppLocalizations strings) async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _message = null;
    });
    try {
      final message = await ref
          .read(authControllerProvider.notifier)
          .requestOtp(_mobileController.text.trim());
      if (!mounted) return;
      setState(() {
        _otpRequested = true;
        _message = message;
        _messageIsError = false;
      });
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _message = error.message;
        _messageIsError = true;
      });
    } on FormatException catch (error) {
      if (!mounted) return;
      setState(() {
        _message = error.message;
        _messageIsError = true;
      });
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _verifyOtp() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _message = null;
    });
    await ref
        .read(authControllerProvider.notifier)
        .verifyOtp(_mobileController.text.trim(), _otpController.text.trim());
    if (!mounted) return;
    final result = ref.read(authControllerProvider);
    setState(() {
      _busy = false;
      if (result.hasError) {
        final error = result.error;
        _message = error is ApiException
            ? error.message
            : 'Could not verify the code. Request a new OTP and try again.';
        _messageIsError = true;
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final configured = ref.watch(apiConfigProvider).isConfigured;

    return Scaffold(
      body: SafeArea(
        child: LayoutBuilder(
          builder: (context, constraints) {
            final horizontalPadding = constraints.maxWidth < 480 ? 24.0 : 40.0;
            return Center(
              child: SingleChildScrollView(
                padding: EdgeInsets.symmetric(
                  horizontal: horizontalPadding,
                  vertical: 32,
                ),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 480),
                  child: Form(
                    key: _formKey,
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Align(
                          alignment: Alignment.centerRight,
                          child: PopupMenuButton<String>(
                            tooltip: strings.language,
                            onSelected: (locale) => ref
                                .read(localeProvider.notifier)
                                .setLocale(locale),
                            itemBuilder: (context) => [
                              PopupMenuItem(
                                value: 'en',
                                child: Text(strings.english),
                              ),
                              PopupMenuItem(
                                value: 'mr',
                                child: Text(strings.marathi),
                              ),
                            ],
                            child: Padding(
                              padding: const EdgeInsets.all(8),
                              child: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  const Icon(Icons.language),
                                  const SizedBox(width: 8),
                                  Text(strings.language),
                                ],
                              ),
                            ),
                          ),
                        ),
                        Center(
                          child: Image.asset(
                            'assets/brand/smc_logo.png',
                            width: 112,
                            height: 112,
                            fit: BoxFit.contain,
                            semanticLabel: 'Solapur Municipal Corporation logo',
                          ),
                        ),
                        const SizedBox(height: 24),
                        Text(
                          strings.loginTitle,
                          textAlign: TextAlign.center,
                          style: Theme.of(context).textTheme.headlineMedium,
                        ),
                        const SizedBox(height: 8),
                        Text(
                          strings.loginSubtitle,
                          textAlign: TextAlign.center,
                          style: Theme.of(context).textTheme.bodyLarge,
                        ),
                        const SizedBox(height: 28),
                        TextFormField(
                          controller: _mobileController,
                          enabled: !_otpRequested && !_busy,
                          keyboardType: TextInputType.phone,
                          textInputAction: _otpRequested
                              ? TextInputAction.next
                              : TextInputAction.done,
                          maxLength: 10,
                          decoration: InputDecoration(
                            labelText: strings.mobileNumber,
                            prefixIcon: const Icon(Icons.phone_outlined),
                            counterText: '',
                          ),
                          validator: (value) {
                            if (value == null ||
                                !RegExp(r'^\d{10}$').hasMatch(value.trim())) {
                              return 'Enter a valid 10-digit mobile number.';
                            }
                            return null;
                          },
                        ),
                        if (_otpRequested) ...[
                          const SizedBox(height: 16),
                          TextFormField(
                            controller: _otpController,
                            enabled: !_busy,
                            keyboardType: TextInputType.number,
                            textInputAction: TextInputAction.done,
                            maxLength: 6,
                            obscureText: true,
                            decoration: InputDecoration(
                              labelText: strings.otpCode,
                              prefixIcon: const Icon(Icons.lock_outline),
                              counterText: '',
                            ),
                            validator: (value) {
                              if (value == null ||
                                  !RegExp(r'^\d{6}$').hasMatch(value.trim())) {
                                return 'Enter the 6-digit code.';
                              }
                              return null;
                            },
                          ),
                        ],
                        if (!configured) ...[
                          const SizedBox(height: 16),
                          Text(
                            strings.apiNotConfigured,
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.error,
                            ),
                            textAlign: TextAlign.center,
                          ),
                          const SizedBox(height: 4),
                          Text(
                            ref.watch(apiConfigProvider).configurationHint,
                            textAlign: TextAlign.center,
                          ),
                        ],
                        if (_message != null) ...[
                          const SizedBox(height: 16),
                          Text(
                            _message!,
                            style: TextStyle(
                              color: _messageIsError
                                  ? Theme.of(context).colorScheme.error
                                  : Theme.of(context).colorScheme.primary,
                            ),
                            textAlign: TextAlign.center,
                          ),
                        ],
                        const SizedBox(height: 24),
                        FilledButton(
                          onPressed: !configured || _busy
                              ? null
                              : _otpRequested
                              ? _verifyOtp
                              : () => _requestOtp(strings),
                          child: _busy
                              ? const SizedBox.square(
                                  dimension: 20,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                  ),
                                )
                              : Text(
                                  _otpRequested
                                      ? strings.verifyAndContinue
                                      : strings.requestOtp,
                                ),
                        ),
                        if (_otpRequested) ...[
                          const SizedBox(height: 12),
                          TextButton(
                            onPressed: _busy
                                ? null
                                : () => setState(() {
                                    _otpRequested = false;
                                    _otpController.clear();
                                  }),
                            child: const Text('Change mobile number'),
                          ),
                        ],
                      ],
                    ),
                  ),
                ),
              ),
            );
          },
        ),
      ),
    );
  }
}
