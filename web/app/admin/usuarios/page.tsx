"use client";

/**
 * Panel admin: gestión de usuarios (solo rol Admin).
 *
 * Reemplaza a `/admin/estudiantes` (que solo listaba) con las acciones que el
 * Admin necesita: editar el nombre, cambiar el rol y desactivar/reactivar la
 * cuenta. Los tutores se editan además en `TutorEditDialog` (perfil profesional).
 *
 * Guard client-side con useAuth — la autorización real la aplica el backend con
 * `[Authorize(Roles=Admin)]`; esta página solo oculta la vista.
 */

import { useState } from "react";
import Link from "next/link";
import { MaterialIcon } from "@/components/material-icon";
import { UserEditDialog } from "@/components/admin/user-edit-dialog";
import { DeactivateDialog } from "@/components/admin/deactivate-dialog";
import { TutorEditDialog } from "@/components/admin/tutor-edit-dialog";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { useAdminUsers } from "@/hooks/use-admin-users";
import { changeUserRole, updateAdminUser } from "@/lib/api";
import { formatLongDateEsCr } from "@/lib/time";
import type { AdminUser } from "@/lib/api";

const ROLE_LABEL: Record<AdminUser["role"], string> = {
  Estudiante: "Estudiante",
  Tutor: "Tutor",
  Admin: "Admin",
};

const ROLE_TONE: Record<AdminUser["role"], string> = {
  Estudiante: "bg-primary-container text-on-primary-container",
  Tutor: "bg-secondary-container text-on-secondary-container",
  Admin: "bg-tertiary-container text-on-tertiary-container",
};

const ROLE_FILTERS = ["Todos", "Estudiante", "Tutor", "Admin"] as const;
const ROLES: AdminUser["role"][] = ["Estudiante", "Tutor", "Admin"];

export default function AdminUsuariosPage() {
  const { state: authState } = useAuth();

  const isAdmin = authState.status === "authenticated" && authState.session.role === "Admin";
  const token = authState.status === "authenticated" ? authState.session.token : "";
  const currentUserId = authState.status === "authenticated" ? authState.session.id : "";

  const [query, setQuery] = useState("");
  const [roleFilter, setRoleFilter] = useState<(typeof ROLE_FILTERS)[number]>("Todos");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const { state, reload } = useAdminUsers(isAdmin ? token : "", {
    query: query || undefined,
    role: roleFilter === "Todos" ? undefined : roleFilter,
    page,
    pageSize,
  });

  const [actionError, setActionError] = useState<string | null>(null);
  const toast = useToast();
  const [busyId, setBusyId] = useState<string | null>(null);

  const [editing, setEditing] = useState<AdminUser | null>(null);
  const [deactivating, setDeactivating] = useState<AdminUser | null>(null);
  const [editingTutor, setEditingTutor] = useState<AdminUser | null>(null);

  const data = state.status === "success" ? state.data : null;
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / pageSize)) : 1;

  const onRoleChange = async (user: AdminUser, role: AdminUser["role"]) => {
    setActionError(null);
    setBusyId(user.id);
    const result = await changeUserRole(token, user.id, role);
    setBusyId(null);
    if (result.ok) {
      toast.success(`Rol actualizado a ${role}.`);
      reload();
    } else {
      setActionError(result.error);
      toast.error(result.error);
    }
  };

  const onSaveName = async (fullName: string) => {
    if (!editing) return;
    setActionError(null);
    setBusyId(editing.id);
    const result = await updateAdminUser(token, editing.id, { fullName });
    setBusyId(null);
    if (result.ok) {
      toast.success("Datos del usuario actualizados.");
      setEditing(null);
      reload();
    } else {
      setActionError(result.error);
      toast.error(result.error);
    }
  };

  const onToggleActive = async (reason: string | undefined) => {
    if (!deactivating) return;
    setActionError(null);
    setBusyId(deactivating.id);
    const result = await updateAdminUser(token, deactivating.id, {
      isActive: !deactivating.isActive,
      reason,
    });
    setBusyId(null);
    if (result.ok) {
      toast.success(deactivating.isActive ? "Cuenta desactivada." : "Cuenta reactivada.");
      setDeactivating(null);
      reload();
    } else {
      setActionError(result.error);
      toast.error(result.error);
    }
  };

  return (
    <main className="mx-auto w-full max-w-7xl flex-1 px-6 py-10 lg:px-12">
      <header className="mb-8 flex flex-col gap-2">
        <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-secondary-container px-3 py-1 text-label-md font-semibold text-on-secondary-container">
          <MaterialIcon name="admin_panel_settings" className="text-[16px]" />
          Panel de administración
        </span>
        <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">Usuarios</h1>
        <p className="text-body-md text-on-surface-variant">
          Estudiantes y tutores registrados. Puedes editar sus datos, cambiar el rol o desactivar
          la cuenta si es necesario.
        </p>
      </header>

      {!isAdmin && authState.status !== "loading" ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-error/30 bg-error-container/20 py-20 text-center">
          <div className="mb-4 grid h-16 w-16 place-items-center rounded-full bg-error-container">
            <MaterialIcon name="lock" className="text-[28px] text-on-error-container" />
          </div>
          <h2 className="mb-2 text-title-md font-bold text-on-surface">Acceso restringido</h2>
          <p className="mb-6 max-w-xs text-body-md text-on-surface-variant">
            Este panel es solo para administradores. Inicia sesión con una cuenta Admin.
          </p>
          <Link
            href="/login"
            className="rounded-lg bg-primary px-6 py-2.5 text-label-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant"
          >
            Iniciar sesión
          </Link>
        </div>
      ) : isAdmin ? (
        <>
          {actionError && (
            <p
              role="alert"
              className="mb-5 rounded-lg bg-error-container p-3 text-label-md text-on-error-container"
            >
              {actionError}
            </p>
          )}

          <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-center">
            <div className="relative flex-1">
              <MaterialIcon
                name="search"
                className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-[20px] text-on-surface-variant"
              />
              <input
                type="search"
                value={query}
                onChange={(e) => {
                  setQuery(e.target.value);
                  setPage(1);
                }}
                placeholder="Buscar por nombre o correo…"
                aria-label="Buscar usuarios por nombre o correo"
                className="w-full rounded-lg border border-outline-variant bg-surface-container-lowest py-2.5 pl-10 pr-3.5 text-sm text-on-surface placeholder:text-outline transition-colors focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
              />
            </div>
            <div
              role="group"
              aria-label="Filtrar por rol"
              className="flex items-center gap-1 rounded-lg bg-surface-container-low p-1"
            >
              {ROLE_FILTERS.map((r) => (
                <button
                  key={r}
                  type="button"
                  aria-pressed={roleFilter === r}
                  onClick={() => {
                    setRoleFilter(r);
                    setPage(1);
                  }}
                  className={
                    roleFilter === r
                      ? "rounded bg-surface-container-lowest px-3 py-1.5 text-label-md font-semibold text-on-surface shadow-sm"
                      : "rounded px-3 py-1.5 text-label-md font-semibold text-on-surface-variant transition-colors hover:text-on-surface"
                  }
                >
                  {r}
                </button>
              ))}
            </div>
          </div>

          {state.status === "loading" ? (
            <div className="flex flex-col gap-3" aria-busy="true">
              {Array.from({ length: 5 }).map((_, i) => (
                <div key={i} className="h-20 animate-pulse rounded-xl bg-surface-container-lowest shadow-sm" />
              ))}
            </div>
          ) : state.status === "error" ? (
            <div className="flex flex-col items-center justify-center rounded-xl border border-error/30 bg-error-container/20 py-16 text-center">
              <div className="mb-4 grid h-16 w-16 place-items-center rounded-full bg-error-container">
                <MaterialIcon name="cloud_off" className="text-[28px] text-on-error-container" />
              </div>
              <h2 className="mb-2 text-title-md font-bold text-on-surface">No se pudo cargar el listado</h2>
              <p className="mb-6 max-w-xs text-body-md text-on-surface-variant">{state.error}</p>
              <button
                type="button"
                onClick={reload}
                className="rounded-lg bg-primary px-6 py-2.5 text-label-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant"
              >
                Reintentar
              </button>
            </div>
          ) : data && data.items.length === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-xl bg-surface-container-lowest py-16 text-center shadow-sm">
              <MaterialIcon name="person_search" className="text-[40px] text-on-surface-variant" />
              <p className="mt-2 text-body-md text-on-surface-variant">
                No hay usuarios que coincidan con la búsqueda.
              </p>
            </div>
          ) : data ? (
            <>
              <p className="mb-3 text-label-md text-on-surface-variant" aria-live="polite">
                {data.totalCount} usuario{data.totalCount === 1 ? "" : "s"} · página {data.page} de {totalPages}
              </p>
              <ul className="flex flex-col gap-3">
                {data.items.map((u) => {
                  const isSelf = u.id === currentUserId;
                  const busy = busyId === u.id;
                  return (
                    <li
                      key={u.id}
                      className="flex flex-col gap-3 rounded-xl bg-surface-container-lowest p-4 shadow-sm sm:flex-row sm:items-center"
                    >
                      <div
                        className={`grid h-10 w-10 shrink-0 place-items-center rounded-full text-label-md font-bold ${
                          u.isActive
                            ? "bg-primary-container text-on-primary-container"
                            : "bg-surface-container-high text-on-surface-variant"
                        }`}
                      >
                        {initialsOf(u.fullName)}
                      </div>

                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <p className="truncate text-title-md font-bold text-on-surface">{u.fullName}</p>
                          <span className={`rounded-full px-2.5 py-0.5 text-label-sm font-semibold ${ROLE_TONE[u.role]}`}>
                            {ROLE_LABEL[u.role]}
                          </span>
                          {!u.isActive && (
                            <span className="inline-flex items-center gap-1 rounded-full bg-error-container px-2.5 py-0.5 text-label-sm font-semibold text-on-error-container">
                              <MaterialIcon name="block" className="text-[14px]" />
                              Desactivada
                            </span>
                          )}
                        </div>
                        <p className="truncate text-label-md text-on-surface-variant">{u.email}</p>
                        <p className="mt-0.5 text-label-sm text-on-surface-variant">
                          Registrado {formatLongDateEsCr(u.createdAt)}
                          {u.deactivatedAt && ` · Desactivada ${formatLongDateEsCr(u.deactivatedAt)}`}
                        </p>
                      </div>

                      <div className="flex flex-wrap items-center gap-2">
                        <label className="sr-only" htmlFor={`rol-${u.id}`}>
                          Rol de {u.fullName}
                        </label>
                        <select
                          id={`rol-${u.id}`}
                          value={u.role}
                          disabled={busy || isSelf}
                          onChange={(e) => void onRoleChange(u, e.target.value as AdminUser["role"])}
                          className="rounded-lg border border-outline-variant bg-surface-container-lowest px-2.5 py-1.5 text-label-md font-semibold text-on-surface disabled:opacity-40"
                        >
                          {ROLES.map((r) => (
                            <option key={r} value={r}>
                              {ROLE_LABEL[r]}
                            </option>
                          ))}
                        </select>

                        <button
                          type="button"
                          onClick={() => setEditing(u)}
                          disabled={busy}
                          className="inline-flex items-center gap-1 rounded-lg border border-outline-variant px-3 py-1.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-40"
                        >
                          <MaterialIcon name="edit" className="text-[18px]" />
                          Editar
                        </button>

                        {u.role === "Tutor" && (
                          <button
                            type="button"
                            onClick={() => setEditingTutor(u)}
                            disabled={busy}
                            className="inline-flex items-center gap-1 rounded-lg border border-outline-variant px-3 py-1.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-40"
                          >
                            <MaterialIcon name="badge" className="text-[18px]" />
                            Perfil tutor
                          </button>
                        )}

                        <button
                          type="button"
                          onClick={() => setDeactivating(u)}
                          disabled={busy || isSelf}
                          className={`inline-flex items-center gap-1 rounded-lg px-3 py-1.5 text-label-md font-semibold transition-colors disabled:opacity-40 ${
                            u.isActive
                              ? "border border-error/40 text-error hover:bg-error-container/30"
                              : "border border-primary/40 text-primary hover:bg-primary-container/30"
                          }`}
                        >
                          <MaterialIcon name={u.isActive ? "block" : "check_circle"} className="text-[18px]" />
                          {u.isActive ? "Desactivar" : "Reactivar"}
                        </button>
                      </div>
                    </li>
                  );
                })}
              </ul>

              {totalPages > 1 && (
                <nav aria-label="Paginación de usuarios" className="mt-6 flex items-center justify-center gap-2">
                  <button
                    type="button"
                    disabled={page <= 1}
                    onClick={() => setPage((p) => Math.max(1, p - 1))}
                    className="rounded-lg border border-outline px-3 py-1.5 text-label-md font-semibold text-on-surface disabled:opacity-40"
                  >
                    Anterior
                  </button>
                  <span className="text-label-md text-on-surface-variant">
                    {page} / {totalPages}
                  </span>
                  <button
                    type="button"
                    disabled={page >= totalPages}
                    onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                    className="rounded-lg border border-outline px-3 py-1.5 text-label-md font-semibold text-on-surface disabled:opacity-40"
                  >
                    Siguiente
                  </button>
                </nav>
              )}
            </>
          ) : null}
        </>
      ) : null}

      {editing && (
        <UserEditDialog
          user={editing}
          submitting={busyId === editing.id}
          onSave={onSaveName}
          onCancel={() => setEditing(null)}
        />
      )}

      {deactivating && (
        <DeactivateDialog
          user={deactivating}
          submitting={busyId === deactivating.id}
          onConfirm={onToggleActive}
          onCancel={() => setDeactivating(null)}
        />
      )}

      {editingTutor && (
        <TutorEditDialog
          user={editingTutor}
          token={token}
          onClose={() => setEditingTutor(null)}
          onSaved={reload}
        />
      )}
    </main>
  );
}

function initialsOf(fullName: string): string {
  return fullName
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((w) => w[0]?.toUpperCase() ?? "")
    .join("");
}
