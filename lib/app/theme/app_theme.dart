import 'package:material_ui/material_ui.dart';

class AppTheme {
  static const brandPurple = Color(0xFF3B0D50);
  static const brandRose = Color(0xFFA34A84);
  static const background = Color(0xFFEDF3F6);

  static final light = ThemeData(
    colorScheme: ColorScheme.fromSeed(
      seedColor: brandPurple,
      surface: background,
    ).copyWith(
      primary: brandPurple,
      secondary: brandRose,
      primaryContainer: const Color(0xFFF3E8F0),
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
