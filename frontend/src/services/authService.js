import { api, demo } from "./api";
import { authenticate, preview, users, requestOwner } from "./demo";
export const authService = {
  requestOwner: async () =>
    demo ? requestOwner() : api("Auth/owner-request", "POST"),
  requestStatus: async (id) =>
    demo ? users().find((u) => u.userId === id) : api("Auth/owner-request"),
  login: (data) =>
    demo ? authenticate(data, false) : api("Auth/login", "POST", data),
  register: (data) =>
    demo ? authenticate(data, true) : api("Auth/register", "POST", data),
  preview: (role) => demo && preview(role),
};
