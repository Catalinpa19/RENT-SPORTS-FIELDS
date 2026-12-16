import { api, demo, session } from "./api";
import { list, change } from "./demo";
import { statuses } from "../domain";
const normalize = (b) => ({
  ...b,
  status: Object.keys(statuses)[b.status] ?? b.status,
});
export const bookingService = {
  all: async () =>
    demo ? list("bookings") : (await api("Bookings")).map(normalize),
  get: async (id) =>
    demo
      ? list("bookings").find((b) => b.id === id)
      : normalize(await api("Bookings/" + id)),
  create: async (data) =>
    demo
      ? change("bookings", null, data)
      : api(
          "Bookings",
          "POST",
          import.meta.env.VITE_INCLUDE_CUSTOMER_ID === "true"
            ? { ...data, customerId: session().userId }
            : data,
        ),
  cancel: async (id) =>
    demo
      ? change("bookings", id, { status: "Cancelled" })
      : api("Bookings/" + id + "/cancel", "PUT"),
};
