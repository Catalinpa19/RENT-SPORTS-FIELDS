import { conflict, session } from "./api";
import { overlaps } from "../domain";
const accounts = ["Customer", "Owner", "Admin"].map((role, i) => ({
  role,
  userId: i + 1,
  firstName: ["Ana", "Dan", "Ioana"][i],
  lastName: "Popescu",
  email: role.toLowerCase() + "@example.test",
}));
const fields = [
  [
    "Arena Verde",
    "Football",
    "Cluj-Napoca, Gheorgheni",
    150,
    "Gazon sintetic, nocturnă și vestiare pentru două echipe.",
  ],
  [
    "Tenis Club Central",
    "Tennis",
    "București, Herăstrău",
    80,
    "Teren de zgură în aer liber, cu bănci la umbră.",
  ],
  [
    "Padel Point",
    "Padel",
    "Brașov, Tractorul",
    120,
    "Teren panoramic pentru meciuri de dublu.",
  ],
  [
    "Sala Olimpia",
    "Basketball",
    "București, Vitan",
    180,
    "Parchet sportiv și două panouri reglabile.",
  ],
  [
    "Beach Arena",
    "Volleyball",
    "Constanța, Mamaia",
    90,
    "Teren cu nisip fin, lângă plajă.",
  ],
].map(([name, sport, location, pricePerHour, description], i) => ({
  id: i + 1,
  name,
  sport,
  location,
  pricePerHour,
  description,
  ownerId: 2,
}));
const future = (h) => new Date(Date.now() + h * 3600000).toISOString();
const db = JSON.parse(sessionStorage.getItem("sportbook-demo")) || {
  accounts,
  fields,
  bookings: [
    {
      id: 1,
      fieldId: 1,
      customerId: 1,
      startsAt: future(24),
      endsAt: future(25),
      status: "Confirmed",
      notes: "",
    },
  ],
};
function save() {
  sessionStorage.setItem("sportbook-demo", JSON.stringify(db));
}
function login({ digest, ...user }) {
  return { ...user, expiresAt: future(2), token: "local-demo" };
}
export const preview = (role) => login(accounts.find((a) => a.role === role));
export async function authenticate({ password, ...profile }, register) {
  const found = db.accounts.find(
    (a) => a.email.toLowerCase() === profile.email.toLowerCase(),
  );
  const digest = String(
    new Uint8Array(
      await crypto.subtle.digest(
        "SHA-256",
        new TextEncoder().encode(profile.email.toLowerCase() + password),
      ),
    ),
  );
  if (!register) {
    if (found?.digest !== digest) throw Error("Email sau parolă incorectă.");
    return login(found);
  }
  if (found) throw Error("Adresa este deja folosită.");
  const account = {
    ...profile,
    digest,
    role: "Customer",
    userId: db.accounts.length + 1,
  };
  db.accounts.push(account);
  save();
  return login(account);
}
export const users = () => db.accounts.map(({ digest, ...u }) => u);
export function list(name) {
  return structuredClone(db[name]);
}
export function change(name, id, data) {
  const items = db[name];
  const index = items.findIndex((i) => i.id === id);
  if (id && index < 0) throw Error("Element inexistent.");
  if (!id) {
    if (name === "bookings") {
      if (items.some((b) => overlaps(b, data))) throw Error(conflict);
      data = { ...data, status: "Pending", customerId: session().userId };
    }
    items.push({ ...data, id: Date.now() });
  } else if (data) items[index] = { ...items[index], ...data };
  else {
    if (db.bookings.some((b) => b.fieldId === id && b.status !== "Cancelled"))
      throw Error("Terenul are rezervări active.");
    items.splice(index, 1);
  }
  save();
}
