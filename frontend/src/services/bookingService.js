import { api, demo } from "./api";
import { list, change } from "./demo";
import { statuses } from "../domain";
const normalize = (b) => ({
  ...b,
  status: Object.keys(statuses)[b.status] ?? b.status,
});
export const bookingService = {
  availability: async (fieldId, date) => {
    const start = new Date(date + "T00:00:00"),
      end = new Date(start);
    end.setDate(end.getDate() + 1);
    if (demo)
      return list("bookings").filter(
        (b) =>
          b.fieldId === fieldId &&
          b.status !== "Cancelled" &&
          Date.parse(b.startsAt) < end &&
          Date.parse(b.endsAt) > start,
      );
    return api(
      "Bookings/availability?" +
        new URLSearchParams({
          fieldId,
          from: start.toISOString(),
          to: end.toISOString(),
        }),
    );
  },
  all: async () =>
    demo ? list("bookings") : (await api("Bookings")).map(normalize),
  get: async (id) =>
    demo
      ? list("bookings").find((b) => b.id === id)
      : normalize(await api("Bookings/" + id)),
  create: async (data) =>
    demo ? change("bookings", null, data) : api("Bookings", "POST", data),
  decide: async (id, confirm) =>
    demo
      ? change("bookings", id, { status: confirm ? "Confirmed" : "Cancelled" })
      : api("Bookings/" + id + (confirm ? "/confirm" : "/reject"), "PUT"),
  checkout: async (id) => api("payments/" + id, "POST"),
  cancel: async (id) =>
    demo
      ? change("bookings", id, { status: "Cancelled" })
      : api("Bookings/" + id + "/cancel", "PUT"),
};
