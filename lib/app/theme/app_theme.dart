import 'package:material_ui/material_ui.dart';

class AppTheme {
  static const brandBlue = Color(0xFF075F7F);
  static const background = Color(0xFFF8FBFC);

  static final light = ThemeData(
    colorScheme: ColorScheme.fromSeed(
      seedColor: brandBlue,
      surface: background,
    ),
    scaffoldBackgroundColor: background,
    useMaterial3: true,
    inputDecorationTheme: const InputDecorationTheme(
      border: OutlineInputBorder(),
      filled: true,
      fillColor: Colors.white,
    ),
    cardTheme: CardThemeData(
      color: Colors.white,
      elevation: 0,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
    ),
  );
}
