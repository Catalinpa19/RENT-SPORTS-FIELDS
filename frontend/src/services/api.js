export const demo =
  import.meta.env.MODE === "pages" || import.meta.env.VITE_DEMO === "true";
export const key = demo ? "demo-session" : "sportbook-session";
export function session() {
  const user = JSON.parse(sessionStorage.getItem(key));
  return user?.token && Date.parse(user.expiresAt) > Date.now() ? user : null;
}
export const conflict = "Intervalul este deja ocupat. Alege altă oră.";
export async function api(path, method = "GET", body) {
  const token = session()?.token;
  const base = import.meta.env.DEV
    ? ""
    : (import.meta.env.VITE_API_URL || "").replace(/\/$/, "");
  let res;
  try {
    res = await fetch(base + "/api/" + path, {
      method,
      headers: {
        ...(body &&
          !(body instanceof FormData) && {
            "Content-Type": "application/json",
          }),
        ...(token && { Authorization: "Bearer " + token }),
      },
      body: body instanceof FormData ? body : JSON.stringify(body),
      signal: AbortSignal.timeout(15000),
    });
  } catch {
    throw Error("Conexiunea cu serverul a eșuat. Încearcă din nou.");
  }
  if (res.status === 401 && token && session()?.token === token)
    window.dispatchEvent(new Event("expired"));
  if (res.status === 409 && path === "Bookings") throw Error(conflict);
  const data = await res.json().catch(() => null);
  if (!res.ok)
    throw Error(
      Object.values(data?.errors || {})
        .flat()
        .join(" ") ||
        data?.message ||
        {
          401: "Date de autentificare invalide.",
          403: "Acces interzis.",
          404: "Resursa nu există.",
          409: "Datele există deja.",
        }[res.status] ||
        "Cererea a eșuat (" + res.status + ").",
    );
  return data;
}
