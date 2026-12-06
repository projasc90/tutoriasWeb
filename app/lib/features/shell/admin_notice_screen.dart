import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/theme/app_theme.dart';
import '../../core/widgets/state_views.dart';
import '../auth/presentation/auth_controller.dart';
import 'role_shell.dart';

/// Aviso para cuentas con rol Admin: el back-office vive en el sitio web.
class AdminNoticeScreen extends ConsumerWidget {
  const AdminNoticeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(currentSessionProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Cuenta de administración'),
        actions: const [SignOutButton()],
      ),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 460),
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                SectionCard(
                  accentColor: AppColors.tertiaryContainer,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          const Icon(
                            Icons.desktop_windows_rounded,
                            color: AppColors.tertiary,
                            size: 22,
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Text(
                              'El panel administrativo está en la web',
                              style: Theme.of(context).textTheme.titleMedium,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      Text(
                        'Hola ${session?.fullName ?? ''}. Las tareas de '
                        'administración (pagos, verificaciones, liquidaciones y '
                        'configuración) se hacen desde el sitio web. Esta app '
                        'es solo para estudiantes y docentes.',
                        style: Theme.of(context).textTheme.bodyMedium
                            ?.copyWith(height: 1.55),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
