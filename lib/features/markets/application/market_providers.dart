import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';

final marketListProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(marketRepositoryProvider).list(),
);
