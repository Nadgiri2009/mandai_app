import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:mandai/features/splash/presentation/splash_screen.dart';

void main() {
  testWidgets('SMC logo stays centered across responsive screen sizes', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetDevicePixelRatio);
    addTearDown(tester.view.resetPhysicalSize);

    for (final size in [
      const Size(360, 640),
      const Size(844, 390),
      const Size(768, 1024),
    ]) {
      tester.view.physicalSize = size;
      await tester.pumpWidget(const MaterialApp(home: SplashScreen()));
      await tester.pumpAndSettle();

      final logo = find.byKey(const Key('smc-splash-logo'));
      expect(logo, findsOneWidget);
      expect(find.text('Mandai Management'), findsOneWidget);
      expect(tester.getRect(logo).center.dx, closeTo(size.width / 2, 1));
      expect(tester.getRect(logo).center.dy, closeTo(size.height / 2, 1));
      expect(tester.takeException(), isNull);
    }
  });
}
