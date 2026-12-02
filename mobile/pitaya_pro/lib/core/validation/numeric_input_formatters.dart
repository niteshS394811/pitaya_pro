import 'package:flutter/services.dart';

/// Restricts a text field to characters that can actually form a decimal
/// number, at the keystroke level - not just at validation time. `keyboardType`
/// alone only changes which on-screen keyboard shows up; it does nothing to
/// block a physical keyboard or a paste, which is what these formatters are for.
class NumericInputFormatters {
  NumericInputFormatters._();

  /// For values that can be negative (latitude, longitude): digits, at most
  /// one leading '-', at most one '.'.
  static final signedDecimal = <TextInputFormatter>[
    FilteringTextInputFormatter.allow(RegExp(r'[\d.\-]')),
    TextInputFormatter.withFunction((oldValue, newValue) {
      if (newValue.text.isEmpty || RegExp(r'^-?\d*\.?\d*$').hasMatch(newValue.text)) {
        return newValue;
      }
      return oldValue;
    }),
  ];

  /// For values that can't be negative (area): digits and at most one '.'.
  static final unsignedDecimal = <TextInputFormatter>[
    FilteringTextInputFormatter.allow(RegExp(r'[\d.]')),
    TextInputFormatter.withFunction((oldValue, newValue) {
      if (newValue.text.isEmpty || RegExp(r'^\d*\.?\d*$').hasMatch(newValue.text)) {
        return newValue;
      }
      return oldValue;
    }),
  ];
}
