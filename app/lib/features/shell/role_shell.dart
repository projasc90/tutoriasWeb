import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/router/app_router.dart';
import '../../core/theme/app_theme.dart';
import '../auth/presentation/auth_controller.dart';

/// Contenedor con la barra de navegación del rol activo.
class RoleShell extends ConsumerWidget {
  const RoleShell({required this.child, super.key});

  final Widget child;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(currentSessionProvider);
    final location = GoRouterState.of(context).matchedLocation;

    final destinations = session != null && session.isTutor
        ? _tutorDestinations
        : _studentDestinations;

    final currentIndex = _indexFor(destinations, location);

    return Scaffold(
      body: child,
      bottomNavigationBar: NavigationBar(
        selectedIndex: currentIndex,
        onDestinationSelected: (index) => context.go(destinations[index].route),
        destinations: [
          for (final item in destinations)
            NavigationDestination(
              icon: Icon(item.icon),
              selectedIcon: Icon(item.selectedIcon),
              label: item.label,
            ),
        ],
      ),
    );
  }

  int _indexFor(List<_Destination> destinations, String location) {
    for (var i = 0; i < destinations.length; i++) {
      if (location == destinations[i].route ||
          location.startsWith('${destinations[i].route}/')) {
        return i;
      }
    }
    return 0;
  }
}

class _Destination {
  const _Destination({
    required this.route,
    required this.label,
    required this.icon,
    required this.selectedIcon,
  });

  final String route;
  final String label;
  final IconData icon;
  final IconData selectedIcon;
}

const List<_Destination> _studentDestinations = [
  _Destination(
    route: Routes.tutors,
    label: 'Buscar',
    icon: Icons.search_rounded,
    selectedIcon: Icons.search_rounded,
  ),
  _Destination(
    route: Routes.reservations,
    label: 'Mis tutorías',
    icon: Icons.event_note_outlined,
    selectedIcon: Icons.event_note_rounded,
  ),
  _Destination(
    route: Routes.studentWallet,
    label: 'Monedero',
    icon: Icons.account_balance_wallet_outlined,
    selectedIcon: Icons.account_balance_wallet_rounded,
  ),
];

const List<_Destination> _tutorDestinations = [
  _Destination(
    route: Routes.sessions,
    label: 'Sesiones',
    icon: Icons.view_agenda_outlined,
    selectedIcon: Icons.view_agenda_rounded,
  ),
  _Destination(
    route: Routes.availability,
    label: 'Agenda',
    icon: Icons.calendar_month_outlined,
    selectedIcon: Icons.calendar_month_rounded,
  ),
  _Destination(
    route: Routes.tutorWallet,
    label: 'Ganancias',
    icon: Icons.payments_outlined,
    selectedIcon: Icons.payments_rounded,
  ),
  _Destination(
    route: Routes.profile,
    label: 'Perfil',
    icon: Icons.person_outline_rounded,
    selectedIcon: Icons.person_rounded,
  ),
];

/// Botón de cerrar sesión reutilizable (AppBar del shell).
class SignOutButton extends ConsumerWidget {
  const SignOutButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return IconButton(
      tooltip: 'Cerrar sesión',
      icon: const Icon(Icons.logout_rounded, color: AppColors.onSurfaceVariant),
      onPressed: () => ref.read(authControllerProvider.notifier).signOut(),
    );
  }
}
