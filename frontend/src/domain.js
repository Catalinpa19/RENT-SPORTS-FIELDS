export const sports = {
  Football: "Fotbal",
  Tennis: "Tenis",
  Basketball: "Baschet",
  Volleyball: "Volei",
  Padel: "Padel",
};
export const statuses = {
  Pending: "În așteptare",
  Confirmed: "Confirmată",
  Cancelled: "Anulată",
};
export const roles = {
  Customer: "Client",
  Owner: "Proprietar",
  Admin: "Administrator",
};
export const money = (value) =>
  new Intl.NumberFormat("ro-RO", { maximumFractionDigits: 2 }).format(value) +
  " lei";
const normalize = (s) =>
  s.normalize("NFD").replace(/\p{M}/gu, "").toLowerCase().trim();
export const matches = (f, sport, location) =>
  (!sport || f.sport === sport) &&
  normalize(f.location).includes(normalize(location));
export const visibleBookings = (list, fields, user) =>
  list.filter(
    (b) =>
      user.role === "Admin" ||
      (user.role === "Customer"
        ? b.customerId === user.userId
        : fields.some((f) => f.id === b.fieldId && f.ownerId === user.userId)),
  );
export const overlaps = (a, b) =>
  a.fieldId === b.fieldId &&
  a.status !== "Cancelled" &&
  Date.parse(a.startsAt) < Date.parse(b.endsAt) &&
  Date.parse(a.endsAt) > Date.parse(b.startsAt);
export function interval(date, start, end) {
  const from = new Date(date + "T" + start),
    to = new Date(date + "T" + end);
  if (!(from > Date.now())) throw Error("Alege o oră de început în viitor.");
  if (!(to > from))
    throw Error("Ora de final trebuie să fie după ora de început.");
  return { startsAt: from.toISOString(), endsAt: to.toISOString() };
}
