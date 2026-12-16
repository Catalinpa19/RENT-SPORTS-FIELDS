import { api, demo } from "./api";
import { authenticate, preview } from "./demo";
export const authService = {
  login: (data) =>
    demo ? authenticate(data, false) : api("Auth/login", "POST", data),
  register: (data) =>
    demo ? authenticate(data, true) : api("Auth/register", "POST", data),
  preview: (role) => demo && preview(role),
};
