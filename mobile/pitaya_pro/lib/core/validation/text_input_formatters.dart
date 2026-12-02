import 'package:flutter/services.dart';

/// Character-class restrictions for fields that aren't numeric but still
/// have an obvious "shouldn't contain this" rule - unlike a farm name,
/// address or notes field, which are genuinely free text and are left alone.
class TextInputFormatters {
  TextInputFormatters._();

  /// Letters (including accented/international ones), spaces, hyphens,
  /// apostrophes and periods - covers names like "Mary-Jane", "O'Brien" or
  /// "Jr." without allowing digits or other symbols.
  static final personName = <TextInputFormatter>[
    FilteringTextInputFormatter.allow(RegExp(r"[a-zA-ZÀ-ɏ '\-.]")),
  ];
}
