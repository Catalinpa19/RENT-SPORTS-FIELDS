import { api, demo } from "./api";
import { list, change } from "./demo";
import { sports } from "../domain";
const payload = (data) => ({
  ...data,
  sport: Object.keys(sports).indexOf(data.sport),
});
export const fieldService = {
  all: async () => (demo ? list("fields") : api("Fields")),
  get: async (id) =>
    demo ? list("fields").find((f) => f.id === id) : api("Fields/" + id),
  create: async (data) =>
    demo ? change("fields", null, data) : api("Fields", "POST", payload(data)),
  update: async (id, data) =>
    demo
      ? change("fields", id, data)
      : api("Fields/" + id, "PUT", payload(data)),
  remove: async (id) =>
    demo ? change("fields", id) : api("Fields/" + id, "DELETE"),
};
