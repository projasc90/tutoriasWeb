import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../features/auth/presentation/auth_controller.dart';
import '../../features/auth/presentation/login_screen.dart';
import '../../features/availability/presentation/availability_screen.dart';
import '../../features/profile/presentation/tutor_profile_screen.dart';
import '../../features/reservations/presentation/reservations_screen.dart';
import '../../features/reservations/presentation/tutor_sessions_screen.dart';
import '../../features/shell/admin_notice_screen.dart';
import '../../features/shell/role_shell.dart';
import '../../features/tutors/presentation/tutor_detail_screen.dart';
import '../../features/tutors/presentation/tutors_screen.dart';
import '../../features/wallet/presentation/student_wallet_screen.dart';
import '../../features/wallet/presentation/tutor_wallet_screen.dart';

/// Rutas de la app.
abstract final class Routes {
  static const String login = '/login';
  static const String adminNotice = '/admin-notice';

  // Estudiante
  static const String tutors = '/tutors';
  static const String reservations = '/reservations';
  static const String studentWallet = '/wallet';

  // Tutor
  static const String sessions = '/sessions';
  static const String availability = '/availability';
  static const String tutorWallet = '/tutor-wallet';
  static const String profile = '/profile';

  // Compartida
  static String tutorDetail(String id) => '/tutors/$id';
}

const Set<String> _studentAreas = {
  Routes.tutors,
  Routes.reservations,
  Routes.studentWallet,
};

const Set<String> _tutorAreas = {
  Routes.sessions,
  Routes.availability,
  Routes.tutorWallet,
  Routes.profile,
};

/// Navegación con guarda declarativa por rol.
///
/// El rol del JWT decide el destino: `Estudiante` → tutores, `Tutor` → sesiones,
/// `Admin` → aviso de «usa el web» (panel fuera de alcance, ADR-023).
final routerProvider = Provider<GoRouter>((ref) {
  final rootKey = GlobalKey<NavigatorState>();
  final authListenable = _AuthListenable(ref);
  ref.onDispose(authListenable.dispose);

  return GoRouter(
    navigatorKey: rootKey,
    initialLocation: Routes.login,
    refreshListenable: authListenable,
    redirect: (context, state) {
      final auth = ref.read(authControllerProvider);
      final location = state.matchedLocation;
      final onLogin = location == Routes.login;

      if (auth.status == AuthStatus.loading) {
        return onLogin ? null : Routes.login;
      }

      if (!auth.isAuthenticated) {
        return onLogin ? null : Routes.login;
      }

      final session = auth.session!;

      // Admin: fuera de alcance, se le indica usar el web.
      if (session.isAdmin) {
        return location == Routes.adminNotice ? null : Routes.adminNotice;
      }

      // Un autenticado en /login va a su home.
      if (onLogin) {
        return session.isTutor ? Routes.sessions : Routes.tutors;
      }

      if (location == Routes.adminNotice) {
        return session.isTutor ? Routes.sessions : Routes.tutors;
      }

      // Guarda cruzada de rol (el detalle de tutor lo ven ambos).
      final isStudentArea = _studentAreas.contains(location);
      final isTutorArea = _tutorAreas.contains(location);

      if (isStudentArea && !session.isStudent) return Routes.sessions;
      if (isTutorArea && !session.isTutor) return Routes.tutors;

      return null;
    },
    routes: [
      GoRoute(
        path: Routes.login,
        builder: (context, state) => const LoginScreen(),
      ),
      GoRoute(
        path: Routes.adminNotice,
        builder: (context, state) => const AdminNoticeScreen(),
      ),
      ShellRoute(
        builder: (context, state, child) => RoleShell(child: child),
        routes: [
          GoRoute(
            path: Routes.tutors,
            builder: (context, state) => const TutorsScreen(),
            routes: [
              GoRoute(
                path: ':id',
                builder: (context, state) =>
                    TutorDetailScreen(tutorId: state.pathParameters['id']!),
              ),
            ],
          ),
          GoRoute(
            path: Routes.reservations,
            builder: (context, state) => const ReservationsScreen(),
          ),
          GoRoute(
            path: Routes.studentWallet,
            builder: (context, state) => const StudentWalletScreen(),
          ),
          GoRoute(
            path: Routes.sessions,
            builder: (context, state) => const TutorSessionsScreen(),
          ),
          GoRoute(
            path: Routes.availability,
            builder: (context, state) => const AvailabilityScreen(),
          ),
          GoRoute(
            path: Routes.tutorWallet,
            builder: (context, state) => const TutorWalletScreen(),
          ),
          GoRoute(
            path: Routes.profile,
            builder: (context, state) => const TutorProfileScreen(),
          ),
        ],
      ),
    ],
  );
});

/// Puente entre el estado de Riverpod y `GoRouter.refreshListenable`.
class _AuthListenable extends ChangeNotifier {
  _AuthListenable(Ref ref) {
    ref.listen<AuthState>(
      authControllerProvider,
      (previous, next) => notifyListeners(),
      fireImmediately: false,
    );
  }
}
