import { api, demo } from "./api";
import { users, changeRole } from "./demo";
import { roles } from "../domain";
export const adminService = {
  setRole: async (id, role, reviewRequest = false) =>
    demo
      ? changeRole(id, role, reviewRequest)
      : api("Admin/users/" + id + "/role", "PUT", {
          role: Object.keys(roles).indexOf(role),
          reviewRequest,
        }),
  users: async () =>
    demo
      ? users()
      : (await api("Admin/users")).map((u) => ({
          ...u,
          role: ["Customer", "Owner", "Admin"][u.role] ?? u.role,
        })),
};
