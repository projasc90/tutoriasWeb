"use client";

/**
 * Panel del estudiante → Mi perfil: nombre visible editable y teléfono de
 * contacto opcional. El correo de la cuenta de Google es de solo lectura.
 * Espejo de /tutor/perfil con el patrón visual de /estudiante/monedero.
 */

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { StudentProfileForm } from "@/components/estudiante/profile/student-profile-form";
import { useAuth } from "@/hooks/use-auth";
import { useMyProfile } from "@/hooks/use-my-profile";

export default function StudentPerfilPage() {
  const router = useRouter();
  const { state: authState, refreshProfile } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { profile, isLoading, isError, error, saving, saved, saveError, save } =
    useMyProfile(token);

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  // Relee el perfil del servidor para que el menú muestre el nombre vigente
  // aunque la sesión persistida se haya quedado con el anterior.
  useEffect(() => {
    if (token) void refreshProfile();
  }, [token, refreshProfile]);

  if (authState.status === "loading" || authState.status === "anonymous" || isLoading) {
    return (
      <main className="flex min-h-screen flex-1 flex-col bg-background">
        <div className="mx-auto max-w-4xl px-6 py-12">
          <p className="text-body-lg text-on-surface-variant">Cargando tu perfil…</p>
        </div>
      </main>
    );
  }

  if (isError || !profile) {
    return (
      <main className="flex min-h-screen flex-1 flex-col bg-background">
        <div className="mx-auto flex w-full max-w-4xl flex-col items-center gap-4 px-6 py-24 text-center">
          <span className="grid h-16 w-16 place-items-center rounded-full bg-surface-container-high">
            <MaterialIcon name="person_off" className="text-[32px] text-on-surface-variant" />
          </span>
          <h1 className="text-headline-sm font-bold text-on-surface">No se pudo cargar tu perfil</h1>
          <p className="max-w-md text-body-md text-on-surface-variant">
            {error ?? "Inténtalo de nuevo en unos momentos."}
          </p>
        </div>
      </main>
    );
  }

  return (
    <main className="flex min-h-screen flex-1 flex-col bg-background">
      <section className="border-b border-outline-variant/40 bg-surface-container-low">
        <div className="mx-auto max-w-4xl px-6 py-10 lg:px-12">
          <h1 className="text-headline-lg font-bold text-on-surface">Mi perfil</h1>
          <p className="mt-1 text-body-md text-on-surface-variant">
            Actualiza tus datos personales de contacto.
          </p>
        </div>
      </section>

      <section className="mx-auto w-full max-w-4xl px-6 py-10 lg:px-12">
        <div className="rounded-xl border border-outline-variant bg-surface-container-lowest p-6">
          <StudentProfileForm
            profile={profile}
            saving={saving}
            saved={saved}
            saveError={saveError}
            onSave={(payload) => void save(payload)}
          />
        </div>
      </section>
    </main>
  );
}
