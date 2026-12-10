import 'dart:async';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../../../core/widgets/auth_scaffold_background.dart';
import '../viewmodels/auth_viewmodel.dart';
import 'login_view.dart';
import 'reset_password_view.dart';

enum OtpVerificationMode {
  emailVerification,
  passwordReset,
}

class VerifyEmailView extends StatefulWidget {
  final String email;
  final OtpVerificationMode mode;

  const VerifyEmailView({
    super.key,
    required this.email,
    this.mode = OtpVerificationMode.emailVerification,
  });

  @override
  State<VerifyEmailView> createState() => _VerifyEmailViewState();
}

class _VerifyEmailViewState extends State<VerifyEmailView> {
  final List<TextEditingController> _digitControllers =
      List.generate(5, (_) => TextEditingController());
  final List<FocusNode> _focusNodes = List.generate(5, (_) => FocusNode());
  Timer? _cooldownTimer;
  int _resendCooldownSeconds = 0;

  bool get _isPasswordReset =>
      widget.mode == OtpVerificationMode.passwordReset;

  @override
  void dispose() {
    _cooldownTimer?.cancel();
    for (final c in _digitControllers) {
      c.dispose();
    }
    for (final f in _focusNodes) {
      f.dispose();
    }
    super.dispose();
  }

  String get _otp => _digitControllers.map((c) => c.text).join();

  void _startResendCooldown() {
    _cooldownTimer?.cancel();
    setState(() => _resendCooldownSeconds = 60);
    _cooldownTimer = Timer.periodic(const Duration(seconds: 1), (timer) {
      if (!mounted) {
        timer.cancel();
        return;
      }
      if (_resendCooldownSeconds <= 1) {
        timer.cancel();
        setState(() => _resendCooldownSeconds = 0);
      } else {
        setState(() => _resendCooldownSeconds--);
      }
    });
  }

  Future<void> _handleResend() async {
    if (_resendCooldownSeconds > 0) return;

    final vm = context.read<AuthViewModel>();
    final success = _isPasswordReset
        ? await vm.sendPasswordResetOtp(widget.email)
        : await vm.resendVerificationOtp(widget.email);

    if (!mounted) return;
    if (success) {
      _startResendCooldown();
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('A new 5-digit code was sent to ${widget.email}.'),
          backgroundColor: AppColors.primaryGreen,
        ),
      );
    } else if (vm.errorMessage != null) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(vm.errorMessage!),
          backgroundColor: AppColors.danger,
        ),
      );
    }
  }

  Future<void> _handleVerify() async {
    if (_otp.length < 5) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please enter all 5 digits of the code')),
      );
      return;
    }

    final vm = context.read<AuthViewModel>();
    final success = _isPasswordReset
        ? await vm.verifyResetOtp(widget.email, _otp)
        : await vm.verifyEmail(widget.email, _otp);

    if (!mounted) return;
    if (success) {
      if (_isPasswordReset) {
        Navigator.of(context).push(
          MaterialPageRoute(
            builder: (_) => ResetPasswordView(
              email: widget.email,
              otp: _otp,
            ),
          ),
        );
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Email verified successfully! You can now log in.'),
            backgroundColor: AppColors.primaryGreen,
          ),
        );
        Navigator.of(context).pushAndRemoveUntil(
          MaterialPageRoute(builder: (_) => const LoginView()),
          (route) => false,
        );
      }
    } else if (vm.errorMessage != null) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(vm.errorMessage!),
          backgroundColor: AppColors.danger,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final authVm = context.watch<AuthViewModel>();

    return AuthScaffoldBackground(
      child: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.symmetric(horizontal: 28.0, vertical: 20.0),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const SizedBox(height: 50),
              RichText(
                text: TextSpan(
                  text: 'Welcome\nBack to ',
                  style: AppTypography.headlineCairo.copyWith(
                    fontSize: 32,
                    fontWeight: FontWeight.w800,
                    color: AppColors.deepForest,
                    height: 1.2,
                  ),
                  children: const [
                    TextSpan(
                      text: 'EcoBin',
                      style: TextStyle(
                        color: AppColors.primaryGreen,
                        fontWeight: FontWeight.w900,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 36),

              Text(
                _isPasswordReset ? 'Verify Reset Code' : 'Verify Email',
                style: AppTypography.titlePlex.copyWith(
                  fontSize: 26,
                  color: AppColors.deepForest,
                ),
              ),
              const SizedBox(height: 10),
              Text(
                _isPasswordReset
                    ? 'Please enter the 5-digit password reset code sent to ${widget.email}'
                    : 'Please enter the 5-digit verification code sent to ${widget.email}',
                style: AppTypography.subtitlePlex.copyWith(fontSize: 13),
              ),
              const SizedBox(height: 32),

              // 5 OTP Digit Input Boxes
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: List.generate(5, (index) {
                  return SizedBox(
                    width: 54,
                    height: 60,
                    child: TextField(
                      controller: _digitControllers[index],
                      focusNode: _focusNodes[index],
                      textAlign: TextAlign.center,
                      keyboardType: TextInputType.number,
                      inputFormatters: [
                        LengthLimitingTextInputFormatter(1),
                        FilteringTextInputFormatter.digitsOnly,
                      ],
                      style: AppTypography.headlineCairo.copyWith(
                        fontSize: 24,
                        color: AppColors.primaryGreen,
                      ),
                      decoration: InputDecoration(
                        filled: true,
                        fillColor: Colors.white,
                        contentPadding: EdgeInsets.zero,
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(16),
                          borderSide: const BorderSide(
                            color: AppColors.inputBorder,
                            width: 1.5,
                          ),
                        ),
                        focusedBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(16),
                          borderSide: const BorderSide(
                            color: AppColors.primaryGreen,
                            width: 2,
                          ),
                        ),
                      ),
                      onChanged: (value) {
                        if (value.isNotEmpty && index < 4) {
                          _focusNodes[index + 1].requestFocus();
                        } else if (value.isEmpty && index > 0) {
                          _focusNodes[index - 1].requestFocus();
                        }
                      },
                    ),
                  );
                }),
              ),
              const SizedBox(height: 8),

              // Resend OTP and Change Email links
              SizedBox(
                width: double.infinity,
                child: Wrap(
                  alignment: WrapAlignment.spaceBetween,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  spacing: 8,
                  runSpacing: 4,
                  children: [
                    TextButton(
                      style: TextButton.styleFrom(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 4,
                          vertical: 6,
                        ),
                        minimumSize: Size.zero,
                        tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                      ),
                      onPressed: authVm.isLoading || _resendCooldownSeconds > 0
                          ? null
                          : _handleResend,
                      child: Text(
                        _resendCooldownSeconds > 0
                            ? 'Resend in ${_resendCooldownSeconds}s'
                            : 'Resend Code',
                        style: AppTypography.subtitlePlex.copyWith(
                          color: _resendCooldownSeconds > 0
                              ? AppColors.textSecondary
                              : AppColors.primaryGreen,
                          fontWeight: FontWeight.w600,
                          fontSize: 13,
                        ),
                      ),
                    ),
                    TextButton(
                      style: TextButton.styleFrom(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 4,
                          vertical: 6,
                        ),
                        minimumSize: Size.zero,
                        tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                      ),
                      onPressed: () => Navigator.of(context).pop(),
                      child: Text(
                        'Change Email',
                        style: AppTypography.subtitlePlex.copyWith(
                          color: AppColors.darkSlate,
                          fontWeight: FontWeight.w600,
                          fontSize: 13,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 20),

              // Verify button
              ElevatedButton(
                onPressed: authVm.isLoading ? null : _handleVerify,
                child: authVm.isLoading
                    ? const SizedBox(
                        height: 22,
                        width: 22,
                        child: CircularProgressIndicator(
                          color: Colors.white,
                          strokeWidth: 2,
                        ),
                      )
                    : const Text('Verify'),
              ),
              const SizedBox(height: 40),
            ],
          ),
        ),
      ),
    );
  }
}
