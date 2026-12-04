import { redirect } from "next/navigation";

/**
 * Compatibilidad: `/admin/estudiantes` pasó a ser `/admin/usuarios`, que además
 * de listar permite editar, cambiar el rol y desactivar/reactivar la cuenta.
 */
export default function AdminEstudiantesRedirect() {
  redirect("/admin/usuarios");
}
