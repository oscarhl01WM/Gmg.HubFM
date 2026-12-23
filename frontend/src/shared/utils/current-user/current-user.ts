/** Identidad temporal exclusivamente para la interfaz de desarrollo. */
export function getCurrentUser(
  environment = process.env.NODE_ENV,
): { role: "admin" } | null {
  return environment === "development" || environment === "test"
    ? { role: "admin" }
    : null;
}
