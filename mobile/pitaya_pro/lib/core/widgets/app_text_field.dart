import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// A labeled text field with the project's standard spacing, used for every
/// form in the app so inputs look and behave the same everywhere.
class AppTextField extends StatelessWidget {
  const AppTextField({
    super.key,
    required this.label,
    this.controller,
    this.obscureText = false,
    this.keyboardType,
    this.validator,
    this.enabled = true,
    this.autofillHints,
    this.maxLines = 1,
    this.suffixIcon,
    this.maxLength,
    this.inputFormatters,
    this.onChanged,
  });

  final String label;
  final TextEditingController? controller;
  final bool obscureText;
  final TextInputType? keyboardType;
  final String? Function(String?)? validator;
  final bool enabled;
  final Iterable<String>? autofillHints;
  final int maxLines;
  final Widget? suffixIcon;
  final void Function(String)? onChanged;

  /// Matches a backend MaxLength constraint - shown as a live counter and
  /// enforced at the keyboard, so a user can't type past the limit and only
  /// find out on submit.
  final int? maxLength;

  /// Restricts which characters can be typed/pasted - e.g.
  /// [NumericInputFormatters] for a latitude/area field, so a letter is
  /// rejected at the keystroke instead of only failing validation on submit.
  final List<TextInputFormatter>? inputFormatters;

  @override
  Widget build(BuildContext context) {
    return TextFormField(
      controller: controller,
      obscureText: obscureText,
      keyboardType: keyboardType,
      validator: validator,
      enabled: enabled,
      autofillHints: autofillHints,
      maxLines: obscureText ? 1 : maxLines,
      maxLength: maxLength,
      inputFormatters: inputFormatters,
      onChanged: onChanged,
      decoration: InputDecoration(labelText: label, suffixIcon: suffixIcon),
    );
  }
}
