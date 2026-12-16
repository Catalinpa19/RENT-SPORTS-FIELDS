import { demo } from "./api";
import { users } from "./demo";
export const adminService = { users: async () => (demo ? users() : null) };
